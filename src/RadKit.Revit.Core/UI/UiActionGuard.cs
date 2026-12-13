using System;
using System.Windows;
using Serilog;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// Runs a click handler's work so a failure is logged and shown, never thrown into WPF (TASK-200): an exception
/// out of a handler reaches Revit's dispatcher. <c>Clipboard.SetText</c> throws when another process holds the
/// clipboard, and <c>Process.Start</c> when the shell refuses.
/// </summary>
internal static class UiActionGuard
{
    /// <summary>
    /// Runs <paramref name="work"/>; on failure logs it and passes <paramref name="show"/> a message naming
    /// <paramref name="action"/>. A failure to show is logged too, never thrown.
    /// </summary>
    public static void Run(string action, Action work, Action<string> show)
    {
        try
        {
            work();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "{Action} failed", action);
            try
            {
                show($"{action} failed: {ex.Message}");
            }
            catch (Exception showEx)
            {
                Log.Warning(showEx, "{Action}: the failure could not be shown", action);
            }
        }
    }

    /// <summary>Runs <paramref name="work"/>, showing a failure in a warning box owned by <paramref name="source"/>'s window.</summary>
    public static void Run(string action, Action work, DependencyObject source)
        => Run(action, work, message =>
        {
            const string caption = "RAD·kit";
            if (Window.GetWindow(source) is { } owner)
                MessageBox.Show(owner, message, caption, MessageBoxButton.OK, MessageBoxImage.Warning);
            else
                MessageBox.Show(message, caption, MessageBoxButton.OK, MessageBoxImage.Warning);
        });
}
