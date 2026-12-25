// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.TUI.Core.Services;

using System.Runtime.InteropServices;

using ktsu.TUI.Core.Contracts;

/// <summary>
/// An <see cref="IInterruptSource"/> backed by the process's real interrupt signals
/// </summary>
/// <remarks>
/// Ctrl+C is taken through <see cref="Console.CancelKeyPress"/> rather than by setting
/// <see cref="Console.TreatControlCAsInput"/>, because the latter only delivers the key while the
/// application happens to be inside a blocking read, whereas the event is observed wherever the
/// application is. SIGTERM is taken for the same reason: left alone, either signal ends the
/// process before the application can put back the terminal state it changed.
/// </remarks>
internal sealed class ConsoleInterruptSource : IInterruptSource
{
	/// <inheritdoc />
	public IDisposable Register(Action onInterrupt)
	{
		Ensure.NotNull(onInterrupt);

		return new Registration(onInterrupt);
	}

	/// <summary>
	/// Responds to an arriving signal, whichever mechanism delivered it
	/// </summary>
	/// <param name="latch">Records whether this registration has already taken a signal</param>
	/// <param name="cancelDefaultTermination">Cancels the runtime's default "terminate now" response</param>
	/// <param name="onInterrupt">Notifies the application that it should shut down</param>
	/// <remarks>
	/// Both delivery mechanisms funnel through here because neither
	/// <see cref="ConsoleCancelEventArgs"/> nor <see cref="PosixSignalContext"/> can be constructed
	/// by a test, so the response to a signal is only assertable once it is separated from the
	/// delivery of one.
	/// <para>
	/// Only the first signal is cancelled and turned into a graceful shutdown. A later one, while
	/// that shutdown is still pending, is left to the runtime, which ends the process. Cancelling
	/// every signal made an application whose own code hung, in a handler, a render or a
	/// synchronous wait, immune to Ctrl+C and SIGTERM until it was killed with SIGKILL
	/// (ktsu-dev/TUI#183).
	/// </para>
	/// </remarks>
	internal static void OnSignal(SignalLatch latch, Action cancelDefaultTermination, Action onInterrupt)
	{
		if (!latch.TryTakeFirst())
		{
			return;
		}

		// Cancel first. Notifying can run arbitrary application code, and until the default
		// response is cancelled the runtime is still entitled to kill the process underneath it.
		cancelDefaultTermination();
		onInterrupt();
	}

	/// <summary>
	/// Lets exactly one signal through per registration, whichever mechanism delivers it
	/// </summary>
	internal sealed class SignalLatch
	{
		private int _taken;

		/// <summary>
		/// Takes the latch
		/// </summary>
		/// <returns><see langword="true"/> for the first call only</returns>
		internal bool TryTakeFirst() => Interlocked.Exchange(ref _taken, 1) == 0;
	}

	/// <summary>
	/// Holds the signal hooks for one <see cref="Register"/> call and unhooks them on disposal
	/// </summary>
	private sealed class Registration : IDisposable
	{
		private readonly ConsoleCancelEventHandler _cancelKeyPress;
		private readonly PosixSignalRegistration? _sigTerm;
		private readonly SignalLatch _latch = new();
		private bool _disposed;

		internal Registration(Action onInterrupt)
		{
			_cancelKeyPress = (_, e) => OnSignal(_latch, () => e.Cancel = true, onInterrupt);

			Console.CancelKeyPress += _cancelKeyPress;
			_sigTerm = TryRegisterSigTerm(_latch, onInterrupt);
		}

		/// <inheritdoc />
		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;
			Console.CancelKeyPress -= _cancelKeyPress;
			_sigTerm?.Dispose();
		}

		private static PosixSignalRegistration? TryRegisterSigTerm(SignalLatch latch, Action onInterrupt)
		{
			try
			{
				return PosixSignalRegistration.Create(
					PosixSignal.SIGTERM,
					context => OnSignal(latch, () => context.Cancel = true, onInterrupt));
			}
			catch (PlatformNotSupportedException)
			{
				// Nothing to do: Ctrl+C is still handled, which is the common case.
				return null;
			}
		}
	}
}
