using System;
using System.Windows;
using System.Windows.Threading;

namespace RadKit.Revit.Core.Output;

/// <summary>
/// Seam over the UI thread's dispatcher (TASK-158, N-03; reused by TASK-198's logging seams).
/// </summary>
/// <remarks>
/// There is deliberately no blocking <c>Invoke</c>: a worker that waits for the UI thread while the UI
/// thread waits for that worker hangs Revit (CQ-01 — Update Modules' sync-over-async check logging
/// from a thread-pool continuation). Work for the UI thread is posted, never waited on.
/// </remarks>
internal interface IUiDispatcher
{
    /// <summary>True when the caller is on the UI thread, or when there is no UI thread to marshal to.</summary>
    bool CheckAccess();

    /// <summary>
    /// Queues <paramref name="action"/> to run on the UI thread and returns at once. With
    /// <paramref name="behindInput"/> it waits behind pending input and rendering (TASK-213), so a stream of
    /// such posts never starves the user's clicks or the repaint.
    /// </summary>
    void Post(Action action, bool behindInput);
}

/// <summary>
/// Production <see cref="IUiDispatcher"/> over a WPF <see cref="Dispatcher"/>, resolved on every call
/// (default: <c>Application.Current?.Dispatcher</c>, which is null until WPF is up). With no dispatcher
/// <see cref="CheckAccess"/> is true, so callers run the work inline. <see cref="Post"/>'s own inline
/// fallback is reached only if the dispatcher disappears between the two calls (at shutdown); keep it.
/// </summary>
internal sealed class WpfUiDispatcher : IUiDispatcher
{
    private readonly Func<Dispatcher?> _resolve;

    /// <summary>The dispatcher of the running WPF application (Revit's UI thread).</summary>
    public WpfUiDispatcher() : this(() => Application.Current?.Dispatcher) { }

    /// <summary>A specific dispatcher, e.g. an STA test thread's <c>Dispatcher.CurrentDispatcher</c>.</summary>
    public WpfUiDispatcher(Func<Dispatcher?> resolve) => _resolve = resolve;

    /// <inheritdoc/>
    public bool CheckAccess() => _resolve()?.CheckAccess() ?? true;

    /// <inheritdoc/>
    public void Post(Action action, bool behindInput)
    {
        if (_resolve() is { } dispatcher)
            dispatcher.BeginInvoke(behindInput ? DispatcherPriority.Background : DispatcherPriority.Normal, action);
        else
            action();
    }
}
