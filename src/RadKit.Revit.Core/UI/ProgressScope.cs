using System;
using System.Windows;
using System.Windows.Threading;
using RadKit.Revit.SDK.Ui;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// <see cref="IProgressScope"/> implementation driving a <see cref="ProgressWindow"/>.
/// </summary>
/// <remarks>
/// The owning command runs on Revit's UI thread and blocks the dispatcher, so each
/// <see cref="Step"/>/<see cref="Report"/> pumps the dispatcher at
/// <see cref="DispatcherPriority.Background"/> — this both repaints the bar and services the
/// Cancel button's click before returning to the caller's loop.
/// </remarks>
internal sealed class ProgressScope : IProgressScope
{
    private readonly ProgressWindow _window;
    private int _value;
    private bool _disposed;

    public ProgressScope(ProgressWindow window, int max)
    {
        _window = window;
        Maximum = Math.Max(1, max);
        _window.CancelRequested += () => Cancelled = true;
    }

    /// <inheritdoc/>
    public int Maximum { get; }

    /// <inheritdoc/>
    public bool Cancelled { get; private set; }

    /// <inheritdoc/>
    public void Step() => Report(_value + 1);

    /// <inheritdoc/>
    public void Report(int value)
    {
        _value = Math.Clamp(value, 0, Maximum);
        _window.SetProgress(_value, Maximum);
        Pump();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _window.Close();
    }

    /// <summary>Flushes the dispatcher queue so the bar repaints and the Cancel button responds.</summary>
    private static void Pump()
        => Application.Current?.Dispatcher.Invoke(() => { }, DispatcherPriority.Background);
}
