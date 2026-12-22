// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.TUI.Test;

using ktsu.TUI.Core.Elements.Primitives;
using ktsu.TUI.Core.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Tests that <see cref="Core.Elements.UIElementBase.Padding"/> on a <see cref="BorderElement"/> is space inside
/// the frame, and that the frame is reserved apart from it (ktsu-dev/TUI#200).
/// </summary>
[TestClass]
public sealed class BorderElementPaddingTests
{
	/// <summary>
	/// Gets every border style except <see cref="BorderStyle.None"/>, which draws no frame.
	/// </summary>
	public static IEnumerable<object[]> FramedStyles =>
		Enum.GetValues<BorderStyle>().Where(s => s != BorderStyle.None).Select(s => new object[] { s });

	/// <summary>
	/// Gets every border style paired with paddings that used to replace the frame reservation.
	/// </summary>
	public static IEnumerable<object[]> FramedStylesAndPaddings =>
		from style in Enum.GetValues<BorderStyle>().Where(s => s != BorderStyle.None)
		from padding in new[] { Padding.None, Padding.CreateHorizontal(1), Padding.CreateVertical(1), new Padding(0, 2, 0, 0), Padding.Uniform(1) }
		select new object[] { style, padding };

	private static BorderElement CreateBorder(BorderStyle style, Padding padding, TextElement child) => new()
	{
		BorderStyle = style,
		Padding = padding,
		Title = "Log",
		Position = Position.Origin,
		Dimensions = new Dimensions(12, 6),
		Child = child,
	};

	/// <summary>
	/// A uniform padding of one leaves a one-cell gap inside the frame.
	/// </summary>
	/// <param name="style">The border style under test.</param>
	[TestMethod]
	[DynamicData(nameof(FramedStyles))]
	public void UniformPaddingStartsTheChildInsideTheFrameAndTheGap(BorderStyle style)
	{
		TextElement child = new("hello");
		BorderElement border = CreateBorder(style, Padding.Uniform(1), child);

		border.ArrangeChildren();

		Assert.AreEqual(new Position(2, 2), child.Position);
		Assert.AreEqual(new Dimensions(8, 2), child.Dimensions);
		Assert.AreEqual(new Dimensions(5 + 4, 1 + 4), border.CalculateRequiredDimensions());
	}

	/// <summary>
	/// No padding lets the child onto the frame or the title row, and the measured size always
	/// includes the frame.
	/// </summary>
	/// <param name="style">The border style under test.</param>
	/// <param name="padding">The padding under test.</param>
	[TestMethod]
	[DynamicData(nameof(FramedStylesAndPaddings))]
	public void NoPaddingPutsTheChildOnTheFrame(BorderStyle style, Padding padding)
	{
		TextElement child = new("hello");
		BorderElement border = CreateBorder(style, padding, child);

		border.ArrangeChildren();

		Assert.IsGreaterThanOrEqualTo(1 + padding.Left, child.Position.X, "The child must start right of the left edge and its padding");
		Assert.IsGreaterThanOrEqualTo(1 + padding.Top, child.Position.Y, "The child must start below the top edge and its padding");
		Assert.IsLessThanOrEqualTo(border.Dimensions.Width - 1 - padding.Right, child.Position.X + child.Dimensions.Width, "The child must end left of the right edge");
		Assert.IsLessThanOrEqualTo(border.Dimensions.Height - 1 - padding.Bottom, child.Position.Y + child.Dimensions.Height, "The child must end above the bottom edge");

		Dimensions required = border.CalculateRequiredDimensions();
		Assert.AreEqual(5 + 2 + padding.Horizontal, required.Width);
		Assert.AreEqual(1 + 2 + padding.Vertical, required.Height);
	}

	/// <summary>
	/// Rendered with a horizontal padding, the frame and title are intact and the child is drawn
	/// inside them.
	/// </summary>
	[TestMethod]
	public void HorizontalPaddingKeepsTheTitleAndDrawsTheChildInside()
	{
		TextElement child = new("hello");
		BorderElement border = CreateBorder(BorderStyle.SingleLine, Padding.CreateHorizontal(1), child);
		border.ArrangeChildren();
		RecordingConsoleProvider provider = new();

		border.Render(provider);

		Assert.ContainsSingle(provider.WritesOf(" Log "));
		Assert.AreEqual(new Position(2, 1), provider.WritesOf("hello").Single().Position);
	}

	/// <summary>
	/// Without a frame and without padding, the child sits at the element's own position and fills it.
	/// </summary>
	[TestMethod]
	public void NoneStyleWithoutPaddingReservesNothing()
	{
		TextElement child = new("hello");
		BorderElement border = new()
		{
			BorderStyle = BorderStyle.None,
			Position = new Position(3, 4),
			Dimensions = new Dimensions(12, 3),
			Child = child,
		};

		border.ArrangeChildren();

		Assert.AreEqual(new Position(3, 4), child.Position);
		Assert.AreEqual(new Dimensions(12, 3), child.Dimensions);
		Assert.AreEqual(new Dimensions(5, 1), border.CalculateRequiredDimensions());
	}

	/// <summary>
	/// Switching to or from <see cref="BorderStyle.None"/> moves the child, since the frame comes and goes.
	/// </summary>
	[TestMethod]
	public void ChangingToAndFromNoneRearrangesTheChild()
	{
		TextElement child = new("hello");
		BorderElement border = CreateBorder(BorderStyle.SingleLine, Padding.None, child);
		border.ArrangeChildren();
		Assert.AreEqual(new Position(1, 1), child.Position);

		border.BorderStyle = BorderStyle.None;
		Assert.AreEqual(Position.Origin, child.Position);
		Assert.AreEqual(new Dimensions(12, 6), child.Dimensions);

		border.BorderStyle = BorderStyle.Rounded;
		Assert.AreEqual(new Position(1, 1), child.Position);
		Assert.AreEqual(new Dimensions(10, 4), child.Dimensions);
	}
}
