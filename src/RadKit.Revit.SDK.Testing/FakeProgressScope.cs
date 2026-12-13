using System;
using RadKit.Revit.SDK.Ui;

namespace RadKit.Revit.SDK.Testing;

/// <summary>
/// In-memory <see cref="IProgressScope"/> returned by <see cref="FakeRadKitUiService.BeginProgress"/>.
/// Records progress without showing a window. Set <see cref="Cancelled"/> to simulate the user
/// cancelling. Fully Revit-free.
/// </summary>
public sealed class FakeProgressScope : IProgressScope
{
    /// <summary>Creates a scope with the given maximum.</summary>
    public FakeProgressScope(int maximum) => Maximum = maximum;

    /// <inheritdoc/>
    public int Maximum { get; }

    /// <inheritdoc/>
    public bool Cancelled { get; set; }

    /// <summary>
    /// The current progress value: the last <see cref="Report"/>, or the accumulated <see cref="Step"/>s, clamped to
    /// <c>[0, Maximum]</c> as RAD·kit's progress window clamps it.
    /// </summary>
    public int Value { get; private set; }

    /// <summary>How many times <see cref="Step"/> was called, including steps past <see cref="Maximum"/>.</summary>
    public int StepCount { get; private set; }

    /// <summary>True once <see cref="Dispose"/> has been called.</summary>
    public bool Disposed { get; private set; }

    /// <inheritdoc/>
    public void Step() { StepCount++; Report(Value + 1); }

    /// <inheritdoc/>
    public void Report(int value) => Value = Math.Clamp(value, 0, Maximum);

    /// <inheritdoc/>
    public void Dispose() => Disposed = true;
}
