// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.TUI.Test;

using ktsu.TUI.Core.Contracts;
using ktsu.TUI.Core.Elements.Layouts;
using ktsu.TUI.Core.Elements.Primitives;
using ktsu.TUI.Core.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

/// <summary>
/// Tests for <see cref="BorderElement"/>
/// </summary>
[TestClass]
public sealed class BorderElementTests
{
	/// <summary>
	/// Tests that BorderElement initializes with correct default values
	/// </summary>
	[TestMethod]
	public void BorderElementDefaultConstructorInitializesCorrectly()
	{
		// Arrange & Act
		BorderElement borderElement = [];

		// Assert
		Assert.AreEqual(BorderStyle.SingleLine, borderElement.BorderStyle);
		Assert.AreEqual(string.Empty, borderElement.Title);
		Assert.AreEqual(HorizontalAlignment.Left, borderElement.TitleAlignment);
		Assert.IsNull(borderElement.Child);
		Assert.IsTrue(borderElement.IsVisible, "Default IsVisible should be true");
	}

	/// <summary>
	/// Tests that BorderElement properly sets and gets title property
	/// </summary>
	[TestMethod]
	public void BorderElementSetTitleUpdatesTitleProperty()
	{
		// Arrange
		BorderElement borderElement = [];
		string expectedTitle = "Test Title";

		// Act
		borderElement.Title = expectedTitle;

		// Assert
		Assert.AreEqual(expectedTitle, borderElement.Title);
	}

	/// <summary>
	/// Tests that BorderElement invalidates when title changes
	/// </summary>
	[TestMethod]
	public void BorderElementChangeTitleTriggersInvalidation()
	{
		// Arrange
		BorderElement borderElement = new()
		{ Title = "Initial Title" };
		bool invalidated = false;
		borderElement.Invalidated += (sender, args) => invalidated = true;

		// Act
		borderElement.Title = "New Title";

		// Assert
		Assert.IsTrue(invalidated, "Changing title should trigger invalidation event");
	}

	/// <summary>
	/// Tests that BorderElement doesn't invalidate when setting same title
	/// </summary>
	[TestMethod]
	public void BorderElementSetSameTitleDoesNotInvalidate()
	{
		// Arrange
		string initialTitle = "Same Title";
		BorderElement borderElement = new()
		{ Title = initialTitle };
		bool invalidated = false;
		borderElement.Invalidated += (sender, args) => invalidated = true;

		// Act
		borderElement.Title = initialTitle;

		// Assert
		Assert.IsFalse(invalidated, "Setting the same title value should not trigger invalidation");
	}

	/// <summary>
	/// Tests that BorderElement properly sets border style
	/// </summary>
	[TestMethod]
	public void BorderElementSetBorderStyleUpdatesBorderStyleProperty()
	{
		// Arrange
		BorderElement borderElement = [];
		BorderStyle expectedStyle = BorderStyle.DoubleLine;

		// Act
		borderElement.BorderStyle = expectedStyle;

		// Assert
		Assert.AreEqual(expectedStyle, borderElement.BorderStyle);
	}

	/// <summary>
	/// Tests that BorderElement invalidates when border style changes
	/// </summary>
	[TestMethod]
	public void BorderElementChangeBorderStyleTriggersInvalidation()
	{
		// Arrange
		BorderElement borderElement = new()
		{ BorderStyle = BorderStyle.SingleLine };
		bool invalidated = false;
		borderElement.Invalidated += (sender, args) => invalidated = true;

		// Act
		borderElement.BorderStyle = BorderStyle.DoubleLine;

		// Assert
		Assert.IsTrue(invalidated, "Changing border style should trigger invalidation event");
	}

	/// <summary>
	/// Tests that BorderElement properly sets title alignment
	/// </summary>
	[TestMethod]
	public void BorderElementSetTitleAlignmentUpdatesTitleAlignmentProperty()
	{
		// Arrange
		BorderElement borderElement = [];
		HorizontalAlignment expectedAlignment = HorizontalAlignment.Center;

		// Act
		borderElement.TitleAlignment = expectedAlignment;

		// Assert
		Assert.AreEqual(expectedAlignment, borderElement.TitleAlignment);
	}

	/// <summary>
	/// Tests that BorderElement invalidates when title alignment changes
	/// </summary>
	[TestMethod]
	public void BorderElementChangeTitleAlignmentTriggersInvalidation()
	{
		// Arrange
		BorderElement borderElement = new()
		{ TitleAlignment = HorizontalAlignment.Left };
		bool invalidated = false;
		borderElement.Invalidated += (sender, args) => invalidated = true;

		// Act
		borderElement.TitleAlignment = HorizontalAlignment.Right;

		// Assert
		Assert.IsTrue(invalidated, "Changing title alignment should trigger invalidation event");
	}

	/// <summary>
	/// Tests that BorderElement properly sets child element
	/// </summary>
	[TestMethod]
	public void BorderElementSetChildUpdatesChildProperty()
	{
		// Arrange
		BorderElement borderElement = [];
		TextElement childElement = new("Child content");

		// Act
		borderElement.Child = childElement;

		// Assert
		Assert.AreEqual(childElement, borderElement.Child);
		Assert.AreSame(borderElement, childElement.Parent);
	}

	/// <summary>
	/// Tests that BorderElement invalidates when child changes
	/// </summary>
	[TestMethod]
	public void BorderElementChangeChildTriggersInvalidation()
	{
		// Arrange
		BorderElement borderElement = new()
		{ Child = new TextElement("Initial child") };
		bool invalidated = false;
		borderElement.Invalidated += (sender, args) => invalidated = true;

		// Act
		borderElement.Child = new TextElement("New child");

		// Assert
		Assert.IsTrue(invalidated, "Changing child should trigger invalidation event");
	}

	/// <summary>
	/// Tests that BorderElement handles null child gracefully
	/// </summary>
	[TestMethod]
	public void BorderElementSetNullChildHandlesGracefully()
	{
		// Arrange
		BorderElement borderElement = [];
		TextElement initialChild = new("Initial child");
		borderElement.Child = initialChild;

		// Act
		borderElement.Child = null;

		// Assert
		Assert.IsNull(borderElement.Child);
		Assert.IsNull(initialChild.Parent);
	}

	/// <summary>
	/// Tests all border style enum values
	/// </summary>
	[TestMethod]
	[DataRow(BorderStyle.SingleLine)]
	[DataRow(BorderStyle.DoubleLine)]
	[DataRow(BorderStyle.Rounded)]
	[DataRow(BorderStyle.Thick)]
	[DataRow(BorderStyle.Ascii)]
	public void BorderElementSetBorderStyleValuesAcceptsAllValidValues(BorderStyle borderStyle)
	{
		// Arrange
		BorderElement borderElement = new()
		{
			// Act
			BorderStyle = borderStyle
		};

		// Assert
		Assert.AreEqual(borderStyle, borderElement.BorderStyle);
	}

	/// <summary>
	/// Tests that BorderElement constructor with child sets properties correctly
	/// </summary>
	[TestMethod]
	public void BorderElementConstructorWithChildSetsPropertiesCorrectly()
	{
		// Arrange
		TextElement childElement = new("Constructor child");

		// Act
		BorderElement borderElement = new()
		{ Child = childElement };

		// Assert
		Assert.AreEqual(childElement, borderElement.Child);
		Assert.AreSame(borderElement, childElement.Parent);
	}

	/// <summary>
	/// Tests that BorderElement with title renders correctly when not visible
	/// </summary>
	[TestMethod]
	public void BorderElementRenderWhenNotVisibleDoesNotCallOnRender()
	{
		// Arrange
		// The border is sized and arranged before it is hidden, so its child has a real area and
		// would draw if the container went on to render it (ktsu-dev/TUI#180)
		Mock<IConsoleProvider> mockProvider = new();
		BorderElement borderElement = new()
		{
			Title = "Test Border",
			Child = new TextElement("Test content"),
			Dimensions = new Dimensions(30, 3),
		};
		borderElement.ArrangeChildren();
		borderElement.IsVisible = false;

		// Act
		borderElement.Render(mockProvider.Object);

		// Assert
		mockProvider.VerifyNoOtherCalls();
	}

	/// <summary>
	/// Tests that BorderElement handles input by delegating to child
	/// </summary>
	[TestMethod]
	public void BorderElementHandleInputDelegatesToChild()
	{
		// Arrange
		Mock<IUIElement> mockChild = new();
		mockChild.Setup(c => c.HandleInput(It.IsAny<InputResult>())).Returns(true);
		mockChild.Setup(c => c.IsVisible).Returns(true);
		BorderElement borderElement = new()
		{ Child = mockChild.Object, Dimensions = new Dimensions(10, 5) };
		InputResult input = new()
		{ Key = ConsoleKey.Enter, Modifiers = InputModifiers.None };

		// Act
		bool result = borderElement.HandleInput(input);

		// Assert
		Assert.IsTrue(result, "HandleInput should return true when child handles the input");
		mockChild.Verify(c => c.HandleInput(input), Times.Once);
	}

	/// <summary>
	/// Tests that BorderElement with no child returns false for input
	/// </summary>
	[TestMethod]
	public void BorderElementHandleInputWithNoChildReturnsFalse()
	{
		// Arrange
		BorderElement borderElement = [];
		InputResult input = new()
		{ Key = ConsoleKey.Enter, Modifiers = InputModifiers.None };

		// Act
		bool result = borderElement.HandleInput(input);

		// Assert
		Assert.IsFalse(result, "HandleInput should return false when there is no child");
	}

	/// <summary>
	/// Tests that the border is counted once: a border around "abc" needs one column and row on
	/// each side of the text and no more (ktsu-dev/TUI#132)
	/// </summary>
	[TestMethod]
	public void BorderElementRequiredDimensionsAddOneCellOfBorderOnEachSide()
	{
		// Arrange
		BorderElement borderElement = new()
		{ Child = new TextElement("abc") };

		// Act
		Dimensions required = borderElement.CalculateRequiredDimensions();

		// Assert
		Assert.AreEqual(new Dimensions(5, 3), required);
	}

	/// <summary>
	/// Tests that an empty border needs exactly the 2x2 its corners occupy (ktsu-dev/TUI#132)
	/// </summary>
	[TestMethod]
	public void BorderElementWithNoChildRequiresTwoByTwo()
	{
		// Arrange
		BorderElement borderElement = [];

		// Act
		Dimensions required = borderElement.CalculateRequiredDimensions();

		// Assert
		Assert.AreEqual(new Dimensions(2, 2), required);
	}

	/// <summary>
	/// A border squeezed to 1 or 2 rows has no content area, so it routes no input to its child,
	/// which is never drawn (ktsu-dev/TUI#278).
	/// </summary>
	[TestMethod]
	[DataRow(1)]
	[DataRow(2)]
	public void BorderWithNoContentRowsRoutesNoInputToChild(int height)
	{
		bool consumed = false;
		BorderElement border = new() { Child = new KeyConsumer(() => consumed = true), Dimensions = new Dimensions(20, height) };
		border.ArrangeChildren();

		Assert.IsFalse(border.HandleInput(InputResult.FromKey(ConsoleKey.Enter)));
		Assert.IsFalse(consumed);
	}

	/// <summary>
	/// A border with a content row routes input to its child, even an empty input element.
	/// </summary>
	[TestMethod]
	public void BorderWithAContentRowRoutesInputToEmptyChild()
	{
		InputField field = new();
		BorderElement border = new() { Child = field, Dimensions = new Dimensions(20, 3) };
		border.ArrangeChildren();

		Assert.IsTrue(border.HandleInput(InputResult.FromCharacter('a')));
		Assert.AreEqual("a", field.Text);
	}

	/// <summary>
	/// The issue's repro: a bordered section a StackPanel clips to one row no longer takes a key
	/// before the elements on screen.
	/// </summary>
	[TestMethod]
	public void ClippedBorderInStackPanelLeavesTheKeyForItsSiblings()
	{
		bool hiddenConsumed = false;
		bool siblingConsumed = false;
		BorderElement border = new() { Child = new KeyConsumer(() => hiddenConsumed = true) };
		StackPanel panel = [new SiblingConsumer(() => siblingConsumed = true), border];
		panel.Dimensions = new Dimensions(20, 5);
		panel.ArrangeChildren();
		border.ArrangeChildren();

		Assert.AreEqual(1, border.Dimensions.Height);
		Assert.IsTrue(panel.HandleInput(InputResult.FromKey(ConsoleKey.Enter)));
		Assert.IsFalse(hiddenConsumed);
		Assert.IsTrue(siblingConsumed);
	}

	private sealed class KeyConsumer(Action consume) : TextElement("key")
	{
		protected override bool OnHandleInput(InputResult input)
		{
			consume();
			return true;
		}
	}

	private sealed class SiblingConsumer(Action consume) : TextElement("a\nb\nc\nd")
	{
		protected override bool OnHandleInput(InputResult input)
		{
			consume();
			return true;
		}
	}

	private sealed class InputField : TextElement
	{
		protected override bool OnHandleInput(InputResult input)
		{
			if (input.Character is char c)
			{
				Text += c;
				return true;
			}

			return false;
		}
	}

	/// <summary>
	/// Tests that a border's width-less measure reports wrapped content at its natural width after
	/// the border has been arranged narrow. The text used to wrap against the width that arrange
	/// gave it, so a border measured this way stayed squeezed after its room grew (ktsu-dev/TUI#197).
	/// </summary>
	[TestMethod]
	public void BorderElementWidthlessMeasureOfWrappedTextRewidensAfterANarrowArrange()
	{
		TextElement text = new("hello world foo") { WordWrap = true };
		BorderElement border = [text];

		border.Dimensions = new Dimensions(7, 6);
		border.ArrangeChildren();
		Assert.AreEqual(5, text.Dimensions.Width, "The narrow border should give the text five columns");

		Assert.AreEqual(new Dimensions(17, 3), border.CalculateRequiredDimensions());
	}
}
