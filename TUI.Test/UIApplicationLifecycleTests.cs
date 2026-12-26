// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.TUI.Test;

using ktsu.TUI.Core.Models;
using ktsu.TUI.Core.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Tests for <see cref="UIApplication"/>'s run lifecycle: how a run ends, and whether the terminal
/// state it changes on the way in is put back on the way out.
/// </summary>
/// <remarks>
/// Separate from <c>UIApplicationTests</c>, which covers the render loop. These are about the
/// shutdown path — the area where ktsu-dev/TUI#110 lived.
/// </remarks>
[TestClass]
public sealed class UIApplicationLifecycleTests
{
	/// <summary>
	/// How long any single step of a run is given before it is declared stuck. Generous, because
	/// the assertion being made is "this happens at all", not "this happens quickly".
	/// </summary>
	/// <remarks>
	/// Every wait in this class is bounded by it. The behaviour under test is an application that
	/// fails to notice a shutdown request, so an unbounded wait would hang the suite on a
	/// regression instead of reporting one.
	/// </remarks>
	private static readonly TimeSpan StepTimeout = TimeSpan.FromSeconds(10);

	/// <summary>
	/// The order a signal must be handled in: cancel the runtime's default response, then notify.
	/// </summary>
	private static readonly string[] CancelThenNotify = ["cancel", "notify"];
	private static readonly string[] FirstSignalOnly = ["cancel 1", "notify 1"];

	/// <summary>
	/// Gets or sets the test context MSTest injects, used for its cancellation token so a run
	/// started by a test ends when the test run itself is cancelled.
	/// </summary>
	public TestContext TestContext { get; set; } = null!;

	/// <summary>
	/// Tests that an interrupt signal ends a run that is blocked waiting for a key, and leaves the
	/// cursor visible. Ctrl+C used to terminate the process at the runtime level instead, skipping
	/// the teardown that restores the cursor and leaving the user's terminal without one.
	/// </summary>
	[TestMethod]
	public async Task InterruptSignalEndsTheRunAndRestoresTheCursor()
	{
		// Arrange
		BlockingConsoleProvider provider = new();
		FakeInterruptSource interrupts = new();
		UIApplication app = new(provider) { InterruptSource = interrupts };

		Task run = app.RunAsync(TestContext.CancellationToken);
		await AssertCompletesAsync(interrupts.Registered, "The application should register an interrupt handler when it starts").ConfigureAwait(false);
		await AssertCompletesAsync(provider.ReadStarted, "The application should start waiting for input").ConfigureAwait(false);
		Assert.IsFalse(provider.CursorVisible, "The application should hide the cursor while running");

		// Act
		interrupts.RaiseInterrupt();

		// Assert
		await AssertCompletesAsync(run, "An interrupt should end the run even while it is blocked waiting for a key").ConfigureAwait(false);
		Assert.IsTrue(provider.CursorVisible, "The cursor must be visible again once the application has exited");
		Assert.IsFalse(app.IsRunning, "The application should not report itself as running after an interrupt");
	}

	/// <summary>
	/// Tests that the interrupt registration is released when the run ends, so the application
	/// stops taking Ctrl+C once it is no longer the one owning the terminal.
	/// </summary>
	[TestMethod]
	public async Task TheInterruptRegistrationIsReleasedWhenTheRunEnds()
	{
		// Arrange
		BlockingConsoleProvider provider = new();
		FakeInterruptSource interrupts = new();
		UIApplication app = new(provider) { InterruptSource = interrupts };

		Task run = app.RunAsync(TestContext.CancellationToken);
		await AssertCompletesAsync(interrupts.Registered, "The application should register an interrupt handler when it starts").ConfigureAwait(false);
		Assert.AreEqual(0, interrupts.DisposeCount, "The registration should stay live while the application runs");

		// Act
		interrupts.RaiseInterrupt();
		await AssertCompletesAsync(run, "An interrupt should end the run").ConfigureAwait(false);

		// Assert
		Assert.AreEqual(1, interrupts.DisposeCount, "The interrupt registration should be disposed exactly once");
	}

	/// <summary>
	/// Tests that cancelling the token passed to <see cref="UIApplication.RunAsync"/> ends a run
	/// that is blocked waiting for a key. The input loop used to await the provider's read
	/// directly, so a cancelled run kept waiting until the user pressed an unrelated key.
	/// </summary>
	[TestMethod]
	public async Task CancellingTheRunTokenEndsARunBlockedOnInput()
	{
		// Arrange
		BlockingConsoleProvider provider = new();
		FakeInterruptSource interrupts = new();
		using CancellationTokenSource cancellation = new();
		UIApplication app = new(provider) { InterruptSource = interrupts };

		Task run = app.RunAsync(cancellation.Token);
		await AssertCompletesAsync(provider.ReadStarted, "The application should start waiting for input").ConfigureAwait(false);

		// Act
		await cancellation.CancelAsync().ConfigureAwait(false);

		// Assert
		await AssertCompletesAsync(run, "Cancelling the run token should end a run blocked waiting for a key").ConfigureAwait(false);
		Assert.IsTrue(provider.CursorVisible, "The cursor must be visible again once the application has exited");
	}

	/// <summary>
	/// Tests that <see cref="UIApplication.Shutdown"/> ends a run blocked waiting for a key, which
	/// is the path an interrupt takes and the path an element requesting exit takes.
	/// </summary>
	[TestMethod]
	public async Task ShutdownEndsARunBlockedOnInput()
	{
		// Arrange
		BlockingConsoleProvider provider = new();
		FakeInterruptSource interrupts = new();
		UIApplication app = new(provider) { InterruptSource = interrupts };

		Task run = app.RunAsync(TestContext.CancellationToken);
		await AssertCompletesAsync(provider.ReadStarted, "The application should start waiting for input").ConfigureAwait(false);

		// Act
		app.Shutdown();

		// Assert
		await AssertCompletesAsync(run, "Shutdown should end a run blocked waiting for a key").ConfigureAwait(false);
		Assert.IsTrue(provider.CursorVisible, "The cursor must be visible again once the application has exited");
	}

	/// <summary>
	/// Tests that the ordinary exit path still works: input flagged as an exit request ends the
	/// run and restores the cursor.
	/// </summary>
	[TestMethod]
	public async Task ExitInputEndsTheRunAndRestoresTheCursor()
	{
		// Arrange
		BlockingConsoleProvider provider = new();
		FakeInterruptSource interrupts = new();
		UIApplication app = new(provider) { InterruptSource = interrupts };

		Task run = app.RunAsync(TestContext.CancellationToken);
		await AssertCompletesAsync(provider.ReadStarted, "The application should start waiting for input").ConfigureAwait(false);

		// Act
		provider.Release(InputResult.Exit());

		// Assert
		await AssertCompletesAsync(run, "Exit input should end the run").ConfigureAwait(false);
		Assert.IsTrue(provider.CursorVisible, "The cursor must be visible again once the application has exited");
		Assert.IsFalse(app.IsRunning, "The application should not report itself as running after exiting");
	}

	/// <summary>
	/// Tests that the real interrupt source hooks and unhooks the process signals without
	/// throwing on whichever platform the suite is running on, and that disposing twice is safe.
	/// </summary>
	[TestMethod]
	public void TheConsoleInterruptSourceHooksAndUnhooksTheProcessSignals()
	{
		// Arrange
		ConsoleInterruptSource source = new();

		// Act
		IDisposable registration = source.Register(() => { });

		// Assert
		Assert.IsNotNull(registration, "Registering should return a registration to dispose");
		registration.Dispose();
		registration.Dispose();
	}

	/// <summary>
	/// Tests that a signal cancels the runtime's default termination before notifying the
	/// application, and not the other way round.
	/// </summary>
	/// <remarks>
	/// The order is the whole point. Notifying runs application shutdown code, and until the
	/// default response is cancelled the runtime is still entitled to kill the process partway
	/// through it — which is the failure this PR exists to stop.
	/// </remarks>
	[TestMethod]
	public void ASignalCancelsDefaultTerminationBeforeNotifyingTheApplication()
	{
		// Arrange
		List<string> order = [];

		// Act
		ConsoleInterruptSource.OnSignal(new ConsoleInterruptSource.SignalLatch(), () => order.Add("cancel"), () => order.Add("notify"));

		// Assert
		Assert.AreSequenceEqual(
			CancelThenNotify,
			order,
			"The default termination must be cancelled before the application is notified");
	}

	/// <summary>
	/// Tests that only the first signal of a registration is cancelled and turned into a shutdown,
	/// so a later Ctrl+C or SIGTERM gets the runtime's default response and ends the process.
	/// </summary>
	/// <remarks>
	/// Every signal used to be cancelled, so once application code hung, in a handler, a render or
	/// a synchronous wait, nothing short of SIGKILL could end the run (ktsu-dev/TUI#183).
	/// </remarks>
	[TestMethod]
	public void OnlyTheFirstSignalIsCancelledSoALaterOneTerminates()
	{
		// Arrange
		ConsoleInterruptSource.SignalLatch latch = new();
		List<string> calls = [];

		// Act
		ConsoleInterruptSource.OnSignal(latch, () => calls.Add("cancel 1"), () => calls.Add("notify 1"));
		ConsoleInterruptSource.OnSignal(latch, () => calls.Add("cancel 2"), () => calls.Add("notify 2"));
		ConsoleInterruptSource.OnSignal(latch, () => calls.Add("cancel 3"), () => calls.Add("notify 3"));

		// Assert
		Assert.AreSequenceEqual(
			FirstSignalOnly,
			calls,
			"Only the first signal should be cancelled and notified; later ones must reach the runtime");
	}

	/// <summary>
	/// Tests that each registration takes its own first signal, so a later run is not left
	/// unable to shut down gracefully because an earlier run already took one.
	/// </summary>
	[TestMethod]
	public void EachRegistrationTakesItsOwnFirstSignal()
	{
		// Arrange
		ConsoleInterruptSource.SignalLatch first = new();
		ConsoleInterruptSource.SignalLatch second = new();
		int notified = 0;

		// Act
		ConsoleInterruptSource.OnSignal(first, () => { }, () => notified++);
		ConsoleInterruptSource.OnSignal(second, () => { }, () => notified++);

		// Assert
		Assert.AreEqual(2, notified, "A fresh registration should still turn its first signal into a shutdown");
	}

	/// <summary>
	/// Tests that taking an interrupt is logged, so an operator can tell why an application
	/// exited rather than being left to guess.
	/// </summary>
	[TestMethod]
	public async Task AnInterruptIsLogged()
	{
		// Arrange
		BlockingConsoleProvider provider = new();
		FakeInterruptSource interrupts = new();
		RecordingLogger logger = new();
		UIApplication app = new(provider, logger) { InterruptSource = interrupts };

		Task run = app.RunAsync(TestContext.CancellationToken);
		await AssertCompletesAsync(interrupts.Registered, "The application should register an interrupt handler when it starts").ConfigureAwait(false);

		// Act
		interrupts.RaiseInterrupt();
		await AssertCompletesAsync(run, "An interrupt should end the run").ConfigureAwait(false);

		// Assert
		Assert.Contains(
			m => m.Contains("Interrupt signal received", StringComparison.Ordinal),
			logger.Messages,
			"The interrupt should have been logged");
	}

	/// <summary>
	/// Tests that the real interrupt source rejects a missing callback rather than hooking a
	/// signal it cannot act on.
	/// </summary>
	[TestMethod]
	public void TheConsoleInterruptSourceRejectsAMissingCallback()
	{
		// Arrange
		ConsoleInterruptSource source = new();

		// Act & Assert
		Assert.ThrowsExactly<ArgumentNullException>(() => source.Register(null!));
	}

	/// <summary>
	/// Tests that each run disposes the token source it links to the caller's token. The source
	/// used to be left behind, so a host running the UI repeatedly with one long-lived token
	/// collected a registration on that token per run (ktsu-dev/TUI#199).
	/// </summary>
	[TestMethod]
	public async Task EachRunDisposesTheTokenSourceLinkedToTheCallersToken()
	{
		// Arrange
		BlockingConsoleProvider provider = new();
		FakeInterruptSource interrupts = new();
		using CancellationTokenSource hostLifetime = new();
		UIApplication app = new(provider) { InterruptSource = interrupts };
		List<CancellationTokenSource> linkedSources = [];

		// Act: run twice with the same long-lived token, as a host showing one screen after another would
		for (int i = 0; i < 2; i++)
		{
			// The run links its source before its first await, so it is in place once RunAsync returns
			Task run = app.RunAsync(hostLifetime.Token);
			CancellationTokenSource? linked = app.RunCancellationSource;
			Assert.IsNotNull(linked, "A running application should hold a token source linked to the caller's token");
			linkedSources.Add(linked);

			interrupts.RaiseInterrupt();
			await AssertCompletesAsync(run, "An interrupt should end the run").ConfigureAwait(false);
			Assert.IsNull(app.RunCancellationSource, "A finished run should not keep its linked token source");
		}

		// Assert
		Assert.AreNotSame(linkedSources[0], linkedSources[1], "Each run should link a token source of its own");
		foreach (CancellationTokenSource linked in linkedSources)
		{
			// Token throws only once the source is disposed, which is what removes its registration
			Assert.ThrowsExactly<ObjectDisposedException>(() => _ = linked.Token, "A finished run's linked token source should be disposed");
		}

		app.Shutdown();
		Assert.IsFalse(hostLifetime.IsCancellationRequested, "Shutting down after the run ended should not reach the caller's token");
	}

	/// <summary>
	/// Awaits <paramref name="task"/> and fails with <paramref name="because"/> if it does not
	/// finish within <see cref="StepTimeout"/>.
	/// </summary>
	/// <param name="task">The task to await.</param>
	/// <param name="because">The assertion message to report on a timeout.</param>
	private static async Task AssertCompletesAsync(Task task, string because)
	{
		Task finished = await Task.WhenAny(task, Task.Delay(StepTimeout)).ConfigureAwait(false);
		Assert.AreSame(task, finished, because);

		// Observed separately so a task that failed reports its own exception, not the timeout.
		await task.ConfigureAwait(false);
	}
}
