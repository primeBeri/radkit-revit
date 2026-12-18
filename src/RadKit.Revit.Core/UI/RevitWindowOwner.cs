using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using Autodesk.Revit.UI;
using Serilog;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// The owner of every Core window: Revit's frame (TASK-250). Never <see cref="Process.MainWindowHandle"/>: .NET
/// returns the first visible unowned window, which on Revit 2027 is at times a short-lived untitled one, and a WPF
/// window closes with its owner, so a dialog it owned vanished or never appeared.
/// </summary>
internal static class RevitWindowOwner
{
    private const string FrameTitlePrefix = "Autodesk Revit";

    /// <summary>
    /// Revit's frame: <paramref name="app"/>'s <see cref="UIApplication.MainWindowHandle"/>, else the last
    /// <see cref="UIApplication"/> seen at command dispatch, else the process's visible top-level window titled
    /// "Autodesk Revit…". <see cref="Process.MainWindowHandle"/> only if none of those is at hand.
    /// </summary>
    internal static IntPtr Handle(UIApplication? app = null)
    {
        var fromApi = FromApi(app ?? Ribbon.CommandRegistry.CurrentUiApplication);
        if (fromApi != IntPtr.Zero)
            return fromApi;

        var byTitle = FindFrameByTitle();
        return byTitle != IntPtr.Zero ? byTitle : Process.GetCurrentProcess().MainWindowHandle;
    }

    /// <summary>
    /// Revit's frame from the API or by its title, else <see cref="IntPtr.Zero"/>: never the process's main window, which
    /// at start-up can be the splash, and a window it owns would close with it (TASK-394's toast waits instead).
    /// </summary>
    internal static IntPtr FrameOrZero()
    {
        var fromApi = FromApi(App.Current?.LastUiApplication ?? Ribbon.CommandRegistry.CurrentUiApplication);
        return fromApi != IntPtr.Zero ? fromApi : FindFrameByTitle();
    }

    /// <summary>Gives <paramref name="window"/> Revit's frame as its owner; see <see cref="Handle"/>.</summary>
    internal static void Apply(Window window, UIApplication? app = null)
        => new WindowInteropHelper(window).Owner = Handle(app);

    /// <summary>
    /// Shows a Windows file or folder dialog modal to Revit's frame (TASK-087), as <see cref="Window.ShowDialog"/>
    /// shows Core's own dialogs. <see cref="Microsoft.Win32.CommonDialog"/> takes only a WPF owner and disables only
    /// that owner; with none it owns itself to whatever window is active (a progress window, a floating pane, or nothing
    /// when Revit is in the background). So the dialog gets a hidden host that Revit's frame owns, centred on the frame
    /// so the dialog opens over Revit, and every visible, enabled window on this thread is disabled while it is open
    /// (the frame, floating panes, the Output window, a module's windows), as <see cref="Window.ShowDialog"/> does: the
    /// user cannot reach Revit or RAD·kit mid-command. Afterwards the window that was active gets the focus back.
    /// </summary>
    internal static bool? ShowModal(Microsoft.Win32.CommonDialog dialog)
    {
        var frame = Handle();
        var wasActive = GetActiveWindow();
        var host = new Window
        {
            Width = 0,
            Height = 0,
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            ShowActivated = false,
        };
        List<IntPtr> disabled = [];
        try
        {
            var hostHandle = new WindowInteropHelper(host) { Owner = frame }.EnsureHandle();
            CentreOn(hostHandle, frame);
            disabled = DisableThreadWindows(except: hostHandle);
            return dialog.ShowDialog(host);
        }
        finally
        {
            foreach (var window in disabled)
                EnableWindow(window, true);
            // The dialog's owner is the hidden host, which cannot take the focus: give it back, or Windows passes it on
            // to another application.
            var back = wasActive != IntPtr.Zero && IsWindow(wasActive) ? wasActive : frame;
            if (back != IntPtr.Zero)
                SetForegroundWindow(back);
            host.Close();
        }
    }

    private static void CentreOn(IntPtr window, IntPtr frame)
    {
        if (frame != IntPtr.Zero && GetWindowRect(frame, out var bounds))
            SetWindowPos(window, IntPtr.Zero, (bounds.Left + bounds.Right) / 2, (bounds.Top + bounds.Bottom) / 2, 0, 0,
                SwpNoSize | SwpNoZOrder | SwpNoActivate);
    }

    /// <summary>
    /// Disables every visible, enabled top-level window on the calling thread but <paramref name="except"/>, and returns
    /// them; a window already disabled is not listed, so re-enabling the list leaves it as it was found.
    /// </summary>
    private static List<IntPtr> DisableThreadWindows(IntPtr except)
    {
        var found = new List<IntPtr>();
        EnumThreadWindows(GetCurrentThreadId(), (hwnd, _) =>
        {
            if (hwnd != except && IsWindowVisible(hwnd) && IsWindowEnabled(hwnd))
                found.Add(hwnd);
            return true;
        }, IntPtr.Zero);
        foreach (var window in found)
            EnableWindow(window, false);
        return found;
    }

    /// <summary>The current process's visible, unowned top-level window whose title starts "Autodesk Revit".</summary>
    internal static IntPtr FindFrameByTitle()
    {
        var pid = (uint)Environment.ProcessId;
        var found = IntPtr.Zero;
        var title = new StringBuilder(256);
        EnumWindows((hwnd, _) =>
        {
            if (GetWindowThreadProcessId(hwnd, out var owner) == 0 || owner != pid
                || !IsWindowVisible(hwnd) || GetWindow(hwnd, GwOwner) != IntPtr.Zero)
                return true;
            title.Clear();
            GetWindowText(hwnd, title, title.Capacity);
            if (!title.ToString().StartsWith(FrameTitlePrefix, StringComparison.Ordinal))
                return true;
            found = hwnd;
            return false;
        }, IntPtr.Zero);
        return found;
    }

    private static IntPtr FromApi(UIApplication? app)
    {
        if (app is null)
            return IntPtr.Zero;
        try
        {
            return app.MainWindowHandle;
        }
        catch (Exception ex)
        {
            // A UIApplication kept from an earlier command can be no longer valid; the title search follows.
            Log.Debug(ex, "UIApplication.MainWindowHandle failed; finding Revit's frame by its title");
            return IntPtr.Zero;
        }
    }

    private const uint GwOwner = 4;

    private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr hwnd, uint command);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hwnd, StringBuilder text, int maxCount);

    [DllImport("user32.dll")]
    private static extern bool EnableWindow(IntPtr hwnd, bool enable);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern bool EnumThreadWindows(uint threadId, EnumWindowsProc callback, IntPtr lParam);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern bool IsWindowEnabled(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern bool IsWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetActiveWindow();

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);

    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }
}
