// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.TUI.Test;

using ktsu.TUI.Core.Contracts;
using ktsu.TUI.Core.Elements;
using ktsu.TUI.Core.Models;
using ktsu.TUI.Core.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Escape is offered to the element tree before it ends the application, so an element can use it
/// to close a dialog or cancel an edit, and it still exits when nothing handles it
/// (ktsu-dev/TUI#186).
/// </summary>
[TestClass]
public sealed class EscapeKeyTests
{
	/// <summary>
	/// How long a run is given to end before it is declared stuck.
	/// </summary>
	private static readonly TimeSpan StepTimeout = TimeSpan.FromSeconds(10);

	/// <summary>
	/// Gets or sets the test context MSTest injects.
	/// </summary>
	public TestContext TestContext { get; set; } = null!;

	/// <summary>
	/// An element that handles Escape receives every press, and the application keeps running.
	/// </summary>
	[TestMethod]
	public async Task EscapeHandledByAnElementDoesNotEndTheRun()
	{
		KeyElement root = new(handlesEscape: true);
		ScriptedConsoleProvider provider = new(InputResult.FromKey(ConsoleKey.Escape), InputResult.FromKey(ConsoleKey.Escape));

		await RunAsync(provider, root).ConfigureAwait(false);

		Assert.AreEqual(2, root.EscapeCount, "The element should receive each Escape");
		Assert.AreEqual(3, provider.ReadCount, "The run should go on reading after a handled Escape");
	}

	/// <summary>
	/// With no element to handle it, Escape still ends the run, and nothing after it is read.
	/// </summary>
	[TestMethod]
	public async Task UnhandledEscapeEndsTheRun()
	{
		KeyElement root = new(handlesEscape: false);
		ScriptedConsoleProvider provider = new(InputResult.FromKey(ConsoleKey.Escape), InputResult.FromKey(ConsoleKey.A));

		await RunAsync(provider, root).ConfigureAwait(false);

		Assert.AreEqual(1, root.EscapeCount, "The element should be offered Escape first");
		Assert.AreEqual(1, provider.ReadCount, "An unhandled Escape should end the run");
	}

	/// <summary>
	/// A hidden root takes no input, so Escape ends the run.
	/// </summary>
	[TestMethod]
	public async Task EscapeEndsTheRunWhenTheRootIsHidden()
	{
		KeyElement root = new(handlesEscape: true) { IsVisible = false };
		ScriptedConsoleProvider provider = new(InputResult.FromKey(ConsoleKey.Escape), InputResult.FromKey(ConsoleKey.A));

		await RunAsync(provider, root).ConfigureAwait(false);

		Assert.AreEqual(0, root.EscapeCount);
		Assert.AreEqual(1, provider.ReadCount);
	}

	private async Task RunAsync(ScriptedConsoleProvider provider, IUIElement root)
	{
		UIApplication app = new(provider) { InterruptSource = new FakeInterruptSource() };
		app.Setup(root);

		using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);
		Task run = Task.Run(() => app.RunAsync(timeout.Token), TestContext.CancellationToken);
		Task finished = await Task.WhenAny(run, Task.Delay(StepTimeout, TestContext.CancellationToken)).ConfigureAwait(false);
		await timeout.CancelAsync().ConfigureAwait(false);

		Assert.AreSame(run, finished, "The run should end on its own");
		await run.ConfigureAwait(false);
	}

	/// <summary>
	/// A leaf element that counts the Escape presses it is offered and optionally claims them.
	/// </summary>
	private sealed class KeyElement(bool handlesEscape) : UIElementBase
	{
		public int EscapeCount { get; private set; }

		protected override void OnRender(IConsoleProvider provider) { }

		protected override bool OnHandleInput(InputResult input)
		{
			if (input.Key != ConsoleKey.Escape)
			{
				return false;
			}

			EscapeCount++;
			return handlesEscape;
		}
	}

	/// <summary>
	/// A provider that returns the given inputs in order, then exit inputs.
	/// </summary>
	private sealed class ScriptedConsoleProvider(params InputResult[] inputs) : IConsoleProvider
	{
		private int readCount;

		public int ReadCount => Volatile.Read(ref readCount);

		public Dimensions Dimensions => new(80, 24);

		public void Clear() { }

		public void Render(IUIElement element, Position position) => element?.Render(this);

		public void WriteAt(string text, Position position, TextStyle? style = null) { }

		public Task<InputResult> ReadInputAsync()
		{
			int count = Interlocked.Increment(ref readCount);
			return Task.FromResult(count <= inputs.Length ? inputs[count - 1] : InputResult.Exit());
		}

		public void SetCursorVisibility(bool visible) { }

		public void SetCursorPosition(Position position) { }
	}
}
