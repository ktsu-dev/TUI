// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.TUI.Core.Services;

using System.Globalization;
using ktsu.TUI.Core.Contracts;
using ktsu.TUI.Core.Elements.Primitives;
using ktsu.TUI.Core.Models;
using Spectre.Console;

/// <summary>
/// Console provider implementation using Spectre.Console
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="SpectreConsoleProvider"/> class
/// </remarks>
/// <param name="console">The Spectre.Console instance to use</param>
public class SpectreConsoleProvider(IAnsiConsole? console = null) : IConsoleProvider
{
	private readonly IAnsiConsole _console = console ?? AnsiConsole.Console;
	private readonly Func<ConsoleKeyInfo> _readKey = () => Console.ReadKey(true);
	private readonly Func<bool> _keyAvailable = () => Console.KeyAvailable;

	/// <summary>
	/// How often a cancellable read checks for a key. Short enough that typing does not feel
	/// delayed, long enough that waiting for a key costs next to nothing.
	/// </summary>
	internal static readonly TimeSpan KeyPollInterval = TimeSpan.FromMilliseconds(15);

	/// <summary>
	/// Initializes a new instance of the <see cref="SpectreConsoleProvider"/> class that reads keys
	/// from <paramref name="readKey"/> instead of <see cref="Console.ReadKey(bool)"/>, so tests can
	/// feed it input.
	/// </summary>
	/// <param name="console">The Spectre.Console instance to use</param>
	/// <param name="readKey">Reads the next key.</param>
	internal SpectreConsoleProvider(IAnsiConsole? console, Func<ConsoleKeyInfo> readKey)
		: this(console, readKey, keyAvailable: () => true)
	{
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="SpectreConsoleProvider"/> class that reads keys
	/// from <paramref name="readKey"/> and asks <paramref name="keyAvailable"/> whether one is
	/// waiting, instead of using <see cref="Console"/>, so tests can feed it input.
	/// </summary>
	/// <param name="console">The Spectre.Console instance to use</param>
	/// <param name="readKey">Reads the next key.</param>
	/// <param name="keyAvailable">Reports whether a key is waiting to be read.</param>
	internal SpectreConsoleProvider(IAnsiConsole? console, Func<ConsoleKeyInfo> readKey, Func<bool> keyAvailable)
		: this(console)
	{
		_readKey = readKey;
		_keyAvailable = keyAvailable;
	}

	/// <inheritdoc />
	public Dimensions Dimensions => new(_console.Profile.Width, _console.Profile.Height);

	/// <inheritdoc />
	public void Clear() => _console.Clear();

	/// <inheritdoc />
	/// <remarks>
	/// Elements draw at their own <see cref="IUIElement.Position"/>, and every write moves the
	/// cursor itself, so moving the cursor first used to have no effect and the element was drawn
	/// where it already was. Its writes are shifted by the difference instead, which leaves the
	/// element and its layout untouched (ktsu-dev/TUI#156).
	/// </remarks>
	public void Render(IUIElement element, Position position)
	{
		Ensure.NotNull(element);

		if (!element.IsVisible)
		{
			return;
		}

		Position offset = position - element.Position;
		element.Render(offset == Position.Origin ? this : new OffsetConsoleProvider(this, offset));
	}

	/// <inheritdoc />
	public void WriteAt(string text, Position position, TextStyle? style = null)
	{
		if (string.IsNullOrEmpty(text))
		{
			return;
		}

		// Nothing written may command the terminal: a control character from the text would move
		// the cursor, recolour or clear the screen. Elements normalise their own text, so this only
		// catches text reaching the provider some other way (ktsu-dev/TUI#159).
		text = ReplaceControlCharacters(text);

		// Clip to the screen before moving the cursor. SetCursorPosition ignores an off-screen
		// position, so writing anyway would put the text wherever the last write left the cursor,
		// and text running past the right edge would wrap onto the next line (ktsu-dev/TUI#139).
		string visibleText = ClipToScreen(text, position, out Position visiblePosition);
		if (visibleText.Length == 0)
		{
			return;
		}

		SetCursorPosition(visiblePosition);

		if (style.HasValue)
		{
			_console.Write(CreateStyledText(visibleText, style.Value));
		}
		else
		{
			_console.Write(visibleText);
		}
	}

	/// <inheritdoc />
	public async Task<InputResult> ReadInputAsync() =>
		await Task.Run(() => ToInputResult(_readKey())).ConfigureAwait(false);

	/// <inheritdoc />
	/// <remarks>
	/// <see cref="Console.ReadKey(bool)"/> cannot be interrupted, so this waits for
	/// <see cref="Console.KeyAvailable"/> and reads only once a key is there. A cancelled read
	/// therefore leaves no thread blocked in ReadKey to take the next key (ktsu-dev/TUI#149).
	/// </remarks>
	public Task<InputResult> ReadInputAsync(CancellationToken cancellationToken) =>
		Task.Run(
			async () =>
			{
				while (!_keyAvailable())
				{
					await Task.Delay(KeyPollInterval, cancellationToken).ConfigureAwait(false);
				}

				return ToInputResult(_readKey());
			},
			cancellationToken);

	/// <summary>
	/// Converts a key read from the console into an input result.
	/// </summary>
	/// <param name="keyInfo">The key that was read.</param>
	/// <returns>The input result.</returns>
	internal static InputResult ToInputResult(ConsoleKeyInfo keyInfo)
	{
		// Handle special cases. Ctrl+C normally arrives as an interrupt signal rather than as
		// a key, and UIApplication handles it there; this branch only fires for a host that
		// has set Console.TreatControlCAsInput. Escape is an ordinary key: UIApplication offers it
		// to the element tree first and exits only when nothing handles it, so an element can use
		// it to close a dialog or cancel an edit (ktsu-dev/TUI#186).
		if (IsControlC(keyInfo))
		{
			return InputResult.Exit();
		}

		// Keep the typed character alongside the key. Only the character tells '!' from '1', and
		// only it reflects Caps Lock and the keyboard layout, so text entry needs it
		// (ktsu-dev/TUI#152). The key and modifiers stay, so key-based handlers are unaffected.
		InputResult result = InputResult.FromKey(keyInfo.Key, keyInfo.Modifiers);
		return keyInfo.KeyChar != '\0' && !char.IsControl(keyInfo.KeyChar)
			? result with { Character = keyInfo.KeyChar }
			: result;
	}

	/// <summary>
	/// Whether a key is Ctrl+C rather than a character typed with AltGr+C.
	/// </summary>
	/// <remarks>
	/// Windows reports AltGr as Ctrl+Alt, so on layouts where AltGr+C types a character ("ć" on
	/// Polish, "&amp;" on Hungarian) the key arrives as C with Control set. The ETX character is
	/// what identifies a real Ctrl+C; without it, Control has to come without Alt
	/// (ktsu-dev/TUI#237).
	/// </remarks>
	/// <param name="keyInfo">The key that was read.</param>
	/// <returns><see langword="true"/> if the key is Ctrl+C.</returns>
	private static bool IsControlC(ConsoleKeyInfo keyInfo) =>
		keyInfo.Key == ConsoleKey.C &&
		(keyInfo.KeyChar == '\u0003' ||
			(keyInfo.Modifiers.HasFlag(ConsoleModifiers.Control) && !keyInfo.Modifiers.HasFlag(ConsoleModifiers.Alt)));

	/// <inheritdoc />
	/// <remarks>
	/// Writes to the injected console rather than <see cref="Console"/>, and leaves the cursor where
	/// it is (ktsu-dev/TUI#153).
	/// </remarks>
	public void SetCursorVisibility(bool visible) => _console.Cursor.Show(visible);

	/// <inheritdoc />
	public void SetCursorPosition(Position position)
	{
		if (position.X >= 0 && position.Y >= 0 &&
			position.X < Dimensions.Width && position.Y < Dimensions.Height)
		{
			// Spectre's ANSI cursor writes the CUP sequence without translating, and CUP is 1-based,
			// so a 0-based position has to be shifted or row 0 and row 1 collapse (ktsu-dev/TUI#138).
			// Without ANSI, Spectre's legacy cursor forwards to Console.SetCursorPosition, which is
			// already 0-based, so the shift would move every write one cell down and right and push
			// the last row and column off the screen (ktsu-dev/TUI#218).
			int offset = _console.Profile.Capabilities.Ansi ? 1 : 0;
			_console.Cursor.SetPosition(position.X + offset, position.Y + offset);
		}
	}

	/// <summary>
	/// Clips <paramref name="text"/> to the columns of the screen, measuring in terminal cells and
	/// cutting only between text elements.
	/// </summary>
	/// <remarks>
	/// A char count is wrong for a CJK ideograph, one char in two cells, and a char-index cut can
	/// split a surrogate pair, so wide text would wrap past the right edge or leave half an emoji
	/// (ktsu-dev/TUI#172). A wide glyph that straddles either edge is dropped rather than split.
	/// </remarks>
	private string ClipToScreen(string text, Position position, out Position visiblePosition)
	{
		visiblePosition = position;
		Dimensions dimensions = Dimensions;
		if (position.Y < 0 || position.Y >= dimensions.Height || position.X >= dimensions.Width)
		{
			return string.Empty;
		}

		long x = position.X;
		int startIndex = text.Length;
		int endIndex = text.Length;
		bool started = false;
		TextElementEnumerator elements = StringInfo.GetTextElementEnumerator(text);
		while (elements.MoveNext())
		{
			int width = elements.GetTextElement().GetCellWidth();
			if (!started)
			{
				if (x < 0)
				{
					// Left of the screen, or straddling column 0: drop it.
					x += width;
					continue;
				}

				started = true;
				startIndex = elements.ElementIndex;
				visiblePosition = new Position((int)x, position.Y);
			}

			if (x + width > dimensions.Width)
			{
				endIndex = elements.ElementIndex;
				break;
			}

			x += width;
		}

		return started ? text[startIndex..endIndex] : string.Empty;
	}

	/// <summary>
	/// Builds the renderable for styled text.
	/// </summary>
	/// <remarks>
	/// A <see cref="Text"/> rather than a <see cref="Markup"/>: Markup parses its content, so beyond
	/// the brackets it would also turn an emoji shortcode such as <c>:rocket:</c> into the emoji,
	/// changing what is drawn and leaving it narrower than the element measured (ktsu-dev/TUI#166).
	/// Text draws its content as it is.
	/// </remarks>
	private static Text CreateStyledText(string text, TextStyle style)
	{
		string styleString = BuildStyleString(style);

		return string.IsNullOrEmpty(styleString)
			? new Text(text)
			: new Text(text, Style.Parse(styleString));
	}

	private static string BuildStyleString(TextStyle style)
	{
		List<string> parts = [];

		// A terminal cannot blend, so a fully transparent color means "leave the terminal's own" and
		// any other alpha is drawn opaque. Writing the RGB of Color.Transparent would paint white
		// (ktsu-dev/TUI#155).
		if (style.ForegroundColor is { A: > 0 } foreground)
		{
			parts.Add($"#{foreground.R:X2}{foreground.G:X2}{foreground.B:X2}");
		}

		if (style.BackgroundColor is { A: > 0 } background)
		{
			parts.Add($"on #{background.R:X2}{background.G:X2}{background.B:X2}");
		}

		if (style.IsBold)
		{
			parts.Add("bold");
		}

		if (style.IsItalic)
		{
			parts.Add("italic");
		}

		if (style.IsUnderlined)
		{
			parts.Add("underline");
		}

		if (style.IsStrikethrough)
		{
			parts.Add("strikethrough");
		}

		return string.Join(" ", parts);
	}

	private static string ReplaceControlCharacters(string text)
	{
		if (!text.Any(IsUnsafeToWrite))
		{
			return text;
		}

		return string.Create(text.Length, text, static (chars, source) =>
		{
			for (int i = 0; i < source.Length; i++)
			{
				chars[i] = IsUnsafeToWrite(source[i]) ? TextElement.ControlCharacterPlaceholder : source[i];
			}
		});
	}

	// The Unicode line and paragraph separators are not control characters, but Spectre writes
	// them as a line feed, which moves the cursor off the row being drawn (ktsu-dev/TUI#236)
	private static bool IsUnsafeToWrite(char c) => char.IsControl(c) || c is '\u2028' or '\u2029';
}
