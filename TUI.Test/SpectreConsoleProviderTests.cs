// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.TUI.Test;

using ktsu.TUI.Core.Elements.Primitives;
using ktsu.TUI.Core.Models;
using ktsu.TUI.Core.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Spectre.Console;

/// <summary>
/// Tests for the ANSI that <see cref="SpectreConsoleProvider"/> writes, captured from a Spectre
/// console over a <see cref="StringWriter"/> rather than the test runner's terminal.
/// </summary>
[TestClass]
public sealed class SpectreConsoleProviderTests
{
	/// <summary>
	/// Gets or sets the test context MSTest injects.
	/// </summary>
	public TestContext TestContext { get; set; } = null!;

	private const int Width = 10;
	private const int Height = 5;

	private static (SpectreConsoleProvider Provider, StringWriter Output) CreateProvider(
		ColorSystemSupport colorSystem = ColorSystemSupport.NoColors)
	{
		StringWriter output = new();
		IAnsiConsole console = AnsiConsole.Create(new AnsiConsoleSettings
		{
			Ansi = AnsiSupport.Yes,
			ColorSystem = colorSystem,
			Interactive = InteractionSupport.No,
			Out = new AnsiConsoleOutput(output),
		});
		console.Profile.Width = Width;
		console.Profile.Height = Height;
		return (new SpectreConsoleProvider(console), output);
	}

	/// <summary>
	/// Tests that 0-based positions become 1-based ANSI cursor positions, so the first row and
	/// column stay distinct from the second and the last row and column are reachable
	/// (ktsu-dev/TUI#138).
	/// </summary>
	[TestMethod]
	public void WriteAtTranslatesToOneBasedCursorPositions()
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider();

		provider.WriteAt("A", new Position(0, 0));
		provider.WriteAt("B", new Position(0, 1));
		provider.WriteAt("C", new Position(1, 0));
		provider.WriteAt("D", new Position(Width - 1, Height - 1));

		Assert.AreEqual("\u001b[1;1HA\u001b[2;1HB\u001b[1;2HC\u001b[5;10HD", output.ToString());
	}

	/// <summary>
	/// Tests that without ANSI the 0-based position reaches the cursor unchanged. Spectre's legacy
	/// cursor forwards to <see cref="Console.SetCursorPosition(int, int)"/>, which is already
	/// 0-based, so the +1 the ANSI cursor needs would offset every write by one cell and put the
	/// last row and column out of reach (ktsu-dev/TUI#218).
	/// </summary>
	[TestMethod]
	public void WriteAtPassesZeroBasedPositionsToANonAnsiCursor()
	{
		IAnsiConsole real = AnsiConsole.Create(new AnsiConsoleSettings
		{
			Ansi = AnsiSupport.No,
			ColorSystem = ColorSystemSupport.NoColors,
			Interactive = InteractionSupport.No,
			Out = new AnsiConsoleOutput(new StringWriter()),

			// Spectre's CI enrichers (GitHub Actions among them) turn ANSI back on
			Enrichment = new ProfileEnrichment { UseDefaultEnrichers = false },
		});
		real.Profile.Width = Width;
		real.Profile.Height = Height;
		Assert.IsFalse(real.Profile.Capabilities.Ansi);

		List<(int Column, int Line)> moves = [];
		Mock<IAnsiConsoleCursor> cursor = new();
		cursor.Setup(c => c.SetPosition(It.IsAny<int>(), It.IsAny<int>()))
			.Callback<int, int>((column, line) => moves.Add((column, line)));
		Mock<IAnsiConsole> console = new();
		console.Setup(c => c.Profile).Returns(real.Profile);
		console.Setup(c => c.Cursor).Returns(cursor.Object);
		SpectreConsoleProvider provider = new(console.Object);

		provider.WriteAt("A", new Position(0, 0));
		provider.WriteAt("D", new Position(Width - 1, Height - 1));

		CollectionAssert.AreEqual(new List<(int, int)> { (0, 0), (Width - 1, Height - 1) }, moves);
	}

	/// <summary>
	/// Tests that text on a row outside the screen is not written at all, rather than at the
	/// cursor position the previous write left behind (ktsu-dev/TUI#139).
	/// </summary>
	/// <param name="y">The off-screen row.</param>
	[TestMethod]
	[DataRow(-1)]
	[DataRow(Height)]
	[DataRow(7)]
	public void WriteAtSkipsOffScreenRows(int y)
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider();

		provider.WriteAt("AB", new Position(2, 1));
		provider.WriteAt("XYZ", new Position(3, y));

		Assert.AreEqual("\u001b[2;3HAB", output.ToString());
	}

	/// <summary>
	/// Tests that text lying wholly left or right of the screen is not written.
	/// </summary>
	/// <param name="x">The start column.</param>
	[TestMethod]
	[DataRow(-3)]
	[DataRow(-10)]
	[DataRow(Width)]
	[DataRow(Width + 4)]
	public void WriteAtSkipsTextEntirelyOutsideTheColumns(int x)
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider();

		provider.WriteAt("XYZ", new Position(x, 0));

		Assert.AreEqual(string.Empty, output.ToString());
	}

	/// <summary>
	/// Tests that text starting left of the screen is clipped to the columns that are visible.
	/// </summary>
	[TestMethod]
	public void WriteAtClipsTextStartingLeftOfTheScreen()
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider();

		provider.WriteAt("abcdef", new Position(-2, 3));

		Assert.AreEqual("\u001b[4;1Hcdef", output.ToString());
	}

	/// <summary>
	/// Tests that text running past the right edge is clipped instead of wrapping onto the next row.
	/// </summary>
	[TestMethod]
	public void WriteAtClipsTextOverflowingTheRightEdge()
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider();

		provider.WriteAt("abcdef", new Position(7, 2));

		Assert.AreEqual("\u001b[3;8Habc", output.ToString());
	}

	/// <summary>
	/// Tests that wide text running past the right edge is clipped by cells, not chars, so the last
	/// glyph does not wrap onto the next row (ktsu-dev/TUI#172).
	/// </summary>
	[TestMethod]
	public void WriteAtClipsWideTextByCellsAtTheRightEdge()
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider();

		provider.WriteAt("日本語", new Position(6, 0));

		Assert.AreEqual("\u001b[1;7H日本", output.ToString());
	}

	/// <summary>
	/// Tests that a wide glyph that would only half fit at the right edge is dropped whole.
	/// </summary>
	[TestMethod]
	public void WriteAtDropsAWideGlyphStraddlingTheRightEdge()
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider();

		provider.WriteAt("a日本", new Position(6, 0));

		Assert.AreEqual("\u001b[1;7Ha日", output.ToString());
	}

	/// <summary>
	/// Tests that clipping at the right edge never splits a surrogate pair (ktsu-dev/TUI#172).
	/// </summary>
	[TestMethod]
	public void WriteAtDoesNotSplitAnEmojiAtTheRightEdge()
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider();

		provider.WriteAt("a😀", new Position(8, 0));

		Assert.AreEqual("\u001b[1;9Ha", output.ToString());
	}

	/// <summary>
	/// Tests that an emoji that fits at the right edge is written whole.
	/// </summary>
	[TestMethod]
	public void WriteAtKeepsAnEmojiThatFitsAtTheRightEdge()
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider();

		provider.WriteAt("😀", new Position(Width - 2, 0));

		Assert.AreEqual("\u001b[1;9H😀", output.ToString());
	}

	/// <summary>
	/// Tests that wide text starting left of the screen is clipped by cells, and a wide glyph that
	/// straddles column 0 is dropped rather than split.
	/// </summary>
	/// <param name="x">The start column.</param>
	/// <param name="expected">The expected output.</param>
	[TestMethod]
	[DataRow(-2, "\u001b[1;1H本語")]
	[DataRow(-1, "\u001b[1;2H本語")]
	[DataRow(-3, "\u001b[1;2H語")]
	public void WriteAtClipsWideTextByCellsAtTheLeftEdge(int x, string expected)
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider();

		provider.WriteAt("日本語", new Position(x, 0));

		Assert.AreEqual(expected, output.ToString());
	}

	/// <summary>
	/// Tests that clipping at the left edge never leaves half a surrogate pair.
	/// </summary>
	[TestMethod]
	public void WriteAtDoesNotSplitAnEmojiAtTheLeftEdge()
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider();

		provider.WriteAt("😀ab", new Position(-1, 0));

		Assert.AreEqual("\u001b[1;2Hab", output.ToString());
	}

	/// <summary>
	/// Tests that Render draws the element at the position it is given, not at the element's own
	/// position, and takes no cursor move from <see cref="Console"/> (ktsu-dev/TUI#156).
	/// </summary>
	[TestMethod]
	public void RenderDrawsTheElementAtTheGivenPosition()
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider();
		TextElement text = new("Hi") { Dimensions = new Dimensions(5, 1) };

		provider.Render(text, new Position(4, 2));

		Assert.AreEqual("\u001b[3;5HHi", output.ToString());
		Assert.AreEqual(Position.Origin, text.Position, "Drawing elsewhere must not move the element");
	}

	/// <summary>
	/// Tests that Render shifts everything a container draws, its children included, by the same
	/// amount (ktsu-dev/TUI#156).
	/// </summary>
	[TestMethod]
	public void RenderShiftsAContainerAndItsChildrenTogether()
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider();
		BorderElement border = [];
		border.Position = new Position(1, 1);
		border.Dimensions = new Dimensions(4, 3);
		border.Child = new TextElement("ab");
		border.ArrangeChildren();
		(SpectreConsoleProvider expectedProvider, StringWriter expected) = CreateProvider();
		border.Position = new Position(5, 2);
		border.ArrangeChildren();
		border.Render(expectedProvider);
		border.Position = new Position(1, 1);
		border.ArrangeChildren();

		provider.Render(border, new Position(5, 2));

		Assert.AreEqual(expected.ToString(), output.ToString());
		StringAssert.Contains(output.ToString(), "\u001b[4;7Hab", "The child should be drawn inside the shifted border");
	}

	/// <summary>
	/// Tests that rendering an element at the position it already has draws it there unchanged.
	/// </summary>
	[TestMethod]
	public void RenderAtTheElementsOwnPositionDrawsItThere()
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider();
		TextElement text = new("Hi") { Position = new Position(3, 1), Dimensions = new Dimensions(5, 1) };

		provider.Render(text, new Position(3, 1));

		Assert.AreEqual("\u001b[2;4HHi", output.ToString());
	}

	/// <summary>
	/// Tests that Render draws nothing for an element that is not visible.
	/// </summary>
	[TestMethod]
	public void RenderDrawsNothingForAnInvisibleElement()
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider();
		TextElement text = new("Hi") { Dimensions = new Dimensions(5, 1), IsVisible = false };

		provider.Render(text, new Position(4, 2));

		Assert.AreEqual(string.Empty, output.ToString());
	}

	/// <summary>
	/// Tests that a printable key keeps its typed character as well as its key and modifiers, so
	/// Shift+1 can be told apart from 1 (ktsu-dev/TUI#152).
	/// </summary>
	/// <param name="keyChar">The character the key produced.</param>
	/// <param name="key">The key that was pressed.</param>
	/// <param name="shift">Whether Shift was held.</param>
	[TestMethod]
	[DataRow('!', ConsoleKey.D1, true)]
	[DataRow('1', ConsoleKey.D1, false)]
	[DataRow('A', ConsoleKey.A, true)]
	[DataRow('a', ConsoleKey.A, false)]
	[DataRow('?', ConsoleKey.Oem2, true)]
	[DataRow('é', ConsoleKey.Oem1, false)]
	public void ToInputResultKeepsThePrintableCharacter(char keyChar, ConsoleKey key, bool shift)
	{
		InputResult result = SpectreConsoleProvider.ToInputResult(new ConsoleKeyInfo(keyChar, key, shift, alt: false, control: false));

		Assert.AreEqual(InputType.Keyboard, result.Type);
		Assert.AreEqual(key, result.Key);
		Assert.AreEqual(shift ? ConsoleModifiers.Shift : default, result.Modifiers);
		Assert.AreEqual(keyChar, result.Character);
	}

	/// <summary>
	/// Tests that a key read from the console arrives with its typed character (ktsu-dev/TUI#152).
	/// </summary>
	/// <returns>A task that completes when the test has run.</returns>
	[TestMethod]
	public async Task ReadInputAsyncReturnsTheTypedCharacter()
	{
		SpectreConsoleProvider provider = new(console: null, () => new ConsoleKeyInfo('!', ConsoleKey.D1, shift: true, alt: false, control: false));

		InputResult result = await provider.ReadInputAsync().ConfigureAwait(false);

		Assert.AreEqual(ConsoleKey.D1, result.Key);
		Assert.AreEqual('!', result.Character);
	}

	/// <summary>
	/// Tests that a cancellable read waits for a key to be available and then reads it.
	/// </summary>
	/// <returns>A task that completes when the test has run.</returns>
	[TestMethod]
	public async Task CancellableReadInputAsyncReadsTheKeyOnceOneIsAvailable()
	{
		int polls = 0;
		SpectreConsoleProvider provider = new(
			console: null,
			() => new ConsoleKeyInfo('a', ConsoleKey.A, shift: false, alt: false, control: false),
			keyAvailable: () => Interlocked.Increment(ref polls) > 2);

		InputResult result = await provider.ReadInputAsync(TestContext.CancellationToken).ConfigureAwait(false);

		Assert.AreEqual(ConsoleKey.A, result.Key);
	}

	/// <summary>
	/// Tests that cancelling a read that is waiting for a key ends it without reading one, so no
	/// thread is left blocked in Console.ReadKey to take the next key (ktsu-dev/TUI#149).
	/// </summary>
	/// <returns>A task that completes when the test has run.</returns>
	[TestMethod]
	public async Task CancellingAReadThatIsWaitingEndsItWithoutReadingAKey()
	{
		int keysRead = 0;
		SpectreConsoleProvider provider = new(
			console: null,
			() =>
			{
				Interlocked.Increment(ref keysRead);
				return new ConsoleKeyInfo('a', ConsoleKey.A, shift: false, alt: false, control: false);
			},
			keyAvailable: () => false);
		using CancellationTokenSource cancellation = new();

		Task<InputResult> read = provider.ReadInputAsync(cancellation.Token);
		await cancellation.CancelAsync().ConfigureAwait(false);

		Task finished = await Task.WhenAny(read, Task.Delay(TimeSpan.FromSeconds(10), TestContext.CancellationToken)).ConfigureAwait(false);
		Assert.AreSame(read, finished, "A cancelled read should end");
		Assert.IsTrue(read.IsCanceled);
		Assert.AreEqual(0, keysRead);
	}

	/// <summary>
	/// Tests that a key with no printable character, such as an arrow or Enter, carries no
	/// character.
	/// </summary>
	/// <param name="keyChar">The character the key produced.</param>
	/// <param name="key">The key that was pressed.</param>
	[TestMethod]
	[DataRow('\0', ConsoleKey.UpArrow)]
	[DataRow('\r', ConsoleKey.Enter)]
	[DataRow('\t', ConsoleKey.Tab)]
	[DataRow('\b', ConsoleKey.Backspace)]
	public void ToInputResultLeavesTheCharacterUnsetForNonPrintableKeys(char keyChar, ConsoleKey key)
	{
		InputResult result = SpectreConsoleProvider.ToInputResult(new ConsoleKeyInfo(keyChar, key, shift: false, alt: false, control: false));

		Assert.AreEqual(InputType.Keyboard, result.Type);
		Assert.AreEqual(key, result.Key);
		Assert.IsNull(result.Character);
	}

	/// <summary>
	/// Tests that Escape arrives as an ordinary key, so the application can offer it to the
	/// element tree before treating it as exit (ktsu-dev/TUI#186).
	/// </summary>
	[TestMethod]
	public void ToInputResultReportsEscapeAsAKey()
	{
		InputResult result = SpectreConsoleProvider.ToInputResult(new ConsoleKeyInfo('\u001b', ConsoleKey.Escape, shift: false, alt: false, control: false));

		Assert.IsFalse(result.IsExit);
		Assert.AreEqual(InputType.Keyboard, result.Type);
		Assert.AreEqual(ConsoleKey.Escape, result.Key);
		Assert.IsNull(result.Character);
	}

	/// <summary>
	/// Tests that Ctrl+C asks the application to exit, for a host that has set
	/// <see cref="Console.TreatControlCAsInput"/>.
	/// </summary>
	[TestMethod]
	public void ToInputResultTreatsControlCAsExit()
	{
		InputResult result = SpectreConsoleProvider.ToInputResult(new ConsoleKeyInfo('\u0003', ConsoleKey.C, shift: false, alt: false, control: true));

		Assert.IsTrue(result.IsExit);
	}

	/// <summary>
	/// Tests that a character typed with AltGr+C, which Windows reports as Ctrl+Alt+C, is typed input
	/// rather than an exit request (ktsu-dev/TUI#237).
	/// </summary>
	/// <param name="keyChar">The character the keyboard layout types for AltGr+C.</param>
	[TestMethod]
	[DataRow('\u0107')]
	[DataRow('&')]
	public void ToInputResultTreatsAltGrCAsACharacter(char keyChar)
	{
		InputResult result = SpectreConsoleProvider.ToInputResult(new ConsoleKeyInfo(keyChar, ConsoleKey.C, shift: false, alt: true, control: true));

		Assert.IsFalse(result.IsExit);
		Assert.AreEqual(InputType.Keyboard, result.Type);
		Assert.AreEqual(keyChar, result.Character);
	}

	/// <summary>
	/// Tests that a key carrying the ETX character a real Ctrl+C produces exits even when Alt is
	/// reported too, and that Ctrl+C without a character still exits (ktsu-dev/TUI#237).
	/// </summary>
	/// <param name="keyChar">The character reported with the key.</param>
	/// <param name="alt">Whether Alt is reported.</param>
	[TestMethod]
	[DataRow('\u0003', true)]
	[DataRow('\0', false)]
	public void ToInputResultTreatsControlCAsExitByCharacterOrModifiers(char keyChar, bool alt)
	{
		InputResult result = SpectreConsoleProvider.ToInputResult(new ConsoleKeyInfo(keyChar, ConsoleKey.C, shift: false, alt, control: true));

		Assert.IsTrue(result.IsExit);
	}

	/// <summary>
	/// Tests that C without Ctrl is ordinary typed input, not an exit request.
	/// </summary>
	[TestMethod]
	public void ToInputResultTreatsPlainCAsACharacter()
	{
		InputResult result = SpectreConsoleProvider.ToInputResult(new ConsoleKeyInfo('c', ConsoleKey.C, shift: false, alt: false, control: false));

		Assert.IsFalse(result.IsExit);
		Assert.AreEqual('c', result.Character);
	}

	/// <summary>
	/// Tests that showing or hiding the cursor writes the DECTCEM sequence to the injected console
	/// and does not move the cursor (ktsu-dev/TUI#153).
	/// </summary>
	/// <param name="visible">Whether the cursor is shown.</param>
	/// <param name="expected">The sequence expected in the captured output.</param>
	[TestMethod]
	[DataRow(false, "\u001b[?25l")]
	[DataRow(true, "\u001b[?25h")]
	public void SetCursorVisibilityWritesToTheInjectedConsoleWithoutMovingTheCursor(bool visible, string expected)
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider();

		provider.SetCursorVisibility(visible);

		Assert.AreEqual(expected, output.ToString());
	}

	/// <summary>
	/// Tests that a fully transparent background is left to the terminal rather than painted as the
	/// opaque color its RGB channels happen to hold (ktsu-dev/TUI#155).
	/// </summary>
	[TestMethod]
	public void TransparentBackgroundNameWritesNoBackground()
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider(ColorSystemSupport.TrueColor);

		provider.WriteAt("Hi", new Position(0, 0), new TextStyle { Foreground = "Yellow", Background = "Transparent" });

		Assert.AreEqual("\u001b[1;1H\u001b[38;2;255;255;0mHi\u001b[0m", output.ToString());
	}

	/// <summary>
	/// Tests that a zero-alpha background color writes no background SGR parameter, whatever its
	/// RGB channels (ktsu-dev/TUI#155).
	/// </summary>
	[TestMethod]
	public void ZeroAlphaBackgroundColorWritesNoBackground()
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider(ColorSystemSupport.TrueColor);

		provider.WriteAt("Hi", new Position(0, 0), new TextStyle { BackgroundColor = System.Drawing.Color.FromArgb(0, 0, 0, 0), IsBold = true });

		Assert.DoesNotContain("48;", output.ToString());
		Assert.Contains("Hi", output.ToString());
	}

	/// <summary>
	/// Tests that a transparent foreground writes no foreground SGR parameter, so the text keeps the
	/// terminal's own color (ktsu-dev/TUI#155).
	/// </summary>
	[TestMethod]
	public void TransparentForegroundWritesNoForeground()
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider(ColorSystemSupport.TrueColor);

		provider.WriteAt("Hi", new Position(0, 0), new TextStyle { Foreground = "Transparent", Background = "Blue" });

		Assert.DoesNotContain("38;", output.ToString());
		Assert.Contains("48;2;0;0;255", output.ToString());
	}

	/// <summary>
	/// Tests that a partially transparent color is drawn as if opaque, since a terminal cannot blend
	/// (ktsu-dev/TUI#155).
	/// </summary>
	[TestMethod]
	public void PartiallyTransparentBackgroundIsDrawnOpaque()
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider(ColorSystemSupport.TrueColor);

		provider.WriteAt("Hi", new Position(0, 0), new TextStyle { BackgroundColor = System.Drawing.Color.FromArgb(128, 0, 0, 255) });

		Assert.Contains("48;2;0;0;255", output.ToString());
	}

	/// <summary>
	/// Tests that no control character from element text reaches the terminal, so text cannot
	/// clear the screen or move the cursor itself (ktsu-dev/TUI#159).
	/// </summary>
	[TestMethod]
	public void TextElementWritesNoControlCharactersToTheTerminal()
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider();
		TextElement element = new("x\u001b[2Jy")
		{
			Position = Position.Origin,
			Dimensions = new Dimensions(Width, 1),
		};

		element.Render(provider);

		Assert.AreEqual("\u001b[1;1Hx\uFFFD[2Jy", output.ToString());
	}

	/// <summary>
	/// Tests that the provider replaces control characters in text written to it directly, as well
	/// as in text an element has already normalised (ktsu-dev/TUI#159).
	/// </summary>
	[TestMethod]
	public void WriteAtReplacesControlCharacters()
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider();

		provider.WriteAt("a\tb\u001bc\u009bd", new Position(0, 0));

		Assert.AreEqual("\u001b[1;1Ha\uFFFDb\uFFFDc\uFFFDd", output.ToString());
	}

	/// <summary>
	/// Tests that the provider replaces the Unicode line and paragraph separators, which Spectre
	/// would otherwise write as a line feed (ktsu-dev/TUI#236).
	/// </summary>
	[TestMethod]
	public void WriteAtReplacesUnicodeLineSeparators()
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider();

		provider.WriteAt("a\u2028b\u2029c", new Position(0, 0));

		Assert.AreEqual("\u001b[1;1Ha\uFFFDb\uFFFDc", output.ToString());
	}

	/// <summary>
	/// Tests that styled text containing an emoji shortcode is drawn as written, not as the emoji,
	/// so the drawn width matches the measured width (ktsu-dev/TUI#166).
	/// </summary>
	[TestMethod]
	public void StyledTextKeepsEmojiShortcodes()
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider();

		provider.WriteAt("a :rocket:", new Position(0, 0), new TextStyle { IsBold = true });

		Assert.AreEqual("\u001b[1;1H\u001b[1ma :rocket:\u001b[0m", output.ToString());
	}

	/// <summary>
	/// Tests that styled text containing square brackets is drawn as written rather than read as
	/// markup.
	/// </summary>
	[TestMethod]
	public void StyledTextKeepsSquareBrackets()
	{
		(SpectreConsoleProvider provider, StringWriter output) = CreateProvider();

		provider.WriteAt("[b]x[/]", new Position(0, 0), new TextStyle { IsBold = true });

		Assert.Contains("[b]x[/]", output.ToString());
	}
}
