// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.TUI.Core.Elements;

using ktsu.TUI.Core.Contracts;
using ktsu.TUI.Core.Models;

/// <summary>
/// Base implementation for UI elements
/// </summary>
public abstract class UIElementBase : IUIElement
{
	/// <inheritdoc />
	public Position Position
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
	}

	/// <inheritdoc />
	public Dimensions Dimensions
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
	}

	/// <inheritdoc />
	public bool IsVisible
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
	} = true;

	/// <inheritdoc />
	public IUIContainer? Parent { get; set; }

	/// <summary>
	/// Gets whether the element has changed since it was last drawn
	/// </summary>
	/// <remarks>
	/// This reports pending changes; it does not gate drawing. The library renders with a full
	/// clear followed by a full redraw (see <see cref="Render"/>), so every visible element draws
	/// on every pass regardless of this flag.
	/// </remarks>
	protected bool IsDirty { get; private set; } = true;

	/// <summary>
	/// Gets or sets the padding for this element
	/// </summary>
	public Padding Padding
	{
		get;
		set
		{
			if (field != value)
			{
				field = value;
				OnPaddingChanged();
				Invalidate();
			}
		}
	} = Padding.None;

	/// <summary>
	/// Event raised when the element is invalidated
	/// </summary>
	public event EventHandler? Invalidated;

	/// <inheritdoc />
	/// <remarks>
	/// Drawing is unconditional for a visible element. <see cref="ktsu.TUI.Core.Services.UIApplication.Render"/> clears
	/// the whole console on every pass, so skipping a clean element would not leave its previous
	/// output on screen — it would erase it. Gating on <see cref="IsDirty"/> here is what made
	/// static elements vanish on the frame after their first draw (ktsu-dev/TUI#109).
	/// </remarks>
	public virtual void Render(IConsoleProvider provider)
	{
		if (!IsVisible)
		{
			return;
		}

		OnRender(provider);
		IsDirty = false;
	}

	/// <inheritdoc />
	/// <remarks>
	/// A hidden element takes no input, matching <see cref="Render"/>, so a hidden root is not
	/// left reacting to keys it no longer shows (ktsu-dev/TUI#266).
	/// </remarks>
	public virtual bool HandleInput(InputResult input) => IsVisible && OnHandleInput(input);

	/// <inheritdoc />
	public virtual Dimensions CalculateRequiredDimensions() => OnCalculateRequiredDimensions();

	/// <inheritdoc />
	public virtual Dimensions CalculateRequiredDimensions(int availableWidth) => OnCalculateRequiredDimensions(availableWidth);

	/// <inheritdoc />
	/// <remarks>
	/// The parent hears about this through <see cref="Invalidated"/>, which every container
	/// subscribes to when it adopts a child. Calling the parent directly as well would reach it by
	/// two routes, doubling the count at every level (ktsu-dev/TUI#148).
	/// </remarks>
	public void Invalidate()
	{
		IsDirty = true;
		Invalidated?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when <see cref="Padding"/> changes, before <see cref="Invalidated"/> is raised.
	/// Containers override this to move their children into the new content area.
	/// </summary>
	protected virtual void OnPaddingChanged()
	{
	}

	/// <summary>
	/// When overridden in a derived class, renders the element
	/// </summary>
	/// <param name="provider">The console provider to use for rendering</param>
	protected abstract void OnRender(IConsoleProvider provider);

	/// <summary>
	/// When overridden in a derived class, handles input for the element
	/// </summary>
	/// <param name="input">The input to handle</param>
	/// <returns>True if the input was handled, false otherwise</returns>
	protected virtual bool OnHandleInput(InputResult input) => false;

	/// <summary>
	/// When overridden in a derived class, calculates the required dimensions for the element
	/// </summary>
	/// <returns>The calculated dimensions</returns>
	protected virtual Dimensions OnCalculateRequiredDimensions() => Dimensions;

	/// <summary>
	/// When overridden in a derived class, calculates the required dimensions when the element can
	/// be at most <paramref name="availableWidth"/> columns wide
	/// </summary>
	/// <param name="availableWidth">The width the element will be given</param>
	/// <returns>The calculated dimensions</returns>
	protected virtual Dimensions OnCalculateRequiredDimensions(int availableWidth) => OnCalculateRequiredDimensions();

	/// <summary>
	/// Gets the content area (dimensions minus padding)
	/// </summary>
	/// <returns>The content area dimensions</returns>
	protected Dimensions GetContentArea() => Dimensions.WithoutPadding(ContentInset);

	/// <summary>
	/// Gets the content position (position plus padding offset)
	/// </summary>
	/// <returns>The content position</returns>
	protected Position GetContentPosition() => Position.Offset(ContentInset.Left, ContentInset.Top);

	/// <summary>
	/// Gets the space between the element's edges and its content: <see cref="Padding"/>, plus
	/// anything the element draws there itself, such as a border's frame (ktsu-dev/TUI#200).
	/// </summary>
	private protected virtual Padding ContentInset => Padding;
}
