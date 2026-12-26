// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.TUI.Test;

using ktsu.TUI.Core.Elements.Layouts;
using ktsu.TUI.Core.Elements.Primitives;
using ktsu.TUI.Core.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Render-path tests for <see cref="BorderElement"/>.
/// </summary>
/// <remarks>
/// <see cref="BorderElementTests"/> covers property round-tripping and invalidation. This class
/// covers what the element actually draws, which is where ktsu-dev/TUI#102 lived: a titled
/// border with the default <see cref="BorderElement.TitleAlignment"/>, and every
/// <see cref="BorderStyle.None"/> element, threw <see cref="NotImplementedException"/>.
/// </remarks>
[TestClass]
public sealed class BorderElementRenderTests
{
	private static BorderElement CreateElement(int width = 30, int height = 5)
	{
		BorderElement element = [];
		element.Position = Position.Origin;
		element.Dimensions = new Dimensions(width, height);
		return element;
	}

	/// <summary>
	/// A titled border with default alignment must render. This is the case that used to throw.
	/// </summary>
	[TestMethod]
	public void RenderTitledBorderWithDefaultAlignmentDrawsTheTitle()
	{
		// Arrange
		BorderElement element = CreateElement();
		element.Title = "Title";
		RecordingConsoleProvider provider = new();

		// Act
		element.Render(provider);

		// Assert
		Assert.AreEqual(HorizontalAlignment.Left, element.TitleAlignment, "Left must remain the default");
		Assert.ContainsSingle(provider.WritesOf(" Title "));
	}

	/// <summary>
	/// Every border style and title alignment pairing must render rather than throw.
	/// </summary>
	/// <param name="style">The border style under test.</param>
	/// <param name="alignment">The title alignment under test.</param>
	[TestMethod]
	[DynamicData(nameof(StyleAlignmentCombinations))]
	public void RenderSucceedsForEveryStyleAndTitleAlignment(BorderStyle style, HorizontalAlignment alignment)
	{
		// Arrange
		BorderElement element = CreateElement();
		element.BorderStyle = style;
		element.Title = "Title";
		element.TitleAlignment = alignment;
		RecordingConsoleProvider provider = new();

		// Act
		element.Render(provider);

		// Assert
		int expectedTitles = style == BorderStyle.None ? 0 : 1;
		Assert.HasCount(expectedTitles, provider.WritesOf(" Title ").ToList());
	}

	/// <summary>
	/// Gets every border style and title alignment pairing.
	/// </summary>
	public static IEnumerable<object[]> StyleAlignmentCombinations =>
		from style in Enum.GetValues<BorderStyle>()
		from alignment in Enum.GetValues<HorizontalAlignment>()
		select new object[] { style, alignment };

	/// <summary>
	/// <see cref="BorderStyle.None"/> must draw nothing rather than throwing or drawing a
	/// single-line border, which is what the fallback arm would otherwise have produced.
	/// </summary>
	[TestMethod]
	public void BorderStyleNoneDrawsNothing()
	{
		// Arrange
		BorderElement element = CreateElement();
		element.BorderStyle = BorderStyle.None;
		element.Title = "Title";
		RecordingConsoleProvider provider = new();

		// Act
		element.Render(provider);

		// Assert
		Assert.IsEmpty(provider.Writes);
	}

	/// <summary>
	/// <see cref="BorderStyle.None"/> must still render children, so it remains a usable container.
	/// </summary>
	[TestMethod]
	public void BorderStyleNoneStillRendersChildren()
	{
		// Arrange
		BorderElement element = CreateElement();
		element.BorderStyle = BorderStyle.None;
		element.Child = new TextElement("child")
		{
			Position = Position.Origin,
			Dimensions = new Dimensions(20, 1),
		};
		RecordingConsoleProvider provider = new();

		// Act
		element.Render(provider);

		// Assert
		Assert.ContainsSingle(provider.WritesOf("child"));
	}

	/// <summary>
	/// Each visible border style must draw its own corner glyph.
	/// </summary>
	/// <param name="style">The border style under test.</param>
	/// <param name="expectedTopLeft">The corner glyph that style is expected to draw.</param>
	[TestMethod]
	[DataRow(BorderStyle.SingleLine, "┌")]
	[DataRow(BorderStyle.DoubleLine, "╔")]
	[DataRow(BorderStyle.Rounded, "╭")]
	[DataRow(BorderStyle.Thick, "┏")]
	[DataRow(BorderStyle.Ascii, "+")]
	public void EachStyleDrawsItsOwnCornerGlyph(BorderStyle style, string expectedTopLeft)
	{
		// Arrange
		BorderElement element = CreateElement();
		element.BorderStyle = style;
		RecordingConsoleProvider provider = new();

		// Act
		element.Render(provider);

		// Assert
		Assert.AreEqual(expectedTopLeft, provider.Writes[0].Text);
		Assert.AreEqual(Position.Origin, provider.Writes[0].Position);
	}

	/// <summary>
	/// Left title alignment must sit left of centre alignment, which must sit left of right.
	/// </summary>
	[TestMethod]
	public void TitleAlignmentOrdersLeftThenCenterThenRight()
	{
		// Arrange & Act
		static int Render(HorizontalAlignment alignment)
		{
			BorderElement element = CreateElement(width: 40);
			element.Title = "Title";
			element.TitleAlignment = alignment;
			RecordingConsoleProvider provider = new();
			element.Render(provider);
			return provider.WritesOf(" Title ").Single().Position.X;
		}

		int left = Render(HorizontalAlignment.Left);
		int center = Render(HorizontalAlignment.Center);
		int right = Render(HorizontalAlignment.Right);

		// Assert
		Assert.IsGreaterThan(left, center);
		Assert.IsGreaterThan(center, right);
	}

	/// <summary>
	/// A border smaller than 2x2 has no room to draw and must draw nothing.
	/// </summary>
	[TestMethod]
	public void BorderSmallerThanTwoByTwoDrawsNothing()
	{
		// Arrange
		BorderElement element = CreateElement(width: 1, height: 1);
		RecordingConsoleProvider provider = new();

		// Act
		element.Render(provider);

		// Assert
		Assert.IsEmpty(provider.Writes);
	}

	/// <summary>
	/// The title is only drawn once the border is wide enough to hold it.
	/// </summary>
	[TestMethod]
	public void TitleIsSuppressedWhenTheBorderIsTooNarrow()
	{
		// Arrange
		BorderElement element = CreateElement(width: 4, height: 3);
		element.Title = "Title";
		RecordingConsoleProvider provider = new();

		// Act
		element.Render(provider);

		// Assert
		Assert.IsEmpty(provider.WritesOf(" Title "));
	}

	/// <summary>
	/// A title containing a line break stays on the top border row: no write carries the break to
	/// the terminal, and each break is drawn as a space (ktsu-dev/TUI#151).
	/// </summary>
	/// <param name="title">The title under test.</param>
	[TestMethod]
	[DataRow("ab\ncd")]
	[DataRow("ab\rcd")]
	[DataRow("ab\r\ncd")]
	[DataRow("ab\u2028cd")]
	[DataRow("ab\u2029cd")]
	public void TitleWithALineBreakIsDrawnOnOneRow(string title)
	{
		// Arrange
		BorderElement element = CreateElement(width: 12, height: 4);
		element.Title = title;
		RecordingConsoleProvider provider = new();

		// Act
		element.Render(provider);

		// Assert
		Assert.IsFalse(provider.Writes.Any(w => w.Text.IndexOfAny(['\r', '\n', '\u2028', '\u2029']) >= 0), "A write carried a line break");
		Assert.AreEqual(0, provider.WritesOf(" ab cd ").Single().Position.Y);
	}

	/// <summary>
	/// A tab in the title expands to spaces as it does in a <see cref="TextElement"/>, no other
	/// control character reaches the provider, and the measured width matches the drawn title
	/// (ktsu-dev/TUI#222).
	/// </summary>
	/// <param name="title">The title under test.</param>
	/// <param name="expected">The title as it should be drawn, without its padding spaces.</param>
	[TestMethod]
	[DataRow("Name\tValue", "Name    Value")]
	[DataRow("a\u001b[31mb", "a\uFFFD[31mb")]
	[DataRow("a\u0007b\u009bc", "a\uFFFDb\uFFFDc")]
	public void TitleControlCharactersAreNormalisedLikeTextElement(string title, string expected)
	{
		// Arrange
		ArgumentNullException.ThrowIfNull(expected);
		BorderElement element = CreateElement(width: 30, height: 4);
		element.Title = title;
		RecordingConsoleProvider provider = new();

		// Act
		element.Render(provider);

		// Assert
		Assert.IsFalse(provider.Writes.Any(w => w.Text.Any(char.IsControl)), "A write carried a control character");
		Assert.ContainsSingle(provider.WritesOf($" {expected} "));
		Assert.AreEqual(expected.Length + 4, new BorderElement { Title = title }.CalculateRequiredDimensions().Width);
	}

	/// <summary>
	/// A border whose child is hidden measures as the bare border, so collapsing a section inside a
	/// vertical StackPanel gives its rows back to the elements below (ktsu-dev/TUI#190).
	/// </summary>
	[TestMethod]
	public void HiddenChildIsMeasuredAsAbsent()
	{
		// Arrange
		BorderElement border = new() { Child = new TextElement("details line one\ndetails line two") { IsVisible = false } };
		StackPanel panel = new(Orientation.Vertical);
		panel.AddChild(border);
		panel.AddChild(new TextElement("below"));
		panel.Position = Position.Origin;
		panel.Dimensions = new Dimensions(40, 20);
		RecordingConsoleProvider provider = new();

		// Act
		panel.ArrangeChildren();
		panel.Render(provider);

		// Assert
		Assert.AreEqual(new Dimensions(2, 2), border.CalculateRequiredDimensions());
		Assert.AreEqual(new Dimensions(2, 2), border.CalculateRequiredDimensions(40));
		Assert.AreEqual(2, provider.WritesOf("below").Single().Position.Y);
	}

	/// <summary>
	/// A border sized by a layout is measured wide enough for its title, so a title longer than
	/// the content is drawn in full rather than cut short or dropped (ktsu-dev/TUI#157).
	/// </summary>
	[TestMethod]
	public void TitleLongerThanTheContentIsDrawnInFullInsideAStackPanel()
	{
		// Arrange
		StackPanel panel = new(Orientation.Horizontal) { Spacing = 1 };
		panel.AddChild(new BorderElement { Title = "Single", Child = new TextElement { Text = "Content" } });
		panel.AddChild(new BorderElement { Title = "Status", Child = new TextElement { Text = "OK" } });
		panel.Position = Position.Origin;
		panel.Dimensions = new Dimensions(80, 24);
		RecordingConsoleProvider provider = new();

		// Act
		panel.ArrangeChildren();
		panel.Render(provider);

		// Assert
		Assert.ContainsSingle(provider.WritesOf(" Single "));
		Assert.ContainsSingle(provider.WritesOf(" Status "));
	}

	/// <summary>
	/// The measure reserves room for the title only when a title is drawn: an untitled border, and a
	/// <see cref="BorderStyle.None"/> border, are still exactly as wide as their content.
	/// </summary>
	[TestMethod]
	public void MeasuredWidthMakesRoomForTheTitleOnlyWhenOneIsDrawn()
	{
		BorderElement titled = new() { Title = "Status", Child = new TextElement { Text = "OK" } };
		BorderElement untitled = new() { Child = new TextElement { Text = "OK" } };
		BorderElement borderless = new(BorderStyle.None) { Title = "Status", Child = new TextElement { Text = "OK" } };

		Assert.AreEqual(" Status ".Length + 2, titled.CalculateRequiredDimensions().Width);
		Assert.AreEqual("OK".Length + 2, untitled.CalculateRequiredDimensions().Width);
		// BorderStyle.None draws no frame, so it reserves none either (ktsu-dev/TUI#200)
		Assert.AreEqual("OK".Length, borderless.CalculateRequiredDimensions().Width);
	}

	/// <summary>
	/// A wide (CJK) or emoji title is measured in terminal cells, so a border given exactly its
	/// required width draws the whole title instead of cutting it short (ktsu-dev/TUI#269).
	/// </summary>
	/// <param name="title">The title under test.</param>
	/// <param name="expectedWidth">The required width: the title's cells, its padding and the border.</param>
	[TestMethod]
	[DataRow("日本語", 10)]
	[DataRow("設定とオプション", 20)]
	[DataRow("😀😀", 8)]
	[DataRow("abc", 7)]
	public void WideTitleIsDrawnInFullAtItsRequiredWidth(string title, int expectedWidth)
	{
		BorderElement element = new() { Title = title };
		Dimensions required = element.CalculateRequiredDimensions();
		Assert.AreEqual(expectedWidth, required.Width);

		element.Position = Position.Origin;
		element.Dimensions = new Dimensions(required.Width, 3);
		RecordingConsoleProvider provider = new();
		element.Render(provider);

		Assert.ContainsSingle(provider.WritesOf($" {title} "));
	}

	/// <summary>
	/// A border holds one child, so a second one in a collection initializer is refused instead of
	/// being left unplaced, undrawn and still taking input (ktsu-dev/TUI#163).
	/// </summary>
	[TestMethod]
	public void ASecondChildIsRefused()
	{
		TextElement first = new("first");
		TextElement second = new("second");

		Assert.ThrowsExactly<InvalidOperationException>(() => new BorderElement { first, second });

		BorderElement element = [first];
		Assert.ThrowsExactly<InvalidOperationException>(() => element.AddChild(second));
		Assert.AreSame(first, element.Child);
		Assert.HasCount(1, element.Children);
		Assert.IsNull(second.Parent);
	}

	/// <summary>
	/// Re-adding the existing child and replacing it through <see cref="BorderElement.Child"/> both
	/// still work, and only the current child is drawn.
	/// </summary>
	[TestMethod]
	public void SettingChildReplacesTheOneThatIsDrawn()
	{
		TextElement first = new("first");
		TextElement second = new("second");
		BorderElement element = [first];
		element.AddChild(first);

		element.Child = second;
		element.Position = Position.Origin;
		element.Dimensions = new Dimensions(20, 3);
		element.ArrangeChildren();
		RecordingConsoleProvider provider = new();
		element.Render(provider);

		Assert.AreSame(second, element.Child);
		Assert.IsNull(first.Parent);
		Assert.IsEmpty(provider.WritesOf("first"));
		Assert.ContainsSingle(provider.WritesOf("second"));
	}

	/// <summary>
	/// A wide (CJK) or emoji title stays inside the border in every alignment: it is measured in
	/// terminal cells, so it never overdraws the right corner (ktsu-dev/TUI#171).
	/// </summary>
	/// <param name="title">The title under test.</param>
	/// <param name="width">The border width.</param>
	/// <param name="alignment">The title alignment under test.</param>
	[TestMethod]
	[DynamicData(nameof(WideTitleCases))]
	public void WideTitleNeverExtendsPastTheRightBorder(string title, int width, HorizontalAlignment alignment)
	{
		BorderElement element = CreateElement(width, 3);
		element.Title = title;
		element.TitleAlignment = alignment;
		RecordingConsoleProvider provider = new();

		element.Render(provider);

		RecordingConsoleProvider.Write titleWrite = TitleWrite(provider);
		int lastCell = titleWrite.Position.X + CellWidth.Of(titleWrite.Text) - 1;
		Assert.IsGreaterThanOrEqualTo(1, titleWrite.Position.X, $"'{titleWrite.Text}' starts on the left corner");
		Assert.IsLessThanOrEqualTo(width - 2, lastCell, $"'{titleWrite.Text}' at x={titleWrite.Position.X} overdraws the right border");
		Assert.IsFalse(HasUnpairedSurrogate(titleWrite.Text), $"'{titleWrite.Text}' contains an unpaired surrogate");
	}

	/// <summary>
	/// Gets wide and emoji titles, both ones that fit and ones that need truncating, in every alignment.
	/// </summary>
	public static IEnumerable<object[]> WideTitleCases =>
		from c in new (string Title, int Width)[]
		{
			("日本語タイトル", 12),
			("日本語タイトル", 20),
			("ab😀cd", 7),
			("ab😀cd", 8),
			("😀😀😀😀", 9),
			("x日", 6),
		}
		from alignment in Enum.GetValues<HorizontalAlignment>()
		select new object[] { c.Title, c.Width, alignment };

	/// <summary>
	/// A wide title that fits is drawn whole, and centred by its cell width.
	/// </summary>
	[TestMethod]
	public void WideTitleThatFitsIsCentredByCellWidth()
	{
		BorderElement element = CreateElement(20, 3);
		element.Title = "日本語";
		element.TitleAlignment = HorizontalAlignment.Center;
		RecordingConsoleProvider provider = new();

		element.Render(provider);

		RecordingConsoleProvider.Write titleWrite = TitleWrite(provider);
		Assert.AreEqual(" 日本語 ", titleWrite.Text);
		Assert.AreEqual((20 - 8) / 2, titleWrite.Position.X);
	}

	/// <summary>
	/// Truncating a title cuts between characters, never inside a surrogate pair.
	/// </summary>
	[TestMethod]
	public void TruncatedEmojiTitleIsNotSplitMidSurrogatePair()
	{
		BorderElement element = CreateElement(7, 3);
		element.Title = "ab😀cd";
		RecordingConsoleProvider provider = new();

		element.Render(provider);

		Assert.AreEqual(" ab ", TitleWrite(provider).Text);
	}

	private static RecordingConsoleProvider.Write TitleWrite(RecordingConsoleProvider provider) =>
		provider.Writes.Single(w => w.Position.Y == 0 && w.Text.StartsWith(' '));

	private static bool HasUnpairedSurrogate(string text)
	{
		for (int i = 0; i < text.Length; i++)
		{
			if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
			{
				i++;
			}
			else if (char.IsSurrogate(text[i]))
			{
				return true;
			}
		}

		return false;
	}
}
