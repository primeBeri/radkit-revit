using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Material.Icons;
using RadKit.Revit.Core.Output;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// A command's output as a toast (TASK-394): a small notice in the bottom right of Revit's frame naming the command and
/// its first line, which goes away by itself and never takes focus from Revit. Clicking it opens the Output window at
/// that command's block. One at a time: a new toast replaces the one up.
/// </summary>
/// <remarks>
/// The constructor takes its owner, the frame and the click's action, so the headless suite builds one without Revit;
/// <see cref="Show(OutputCommandBlock)"/> is the production path, which finds Revit's frame.
/// </remarks>
internal sealed class OutputToast : Window
{
    /// <summary>How long a toast stays when the mouse is not over it.</summary>
    internal static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(6);

    private const double SideMargin = 16;

    /// <summary>Clears Revit's status bar at the frame's foot.</summary>
    private const double BottomMargin = 40;

    private static OutputToast? _current;
    private static OutputCommandBlock? _waiting;
    private static DispatcherTimer? _waitForFrame;
    private static int _waitTicks;

    private readonly long _sequence;
    private readonly Rect _frame;
    private readonly Action<long> _open;
    private readonly DispatcherTimer _timer;

    /// <param name="block">The command's block: its title, first line and sequence.</param>
    /// <param name="owner">Revit's frame, or <see cref="IntPtr.Zero"/> for none.</param>
    /// <param name="frame">Revit's frame in device pixels: the toast sits in its bottom right.</param>
    /// <param name="open">Opens the Output window at the block with this sequence: the toast's click.</param>
    /// <param name="lifetime">How long the toast stays while the mouse is not over it.</param>
    internal OutputToast(OutputCommandBlock block, IntPtr owner, Rect frame, Action<long> open, TimeSpan lifetime)
    {
        WpfUiControls.Apply(this);
        SetResourceReference(BackgroundProperty, "RadBackgroundBrush");

        _sequence = block.Sequence;
        _frame = frame;
        _open = open;

        Title = "RAD·kit — " + block.Title;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        SizeToContent = SizeToContent.Height;
        Width = 340;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = -32000; // placed once its height is known (Loaded)
        Top = -32000;
        Cursor = Cursors.Hand;
        ToolTip = "Open the Output window at this command's output";
        AutomationProperties.SetName(this, Title);
        if (owner != IntPtr.Zero)
            new WindowInteropHelper(this).Owner = owner;

        Content = Build(block);

        _timer = new DispatcherTimer { Interval = lifetime };
        _timer.Tick += (_, _) => Close();
        SourceInitialized += (_, _) => NeverActivate();
        Loaded += (_, _) =>
        {
            Place();
            _timer.Start();
        };
        MouseEnter += (_, _) => _timer.Stop();
        MouseLeave += (_, _) => _timer.Start();
        MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            Close();
            _open(_sequence);
        };
        Closed += (_, _) =>
        {
            _timer.Stop();
            if (_current == this)
                _current = null;
        };
    }

    /// <summary>
    /// Shows a toast for <paramref name="block"/> on Revit's frame, replacing the one up. Before the frame is on screen
    /// (Core's start-up notices) the newest block waits for it, for up to two minutes. UI thread.
    /// </summary>
    internal static void Show(OutputCommandBlock block)
    {
        var frame = RevitWindowOwner.Handle();
        if (!IsOnScreen(frame))
        {
            WaitForFrame(block);
            return;
        }

        _current?.Close();
        GetWindowRect(frame, out var r);
        _current = new OutputToast(block, frame, new Rect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top),
            OutputWindow.ShowBlock, Lifetime);
        _current.Show();
    }

    private static void WaitForFrame(OutputCommandBlock block)
    {
        _waiting = block;
        if (_waitForFrame is not null)
            return;
        _waitTicks = 0;
        _waitForFrame = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _waitForFrame.Tick += (_, _) =>
        {
            var frameUp = IsOnScreen(RevitWindowOwner.Handle());
            if (!frameUp && ++_waitTicks < 120)
                return;
            _waitForFrame!.Stop();
            _waitForFrame = null;
            var waiting = _waiting;
            _waiting = null;
            if (frameUp && waiting is not null)
                Show(waiting);
        };
        _waitForFrame.Start();
    }

    private static bool IsOnScreen(IntPtr frame) => frame != IntPtr.Zero && IsWindowVisible(frame) && !IsIconic(frame);

    private static UIElement Build(OutputCommandBlock block)
    {
        var lines = block.Entries
            .Where(e => e.Kind is OutputEntryKind.Line or OutputEntryKind.Header or OutputEntryKind.ElementLink or OutputEntryKind.Error)
            .Select(e => e.Text.Split('\n')[0].Trim())
            .Where(l => l.Length > 0)
            .ToList();

        var title = new TextBlock
        {
            Text = block.Title,
            FontWeight = FontWeights.SemiBold,
            FontSize = 13,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
        };
        title.SetResourceReference(TextBlock.ForegroundProperty, "RadForegroundBrush");

        var close = new Button
        {
            Content = DialogChrome.Icon(MaterialIconKind.Close, 12),
            Padding = new Thickness(4),
            MinWidth = 0,
            MinHeight = 0,
            Background = System.Windows.Media.Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Cursor = Cursors.Arrow,
            ToolTip = "Dismiss",
        };
        AutomationProperties.SetName(close, "Dismiss");
        close.Click += (sender, _) => Window.GetWindow((DependencyObject)sender)?.Close();
        DockPanel.SetDock(close, Dock.Right);

        var head = new DockPanel { LastChildFill = true };
        head.Children.Add(close);
        head.Children.Add(title);

        var first = new TextBlock
        {
            Text = lines.FirstOrDefault() ?? string.Empty,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 4, 0, 0),
        };
        first.SetResourceReference(TextBlock.ForegroundProperty, "RadForegroundBrush");

        var more = lines.Count > 1 ? $"and {lines.Count - 1} more line{(lines.Count == 2 ? "" : "s")} · " : string.Empty;
        var hint = new TextBlock { Text = more + "Click to open Output", FontSize = 11, Margin = new Thickness(0, 6, 0, 0) };
        hint.SetResourceReference(TextBlock.ForegroundProperty, "RadDimmedForegroundBrush");

        var body = new StackPanel { Margin = new Thickness(12, 8, 8, 10) };
        body.Children.Add(head);
        body.Children.Add(first);
        body.Children.Add(hint);

        var stripe = new Border { Width = 4 };
        stripe.SetResourceReference(Border.BackgroundProperty, "RadAccentBrush");
        DockPanel.SetDock(stripe, Dock.Left);
        var row = new DockPanel { LastChildFill = true };
        row.Children.Add(stripe);
        row.Children.Add(body);

        var outer = new Border { BorderThickness = new Thickness(1), Child = row };
        outer.SetResourceReference(Border.BorderBrushProperty, "RadBorderBrush");
        return outer;
    }

    /// <summary>Bottom right of Revit's frame, above its status bar, in this window's own units.</summary>
    private void Place()
    {
        if (PresentationSource.FromVisual(this)?.CompositionTarget is not { } target)
            return;
        var fromDevice = target.TransformFromDevice;
        var bottomRight = fromDevice.Transform(_frame.BottomRight);
        var topLeft = fromDevice.Transform(_frame.TopLeft);
        Left = Math.Max(topLeft.X, bottomRight.X - ActualWidth - SideMargin);
        Top = Math.Max(topLeft.Y, bottomRight.Y - ActualHeight - BottomMargin);
    }

    /// <summary>WS_EX_NOACTIVATE: a click on the toast leaves the focus where it was; a tool window stays out of Alt+Tab.</summary>
    private void NeverActivate()
    {
        var handle = new WindowInteropHelper(this).Handle;
        SetWindowLong(handle, GwlExStyle, GetWindowLong(handle, GwlExStyle) | WsExNoActivate | WsExToolWindow);
    }

    private const int GwlExStyle = -20;
    private const int WsExNoActivate = 0x08000000;
    private const int WsExToolWindow = 0x00000080;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left, Top, Right, Bottom;
    }

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hwnd, out NativeRect rect);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hwnd);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int value);
}
