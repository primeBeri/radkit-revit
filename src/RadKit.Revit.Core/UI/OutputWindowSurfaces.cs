using RadKit.Revit.Core.Output;

namespace RadKit.Revit.Core.UI;

/// <summary>The real <see cref="IOutputSurfaces"/>: the Output window and the toast (TASK-394).</summary>
internal sealed class OutputWindowSurfaces : IOutputSurfaces
{
    /// <inheritdoc/>
    public bool WindowShowing => OutputWindow.IsShowingOutput;

    /// <inheritdoc/>
    public void OpenWindow() => OutputWindow.EnsureVisibleForOutput();

    /// <inheritdoc/>
    public void Toast(OutputCommandBlock block) => OutputToast.Show(block);
}
