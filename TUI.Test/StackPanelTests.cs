// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.TUI.Test;

using ktsu.TUI.Core.Contracts;
using ktsu.TUI.Core.Elements.Layouts;
using ktsu.TUI.Core.Elements.Primitives;
using ktsu.TUI.Core.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

/// <summary>
/// Tests for StackPanel layout functionality
/// </summary>
[TestClass]
public sealed class StackPanelTests
{
	/// <summary>
	/// Tests that StackPanel initializes with correct default values
	/// </summary>
	[TestMethod]
	public void StackPanelDefaultConstructorInitializesCorrectly()
	{
		// Arrange & Act
		StackPanel stackPanel = [];

		// Assert
		Assert.AreEqual(Orientation.Vertical, stackPanel.Orientation);
		Assert.AreEqual(0, stackPanel.Spacing);
		Assert.IsNotNull(stackPanel.Children);
		Assert.IsEmpty(stackPanel.Children);
		Assert.IsTrue(stackPanel.IsVisible, "Default IsVisible should be true");
	}

	/// <summary>
	/// Tests that StackPanel properly sets orientation
	/// </summary>
	[TestMethod]
	public void StackPanelSetOrientationUpdatesOrientationProperty()
	{
		// Arrange
		StackPanel stackPanel = [];
		Orientation expectedOrientation = Orientation.Horizontal;

		// Act
		stackPanel.Orientation = expectedOrientation;

		// Assert
		Assert.AreEqual(expectedOrientation, stackPanel.Orientation);
	}

	/// <summary>
	/// Tests that StackPanel invalidates when orientation changes
	/// </summary>
	[TestMethod]
	public void StackPanelChangeOrientationTriggersInvalidation()
	{
		// Arrange
		StackPanel stackPanel = new()
		{ Orientation = Orientation.Vertical };
		bool invalidated = false;
		stackPanel.Invalidated += (sender, args) => invalidated = true;

		// Act
		stackPanel.Orientation = Orientation.Horizontal;

		// Assert
		Assert.IsTrue(invalidated, "Changing orientation should trigger invalidation event");
	}

	/// <summary>
	/// Tests that StackPanel properly sets spacing
	/// </summary>
	[TestMethod]
	public void StackPanelSetSpacingUpdatesSpacingProperty()
	{
		// Arrange
		StackPanel stackPanel = [];
		int expectedSpacing = 5;

		// Act
		stackPanel.Spacing = expectedSpacing;

		// Assert
		Assert.AreEqual(expectedSpacing, stackPanel.Spacing);
	}

	/// <summary>
	/// Tests that StackPanel invalidates when spacing changes
	/// </summary>
	[TestMethod]
	public void StackPanelChangeSpacingTriggersInvalidation()
	{
		// Arrange
		StackPanel stackPanel = new()
		{ Spacing = 0 };
		bool invalidated = false;
		stackPanel.Invalidated += (sender, args) => invalidated = true;

		// Act
		stackPanel.Spacing = 3;

		// Assert
		Assert.IsTrue(invalidated, "Changing spacing should trigger invalidation event");
	}

	/// <summary>
	/// Tests that StackPanel can add child elements
	/// </summary>
	[TestMethod]
	public void StackPanelAddChildAddsChildToCollection()
	{
		// Arrange
		StackPanel stackPanel = [];
		TextElement child = new("Test child");

		// Act
		stackPanel.AddChild(child);

		// Assert
		Assert.HasCount(1, stackPanel.Children);
		Assert.AreEqual(child, stackPanel.Children.First());
		Assert.AreSame(stackPanel, child.Parent);
	}

	/// <summary>
	/// Tests that StackPanel invalidates when child is added
	/// </summary>
	[TestMethod]
	public void StackPanelAddChildTriggersInvalidation()
	{
		// Arrange
		StackPanel stackPanel = [];
		bool invalidated = false;
		stackPanel.Invalidated += (sender, args) => invalidated = true;

		// Act
		stackPanel.AddChild(new TextElement("Test child"));

		// Assert
		Assert.IsTrue(invalidated, "Adding a child should trigger invalidation event");
	}

	/// <summary>
	/// Tests that StackPanel can remove child elements
	/// </summary>
	[TestMethod]
	public void StackPanelRemoveChildRemovesChildFromCollection()
	{
		// Arrange
		StackPanel stackPanel = [];
		TextElement child = new("Test child");
		stackPanel.AddChild(child);

		// Act
		bool result = stackPanel.RemoveChild(child);

		// Assert
		Assert.IsTrue(result, "RemoveChild should return true when child is successfully removed");
		Assert.IsEmpty(stackPanel.Children);
		Assert.IsNull(child.Parent);
	}

	/// <summary>
	/// Tests that StackPanel invalidates when child is removed
	/// </summary>
	[TestMethod]
	public void StackPanelRemoveChildTriggersInvalidation()
	{
		// Arrange
		StackPanel stackPanel = [];
		TextElement child = new("Test child");
		stackPanel.AddChild(child);
		bool invalidated = false;
		stackPanel.Invalidated += (sender, args) => invalidated = true;

		// Act
		stackPanel.RemoveChild(child);

		// Assert
		Assert.IsTrue(invalidated, "Removing a child should trigger invalidation event");
	}

	/// <summary>
	/// Tests that StackPanel remove returns false for non-existent child
	/// </summary>
	[TestMethod]
	public void StackPanelRemoveNonExistentChildReturnsFalse()
	{
		// Arrange
		StackPanel stackPanel = [];
		TextElement child = new("Test child");

		// Act
		bool result = stackPanel.RemoveChild(child);

		// Assert
		Assert.IsFalse(result, "RemoveChild should return false when child is not in the collection");
	}

	/// <summary>
	/// Tests that StackPanel can clear all children
	/// </summary>
	[TestMethod]
	public void StackPanelClearChildrenRemovesAllChildren()
	{
		// Arrange
		StackPanel stackPanel = [];
		TextElement child1 = new("Child 1");
		TextElement child2 = new("Child 2");
		stackPanel.AddChild(child1);
		stackPanel.AddChild(child2);

		// Act
		stackPanel.ClearChildren();

		// Assert
		Assert.IsEmpty(stackPanel.Children);
		Assert.IsNull(child1.Parent);
		Assert.IsNull(child2.Parent);
	}

	/// <summary>
	/// Tests that StackPanel invalidates when children are cleared
	/// </summary>
	[TestMethod]
	public void StackPanelClearChildrenTriggersInvalidation()
	{
		// Arrange
		StackPanel stackPanel = [];
		stackPanel.AddChild(new TextElement("Test child"));
		bool invalidated = false;
		stackPanel.Invalidated += (sender, args) => invalidated = true;

		// Act
		stackPanel.ClearChildren();

		// Assert
		Assert.IsTrue(invalidated, "Clearing children should trigger invalidation event");
	}

	/// <summary>
	/// Tests that StackPanel handles null child gracefully
	/// </summary>
	[TestMethod]
	public void StackPanelAddNullChildThrowsArgumentNullException()
	{
		// Arrange
		StackPanel stackPanel = [];

		// Act & Assert
		Assert.ThrowsExactly<ArgumentNullException>(() => stackPanel.AddChild(null!));
	}

	/// <summary>
	/// A hidden root StackPanel draws none of its descendants, though they are visible and
	/// arranged into a real area (ktsu-dev/TUI#180).
	/// </summary>
	[TestMethod]
	public void HiddenStackPanelRootDrawsNoDescendants()
	{
		// Arrange
		StackPanel root =
		[
			new TextElement("first"),
			new BorderElement { Child = new TextElement("nested") },
		];
		root.Position = Position.Origin;
		root.Dimensions = new Dimensions(40, 10);
		root.ArrangeChildren();
		root.IsVisible = false;
		RecordingConsoleProvider provider = new();

		// Act
		root.Render(provider);

		// Assert
		Assert.IsEmpty(provider.Writes);
	}

	/// <summary>
	/// A hidden root StackPanel passes no input to its visible children (ktsu-dev/TUI#180).
	/// </summary>
	[TestMethod]
	public void HiddenStackPanelRootPassesNoInputToChildren()
	{
		// Arrange
		StackPanel root = [];
		Mock<IUIElement> child = new();
		child.Setup(c => c.IsVisible).Returns(true);
		child.Setup(c => c.HandleInput(It.IsAny<InputResult>())).Returns(true);
		root.AddChild(child.Object);
		root.IsVisible = false;
		InputResult input = new() { Key = ConsoleKey.Enter, Modifiers = InputModifiers.None };

		// Act
		bool handled = root.HandleInput(input);

		// Assert
		Assert.IsFalse(handled);
		child.Verify(c => c.HandleInput(It.IsAny<InputResult>()), Times.Never);
	}

	[TestMethod]
	public void StackPanelRoutesInputOnlyToChildrenThatFit()
	{
		int handledBy = 0;
		StackPanel panel = [new KeyConsumer(() => handledBy = 1), new KeyConsumer(() => handledBy = 2),
			new KeyConsumer(() => handledBy = 3), new KeyConsumer(() => handledBy = 4)];

		panel.Dimensions = new Dimensions(20, 2);
		panel.ArrangeChildren();
		Assert.IsTrue(panel.HandleInput(InputResult.FromKey(ConsoleKey.Enter)));
		Assert.AreEqual(2, handledBy);

		panel.Dimensions = new Dimensions(20, 4);
		panel.ArrangeChildren();
		Assert.IsTrue(panel.HandleInput(InputResult.FromKey(ConsoleKey.Enter)));
		Assert.AreEqual(4, handledBy);
	}

	/// <summary>
	/// An empty input element the panel placed with zero rows still receives a typed character, so
	/// the user can type its first character (ktsu-dev/TUI#277).
	/// </summary>
	[TestMethod]
	public void VerticalStackPanelRoutesInputToEmptyChildThatFits()
	{
		InputField field = new();
		StackPanel panel = [new TextElement("Name:"), field];
		panel.Dimensions = new Dimensions(20, 5);
		panel.ArrangeChildren();

		Assert.IsTrue(panel.HandleInput(InputResult.FromCharacter('a')));
		Assert.AreEqual("a", field.Text);
	}

	/// <summary>
	/// The horizontal counterpart of <see cref="VerticalStackPanelRoutesInputToEmptyChildThatFits"/>.
	/// </summary>
	[TestMethod]
	public void HorizontalStackPanelRoutesInputToEmptyChildThatFits()
	{
		InputField field = new();
		StackPanel panel = [new TextElement("Name:"), field];
		panel.Orientation = Orientation.Horizontal;
		panel.Dimensions = new Dimensions(20, 5);
		panel.ArrangeChildren();

		Assert.IsTrue(panel.HandleInput(InputResult.FromCharacter('a')));
		Assert.AreEqual("a", field.Text);
	}

	/// <summary>
	/// An empty input element left out because the panel ran out of room still gets no input. It
	/// starts past the end, after the spacing below a sibling that fills the panel. One that starts
	/// exactly at the end is placed (ktsu-dev/TUI#283).
	/// </summary>
	[TestMethod]
	public void StackPanelRoutesNoInputToEmptyChildThatDidNotFit()
	{
		InputField field = new();
		StackPanel panel = new() { Spacing = 1 };
		panel.Add(new TextElement("a\nb"));
		panel.Add(field);
		panel.Dimensions = new Dimensions(20, 2);
		panel.ArrangeChildren();

		Assert.AreEqual(Dimensions.Empty, field.Dimensions);

		Assert.IsFalse(panel.HandleInput(InputResult.FromCharacter('a')));
		Assert.AreEqual(string.Empty, field.Text);
	}

	/// <summary>
	/// An empty input field at the end of a vertical form nested in another panel still gets a typed
	/// character. The parent arranges the form at exactly its measured size, so the field starts at
	/// the form's last row and must be placed there rather than collapsed (ktsu-dev/TUI#283).
	/// </summary>
	[TestMethod]
	public void NestedVerticalFormRoutesInputToTrailingEmptyField()
	{
		InputField field = new();
		StackPanel form = [new TextElement("Name:"), field];
		StackPanel screen = [form, new TextElement("footer")];
		screen.Dimensions = new Dimensions(40, 10);
		screen.ArrangeChildren();
		form.ArrangeChildren();

		Assert.AreEqual(new Dimensions(40, 1), form.Dimensions);
		Assert.AreEqual(new Dimensions(40, 0), field.Dimensions);
		Assert.IsTrue(screen.HandleInput(InputResult.FromCharacter('a')));
		Assert.AreEqual("a", field.Text);
	}

	/// <summary>
	/// The horizontal counterpart of <see cref="NestedVerticalFormRoutesInputToTrailingEmptyField"/>.
	/// </summary>
	[TestMethod]
	public void NestedHorizontalFormRoutesInputToTrailingEmptyField()
	{
		InputField field = new();
		StackPanel form = new(Orientation.Horizontal) { new TextElement("Name:"), field };
		StackPanel row = new(Orientation.Horizontal) { form, new TextElement("end") };
		row.Dimensions = new Dimensions(40, 3);
		row.ArrangeChildren();
		form.ArrangeChildren();

		Assert.AreEqual(new Dimensions(5, 3), form.Dimensions);
		Assert.AreEqual(new Dimensions(0, 3), field.Dimensions);
		Assert.IsTrue(row.HandleInput(InputResult.FromCharacter('a')));
		Assert.AreEqual("a", field.Text);
	}

	/// <summary>
	/// A horizontal row arranged at its measured size places what it measured: a trailing child that
	/// is zero columns wide but three rows tall is placed rather than collapsed, so the rows and the
	/// spacing column the measure counted for it are its own and not blank space left by a child
	/// that was never drawn (ktsu-dev/TUI#283).
	/// </summary>
	[TestMethod]
	public void StackPanelHorizontalPlacesTheZeroWidthChildItMeasured()
	{
		TextElement tall = new("\n\n");
		StackPanel row = new(Orientation.Horizontal) { Spacing = 1 };
		row.Add(new TextElement("abc"));
		row.Add(tall);
		StackPanel outer = new(Orientation.Horizontal) { row };
		StackPanel column = [outer, new TextElement("BELOW")];
		column.Dimensions = new Dimensions(20, 6);
		column.ArrangeChildren();
		outer.ArrangeChildren();
		row.ArrangeChildren();

		Assert.AreEqual(new Dimensions(4, 3), row.Dimensions);
		Assert.AreEqual(new Dimensions(0, 3), tall.Dimensions);
		Assert.AreEqual(new Position(4, 0), tall.Position);
	}

	/// <summary>
	/// A horizontal panel measured to the exact width its first children fill leaves out a later
	/// child that has width, as arranging it there does, while counting a zero-width one, which is
	/// placed (ktsu-dev/TUI#283).
	/// </summary>
	[TestMethod]
	public void StackPanelHorizontalMeasureAtTheBoundaryMatchesArrange()
	{
		StackPanel withWidth = new(Orientation.Horizontal) { new TextElement("abc"), new TextElement("l1\nl2") };
		Assert.AreEqual(new Dimensions(3, 1), withWidth.CalculateRequiredDimensions(3));

		StackPanel zeroWidth = new(Orientation.Horizontal) { new TextElement("abc"), new TextElement("\n") };
		Assert.AreEqual(new Dimensions(3, 2), zeroWidth.CalculateRequiredDimensions(3));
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

	private sealed class KeyConsumer(Action consume) : TextElement("key")
	{
		protected override bool OnHandleInput(InputResult input)
		{
			consume();
			return true;
		}
	}

	/// <summary>
	/// Tests that StackPanel handles input by checking children in reverse order
	/// </summary>
	[TestMethod]
	public void StackPanelHandleInputChecksChildrenInReverseOrder()
	{
		// Arrange
		StackPanel stackPanel = [];
		Mock<IUIElement> mockChild1 = new();
		Mock<IUIElement> mockChild2 = new();

		mockChild1.Setup(c => c.HandleInput(It.IsAny<InputResult>())).Returns(false);
		mockChild1.Setup(c => c.IsVisible).Returns(true);
		mockChild2.Setup(c => c.HandleInput(It.IsAny<InputResult>())).Returns(true);
		mockChild2.Setup(c => c.IsVisible).Returns(true);

		mockChild1.SetupGet(c => c.Dimensions).Returns(new Dimensions(1, 1));
		mockChild2.SetupGet(c => c.Dimensions).Returns(new Dimensions(1, 1));

		stackPanel.AddChild(mockChild1.Object);
		stackPanel.AddChild(mockChild2.Object);

		// Give the panel room, so the arrange places both children rather than collapsing them.
		stackPanel.Dimensions = new Dimensions(10, 10);
		stackPanel.ArrangeChildren();

		InputResult input = new()
		{ Key = ConsoleKey.Enter, Modifiers = InputModifiers.None };

		// Act
		bool result = stackPanel.HandleInput(input);

		// Assert
		Assert.IsTrue(result, "HandleInput should return true when a child handles the input");
		// mockChild2 (added last) should be called first and handle the input
		mockChild2.Verify(c => c.HandleInput(input), Times.Once);
		// mockChild1 should not be called because mockChild2 handled the input
		mockChild1.Verify(c => c.HandleInput(input), Times.Never);
	}

	/// <summary>
	/// Tests that StackPanel checks all children when none handle input
	/// </summary>
	[TestMethod]
	public void StackPanelHandleInputNoChildrenHandleItChecksAllChildren()
	{
		// Arrange
		StackPanel stackPanel = [];
		Mock<IUIElement> mockChild1 = new();
		Mock<IUIElement> mockChild2 = new();

		mockChild1.Setup(c => c.HandleInput(It.IsAny<InputResult>())).Returns(false);
		mockChild1.Setup(c => c.IsVisible).Returns(true);
		mockChild2.Setup(c => c.HandleInput(It.IsAny<InputResult>())).Returns(false);
		mockChild2.Setup(c => c.IsVisible).Returns(true);

		mockChild1.SetupGet(c => c.Dimensions).Returns(new Dimensions(1, 1));
		mockChild2.SetupGet(c => c.Dimensions).Returns(new Dimensions(1, 1));

		stackPanel.AddChild(mockChild1.Object);
		stackPanel.AddChild(mockChild2.Object);

		// Give the panel room, so the arrange places both children rather than collapsing them.
		stackPanel.Dimensions = new Dimensions(10, 10);
		stackPanel.ArrangeChildren();

		InputResult input = new()
		{ Key = ConsoleKey.Enter, Modifiers = InputModifiers.None };

		// Act
		bool result = stackPanel.HandleInput(input);

		// Assert
		Assert.IsFalse(result, "HandleInput should return false when no child handles the input");
		// Both children should be called since neither handles the input
		mockChild1.Verify(c => c.HandleInput(input), Times.Once);
		mockChild2.Verify(c => c.HandleInput(input), Times.Once);
	}

	/// <summary>
	/// Tests that StackPanel with no children returns false for input
	/// </summary>
	[TestMethod]
	public void StackPanelHandleInputWithNoChildrenReturnsFalse()
	{
		// Arrange
		StackPanel stackPanel = [];
		InputResult input = new()
		{ Key = ConsoleKey.Enter, Modifiers = InputModifiers.None };

		// Act
		bool result = stackPanel.HandleInput(input);

		// Assert
		Assert.IsFalse(result, "HandleInput should return false when there are no children");
	}

	/// <summary>
	/// Tests orientation enum values
	/// </summary>
	[TestMethod]
	[DataRow(Orientation.Vertical)]
	[DataRow(Orientation.Horizontal)]
	public void StackPanelSetOrientationValuesAcceptsAllValidValues(Orientation orientation)
	{
		// Arrange
		StackPanel stackPanel = new()
		{
			// Act
			Orientation = orientation
		};

		// Assert
		Assert.AreEqual(orientation, stackPanel.Orientation);
	}

	/// <summary>
	/// Tests that a child pushed out of a vertical panel by a shrink is not drawn at the position
	/// an earlier, taller arrange gave it (ktsu-dev/TUI#140).
	/// </summary>
	[TestMethod]
	public void StackPanelShrinkStopsRenderingVerticalChildrenThatNoLongerFit()
	{
		TextElement a = new("a"), b = new("b"), c = new("c");
		StackPanel panel = new() { Dimensions = new Dimensions(10, 3) };
		panel.Add(a);
		panel.Add(b);
		panel.Add(c);
		panel.ArrangeChildren();

		panel.Dimensions = new Dimensions(10, 2);
		panel.ArrangeChildren();
		RecordingConsoleProvider provider = new();
		panel.Render(provider);

		Assert.ContainsSingle(provider.WritesOf("a"));
		Assert.ContainsSingle(provider.WritesOf("b"));
		Assert.IsEmpty(provider.WritesOf("c"), "c no longer fits in two rows, so it should not be drawn");
	}

	/// <summary>
	/// Tests that a child pushed out of a horizontal panel by a shrink is not drawn either.
	/// </summary>
	[TestMethod]
	public void StackPanelShrinkStopsRenderingHorizontalChildrenThatNoLongerFit()
	{
		TextElement a = new("aa"), b = new("bb"), c = new("cc");
		StackPanel panel = new(Orientation.Horizontal) { Dimensions = new Dimensions(6, 1) };
		panel.Add(a);
		panel.Add(b);
		panel.Add(c);
		panel.ArrangeChildren();

		panel.Dimensions = new Dimensions(4, 1);
		panel.ArrangeChildren();
		RecordingConsoleProvider provider = new();
		panel.Render(provider);

		Assert.ContainsSingle(provider.WritesOf("aa"));
		Assert.ContainsSingle(provider.WritesOf("bb"));
		Assert.IsEmpty(provider.WritesOf("cc"), "cc no longer fits in four columns, so it should not be drawn");
	}

	/// <summary>
	/// Tests that shrinking a panel to an empty content area stops every child being drawn.
	/// </summary>
	[TestMethod]
	public void StackPanelShrinkToEmptyStopsRenderingAllChildren()
	{
		StackPanel panel = new() { Dimensions = new Dimensions(10, 2) };
		panel.Add(new TextElement("a"));
		panel.Add(new TextElement("b"));
		panel.ArrangeChildren();

		panel.Dimensions = new Dimensions(10, 0);
		panel.ArrangeChildren();
		RecordingConsoleProvider provider = new();
		panel.Render(provider);

		Assert.IsEmpty(provider.Writes, "a panel with no content area should draw none of its children");
	}
	/// <summary>
	/// Tests that a word-wrapped TextElement in a vertical panel is given one row per wrapped line,
	/// not the single row its unwrapped text needs (ktsu-dev/TUI#131).
	/// </summary>
	[TestMethod]
	public void StackPanelVerticalGivesAWrappedTextElementARowPerWrappedLine()
	{
		// Children are added before the panel has a size, and it is then arranged once, as
		// UIApplication does for its root. Arranging a second time would hide the bug, because the
		// first pass leaves the text with a width it then wraps against.
		TextElement text = new("hello world foo") { WordWrap = true };
		StackPanel panel = [text];
		panel.Dimensions = new Dimensions(5, 10);
		panel.ArrangeChildren();

		RecordingConsoleProvider provider = new();
		panel.Render(provider);

		Assert.AreEqual(new Dimensions(5, 3), text.Dimensions);
		Assert.AreEqual(new Position(0, 0), Assert.ContainsSingle(provider.WritesOf("hello")).Position);
		Assert.AreEqual(new Position(0, 1), Assert.ContainsSingle(provider.WritesOf("world")).Position);
		Assert.AreEqual(new Position(0, 2), Assert.ContainsSingle(provider.WritesOf("foo")).Position);
	}

	/// <summary>
	/// Tests that wrapped text in a horizontal panel goes back to one line when the panel is
	/// narrowed and then widened again. The text used to be measured against the width the last
	/// arrange gave it, so it could shrink but never grow back (ktsu-dev/TUI#197).
	/// </summary>
	[TestMethod]
	public void StackPanelHorizontalWrappedTextRewidensAfterThePanelGrows()
	{
		TextElement text = new("hello world foo") { WordWrap = true };
		StackPanel panel = new() { Orientation = Orientation.Horizontal };
		panel.AddChild(text);

		panel.Dimensions = new Dimensions(40, 5);
		panel.ArrangeChildren();
		Assert.AreEqual(new Dimensions(15, 1), new Dimensions(text.Dimensions.Width, text.CalculateRequiredDimensions(40).Height));

		panel.Dimensions = new Dimensions(8, 5);
		panel.ArrangeChildren();
		panel.ArrangeChildren();
		Assert.AreEqual(5, text.Dimensions.Width, "The narrowed text should wrap to the panel");

		panel.Dimensions = new Dimensions(40, 5);
		panel.ArrangeChildren();
		panel.ArrangeChildren();

		RecordingConsoleProvider provider = new();
		panel.Render(provider);

		Assert.AreEqual(15, text.Dimensions.Width, "The text should take its natural width again once the panel is wide enough");
		Assert.AreEqual(new Position(0, 0), Assert.ContainsSingle(provider.WritesOf("hello world foo")).Position);
	}

	/// <summary>
	/// Tests that the width-less measure of wrapped text reports its natural size rather than the
	/// width it was last arranged to, which containers clamp and feed back as the next width
	/// (ktsu-dev/TUI#197).
	/// </summary>
	[TestMethod]
	public void TextElementWidthlessMeasureOfWrappedTextIgnoresItsArrangedWidth()
	{
		TextElement text = new("hello world foo") { WordWrap = true, Dimensions = new Dimensions(5, 3) };

		Assert.AreEqual(new Dimensions(15, 1), text.CalculateRequiredDimensions());
	}

	/// <summary>
	/// Tests that the child after a wrapped TextElement starts below all of its wrapped lines.
	/// </summary>
	[TestMethod]
	public void StackPanelVerticalPlacesTheNextChildBelowAWrappedTextElement()
	{
		StackPanel panel = [new TextElement("hello world") { WordWrap = true }, new TextElement("next")];
		panel.Dimensions = new Dimensions(5, 10);
		panel.ArrangeChildren();

		RecordingConsoleProvider provider = new();
		panel.Render(provider);

		Assert.AreEqual(new Position(0, 2), Assert.ContainsSingle(provider.WritesOf("next")).Position);
	}

	/// <summary>
	/// Tests that a wrapped TextElement whose horizontal padding leaves it no room for text claims
	/// only its padding, so the child after it still gets its row. The wrap width used to be
	/// clamped to one column, so the element claimed a row per character it could not draw and
	/// pushed its sibling out of the panel (ktsu-dev/TUI#198).
	/// </summary>
	[TestMethod]
	public void StackPanelVerticalWrappedTextNarrowerThanItsPaddingLeavesRoomForTheNextChild()
	{
		TextElement squeezed = new("hello world") { WordWrap = true, Padding = new Padding(1, 0, 1, 0) };
		TextElement after = new("after");
		StackPanel panel = [squeezed, after];
		panel.Dimensions = new Dimensions(2, 10);
		panel.ArrangeChildren();

		RecordingConsoleProvider provider = new();
		panel.Render(provider);

		Assert.AreEqual(0, squeezed.Dimensions.Height, "Text with no column to draw in should claim no rows");
		Assert.AreEqual(new Position(0, 0), after.Position, "The next child should start where the squeezed text claimed nothing");
		Assert.IsGreaterThan(0, after.Dimensions.Height, "The next child should keep its row");
		Assert.IsNotEmpty(provider.Writes, "The next child should be drawn");
	}

	/// <summary>
	/// Tests that a vertical panel inside a vertical panel passes its width down, so wrapped text in
	/// the inner panel is measured against the width it will actually get.
	/// </summary>
	[TestMethod]
	public void StackPanelNestedVerticalPanelsWrapTextToTheInnerContentWidth()
	{
		StackPanel inner = new() { Padding = new Padding(1, 0, 0, 0) };
		inner.Add(new TextElement("aaaa bbbb") { WordWrap = true });
		StackPanel outer = [inner, new TextElement("next")];
		outer.Dimensions = new Dimensions(5, 10);
		outer.ArrangeChildren();
		inner.ArrangeChildren();

		RecordingConsoleProvider provider = new();
		outer.Render(provider);

		Assert.AreEqual(new Dimensions(5, 2), inner.Dimensions);
		Assert.AreEqual(new Position(1, 0), Assert.ContainsSingle(provider.WritesOf("aaaa")).Position);
		Assert.AreEqual(new Position(1, 1), Assert.ContainsSingle(provider.WritesOf("bbbb")).Position);
		Assert.AreEqual(new Position(0, 2), Assert.ContainsSingle(provider.WritesOf("next")).Position);
	}
	/// <summary>
	/// Tests that measuring a vertical panel with no width, as a parent that does not know one does,
	/// leaves wrapped text unwrapped rather than guessing a width.
	/// </summary>
	[TestMethod]
	public void StackPanelRequiredDimensionsWithoutAWidthMeasureWrappedTextUnwrapped()
	{
		StackPanel panel = [new TextElement("hello world") { WordWrap = true }];

		Assert.AreEqual(new Dimensions(11, 1), panel.CalculateRequiredDimensions());
		Assert.AreEqual(new Dimensions(5, 2), panel.CalculateRequiredDimensions(5));
	}

	[TestMethod]
	[DataRow(30, 1, 3)]
	[DataRow(20, 1, 3)]
	[DataRow(30, 2, 26)]
	public void HorizontalStackMeasuresOnlyVerticalRowsThatFit(int width, int height, int nextColumn)
	{
		StackPanel column = [new TextElement("ab"), new TextElement("a much longer second line")];
		TextElement next = new("NEXT");
		StackPanel row = [column, next];
		row.Orientation = Orientation.Horizontal;
		row.Spacing = 1;
		row.Dimensions = new Dimensions(width, height);
		row.ArrangeChildren();
		Assert.AreEqual(nextColumn, next.Position.X);
		Assert.IsFalse(next.Dimensions.IsEmpty);
	}

	[TestMethod]
	public void HorizontalStackRespectsNestedVerticalPaddingAndSpacing()
	{
		StackPanel column = [new TextElement("ab"), new TextElement("a much longer second line")];
		column.Padding = Padding.Uniform(1);
		column.Spacing = 1;
		TextElement next = new("NEXT");
		StackPanel row = [column, next];
		row.Orientation = Orientation.Horizontal;
		row.Spacing = 1;
		row.Dimensions = new Dimensions(30, 3);
		row.ArrangeChildren();

		Assert.AreEqual(5, next.Position.X);
	}

	[TestMethod]
	public void HorizontalStackCountsZeroHeightChildrenAtNestedBoundary()
	{
		FixedSizeElement boundary = new(new Dimensions(7, 0));
		StackPanel column = [new TextElement("ab"), boundary, new TextElement("a much longer second line")];
		TextElement next = new("NEXT");
		StackPanel row = [column, next];
		row.Orientation = Orientation.Horizontal;
		row.Spacing = 1;
		row.Dimensions = new Dimensions(30, 1);
		row.ArrangeChildren();
		column.ArrangeChildren();

		Assert.AreEqual(8, next.Position.X);
		Assert.AreEqual(new Dimensions(7, 0), boundary.Dimensions);
		Assert.AreEqual(new Position(0, 1), boundary.Position);
	}

	[TestMethod]
	public void HorizontalStackRespectsNestedSubclassMeasurement()
	{
		StackPanel column = new FixedWidthStackPanel { new TextElement("ab") };
		TextElement next = new("NEXT");
		StackPanel row = [column, next];
		row.Orientation = Orientation.Horizontal;
		row.Spacing = 1;
		row.Dimensions = new Dimensions(30, 1);
		row.ArrangeChildren();
		Assert.AreEqual(11, next.Position.X);
	}

	private sealed class FixedWidthStackPanel : StackPanel
	{
		public override Dimensions CalculateRequiredDimensions(int availableWidth) => new(10, 1);
	}

	/// <summary>
	/// Tests that elements whose size does not depend on their width, including ones that implement
	/// IUIElement directly, are measured and placed the same as before the width-aware measure.
	/// </summary>
	[TestMethod]
	public void StackPanelVerticalMeasuresWidthIndependentElementsAtTheirOwnSize()
	{
		FixedSizeElement direct = new(new Dimensions(3, 2));
		TextElement next = new("next");
		StackPanel panel = [direct, next];
		panel.Dimensions = new Dimensions(10, 10);
		panel.ArrangeChildren();

		FixedSizeElementBase derived = new() { Dimensions = new Dimensions(4, 3) };

		Assert.AreEqual(direct.Size, ((IUIElement)direct).CalculateRequiredDimensions(1));
		// The height is the measured one; the width spans the panel (ktsu-dev/TUI#158)
		Assert.AreEqual(new Dimensions(10, 2), direct.Dimensions);
		Assert.AreEqual(new Position(0, 2), next.Position);
		Assert.AreEqual(derived.CalculateRequiredDimensions(), derived.CalculateRequiredDimensions(1));
	}

	/// <summary>
	/// A vertical stack gives each child the panel's full width, so a centered or right-aligned
	/// child has room to align in (ktsu-dev/TUI#158).
	/// </summary>
	/// <param name="alignment">The horizontal alignment under test.</param>
	/// <param name="expectedX">The column the text should be written at.</param>
	[TestMethod]
	[DataRow(HorizontalAlignment.Left, 0)]
	[DataRow(HorizontalAlignment.Center, 19)]
	[DataRow(HorizontalAlignment.Right, 38)]
	public void StackPanelVerticalChildAlignsWithinThePanelWidth(HorizontalAlignment alignment, int expectedX)
	{
		// Arrange
		TextElement text = new("hi") { HorizontalAlignment = alignment };
		StackPanel panel = [text];
		panel.Position = Position.Origin;
		panel.Dimensions = new Dimensions(40, 10);
		RecordingConsoleProvider provider = new();

		// Act
		panel.ArrangeChildren();
		panel.Render(provider);

		// Assert
		Assert.AreEqual(new Dimensions(40, 1), text.Dimensions);
		Assert.AreEqual(expectedX, provider.WritesOf("hi").Single().Position.X);
	}

	/// <summary>
	/// A horizontal stack gives each child the panel's full height and keeps the measured width on
	/// the stacking axis, so the stacking offsets do not change (ktsu-dev/TUI#158).
	/// </summary>
	[TestMethod]
	public void StackPanelHorizontalChildSpansThePanelHeight()
	{
		// Arrange
		TextElement first = new("abc");
		TextElement second = new("de");
		StackPanel panel = new(Orientation.Horizontal) { Spacing = 1 };
		panel.AddChild(first);
		panel.AddChild(second);
		panel.Dimensions = new Dimensions(20, 5);

		// Act
		panel.ArrangeChildren();

		// Assert
		Assert.AreEqual(new Dimensions(3, 5), first.Dimensions);
		Assert.AreEqual(new Dimensions(2, 5), second.Dimensions);
		Assert.AreEqual(new Position(4, 0), second.Position);
	}

	/// <summary>
	/// Tests that a BorderElement passes the width it is measured against down to its child, less
	/// the border, so word-wrapped text inside it reports a row per wrapped line (ktsu-dev/TUI#161).
	/// </summary>
	[TestMethod]
	public void BorderElementMeasuresItsChildAgainstTheWidthInsideTheBorder()
	{
		BorderElement border = [new TextElement("hello world foo") { WordWrap = true }];

		Assert.AreEqual(new Dimensions(17, 3), border.CalculateRequiredDimensions());
		Assert.AreEqual(new Dimensions(11, 4), border.CalculateRequiredDimensions(12));
	}

	/// <summary>
	/// Tests that word-wrapped text inside a border inside a vertical panel is given, and draws,
	/// every wrapped line rather than only the first (ktsu-dev/TUI#161).
	/// </summary>
	[TestMethod]
	public void StackPanelVerticalDrawsEveryWrappedLineOfTextInsideABorder()
	{
		TextElement text = new("hello world foo") { WordWrap = true };
		BorderElement border = [text];
		StackPanel panel = [border];
		panel.Dimensions = new Dimensions(12, 10);
		panel.ArrangeChildren();
		border.ArrangeChildren();

		RecordingConsoleProvider provider = new();
		panel.Render(provider);

		Assert.AreEqual(new Dimensions(12, 4), border.Dimensions);
		Assert.AreEqual(new Dimensions(10, 2), text.Dimensions);
		Assert.AreEqual(new Position(1, 1), Assert.ContainsSingle(provider.WritesOf("hello")).Position);
		Assert.AreEqual(new Position(1, 2), Assert.ContainsSingle(provider.WritesOf("world foo")).Position);
	}

	/// <summary>
	/// Tests that a horizontal panel does not ask for the height of a child it collapses for lack of
	/// width, so a tall child that no longer fits leaves no blank rows and later siblings move up
	/// (ktsu-dev/TUI#224).
	/// </summary>
	[TestMethod]
	public void StackPanelHorizontalRequiredHeightIgnoresChildrenThatDoNotFit()
	{
		TextElement wide = new(new string('A', 20));
		TextElement tall = new("l1\nl2\nl3\nl4\nl5");
		StackPanel row = new(Orientation.Horizontal) { wide, tall };
		TextElement footer = new("footer");
		StackPanel root = [row, footer];
		root.Dimensions = new Dimensions(20, 10);

		root.ArrangeChildren();
		row.ArrangeChildren();

		Assert.AreEqual(new Dimensions(20, 1), row.CalculateRequiredDimensions(20));
		Assert.AreEqual(Dimensions.Empty, tall.Dimensions);
		Assert.AreEqual(new Dimensions(20, 1), row.Dimensions);
		Assert.AreEqual(1, footer.Position.Y);
	}

	/// <summary>
	/// Tests that a horizontal panel still measures every child when no width constrains it.
	/// </summary>
	[TestMethod]
	public void StackPanelHorizontalUnconstrainedMeasureCountsEveryChild()
	{
		StackPanel row = new(Orientation.Horizontal) { Spacing = 1 };
		row.Add(new TextElement(new string('A', 20)));
		row.Add(new TextElement("l1\nl2\nl3\nl4\nl5"));

		Assert.AreEqual(new Dimensions(23, 5), row.CalculateRequiredDimensions());
	}

	/// <summary>
	/// Tests that a horizontal panel measures word-wrapped text against the width it has, so it
	/// reports the wrapped height to a parent rather than one row (ktsu-dev/TUI#161).
	/// </summary>
	[TestMethod]
	public void StackPanelHorizontalRequiredDimensionsWrapTextToTheAvailableWidth()
	{
		StackPanel panel = new() { Orientation = Orientation.Horizontal };
		panel.Add(new TextElement("hello world foo") { WordWrap = true });

		Assert.AreEqual(new Dimensions(15, 1), panel.CalculateRequiredDimensions());
		Assert.AreEqual(new Dimensions(5, 3), panel.CalculateRequiredDimensions(8));
	}

	/// <summary>
	/// Tests that a horizontal panel measures each child against the width its earlier siblings and
	/// the spacing leave, as it does when arranging them (ktsu-dev/TUI#161).
	/// </summary>
	[TestMethod]
	public void StackPanelHorizontalMeasuresEachChildAgainstTheRemainingWidth()
	{
		StackPanel panel = new() { Orientation = Orientation.Horizontal, Spacing = 1 };
		panel.Add(new TextElement("abc"));
		panel.Add(new TextElement("hello world") { WordWrap = true });

		Assert.AreEqual(new Dimensions(9, 2), panel.CalculateRequiredDimensions(9));
	}

	/// <summary>
	/// Tests that word-wrapped text inside a horizontal panel inside a vertical panel is given a row
	/// per wrapped line and draws them all, with the next row placed below it (ktsu-dev/TUI#161).
	/// </summary>
	[TestMethod]
	public void StackPanelVerticalDrawsEveryWrappedLineOfTextInsideAHorizontalPanel()
	{
		StackPanel row = new() { Orientation = Orientation.Horizontal };
		TextElement text = new("hello world foo") { WordWrap = true };
		row.Add(text);
		StackPanel panel = [row, new TextElement("next")];
		panel.Dimensions = new Dimensions(8, 10);
		panel.ArrangeChildren();
		row.ArrangeChildren();

		RecordingConsoleProvider provider = new();
		panel.Render(provider);

		Assert.AreEqual(new Dimensions(8, 3), row.Dimensions);
		Assert.AreEqual(new Dimensions(5, 3), text.Dimensions);
		Assert.AreEqual(new Position(0, 0), Assert.ContainsSingle(provider.WritesOf("hello")).Position);
		Assert.AreEqual(new Position(0, 1), Assert.ContainsSingle(provider.WritesOf("world")).Position);
		Assert.AreEqual(new Position(0, 2), Assert.ContainsSingle(provider.WritesOf("foo")).Position);
		Assert.AreEqual(new Position(0, 3), Assert.ContainsSingle(provider.WritesOf("next")).Position);
	}

	/// <summary>
	/// A UIElementBase whose size is whatever it was given, and which does not override the
	/// width-aware measure.
	/// </summary>
	private sealed class FixedSizeElementBase : ktsu.TUI.Core.Elements.UIElementBase
	{
		protected override void OnRender(IConsoleProvider provider)
		{
		}
	}

	/// <summary>
	/// An IUIElement implemented directly, relying on the interface's default width-aware measure.
	/// </summary>
	private sealed class FixedSizeElement(Dimensions size) : IUIElement
	{
		public Dimensions Size { get; } = size;

		public Position Position { get; set; }

		public Dimensions Dimensions { get; set; }

		public bool IsVisible { get; set; } = true;

		public IUIContainer? Parent { get; set; }

		public event EventHandler? Invalidated;

		public void Render(IConsoleProvider provider)
		{
		}

		public bool HandleInput(InputResult input) => false;

		public Dimensions CalculateRequiredDimensions() => Size;

		public void Invalidate() => Invalidated?.Invoke(this, EventArgs.Empty);
	}
}
