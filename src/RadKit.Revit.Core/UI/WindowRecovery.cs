using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// Brings back a window that has no taskbar entry (TASK-133). The Output window is an owned tool window with
/// <c>ShowInTaskbar = false</c>: minimised, by its caption button or Win+Down, Windows parks it as a stub that the user
/// may not be able to reach, and <see cref="Window.Activate"/> alone leaves it minimised. WPF-only, no Revit types, so
/// the headless suite tests it on a plain <see cref="Window"/>.
/// </summary>
internal static class WindowRecovery
{
    /// <summary>
    /// Makes <paramref name="window"/> visible: a minimised one is restored to the state it had before (normal or
    /// maximised). With <paramref name="activate"/> it is also activated, as when the user asked for it (the ribbon
    /// button, a command's traceback); without, it is restored without taking focus from Revit (output written while
    /// the user works), and an open window is left as it is.
    /// </summary>
    internal static void Surface(Window window, bool activate)
    {
        if (window.WindowState == WindowState.Minimized)
        {
            if (activate)
                window.WindowState = WindowState.Normal; // SW_RESTORE: back to maximised if it was, and activated
            else
                RestoreWithoutActivating(window);
        }

        if (activate)
            window.Activate();
    }

    private static void RestoreWithoutActivating(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle != IntPtr.Zero)
            ShowWindow(handle, SwShowNoActivate); // WPF picks the new state up from WM_SIZE
        if (window.WindowState == WindowState.Minimized)
            window.WindowState = WindowState.Normal; // still minimised: restored, even at the cost of focus
    }

    /// <summary>Shows the window at its most recent size and position without activating it.</summary>
    private const int SwShowNoActivate = 4;

    // The return value says whether the window was visible before, not whether the call worked: ignored.
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
}
