using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Material.Icons;
using RadKit.Revit.Core.Output;
using Serilog;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// A command's output as a toast (TASK-394): a small notice in the bottom right of Revit's frame naming the command and
/// its first line, which goes away by itself and never takes focus from Revit. Clicking it opens the Output window at
/// that command's block. One at a time: a new block replaces the one up, in the same window.
/// </summary>
/// <remarks>
/// The constructor takes its owner, the frame and the click's action, so the headless suite builds one without Revit;
/// <see cref="Show(OutputCommandBlock)"/> is the production path, which finds Revit's frame. Every handler here runs
/// from the dispatcher outside a Revit API call, where an exception ends Revit (TASK-392), so each one catches and logs.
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

    private long _sequence;
    private bool _closed;
    private Rect _frame;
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

        _frame = frame;
        _open = open;

        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        SizeToContent = SizeToContent.Height;
        Width = 340;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = -32000; // placed once its size is known
        Top = -32000;
        Cursor = Cursors.Hand;
        ToolTip = "Open the Output window at this command's output";
        if (owner != IntPtr.Zero)
            new WindowInteropHelper(this).Owner = owner;

        _timer = new DispatcherTimer { Interval = lifetime };
        _timer.Tick += (_, _) => Guarded("closing", () =>
        {
            _timer.Stop();
            Close();
        });
        SetBlock(block);

        SourceInitialized += (_, _) => NeverActivate();
        Loaded += (_, _) => _timer.Start();
        // Its size is known, or changed: new content, or the monitor's DPI once it moves onto Revit's (TASK-394 I4).
        SizeChanged += (_, _) => PlaceSoon();
        MouseEnter += (_, _) => _timer.Stop();
        MouseLeave += (_, _) =>
        {
            if (!_closed)
                _timer.Start();
        };
        MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            Guarded("opening the Output window", () =>
            {
                Close();
                _open(_sequence);
            });
        };
        Closed += (_, _) =>
        {
            _closed = true;
            _timer.Stop();
            if (_current == this)
                _current = null;
        };
    }

    /// <summary>Shows <paramref name="block"/> in this toast and starts its time again.</summary>
    private void SetBlock(OutputCommandBlock block)
    {
        _sequence = block.Sequence;
        Title = "RAD·kit — " + block.Title;
        AutomationProperties.SetName(this, Title);
        Content = Build(block);
        if (IsLoaded && !IsMouseOver)
        {
            _timer.Stop();
            _timer.Start();
        }
    }

    /// <summary>Runs a dispatcher handler, logging what it throws rather than letting it end Revit.</summary>
    private static void Guarded(string what, Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Output toast: {What} failed", what);
        }
    }

    /// <summary>
    /// Shows a toast for <paramref name="block"/> on Revit's frame, in the toast already up if there is one. Before the
    /// frame is on screen (Core's start-up notices), or while Revit is minimised, the newest block waits for it, for up
    /// to two minutes. UI thread; may throw, so the caller falls back to the window.
    /// </summary>
    internal static void Show(OutputCommandBlock block)
    {
        var frame = RevitWindowOwner.FrameOrZero();
        if (!IsOnScreen(frame))
        {
            WaitForFrame(block);
            return;
        }

        // A block shown now is newer than one waiting for the frame.
        _waiting = null;
        _waitForFrame?.Stop();
        _waitForFrame = null;

        GetWindowRect(frame, out var r);
        var bounds = new Rect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
        if (_current is { _closed: false } up && new WindowInteropHelper(up).Owner == frame)
        {
            up._frame = bounds;
            up.SetBlock(block);
            up.PlaceSoon(); // the frame may have moved since; a block of the same height raises no SizeChanged
            return;
        }
        _current?.Close();
        _current = new OutputToast(block, frame, bounds, OutputWindow.ShowBlock, Lifetime);
        _current.Show();
    }

    private static void WaitForFrame(OutputCommandBlock block)
    {
        _waiting = block;
        if (_waitForFrame is not null)
            return;
        _waitTicks = 0;
        _waitForFrame = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _waitForFrame.Tick += (_, _) => Guarded("waiting for Revit's frame", () =>
        {
            var frameUp = IsOnScreen(RevitWindowOwner.FrameOrZero());
            if (!frameUp && ++_waitTicks < 120)
                return;
            _waitForFrame?.Stop();
            _waitForFrame = null;
            var waiting = _waiting;
            _waiting = null;
            if (waiting is null)
                return;
            if (frameUp)
                Show(waiting);
            else
                Log.Information("Output toast: Revit's frame was not on screen for two minutes; {Title} is in the Output window's history",
                    waiting.Title);
        });
        _waitForFrame.Start();
    }

    private static bool IsOnScreen(IntPtr frame) => frame != IntPtr.Zero && IsWindowVisible(frame) && !IsIconic(frame);

    private static UIElement Build(OutputCommandBlock block)
    {
        var lines = OutputToastText.Lines(block);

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
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Cursor = Cursors.Arrow,
            ToolTip = "Dismiss",
        };
        AutomationProperties.SetName(close, "Dismiss");
        close.Click += (sender, _) => Guarded("dismissing", () => Window.GetWindow((DependencyObject)sender)?.Close());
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

        var hint = new TextBlock { Text = OutputToastText.Hint(lines.Count), FontSize = 11, Margin = new Thickness(0, 6, 0, 0) };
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

    /// <summary>Places the toast once the layout pass in hand is done.</summary>
    private void PlaceSoon() => Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => Guarded("placing", Place));

    /// <summary>
    /// Bottom right of Revit's frame, above its status bar, in device pixels from this window's real size and DPI. Once
    /// it moves onto a monitor of another DPI, Windows resizes it and <see cref="FrameworkElement.SizeChanged"/> places
    /// it again, so it settles inside the frame whatever the monitors' scales.
    /// </summary>
    private void Place()
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (_closed || handle == IntPtr.Zero || !GetWindowRect(handle, out var own))
            return;
        var scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        var x = Math.Max(_frame.Left, _frame.Right - (own.Right - own.Left) - SideMargin * scale);
        var y = Math.Max(_frame.Top, _frame.Bottom - (own.Bottom - own.Top) - BottomMargin * scale);
        SetWindowPos(handle, IntPtr.Zero, (int)Math.Round(x), (int)Math.Round(y), 0, 0, SwpNoSize | SwpNoZOrder | SwpNoActivate);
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
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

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
