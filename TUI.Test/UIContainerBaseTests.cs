// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.TUI.Test;

using ktsu.TUI.Core.Elements.Layouts;
using ktsu.TUI.Core.Elements.Primitives;
using ktsu.TUI.Core.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Tests for the child management that every container inherits from UIContainerBase
/// </summary>
[TestClass]
public sealed class UIContainerBaseTests
{
	/// <summary>
	/// Adding an element to a second container moves it there rather than leaving it in both
	/// </summary>
	[TestMethod]
	public void AddChildMovesAChildOutOfItsPreviousContainer()
	{
		StackPanel first = [];
		StackPanel second = [];
		TextElement child = new() { Text = "abc" };

		first.AddChild(child);
		second.AddChild(child);

		Assert.IsEmpty(first.Children);
		Assert.HasCount(1, second.Children);
		Assert.AreSame(second, child.Parent);
	}

	/// <summary>
	/// Removing a moved element from its old container is a no-op and keeps its new parent
	/// </summary>
	[TestMethod]
	public void RemoveChildFromThePreviousContainerLeavesTheParentAlone()
	{
		StackPanel first = [];
		StackPanel second = [];
		TextElement child = new() { Text = "abc" };

		first.AddChild(child);
		second.AddChild(child);

		Assert.IsFalse(first.RemoveChild(child));
		Assert.AreSame(second, child.Parent);
		Assert.HasCount(1, second.Children);
	}

	/// <summary>
	/// The previous container stops listening to a moved element, so it is not invalidated by it
	/// </summary>
	[TestMethod]
	public void AMovedChildNoLongerInvalidatesItsPreviousContainer()
	{
		StackPanel first = [];
		StackPanel second = [];
		TextElement child = new() { Text = "abc" };

		first.AddChild(child);
		second.AddChild(child);

		int firstInvalidations = 0;
		first.Invalidated += (_, _) => firstInvalidations++;
		child.Text = "changed";

		Assert.AreEqual(0, firstInvalidations);
	}

	/// <summary>
	/// A change deep in the tree reaches the root once, not once per route at every level
	/// (ktsu-dev/TUI#148)
	/// </summary>
	[TestMethod]
	public void AChangeNestedManyLevelsDeepInvalidatesTheRootOnce()
	{
		StackPanel root = [];
		StackPanel current = root;
		for (int i = 0; i < 15; i++)
		{
			StackPanel next = [];
			current.AddChild(next);
			current = next;
		}

		TextElement leaf = new() { Text = "x" };
		current.AddChild(leaf);

		int count = 0;
		root.Invalidated += (_, _) => count++;

		leaf.Text = "y";

		Assert.AreEqual(1, count);
	}

	/// <summary>
	/// Each ancestor between the change and the root is invalidated exactly once
	/// </summary>
	[TestMethod]
	public void AChangeInvalidatesEachAncestorOnce()
	{
		StackPanel root = [];
		StackPanel middle = [];
		TextElement leaf = new() { Text = "x" };
		root.AddChild(middle);
		middle.AddChild(leaf);

		int rootCount = 0;
		int middleCount = 0;
		root.Invalidated += (_, _) => rootCount++;
		middle.Invalidated += (_, _) => middleCount++;

		leaf.Text = "y";

		Assert.AreEqual(1, middleCount);
		Assert.AreEqual(1, rootCount);
	}

	/// <summary>
	/// A container cannot be added to itself, and refusing it leaves its children and parent alone
	/// </summary>
	[TestMethod]
	public void AddChildRefusesTheContainerItself()
	{
		StackPanel panel = [];

		Assert.ThrowsExactly<ArgumentException>(() => panel.AddChild(panel));

		Assert.IsEmpty(panel.Children);
		Assert.IsNull(panel.Parent);
	}

	/// <summary>
	/// A container cannot be added under one of its descendants, and refusing it changes nothing
	/// </summary>
	[TestMethod]
	public void AddChildRefusesAnAncestor()
	{
		StackPanel grandparent = [];
		StackPanel parent = [];
		StackPanel grandchild = [];
		grandparent.AddChild(parent);
		parent.AddChild(grandchild);

		Assert.ThrowsExactly<ArgumentException>(() => grandchild.AddChild(grandparent));

		Assert.IsEmpty(grandchild.Children);
		Assert.IsNull(grandparent.Parent);
		Assert.AreSame(grandparent, parent.Parent);
		Assert.AreSame(parent, grandchild.Parent);
		Assert.HasCount(1, grandparent.Children);
		Assert.HasCount(1, parent.Children);
	}

	/// <summary>
	/// Setting a border's Child to one of its ancestors, or to the border itself, is refused before
	/// the old child is detached, so the border keeps its content (ktsu-dev/TUI#215)
	/// </summary>
	[TestMethod]
	public void SettingBorderChildToAnAncestorKeepsTheOldChild()
	{
		TextElement text = new("keep");
		BorderElement border = new() { Child = text };
		StackPanel root = [border];

		Assert.ThrowsExactly<ArgumentException>(() => border.Child = root);
		Assert.ThrowsExactly<ArgumentException>(() => border.Child = border);

		Assert.AreSame(text, border.Child);
		Assert.AreSame(border, text.Parent);

		bool invalidated = false;
		border.Invalidated += (_, _) => invalidated = true;
		text.Text = "changed";
		Assert.IsTrue(invalidated);
	}

	/// <summary>
	/// Setting a border's Child to the child it already holds keeps it in place
	/// </summary>
	[TestMethod]
	public void SettingBorderChildToTheCurrentChildKeepsIt()
	{
		TextElement text = new("keep");
		BorderElement border = new() { Child = text };

		border.Child = text;

		Assert.AreSame(text, border.Child);
		Assert.AreSame(border, text.Parent);
	}

	/// <summary>
	/// Changing a container's padding after its children were arranged moves them into the new
	/// content rectangle instead of leaving them over the padding (ktsu-dev/TUI#170)
	/// </summary>
	[TestMethod]
	public void ChangingPaddingRearrangesChildren()
	{
		TextElement child = new("abc");
		BorderElement border = new()
		{
			Position = Position.Origin,
			Dimensions = new Dimensions(20, 6),
			Child = child,
		};
		border.ArrangeChildren();
		Assert.AreEqual(new Position(1, 1), child.Position);

		// Padding is space inside the frame, so one cell of it moves the child one more cell in (ktsu-dev/TUI#200)
		border.Padding = Padding.Uniform(1);

		Assert.AreEqual(new Position(2, 2), child.Position);
		Assert.AreEqual(new Dimensions(16, 2), child.Dimensions);
	}
}
