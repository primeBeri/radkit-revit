using System;
using System.Windows.Threading;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// Runs an action once input has been quiet for <c>delay</c> (TASK-134: the Log filter box ran a full
/// <c>ICollectionView.Refresh()</c> on every keystroke). Dispatcher-bound: create, trigger and stop it
/// on the UI thread; the action runs on the same thread. Owners must call <see cref="Stop"/> when
/// they detach, so a pending action never runs against a closed window.
/// </summary>
internal sealed class Debouncer
{
    private readonly DispatcherTimer _timer;
    private readonly Action _action;

    public Debouncer(TimeSpan delay, Action action)
    {
        _action = action;
        _timer = new DispatcherTimer(DispatcherPriority.Input) { Interval = delay };
        _timer.Tick += (_, _) => Flush();
    }

    /// <summary>(Re)starts the quiet period; the action runs when it elapses with no further trigger.</summary>
    public void Trigger()
    {
        _timer.Stop();
        _timer.Start();
    }

    /// <summary>Cancels any pending run and runs the action now (e.g. Enter in a filter box).</summary>
    public void Flush()
    {
        _timer.Stop();
        _action();
    }

    /// <summary>Whether a run is pending: triggered, and the quiet period has not yet elapsed.</summary>
    public bool IsPending => _timer.IsEnabled;

    /// <summary>Cancels any pending run without running the action.</summary>
    public void Stop() => _timer.Stop();
}
