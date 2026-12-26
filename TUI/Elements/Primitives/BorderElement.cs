// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.TUI.Core.Elements.Primitives;

using ktsu.TUI.Core.Contracts;
using ktsu.TUI.Core.Models;

/// <summary>
/// A UI element that draws a border
/// </summary>
public class BorderElement : UIContainerBase
{
	/// <summary>
	/// Gets or sets the border style
	/// </summary>
	public BorderStyle BorderStyle
	{
		get;
		set
		{
			if (field != value)
			{
				field = value;

				// Switching to or from None adds or removes the frame, which moves the content area
				ArrangeChildren();
				Invalidate();
			}
		}
	} = BorderStyle.SingleLine;

	/// <summary>
	/// Gets or sets the border style (color, etc.)
	/// </summary>
	public TextStyle Style
	{
		get;
		set
		{
			if (field != value)
			{
				field = value;
				Invalidate();
			}
		}
	} = TextStyle.Default;

	/// <summary>
	/// Gets or sets the title to display in the border
	/// </summary>
	public string Title
	{
		get;
		set
		{
			if (field != value)
			{
				field = value ?? string.Empty;
				Invalidate();
			}
		}
	} = string.Empty;

	/// <summary>
	/// Gets or sets the title alignment
	/// </summary>
	public HorizontalAlignment TitleAlignment
	{
		get;
		set
		{
			if (field != value)
			{
				field = value;
				Invalidate();
			}
		}
	} = HorizontalAlignment.Left;

	/// <summary>
	/// Gets or sets the child element (convenience property for single child)
	/// </summary>
	public IUIElement? Child
	{
		get => Children.FirstOrDefault();
		set
		{
			if (ReferenceEquals(value, Child))
			{
				return;
			}

			// Refuse a cycle before detaching the old child, so a refused set leaves the border as it was (ktsu-dev/TUI#215)
			if (value != null)
			{
				ThrowIfCycle(value);
			}

			ClearChildren();
			if (value != null)
			{
				AddChild(value);
			}
		}
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="BorderElement"/> class
	/// </summary>
	public BorderElement()
	{
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="BorderElement"/> class with the specified style
	/// </summary>
	/// <param name="borderStyle">The border style</param>
	public BorderElement(BorderStyle borderStyle) => BorderStyle = borderStyle;

	// The frame takes one cell on each side and is reserved here, apart from Padding, so Padding
	// means what it means on every other element: space inside the frame. When the frame was
	// reserved by setting Padding, assigning Padding replaced it, and a child could be drawn over
	// the border and title. BorderStyle.None draws no frame, so it reserves none (ktsu-dev/TUI#200).
	private Padding Frame => BorderStyle == BorderStyle.None ? Padding.None : Padding.Uniform(1);

	/// <inheritdoc />
	private protected override Padding ContentInset => new(
		Frame.Left + Padding.Left,
		Frame.Top + Padding.Top,
		Frame.Right + Padding.Right,
		Frame.Bottom + Padding.Bottom);

	/// <summary>
	/// Adds the border's one child. A border arranges and measures a single child, so adding a
	/// second would leave it unplaced but still drawn and still taking input (ktsu-dev/TUI#163);
	/// set <see cref="Child"/> to replace the existing one instead.
	/// </summary>
	/// <param name="child">The element to place inside the border</param>
	/// <exception cref="InvalidOperationException">The border already has a different child</exception>
	public override void AddChild(IUIElement child)
	{
		Ensure.NotNull(child);

		if (Children.Count > 0 && !Children.Contains(child))
		{
			throw new InvalidOperationException("A BorderElement holds a single child. Set Child to replace it, or wrap several elements in a StackPanel.");
		}

		base.AddChild(child);
	}

	/// <inheritdoc />
	protected override void OnRender(IConsoleProvider provider)
	{
		Ensure.NotNull(provider);

		Dimensions dimensions = Dimensions;
		Position position = Position;

		if (dimensions.Width < 2 || dimensions.Height < 2)
		{
			return;
		}

		// BorderStyle.None means draw no border and no title. Children are still rendered by
		// the base class after this method returns, so the element remains a usable container.
		if (BorderStyle == BorderStyle.None)
		{
			return;
		}

		BorderCharacters chars = GetBorderCharacters(BorderStyle);

		// Draw corners
		provider.WriteAt(chars.TopLeft.ToString(), position, Style);
		provider.WriteAt(chars.TopRight.ToString(), position.Offset(dimensions.Width - 1, 0), Style);
		provider.WriteAt(chars.BottomLeft.ToString(), position.Offset(0, dimensions.Height - 1), Style);
		provider.WriteAt(chars.BottomRight.ToString(), position.Offset(dimensions.Width - 1, dimensions.Height - 1), Style);

		// Draw horizontal lines
		string horizontalLine = new(chars.Horizontal, dimensions.Width - 2);
		if (horizontalLine.Length > 0)
		{
			provider.WriteAt(horizontalLine, position.Offset(1, 0), Style);
			provider.WriteAt(horizontalLine, position.Offset(1, dimensions.Height - 1), Style);
		}

		// Draw vertical lines
		for (int y = 1; y < dimensions.Height - 1; y++)
		{
			provider.WriteAt(chars.Vertical.ToString(), position.Offset(0, y), Style);
			provider.WriteAt(chars.Vertical.ToString(), position.Offset(dimensions.Width - 1, y), Style);
		}

		// Draw title if present
		if (!string.IsNullOrEmpty(Title) && dimensions.Width > 4)
		{
			int maxTitleWidth = dimensions.Width - 4; // Leave space for border and padding

			string singleLineTitle = GetSingleLineTitle();
			// Measure and cut in terminal cells, not chars: a CJK title is twice as wide as its length,
			// and a char-index cut can split a surrogate pair (ktsu-dev/TUI#171).
			string displayTitle = TextElement.TakeCells(singleLineTitle, maxTitleWidth);
			string titleWithPadding = $" {displayTitle} ";

			int titleCells = TextElement.MeasureCells(titleWithPadding);

			int titleX = TitleAlignment switch
			{
				HorizontalAlignment.Center => position.X + Math.Max(1, (dimensions.Width - titleCells) / 2),
				HorizontalAlignment.Right => position.X + Math.Max(1, dimensions.Width - titleCells - 1),
				HorizontalAlignment.Left => position.X + 1,
				_ => position.X + 1
			};

			provider.WriteAt(titleWithPadding, new Position(titleX, position.Y), Style);
		}
	}

	// A border 2 cells or less across or tall has no content area, so its child is given no space
	// and never drawn. It is offered no input either, or a section a layout squeezed to its bare
	// border would take keys before the elements on screen (ktsu-dev/TUI#278). The content area is
	// tested rather than the child's size, so an empty input child with a row still gets keys.
	private protected override bool CanRouteInputTo(IUIElement child) =>
		base.CanRouteInputTo(child) && !GetContentArea().IsEmpty;

	/// <inheritdoc />
	protected override void OnArrangeChildren()
	{
		Dimensions contentArea = GetContentArea();
		Position contentPosition = GetContentPosition();

		// For a simple border, we'll just position the first child to fill the content area
		if (Children.Count > 0)
		{
			IUIElement child = Children.First();
			child.Position = contentPosition;
			child.Dimensions = contentArea;
		}
	}

	/// <inheritdoc />
	// The frame and Padding are reserved by ContentInset, which the base class adds to this result, so only the child's own size belongs here (ktsu-dev/TUI#132).
	// A title is drawn as " title " between the corners, so the content area must be at least
	// two wider than the title or a layout sizes the border too narrow to show it (ktsu-dev/TUI#157).
	// A hidden child is measured as absent, so a collapsed section shrinks to the bare border
	// (ktsu-dev/TUI#190).
	protected override Dimensions OnCalculateRequiredDimensionsForChildren() =>
		WithRoomForTitle(GetVisibleChildren().FirstOrDefault()?.CalculateRequiredDimensions() ?? Dimensions.Empty);

	/// <inheritdoc />
	// The base class has already taken the border off availableWidth, so the child is measured
	// against the width it will be arranged into. Without this a word-wrapped child is measured
	// unwrapped and given a single row (ktsu-dev/TUI#161).
	protected override Dimensions OnCalculateRequiredDimensionsForChildren(int availableWidth) =>
		WithRoomForTitle(GetVisibleChildren().FirstOrDefault()?.CalculateRequiredDimensions(availableWidth) ?? Dimensions.Empty);

	private Dimensions WithRoomForTitle(Dimensions childDimensions)
	{
		if (BorderStyle == BorderStyle.None || string.IsNullOrEmpty(Title))
		{
			return childDimensions;
		}

		// The render cuts the title to Width - 4 terminal cells, so reserve it in cells too: a CJK or
		// emoji title is wider than its char count and was cut short at its own measure (ktsu-dev/TUI#269).
		return new Dimensions(Math.Max(childDimensions.Width, TextElement.MeasureCells(GetSingleLineTitle()) + 2), childDimensions.Height);
	}

	// A line break written to the terminal would move the rest of the title off the top
	// border row and over the left edge, so each break becomes a space (ktsu-dev/TUI#151).
	// That includes the Unicode line and paragraph separators, which Spectre writes as a line
	// feed (ktsu-dev/TUI#236).
	// Tabs and the remaining C0/C1 control characters are then normalised the way TextElement
	// normalises its text, so none reaches the console provider raw and the measured width is the
	// drawn width (ktsu-dev/TUI#222).
	private string GetSingleLineTitle() =>
		TextElement.NormalizeControlCharacters(
			Title.Replace("\r\n", " ", StringComparison.Ordinal).Replace('\r', ' ').Replace('\n', ' ')
				.Replace('\u2028', ' ').Replace('\u2029', ' '));

	private static BorderCharacters GetBorderCharacters(BorderStyle style)
	{
		return style switch
		{
			BorderStyle.DoubleLine => new BorderCharacters('╔', '╗', '╚', '╝', '═', '║'),
			BorderStyle.Rounded => new BorderCharacters('╭', '╮', '╰', '╯', '─', '│'),
			BorderStyle.Thick => new BorderCharacters('┏', '┓', '┗', '┛', '━', '┃'),
			BorderStyle.Ascii => new BorderCharacters('+', '+', '+', '+', '-', '|'),
			BorderStyle.SingleLine => new BorderCharacters('┌', '┐', '└', '┘', '─', '│'),
			_ => new BorderCharacters('┌', '┐', '└', '┘', '─', '│') // SingleLine
		};
	}

	private readonly record struct BorderCharacters(
		char TopLeft,
		char TopRight,
		char BottomLeft,
		char BottomRight,
		char Horizontal,
		char Vertical);
}
