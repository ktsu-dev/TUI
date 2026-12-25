// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.TUI.Core.Contracts;

/// <summary>
/// Defines the contract for the main UI application
/// </summary>
public interface IUIApplication
{
	/// <summary>
	/// Gets or sets the root UI element
	/// </summary>
	public IUIElement? RootElement { get; set; }

	/// <summary>
	/// Gets the console provider
	/// </summary>
	public IConsoleProvider ConsoleProvider { get; }

	/// <summary>
	/// Gets whether the application is running
	/// </summary>
	public bool IsRunning { get; }

	/// <summary>
	/// Starts the application
	/// </summary>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>A task representing the application run</returns>
	public Task RunAsync(CancellationToken cancellationToken = default);

	/// <summary>
	/// Shuts down the application
	/// </summary>
	public void Shutdown();

	/// <summary>
	/// Renders the current UI state
	/// </summary>
	public void Render();

	/// <summary>
	/// Asks for a render pass without drawing from the calling thread
	/// </summary>
	/// <remarks>
	/// Safe to call from any thread. For a host that changes what is shown without going through
	/// <see cref="IUIElement.Invalidate"/>. It does not make a change to the tree's structure
	/// safe: use <see cref="Post"/> for that.
	/// </remarks>
	public void RequestRender();

	/// <summary>
	/// Runs <paramref name="action"/> on the input loop's thread, before the next render pass
	/// </summary>
	/// <remarks>
	/// Safe to call from any thread. The element tree is not synchronised, so a timer or a
	/// background task that adds or removes children does so through this method rather than
	/// directly (ktsu-dev/TUI#225). Declared here so a host that resolves the application through
	/// dependency injection can reach it without a downcast (ktsu-dev/TUI#240).
	/// </remarks>
	/// <param name="action">The change to make</param>
	public void Post(Action action);

	/// <summary>
	/// Processes input events
	/// </summary>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>A task representing the input processing</returns>
	public Task ProcessInputAsync(CancellationToken cancellationToken = default);
}
