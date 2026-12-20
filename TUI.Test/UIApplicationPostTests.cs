// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.TUI.Test;

using ktsu.TUI.Core.Elements.Layouts;
using ktsu.TUI.Core.Elements.Primitives;
using ktsu.TUI.Core.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Tests that a host can change the element tree from another thread through
/// <see cref="UIApplication.Post"/> while the application runs.
/// </summary>
/// <remarks>
/// The tree is not synchronised, and the loop thread walks every container's children on each
/// pass. A timer adding and removing children directly dropped frames with "Collection was
/// modified" and then faulted the run with a <see cref="NullReferenceException"/> from a torn
/// <c>List.Add</c> (ktsu-dev/TUI#225).
/// </remarks>
[TestClass]
public sealed class UIApplicationPostTests
{
	private static readonly TimeSpan StepTimeout = TimeSpan.FromSeconds(10);

	private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(1);

	/// <summary>
	/// Gets or sets the test context MSTest injects, used for its cancellation token.
	/// </summary>
	public TestContext TestContext { get; set; } = null!;

	/// <summary>
	/// The issue's reproduction, with the changes posted: a background task adding and removing
	/// children as fast as it can for two seconds neither faults the run nor fails a pass.
	/// </summary>
	[TestMethod]
	public async Task StructuralChangesPostedFromAnotherThreadDoNotFaultTheRun()
	{
		// Arrange
		BlockingConsoleProvider provider = new();
		RecordingLogger logger = new();
		StackPanel root = [];
		for (int i = 0; i < 20; i++)
		{
			root.AddChild(new TextElement("t" + i));
		}

		UIApplication app = new(provider, logger) { RootElement = root, ResizePollInterval = PollInterval };
		Task run = app.RunAsync(TestContext.CancellationToken);
		await AssertCompletesAsync(provider.ReadStarted, "The application should start waiting for input").ConfigureAwait(false);

		// Act
		using CancellationTokenSource stop = new(TimeSpan.FromSeconds(2));
		int posted = 0;
		int pending = 0;
		Task churn = Task.Run(() =>
		{
			while (!stop.IsCancellationRequested)
			{
				// Bounded, so the queue measures the race rather than how fast the loop can drain
				// a backlog of millions.
				if (Volatile.Read(ref pending) >= 100)
				{
					Thread.Yield();
					continue;
				}

				Interlocked.Increment(ref pending);
				app.Post(() =>
				{
					TextElement t = new("x");
					root.AddChild(t);
					root.RemoveChild(t);
					Interlocked.Decrement(ref pending);
				});
				posted++;
			}
		}, TestContext.CancellationToken);
		await churn.ConfigureAwait(false);

		// The last posted change has run once a pass begins after it.
		TaskCompletionSource drained = new(TaskCreationOptions.RunContinuationsAsynchronously);
		app.Post(drained.SetResult);
		await AssertCompletesAsync(drained.Task, "The posted changes should all run").ConfigureAwait(false);

		// Assert
		Assert.IsFalse(run.IsCompleted, $"The run ended while the tree was being changed: {run.Exception}");
		Assert.IsGreaterThan(0, posted);
		Assert.HasCount(20, root.Children);
		Assert.DoesNotContain("An error occurred while rendering the UI", logger.Messages);

		app.Shutdown();
		await AssertCompletesAsync(run, "The run should still end when asked to shut down").ConfigureAwait(false);
	}

	/// <summary>
	/// A change posted from another thread runs and is drawn without a key being pressed.
	/// </summary>
	[TestMethod]
	public async Task APostedChangeRunsAndIsDrawnWithoutAKeypress()
	{
		// Arrange
		BlockingConsoleProvider provider = new();
		StackPanel root = [];
		UIApplication app = new(provider) { RootElement = root, ResizePollInterval = PollInterval };
		Task run = app.RunAsync(TestContext.CancellationToken);
		await AssertCompletesAsync(provider.ReadStarted, "The application should start waiting for input").ConfigureAwait(false);
		int passesBefore = provider.ClearCount;
		TaskCompletionSource ranOn = new(TaskCreationOptions.RunContinuationsAsynchronously);

		// Act
		await Task.Run(() => app.Post(() =>
		{
			root.AddChild(new TextElement("added"));
			ranOn.SetResult();
		}), TestContext.CancellationToken).ConfigureAwait(false);

		// Assert
		await AssertCompletesAsync(ranOn.Task, "The posted change should run").ConfigureAwait(false);
		Assert.HasCount(1, root.Children);
		DateTime deadline = DateTime.UtcNow + StepTimeout;
		while (provider.ClearCount == passesBefore && DateTime.UtcNow < deadline)
		{
			await Task.Delay(PollInterval, TestContext.CancellationToken).ConfigureAwait(false);
		}

		Assert.IsGreaterThan(passesBefore, provider.ClearCount, "Posting a change should produce a render pass with no key pressed");

		app.Shutdown();
		await AssertCompletesAsync(run, "The run should still end when asked to shut down").ConfigureAwait(false);
	}

	/// <summary>
	/// An action that posts its own next step runs once per pass, not over and over in one pass.
	/// </summary>
	/// <remarks>
	/// The queue was drained until empty, so the re-posted step ran in the same drain forever and
	/// the pass never drew (ktsu-dev/TUI#229). The action stops re-posting after a bound, so a
	/// regression fails here instead of hanging.
	/// </remarks>
	[TestMethod]
	public void AnActionPostedByAPostedActionWaitsForTheNextPass()
	{
		// Arrange
		BlockingConsoleProvider provider = new();
		UIApplication app = new(provider) { RootElement = new StackPanel() };
		int ticks = 0;
		void Tick()
		{
			if (++ticks < 1000)
			{
				app.Post(Tick);
			}
		}

		app.Post(Tick);

		// Act
		app.Render();
		int ticksAfterFirstPass = ticks;
		int clearsAfterFirstPass = provider.ClearCount;
		app.Render();

		// Assert
		Assert.AreEqual(1, ticksAfterFirstPass, "A pass should run only the actions posted before it began");
		Assert.AreEqual(1, clearsAfterFirstPass, "The pass should draw after running them");
		Assert.AreEqual(2, ticks, "The re-posted step should run in the next pass");
	}

	/// <summary>
	/// A self-re-posting action keeps running, and every step is drawn, with no key pressed, and
	/// the run still ends when asked to shut down.
	/// </summary>
	/// <remarks>
	/// Once a pass runs only what was queued when it began, a step posted during the pass set the
	/// redraw request before the pass cleared it, so the action stalled after its first step until
	/// a keypress (ktsu-dev/TUI#231).
	/// </remarks>
	[TestMethod]
	public async Task ASelfRepostingActionKeepsDrawingWithoutAKeypress()
	{
		// Arrange
		const int Steps = 20;
		BlockingConsoleProvider provider = new();
		UIApplication app = new(provider) { RootElement = new StackPanel(), ResizePollInterval = PollInterval };
		Task run = app.RunAsync(TestContext.CancellationToken);
		await AssertCompletesAsync(provider.ReadStarted, "The application should start waiting for input").ConfigureAwait(false);
		int passesBefore = provider.ClearCount;
		int ticks = 0;
		TaskCompletionSource done = new(TaskCreationOptions.RunContinuationsAsynchronously);
		void Tick()
		{
			if (++ticks < Steps)
			{
				app.Post(Tick);
			}
			else
			{
				done.SetResult();
			}
		}

		// Act
		app.Post(Tick);

		// Assert
		await AssertCompletesAsync(done.Task, "Every step of the self-re-posting action should run with no key pressed").ConfigureAwait(false);
		Assert.IsGreaterThanOrEqualTo(passesBefore + Steps - 1, provider.ClearCount, "Each step before the last should already be drawn by a pass of its own");

		app.Shutdown();
		await AssertCompletesAsync(run, "The run should still end when asked to shut down").ConfigureAwait(false);
	}

	/// <summary>
	/// Posted actions that throw the recoverable exceptions an input handler may throw are logged,
	/// the actions behind them still run, and the run keeps going, however many there are.
	/// </summary>
	/// <remarks>
	/// The exception reached the run loop during a render pass and ended the run. Before the loop
	/// let render failures end the run, it counted as a failed read, so ten of them did instead
	/// (ktsu-dev/TUI#230).
	/// </remarks>
	[TestMethod]
	public async Task FailingPostedActionsAreLoggedAndTheRunKeepsGoing()
	{
		// Arrange
		const int Failures = UIApplication.MaxConsecutiveReadFailures * 2;
		BlockingConsoleProvider provider = new();
		RecordingLogger logger = new();
		StackPanel root = [];
		BorderElement border = new() { Child = new TextElement("a") };
		root.AddChild(border);
		UIApplication app = new(provider, logger) { RootElement = root, ResizePollInterval = PollInterval };
		Task run = app.RunAsync(TestContext.CancellationToken);
		await AssertCompletesAsync(provider.ReadStarted, "The application should start waiting for input").ConfigureAwait(false);
		int ranAfterFailure = 0;
		TaskCompletionSource lastRan = new(TaskCreationOptions.RunContinuationsAsynchronously);

		// Act
		for (int i = 0; i < Failures; i++)
		{
			bool last = i == Failures - 1;
			app.Post(() => border.AddChild(new TextElement("b")));
			app.Post(() => throw new ArgumentException("A posted action rejected its argument."));
			app.Post(() =>
			{
				ranAfterFailure++;
				if (last)
				{
					lastRan.SetResult();
				}
			});
			await Task.Delay(PollInterval * 5, TestContext.CancellationToken).ConfigureAwait(false);
		}

		// Assert
		await AssertCompletesAsync(lastRan.Task, "Actions posted after failing ones should still run").ConfigureAwait(false);
		Assert.AreEqual(Failures, ranAfterFailure);
		Assert.IsFalse(run.IsCompleted, $"Failing posted actions should not end the run, which is {run.Status}: {run.Exception}");
		Assert.HasCount(Failures * 2, logger.Messages.Where(m => m.Contains("posted", StringComparison.Ordinal)), "Each failure should be logged");

		app.Shutdown();
		await AssertCompletesAsync(run, "The run should still end when asked to shut down").ConfigureAwait(false);
	}

	/// <summary>
	/// Posting nothing is refused at the call, not when the loop reaches it.
	/// </summary>
	[TestMethod]
	public void PostingNullThrows()
	{
		UIApplication app = new(new BlockingConsoleProvider());

		Assert.ThrowsExactly<ArgumentNullException>(() => app.Post(null!));
	}

	private static async Task AssertCompletesAsync(Task task, string because)
	{
		Task finished = await Task.WhenAny(task, Task.Delay(StepTimeout)).ConfigureAwait(false);
		Assert.AreSame(task, finished, because);
		await task.ConfigureAwait(false);
	}
}
