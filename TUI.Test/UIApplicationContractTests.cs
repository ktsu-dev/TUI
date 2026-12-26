// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.TUI.Test;

using ktsu.TUI.Core.Contracts;
using ktsu.TUI.Core.Elements.Layouts;
using ktsu.TUI.Core.Elements.Primitives;
using ktsu.TUI.Core.Extensions;
using ktsu.TUI.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Tests that a host holding only <see cref="IUIApplication"/> can change the tree from another
/// thread and ask for a pass.
/// </summary>
/// <remarks>
/// <c>AddTUI()</c> registers only the interface, and neither <c>Post</c> nor
/// <c>RequestRender</c> was declared on it, so a DI-based host had to downcast or mutate the tree
/// directly, which is the race ktsu-dev/TUI#225 fixed (ktsu-dev/TUI#240).
/// </remarks>
[TestClass]
public sealed class UIApplicationContractTests
{
	private static readonly TimeSpan StepTimeout = TimeSpan.FromSeconds(10);

	private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(1);

	/// <summary>
	/// Gets or sets the test context MSTest injects, used for its cancellation token.
	/// </summary>
	public TestContext TestContext { get; set; } = null!;

	/// <summary>
	/// The contract declares both members, with the signatures <see cref="UIApplication"/> has.
	/// </summary>
	[TestMethod]
	public void ContractDeclaresPostAndRequestRender()
	{
		Assert.IsNotNull(typeof(IUIApplication).GetMethod(nameof(IUIApplication.Post), [typeof(Action)]));
		Assert.IsNotNull(typeof(IUIApplication).GetMethod(nameof(IUIApplication.RequestRender), Type.EmptyTypes));
	}

	/// <summary>
	/// <c>AddTUI()</c> still hands out <see cref="UIApplication"/> as the contract, so the members a
	/// host reaches through it are the thread-safe ones.
	/// </summary>
	[TestMethod]
	public void AddTUIRegistersUIApplicationAsTheContract()
	{
		ServiceCollection services = new();
		services.AddTUI<BlockingConsoleProvider>();

		ServiceDescriptor descriptor = services.Single(d => d.ServiceType == typeof(IUIApplication));
		Assert.AreEqual(typeof(UIApplication), descriptor.ImplementationType);
	}

	/// <summary>
	/// A change posted through the contract from another thread runs on the loop and is drawn,
	/// and a pass requested through the contract is drawn, with no key pressed.
	/// </summary>
	[TestMethod]
	public async Task PostAndRequestRenderThroughTheContractRunAndDraw()
	{
		// Arrange
		BlockingConsoleProvider provider = new();
		StackPanel root = [];
#pragma warning disable CA1859 // Held as the contract on purpose: that is what this test is about
		IUIApplication app = new UIApplication(provider) { RootElement = root, ResizePollInterval = PollInterval };
#pragma warning restore CA1859
		Task run = app.RunAsync(TestContext.CancellationToken);
		await AssertCompletesAsync(provider.ReadStarted, "The application should start waiting for input").ConfigureAwait(false);
		int passesBefore = provider.ClearCount;
		TaskCompletionSource ran = new(TaskCreationOptions.RunContinuationsAsynchronously);

		// Act
		await Task.Run(() => app.Post(() =>
		{
			root.AddChild(new TextElement("added"));
			ran.SetResult();
		}), TestContext.CancellationToken).ConfigureAwait(false);

		// Assert
		await AssertCompletesAsync(ran.Task, "The change posted through the contract should run").ConfigureAwait(false);
		Assert.HasCount(1, root.Children);
		await AssertPassAfterAsync(provider, passesBefore, "Posting through the contract should produce a pass").ConfigureAwait(false);

		int passesBeforeRequest = provider.ClearCount;
		await Task.Run(app.RequestRender, TestContext.CancellationToken).ConfigureAwait(false);
		await AssertPassAfterAsync(provider, passesBeforeRequest, "RequestRender through the contract should produce a pass").ConfigureAwait(false);

		app.Shutdown();
		await AssertCompletesAsync(run, "The run should still end when asked to shut down").ConfigureAwait(false);
	}

	private async Task AssertPassAfterAsync(BlockingConsoleProvider provider, int passesBefore, string because)
	{
		DateTime deadline = DateTime.UtcNow + StepTimeout;
		while (provider.ClearCount == passesBefore && DateTime.UtcNow < deadline)
		{
			await Task.Delay(PollInterval, TestContext.CancellationToken).ConfigureAwait(false);
		}

		Assert.IsGreaterThan(passesBefore, provider.ClearCount, because);
	}

	private static async Task AssertCompletesAsync(Task task, string because)
	{
		Task finished = await Task.WhenAny(task, Task.Delay(StepTimeout)).ConfigureAwait(false);
		Assert.AreSame(task, finished, because);
		await task.ConfigureAwait(false);
	}
}
