// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.TUI.Core.Elements.Layouts;

using ktsu.TUI.Core.Contracts;
using ktsu.TUI.Core.Models;

/// <summary>
/// A container that arranges child elements in a stack (horizontal or vertical)
/// </summary>
public class StackPanel : UIContainerBase
{
	/// <summary>
	/// The children the last arrange gave no space because they did not fit. They are not drawn,
	/// so they are offered no input (ktsu-dev/TUI#193). A child the panel placed but that measured
	/// zero along the stacking axis, such as an empty input field, is not in this set and still gets
	/// input (ktsu-dev/TUI#277).
	/// </summary>
	private readonly HashSet<IUIElement> collapsed = new(ReferenceEqualityComparer.Instance);

	/// <summary>
	/// Gets or sets the orientation of the stack
	/// </summary>
	public Orientation Orientation
	{
		get;
		set
		{
			if (field != value)
			{
				field = value;
				ArrangeChildren();
				Invalidate();
			}
		}
	} = Orientation.Vertical;

	/// <summary>
	/// Gets or sets the spacing between child elements
	/// </summary>
	public int Spacing
	{
		get;
		set
		{
			if (field != value)
			{
				field = Math.Max(0, value);
				ArrangeChildren();
				Invalidate();
			}
		}
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="StackPanel"/> class
	/// </summary>
	public StackPanel()
	{
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="StackPanel"/> class with the specified orientation
	/// </summary>
	/// <param name="orientation">The stack orientation</param>
	public StackPanel(Orientation orientation) => Orientation = orientation;

	/// <inheritdoc />
	protected override void OnRender(IConsoleProvider provider)
	{
		// StackPanel itself doesn't render anything, just arranges children
	}

	/// <inheritdoc />
	protected override void OnArrangeChildren()
	{
		Dimensions contentArea = GetContentArea();
		Position contentPosition = GetContentPosition();
		collapsed.Clear();

		if (Children.Count == 0)
		{
			return;
		}

		// A child left out of this pass would keep the geometry of an earlier, larger arrange, and
		// Render draws every visible child, so it would be drawn outside the panel. Children that
		// get no space are therefore given none (ktsu-dev/TUI#140).
		List<IUIElement> unplaced = [.. GetVisibleChildren()];

		if (contentArea.IsEmpty)
		{
			CollapseAll(unplaced);
			return;
		}

		int currentOffset = 0;
		int size = Orientation == Orientation.Vertical ? contentArea.Height : contentArea.Width;

		foreach (IUIElement child in GetVisibleChildren())
		{
			// A child is measured against the width it can have: the panel's width when stacking
			// vertically, and the width not yet taken when stacking horizontally. Word-wrapped text
			// needs this to report one row per wrapped line (ktsu-dev/TUI#131, ktsu-dev/TUI#161).
			Dimensions childDimensions = Orientation == Orientation.Vertical
				? child.CalculateRequiredDimensions(contentArea.Width)
				: child is StackPanel { Orientation: Orientation.Vertical } nested && nested.GetType() == typeof(StackPanel)
					? nested.MeasureWithinHeight(Math.Max(0, contentArea.Width - currentOffset), contentArea.Height)
					: child.CalculateRequiredDimensions(Math.Max(0, contentArea.Width - currentOffset));

			// Whether a child fits is decided before it is placed, so a zero-size child that starts
			// exactly at the end, such as the empty input field closing a nested form, is placed
			// rather than collapsed (ktsu-dev/TUI#283). The measure applies the same rule.
			if (!Fits(currentOffset, size, ExtentAlongStack(childDimensions)))
			{
				break;
			}

			unplaced.Remove(child);

			if (Orientation == Orientation.Vertical)
			{
				// Vertical stacking. The child spans the panel's width rather than its own measured
				// width, so it has room to apply its own horizontal alignment (ktsu-dev/TUI#158).
				child.Position = contentPosition.Offset(0, currentOffset);
				child.Dimensions = new Dimensions(
					contentArea.Width,
					Math.Min(childDimensions.Height, contentArea.Height - currentOffset)
				);

				currentOffset += child.Dimensions.Height + Spacing;
			}
			else
			{
				// Horizontal stacking. The child spans the panel's height, matching the vertical case.
				child.Position = contentPosition.Offset(currentOffset, 0);
				child.Dimensions = new Dimensions(
					Math.Min(childDimensions.Width, contentArea.Width - currentOffset),
					contentArea.Height
				);

				currentOffset += child.Dimensions.Width + Spacing;
			}
		}

		CollapseAll(unplaced);
	}

	/// <summary>
	/// Whether a child that starts <paramref name="offset"/> cells into a panel
	/// <paramref name="size"/> cells long, and measures <paramref name="extent"/> along the stacking
	/// axis, gets any space. A child that starts inside the panel fits. One that starts exactly at the
	/// end fits only if it needs no space, and one that starts past the end never does.
	/// </summary>
	private static bool Fits(int offset, int size, int extent) =>
		offset < size || (offset == size && extent <= 0);

	private int ExtentAlongStack(Dimensions dimensions) =>
		Orientation == Orientation.Vertical ? dimensions.Height : dimensions.Width;

	private protected override bool CanRouteInputTo(IUIElement child) =>
		base.CanRouteInputTo(child) && !collapsed.Contains(child);

	private void CollapseAll(IEnumerable<IUIElement> children)
	{
		foreach (IUIElement child in children)
		{
			child.Dimensions = Dimensions.Empty;
			collapsed.Add(child);
		}
	}

	/// <inheritdoc />
	protected override Dimensions OnCalculateRequiredDimensionsForChildren() => CalculateRequiredDimensionsForChildren(availableWidth: null);

	/// <inheritdoc />
	protected override Dimensions OnCalculateRequiredDimensionsForChildren(int availableWidth) => CalculateRequiredDimensionsForChildren(availableWidth);

	private Dimensions MeasureWithinHeight(int width, int height)
	{
		int contentWidth = width - Padding.Horizontal;
		int contentHeight = height - Padding.Vertical;
		return contentWidth <= 0 || contentHeight <= 0
			? Dimensions.Empty.WithPadding(Padding)
			: CalculateRequiredDimensionsForChildren(contentWidth, contentHeight).WithPadding(Padding);
	}

	private Dimensions CalculateRequiredDimensionsForChildren(int? availableWidth, int? availableHeight = null)
	{
		if (Children.Count == 0)
		{
			return Dimensions.Empty;
		}

		int totalWidth = 0;
		int totalHeight = 0;
		int maxWidth = 0;
		int maxHeight = 0;

		IUIElement[] visibleChildren = [.. GetVisibleChildren()];
		int measuredChildren = 0;
		int consumedWidth = 0;

		foreach (IUIElement? child in visibleChildren)
		{
			// A child that starts past the available extent is collapsed when arranged,
			// so it adds neither width nor height (ktsu-dev/TUI#224 and ktsu-dev/TUI#268).
			if ((Orientation == Orientation.Horizontal && availableWidth is int limit && consumedWidth > limit)
				|| (Orientation == Orientation.Vertical && availableHeight is int height && totalHeight + (measuredChildren * Spacing) > height))
			{
				break;
			}

			// A horizontal child gets the width its earlier siblings and the spacing between them
			// leave, as it does when arranged (ktsu-dev/TUI#161).
			Dimensions childDimensions = availableWidth switch
			{
				int width when Orientation == Orientation.Vertical => child.CalculateRequiredDimensions(width),
				int width => child.CalculateRequiredDimensions(Math.Max(0, width - consumedWidth)),
				_ => child.CalculateRequiredDimensions(),
			};

			// A child that starts exactly at the end is placed only if its extent along the
			// stacking axis is zero (ktsu-dev/TUI#283).
			if ((Orientation == Orientation.Horizontal && availableWidth is int end && !Fits(consumedWidth, end, childDimensions.Width))
				|| (Orientation == Orientation.Vertical && availableHeight is int bottom && !Fits(totalHeight + (measuredChildren * Spacing), bottom, childDimensions.Height)))
			{
				break;
			}

			measuredChildren++;

			if (Orientation == Orientation.Vertical)
			{
				totalHeight += childDimensions.Height;
				maxWidth = Math.Max(maxWidth, childDimensions.Width);
			}
			else
			{
				totalWidth += childDimensions.Width;
				consumedWidth += childDimensions.Width + Spacing;
				maxHeight = Math.Max(maxHeight, childDimensions.Height);
			}
		}

		int totalSpacing = Math.Max(0, (measuredChildren - 1) * Spacing);

		return Orientation == Orientation.Vertical
			? new Dimensions(maxWidth, totalHeight + totalSpacing)
			: new Dimensions(totalWidth + totalSpacing, maxHeight);
	}
}
