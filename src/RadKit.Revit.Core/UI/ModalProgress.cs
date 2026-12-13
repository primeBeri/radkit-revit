using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Interop;
using Autodesk.Revit.UI;

namespace RadKit.Revit.Core.UI;

/// <summary>What a determinate <see cref="ModalProgress"/> window shows: a status line and how full the bar is (0 to 1;
/// null runs it indeterminate).</summary>
internal readonly record struct ProgressStatus(string Text, double? Fraction);

/// <summary>
/// Runs work off Revit's UI thread behind a modal, cancellable progress window (TASK-157). The window's
/// <see cref="System.Windows.Window.ShowDialog"/> runs a message loop on the UI thread, so Revit keeps painting and
/// answering while the work runs on the thread pool; the window closes itself when the work ends.
/// </summary>
internal static class ModalProgress
{
    /// <summary>
    /// Shows the window, runs <paramref name="work"/> on the thread pool once it is up, and returns its result.
    /// Cancel, or closing the window, cancels the token: work that honours it ends in
    /// <see cref="OperationCanceledException"/>, which is rethrown here, as is any other exception from the work. An
    /// <see cref="OperationCanceledException"/> nobody asked for (a timeout inside the work) is a failure, not a cancel:
    /// it is rethrown as <see cref="InvalidOperationException"/>.
    /// </summary>
    /// <remarks>The work must not need the UI thread: it is blocked in this call's message loop, not free.</remarks>
    public static T Run<T>(string title, UIApplication app, Func<CancellationToken, Task<T>> work)
        => Run(title, app, indeterminate: true, (_, cancellationToken) => work(cancellationToken));

    /// <summary>
    /// As <see cref="Run{T}(string, UIApplication, Func{CancellationToken, Task{T}})"/>, with a determinate bar and a
    /// status line the work reports to from any thread (TASK-116). Reports are posted, never sent: the latest one is
    /// shown when the UI thread is next free, and reports in between are dropped.
    /// </summary>
    public static T Run<T>(string title, UIApplication app, Func<IProgress<ProgressStatus>, CancellationToken, Task<T>> work)
        => Run(title, app, indeterminate: false, work);

    private static T Run<T>(string title, UIApplication app, bool indeterminate,
        Func<IProgress<ProgressStatus>, CancellationToken, Task<T>> work)
    {
        using var cancel = new CancellationTokenSource();
        var window = new ProgressWindow(title, cancellable: true, indeterminate);
        var progress = new WindowProgress(window);
        // Revit's frame, never Process.MainWindowHandle: a window closes with its owner (TASK-250).
        new WindowInteropHelper(window).Owner = app.MainWindowHandle;
        // Cancel, Esc or a close while the work runs is a cancel; the window stays up, pumping, until the work ends.
        // Its own close, after the work ended, is not one.
        Task<T>? running = null;
        var userCancelled = false;
        void CancelByUser() { userCancelled = true; cancel.Cancel(); }
        window.CancelRequested += CancelByUser;
        window.Closing += (_, e) =>
        {
            if (running is null || running.IsCompleted)
                return;
            e.Cancel = true;
            CancelByUser();
        };
        window.Loaded += (_, _) =>
        {
            running = Task.Run(() => work(progress, cancel.Token), CancellationToken.None);
            // Not loaded only when ShowDialog failed.
            running.ContinueWith(_ => window.Dispatcher.InvokeAsync(() => { if (window.IsLoaded) window.Close(); }),
                CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        };

        try
        {
            window.ShowDialog();
        }
        catch
        {
            // The window failed after the work started: stop the work, and observe its end so a failure there is
            // never an unobserved task exception.
            cancel.Cancel();
            running?.ObserveFaults();
            throw;
        }

        if (running is null) // the window closed before it loaded
            throw new OperationCanceledException(cancel.Token);
        try
        {
            // Complete: the window closes only once the work has ended.
            return running.GetAwaiter().GetResult();
        }
        catch (OperationCanceledException ex) when (!userCancelled)
        {
            throw new InvalidOperationException(ex.Message, ex);
        }
    }

    /// <summary>
    /// Shows the latest report on the window. At most one post is pending at a time, so a worker reporting every chunk
    /// never floods the UI thread, and it never waits for it (TASK-158: post, never <c>Dispatcher.Invoke</c>).
    /// </summary>
    private sealed class WindowProgress(ProgressWindow window) : IProgress<ProgressStatus>
    {
        private readonly object _gate = new();
        private ProgressStatus _latest;
        private bool _posted;

        public void Report(ProgressStatus value)
        {
            lock (_gate)
            {
                _latest = value;
                if (_posted)
                    return;
                _posted = true;
            }
            // Below input and rendering: a fast source re-posts at once, and must never starve the repaint or Cancel.
            window.Dispatcher.InvokeAsync(Show, System.Windows.Threading.DispatcherPriority.Background);
        }

        private void Show()
        {
            ProgressStatus status;
            lock (_gate)
            {
                status = _latest;
                _posted = false;
            }
            if (window.IsLoaded)
                window.SetStatus(status.Text, status.Fraction);
        }
    }
}
