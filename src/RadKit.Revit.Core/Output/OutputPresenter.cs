using System;
using System.Diagnostics;
using System.Threading;

namespace RadKit.Revit.Core.Output;

/// <summary>The places output can be shown (TASK-394): the Output window and the toast. A seam for the headless suite.</summary>
internal interface IOutputSurfaces
{
    /// <summary>Whether the Output window is open and in view (not minimised or rolled up).</summary>
    bool WindowShowing { get; }

    /// <summary>Opens or restores the Output window without taking focus from Revit.</summary>
    void OpenWindow();

    /// <summary>Shows a toast for <paramref name="block"/>, replacing any toast already up.</summary>
    void Toast(OutputCommandBlock block);
}

/// <summary>
/// Shows output as <see cref="OutputPresentationPolicy"/> decides (TASK-394). Before it, every written line opened the
/// Output window; now a toast command's lines wait for its end, which shows a toast, or the window for a failure. A
/// write outside a command toasts its block, once for however many lines arrive together.
/// </summary>
internal sealed class OutputPresenter
{
    private static readonly Lazy<OutputPresenter> _default = new(() => new OutputPresenter(
        () => OutputState.Instance.History, new UI.OutputWindowSurfaces(), OutputState.Instance.PostBehindInput));

    private readonly Func<OutputHistory> _history;
    private readonly IOutputSurfaces _surfaces;
    private readonly Action<Action> _post;
    private int _adHocCheckPosted;

    /// <param name="history">The history whose open block a write outside a command lands in.</param>
    /// <param name="surfaces">The window and the toast.</param>
    /// <param name="post">Runs work on the UI thread after the writes queued before it (behind input).</param>
    public OutputPresenter(Func<OutputHistory> history, IOutputSurfaces surfaces, Action<Action> post)
    {
        _history = history;
        _surfaces = surfaces;
        _post = post;
    }

    /// <summary>Core's presenter, over <see cref="OutputState.Instance"/>'s history and the real window and toast.</summary>
    public static OutputPresenter Default => _default.Value;

    /// <summary>The user's <c>always-open-output</c> setting (<c>config.huml</c>): every write opens the window.</summary>
    public bool AlwaysOpenOutput { get; set; }

    /// <summary>
    /// A line was written. A window command's opens the window at once, as before; a toast command's waits for the
    /// command's end, unless it landed outside a command, which toasts its block. Any thread.
    /// </summary>
    public void Written(bool opensWindow)
    {
        if (OutputPresentationPolicy.WriteOpensWindow(AlwaysOpenOutput, opensWindow))
        {
            _surfaces.OpenWindow();
            return;
        }
        // Posted after the write applies, so the check sees the block it landed in; one post for a burst of lines.
        if (Interlocked.Exchange(ref _adHocCheckPosted, 1) != 0)
            return;
        try
        {
            _post(ToastAnOpenAdHocBlock);
        }
        catch
        {
            Interlocked.Exchange(ref _adHocCheckPosted, 0); // or no later write outside a command would toast
            throw;
        }
    }

    private void ToastAnOpenAdHocBlock()
    {
        Interlocked.Exchange(ref _adHocCheckPosted, 0);
        try
        {
            if (_history().Current is { IsAdHoc: true } block && !_surfaces.WindowShowing)
                _surfaces.Toast(block);
        }
        catch (Exception ex)
        {
            // Posted straight to the dispatcher, outside the drain's guard: a throw here would end Revit.
            Trace.TraceError("RAD·kit Output: showing output written outside a command failed: {0}", ex);
        }
    }

    /// <summary>
    /// A command ended (UI thread, after its block closed). <paramref name="block"/> is <see langword="null"/> when the
    /// command wrote nothing.
    /// </summary>
    public void CommandEnded(OutputCommandBlock? block, bool opensWindow, CommandEnd end)
    {
        switch (OutputPresentationPolicy.AtEnd(AlwaysOpenOutput, opensWindow, end, wroteOutput: block is not null))
        {
            case OutputSurface.Window:
                _surfaces.OpenWindow();
                break;
            case OutputSurface.Toast when !_surfaces.WindowShowing:
                _surfaces.Toast(block!);
                break;
        }
    }
}
