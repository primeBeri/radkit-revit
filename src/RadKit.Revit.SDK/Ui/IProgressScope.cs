using System;

namespace RadKit.Revit.SDK.Ui;

/// <summary>
/// A live progress indicator returned by <see cref="IRadKitUiService.BeginProgress"/>.
/// Dispose to close the progress window (use a <c>using</c> block around the work loop).
/// </summary>
/// <remarks>
/// The progress window is driven from Revit's UI thread. Because a long-running command
/// blocks the dispatcher, <see cref="Step"/> and <see cref="Report"/> pump the dispatcher
/// so the bar repaints and the optional Cancel button stays responsive. Check
/// <see cref="Cancelled"/> at the top of each loop iteration and bail out when it is set.
/// </remarks>
public interface IProgressScope : IDisposable
{
    /// <summary>The maximum value passed to <see cref="IRadKitUiService.BeginProgress"/>.</summary>
    int Maximum { get; }

    /// <summary>
    /// True once the user has requested cancellation via the Cancel button
    /// (only possible when the scope was created with <c>cancellable: true</c>).
    /// </summary>
    bool Cancelled { get; }

    /// <summary>Advances the progress value by one and refreshes the display.</summary>
    void Step();

    /// <summary>Sets the absolute progress value (clamped to <c>[0, Maximum]</c>) and refreshes the display.</summary>
    /// <param name="value">The new absolute progress value.</param>
    void Report(int value);
}
