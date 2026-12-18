using System;
using System.Diagnostics;
using System.Windows;
using RadKit.Revit.Core.Output;

namespace RadKit.Revit.Core.UI;

/// <summary>The real <see cref="IOutputSurfaces"/>: the Output window and the toast (TASK-394).</summary>
internal sealed class OutputWindowSurfaces : IOutputSurfaces
{
    /// <inheritdoc/>
    public bool WindowShowing => OnUiThread && OutputWindow.IsShowingOutput;

    /// <inheritdoc/>
    public void OpenWindow() => OutputWindow.EnsureVisibleForOutput();

    /// <inheritdoc/>
    public void Toast(OutputCommandBlock block)
    {
        if (!OnUiThread)
            return; // Revit is shutting down: no dispatcher to show it on
        try
        {
            OutputToast.Show(block);
        }
        catch (Exception ex)
        {
            // Trace, not Serilog: at a command's end this runs inside OutputState's drain, which Serilog's sink feeds.
            Trace.TraceError("RAD·kit Output: the toast for {0} failed; opening the Output window instead: {1}", block.Title, ex);
            OutputWindow.EnsureVisibleForOutput();
        }
    }

    private static bool OnUiThread => Application.Current?.Dispatcher.CheckAccess() == true;
}
