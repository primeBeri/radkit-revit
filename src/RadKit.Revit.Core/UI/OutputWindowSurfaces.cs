using System;
using System.Windows;
using RadKit.Revit.Core.Output;
using Serilog;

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
            Log.Warning(ex, "Output toast for {Title} failed; opening the Output window instead", block.Title);
            OutputWindow.EnsureVisibleForOutput();
        }
    }

    private static bool OnUiThread => Application.Current?.Dispatcher.CheckAccess() == true;
}
