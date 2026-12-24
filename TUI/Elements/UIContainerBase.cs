// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.TUI.Core.Elements;

using System.Collections;
using ktsu.TUI.Core.Contracts;
using ktsu.TUI.Core.Models;

/// <summary>
/// Base implementation for UI containers that can hold child elements
/// </summary>
public abstract class UIContainerBase : UIElementBase, IUIContainer, IEnumerable<IUIElement>
{
	private readonly List<IUIElement> _children = [];

	/// <inheritdoc />
	public IReadOnlyCollection<IUIElement> Children => _children.AsReadOnly();

	/// <inheritdoc />
	public virtual void AddChild(IUIElement child)
	{
		Ensure.NotNull(child);
		ThrowIfCycle(child);

		if (!_children.Contains(child))
		{
			// An element lives in one container at a time, so adding it here moves it out of its old one
			if (child.Parent is IUIContainer previous && !ReferenceEquals(previous, this))
			{
				previous.RemoveChild(child);
			}

			child.Parent = this;
			_children.Add(child);
			child.Invalidated += OnChildInvalidated;
			ArrangeChildren();
			Invalidate();
		}
	}

	/// <summary>
	/// Refuses an element that is this container or one of its ancestors. A container inside itself
	/// would make the Parent chain a cycle, and Invalidate walks that chain until the stack
	/// overflows, so callers run this before touching any state
	/// </summary>
	/// <param name="child">The element about to be added</param>
	/// <exception cref="ArgumentException">The element is this container or one of its ancestors</exception>
	protected void ThrowIfCycle(IUIElement child)
	{
		for (IUIElement? ancestor = this; ancestor is not null; ancestor = ancestor.Parent)
		{
			if (ReferenceEquals(ancestor, child))
			{
				throw new ArgumentException("An element cannot be added to itself or to one of its descendants.", nameof(child));
			}
		}
	}

	/// <inheritdoc />
	public virtual bool RemoveChild(IUIElement child)
	{
		Ensure.NotNull(child);

		if (_children.Remove(child))
		{
			if (ReferenceEquals(child.Parent, this))
			{
				child.Parent = null;
			}

			child.Invalidated -= OnChildInvalidated;
			ArrangeChildren();
			Invalidate();
			return true;
		}

		return false;
	}

	/// <inheritdoc />
	public virtual void ClearChildren()
	{
		foreach (IUIElement child in _children)
		{
			if (ReferenceEquals(child.Parent, this))
			{
				child.Parent = null;
			}

			child.Invalidated -= OnChildInvalidated;
		}

		_children.Clear();
		Invalidate();
	}

	/// <inheritdoc />
	public virtual void ArrangeChildren() => OnArrangeChildren();

	/// <inheritdoc />
	// Padding decides the content area, so children arranged before the change would otherwise
	// stay at the old rectangle and draw over the new padding (ktsu-dev/TUI#170)
	protected override void OnPaddingChanged() => ArrangeChildren();

	/// <inheritdoc />
	public override void Render(IConsoleProvider provider)
	{
		// The base call only skips drawing the container itself, so a hidden container whose
		// Render is called directly (the application's root) must not go on to draw its children
		// (ktsu-dev/TUI#180)
		if (!IsVisible)
		{
			return;
		}

		// Render the container itself
		base.Render(provider);

		// Render all visible children
		foreach (IUIElement? child in _children.Where(c => c.IsVisible))
		{
			child.Render(provider);
		}
	}

	/// <inheritdoc />
	public override bool HandleInput(InputResult input)
	{
		// A hidden container takes no input, and neither do the children it hides (ktsu-dev/TUI#180)
		if (!IsVisible)
		{
			return false;
		}

		// Let children handle input first (reverse order for top-most first)
		foreach (IUIElement child in _children.Reverse<IUIElement>())
		{
			if (CanRouteInputTo(child) && child.HandleInput(input))
			{
				return true;
			}
		}

		// If no child handled it, let the container handle it
		return base.HandleInput(input);
	}

	private protected virtual bool CanRouteInputTo(IUIElement child) => child.IsVisible;

	/// <inheritdoc />
	protected override Dimensions OnCalculateRequiredDimensions()
	{
		Dimensions requiredDimensions = OnCalculateRequiredDimensionsForChildren();
		return requiredDimensions.WithPadding(ContentInset);
	}

	/// <inheritdoc />
	protected override Dimensions OnCalculateRequiredDimensions(int availableWidth)
	{
		if (availableWidth > 0 && availableWidth <= ContentInset.Horizontal)
		{
			// The padding takes every column, so no child can be drawn. Measuring the children at
			// width 0 would read as "no constraint", and a word-wrapped child would then claim its
			// full unwrapped height in rows that never show, taking them from the siblings below
			// (ktsu-dev/TUI#249, the container route to ktsu-dev/TUI#198).
			return Dimensions.Empty.WithPadding(ContentInset);
		}

		Dimensions requiredDimensions = OnCalculateRequiredDimensionsForChildren(availableWidth - ContentInset.Horizontal);
		return requiredDimensions.WithPadding(ContentInset);
	}

	/// <summary>
	/// When overridden in a derived class, arranges the child elements within the container
	/// </summary>
	protected abstract void OnArrangeChildren();

	/// <summary>
	/// When overridden in a derived class, calculates the required dimensions based on children when
	/// the content area can be at most <paramref name="availableWidth"/> columns wide. The default
	/// ignores the width.
	/// </summary>
	/// <param name="availableWidth">The width of the content area (without container padding)</param>
	/// <returns>The calculated dimensions for children (without container padding)</returns>
	protected virtual Dimensions OnCalculateRequiredDimensionsForChildren(int availableWidth) => OnCalculateRequiredDimensionsForChildren();

	/// <summary>
	/// When overridden in a derived class, calculates the required dimensions based on children
	/// </summary>
	/// <returns>The calculated dimensions for children (without container padding)</returns>
	protected virtual Dimensions OnCalculateRequiredDimensionsForChildren()
	{
		if (_children.Count == 0)
		{
			return Dimensions.Empty;
		}

		// Children sit at absolute screen positions, so measure them from the content origin; the
		// container's own position and padding are not part of the content's size
		Position origin = GetContentPosition();
		int maxWidth = 0;
		int maxHeight = 0;

		// A hidden child is not drawn, so it takes no room either (ktsu-dev/TUI#190)
		foreach (IUIElement child in GetVisibleChildren())
		{
			Dimensions childDimensions = child.CalculateRequiredDimensions();
			int childRight = Math.Max(0, child.Position.X - origin.X + childDimensions.Width);
			int childBottom = Math.Max(0, child.Position.Y - origin.Y + childDimensions.Height);

			maxWidth = Math.Max(maxWidth, childRight);
			maxHeight = Math.Max(maxHeight, childBottom);
		}

		return new Dimensions(maxWidth, maxHeight);
	}

	/// <summary>
	/// Gets children that are visible
	/// </summary>
	/// <returns>Enumerable of visible children</returns>
	protected IEnumerable<IUIElement> GetVisibleChildren() => _children.Where(c => c.IsVisible);

	/// <inheritdoc />
	public IEnumerator<IUIElement> GetEnumerator() => _children.GetEnumerator();

	/// <inheritdoc />
	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	/// <summary>
	/// Adds a child element to the container (for collection initializer syntax)
	/// </summary>
	/// <param name="child">The child element to add</param>
	public void Add(IUIElement child) => AddChild(child);

	private void OnChildInvalidated(object? sender, EventArgs e) => Invalidate();
}
