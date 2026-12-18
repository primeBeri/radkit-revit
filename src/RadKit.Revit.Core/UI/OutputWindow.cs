using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using Material.Icons;
using RadKit.Revit.Core.Output;

// Constructed entirely in code — no XAML/InitializeComponent().
// WPF resolves pack URIs only for assemblies in the default ALC.
// RadKit.Revit.Core runs in the host ALC so XAML would technically work here,
// but code-only is the established pattern across this codebase (D-01).
namespace RadKit.Revit.Core.UI;

/// <summary>
/// Floating non-modal Output &amp; Log window — one instance per Revit session.
/// </summary>
/// <remarks>
/// A thin shell that owns the window chrome only: the custom <see cref="WindowChrome"/> title bar
/// (title + keep-on-top pin + min/max/close), the hand-rolled tab strip, and the per-session
/// size/position. The two tabs' content lives in dedicated panes — <see cref="OutputTabView"/>
/// (Output: master command list + detail pane, TASK-30/31) and <see cref="LogPane"/> (Log: filter
/// bar + DataGrid, TASK-49). Each pane owns its own model subscriptions and is released via its
/// <c>Detach()</c> from <see cref="OnClosed"/>.
///
/// <para>The tab strip is hand-rolled rather than using <see cref="TabControl"/> because WPF's
/// default <c>TabItem</c> template resolves backgrounds from <c>SystemColors</c>, which Revit's WPF
/// host does not populate with dark-theme values. The title bar is custom chrome, not a WPF-UI
/// <c>FluentWindow</c>: its non-client area in Revit's owned-window host is unproven. The window takes
/// WPF-UI's controls dictionary like every Core window (TASK-375). See <c>.claude/rules/wpf.md</c>.</para>
/// </remarks>
internal sealed class OutputWindow : Window
{
    // -----------------------------------------------------------------------
    // Singleton
    // -----------------------------------------------------------------------

    private static OutputWindow? _instance;

    /// <summary>
    /// Opens the Output &amp; Log window if it is not already open, or restores the existing
    /// instance if minimised, activates it and brings it to front (TASK-133).
    /// Must be called on the UI thread.
    /// </summary>
    /// <param name="showOutputTab">
    /// When <see langword="true"/> and the window is already open, switches to the Output tab
    /// before activating.  Has no effect on a fresh open (the window always starts on the
    /// Output tab).  Pass <see langword="true"/> when surfacing an error traceback (TASK-2.2).
    /// </param>
    public static void ShowOrActivate(bool showOutputTab = false)
    {
        if (_instance is null || !_instance.IsLoaded)
        {
            var window = new OutputWindow();
            RevitWindowOwner.Apply(window, App.Current?.LastUiApplication);
            _instance = window;
            window.Show();
        }
        else
        {
            if (showOutputTab)
                _instance.SwitchTab(0);
            _instance.Surface(activate: true); // minimised or rolled up included (TASK-133, TASK-343)
        }
    }

    /// <summary>
    /// Ensures the Output window is visible when a command writes output. Creates and shows the
    /// window (on the Output tab) if it is not already open, and restores it if minimised; never
    /// steals focus from Revit. Safe to call from any thread.
    /// </summary>
    public static void EnsureVisibleForOutput()
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null) return;
        if (dispatcher.CheckAccess())
            EnsureVisibleCore();
        else if (Interlocked.Exchange(ref _ensurePosted, 1) == 0)
        {
            // One pending post at most (TASK-213): a worker writing per element would otherwise queue a
            // normal-priority post per write, ahead of input, however the write queue itself is bounded.
            dispatcher.InvokeAsync(() =>
            {
                Interlocked.Exchange(ref _ensurePosted, 0);
                EnsureVisibleCore();
            });
        }
    }

    /// <summary>
    /// Whether new output can be seen now: the window is open, in view (not minimised or rolled up) and on the Output
    /// tab. A toast adds nothing then (TASK-394). UI thread.
    /// </summary>
    internal static bool IsShowingOutput =>
        _instance is { IsLoaded: true, IsVisible: true, IsRolledUp: false } window
        && window.WindowState != WindowState.Minimized
        && window._tabContent.Child == window._outputTabContent;

    /// <summary>
    /// Opens the window, activated, on the Output tab pinned to the block with <paramref name="sequence"/>: a toast's
    /// click (TASK-394). UI thread.
    /// </summary>
    internal static void ShowBlock(long sequence)
    {
        ShowOrActivate(showOutputTab: true);
        _instance?._outputTabView.ShowBlock(sequence);
    }

    /// <summary>1 while an <see cref="EnsureVisibleCore"/> is posted and has not run yet.</summary>
    private static int _ensurePosted;

    private static void EnsureVisibleCore()
    {
        if (_instance is not null && _instance.IsLoaded)
        {
            // Already open: restore it if minimised or rolled up, never activate it, so Revit keeps focus (TASK-133).
            _instance.Surface(activate: false);
            return;
        }

        var window = new OutputWindow();
        RevitWindowOwner.Apply(window, App.Current?.LastUiApplication);
        _instance = window;
        window.SwitchTab(0);
        window.Show();
    }

    // -----------------------------------------------------------------------
    // Session-persistent size / position (cleared when Revit restarts)
    // -----------------------------------------------------------------------

    private static double _savedLeft = double.NaN;
    private static double _savedTop = double.NaN;
    private static double _savedWidth = 700;
    private static double _savedHeight = 480;

    // -----------------------------------------------------------------------
    // Pane controls
    // -----------------------------------------------------------------------

    /// <summary>The Output tab content — owns output rendering and its toolbar (TASK-30).</summary>
    private readonly OutputTabView _outputTabView;

    /// <summary>The Log tab content — owns the Log DataGrid, filter bar and its subscription (TASK-49).</summary>
    private readonly LogPane _logPane;

    // -----------------------------------------------------------------------
    // Roll-up (TASK-343): collapsed to the title bar in place, in Minimise's stead
    // -----------------------------------------------------------------------

    /// <summary>The rolled-up window's height: the 32 px title bar inside the 1 px outer border.</summary>
    internal const double RolledUpHeight = 34;

    private const double NormalMinHeight = 320;

    /// <summary>The title-bar toggle that rolls the window up and down.</summary>
    private ToggleButton? _rollToggle;

    /// <summary>The tab strip, its rule and the tab content: hidden while rolled up.</summary>
    private readonly List<UIElement> _body = [];

    /// <summary>The height to roll back down to.</summary>
    private double _unrolledHeight;

    /// <summary>True while the window shows only its title bar.</summary>
    internal bool IsRolledUp { get; private set; }

    /// <summary>
    /// Collapses the window to its title bar where it stands (a maximised one is restored first), so it stays on screen
    /// and one click away; it cannot be resized until it is rolled down.
    /// </summary>
    private void RollUp()
    {
        if (IsRolledUp) return;
        if (WindowState == WindowState.Maximized)
            WindowState = WindowState.Normal;
        _unrolledHeight = Height;
        IsRolledUp = true;
        foreach (var element in _body)
            element.Visibility = Visibility.Collapsed;
        MinHeight = 0;
        ResizeMode = ResizeMode.NoResize;
        Height = RolledUpHeight;
        SetRollGlyph();
    }

    /// <summary>Brings back the body at the height the window had before it rolled up.</summary>
    private void RollDown()
    {
        if (!IsRolledUp) return;
        IsRolledUp = false;
        foreach (var element in _body)
            element.Visibility = Visibility.Visible;
        ResizeMode = ResizeMode.CanResize;
        MinHeight = NormalMinHeight;
        Height = _unrolledHeight;
        if (_rollToggle is not null)
            _rollToggle.IsChecked = false;
        SetRollGlyph();
    }

    private void SetRollGlyph()
    {
        if (_rollToggle is null) return;
        _rollToggle.Content = DialogChrome.Icon(IsRolledUp ? MaterialIconKind.ChevronDown : MaterialIconKind.ChevronUp, 14);
        _rollToggle.ToolTip = IsRolledUp ? "Roll down" : "Roll up";
    }

    /// <summary>
    /// Makes the window visible as every path that surfaces it wants (TASK-133): rolled down, restored if minimised, and,
    /// with <paramref name="activate"/>, activated (the ribbon button, a command's traceback); without, Revit keeps focus
    /// (new output).
    /// </summary>
    internal void Surface(bool activate)
    {
        RollDown();
        WindowRecovery.Surface(this, activate);
    }

    /// <summary>The custom title bar's maximise/restore button (glyph swaps on window state).</summary>
    private Button? _maxButton;

    // -----------------------------------------------------------------------
    // Manual tab strip state
    // -----------------------------------------------------------------------

    private readonly Border _outputHeaderBorder;
    private readonly TextBlock _outputHeaderText;
    private readonly Border _logHeaderBorder;
    private readonly TextBlock _logHeaderText;
    private readonly Border _tabContent;

    private readonly UIElement _outputTabContent;
    private readonly UIElement _logTabContent;

    // -----------------------------------------------------------------------
    // Constructor (private — use ShowOrActivate)
    // -----------------------------------------------------------------------

    private OutputWindow()
    {
        WpfUiControls.Apply(this); // WPF-UI's look for every control below (TASK-375)

        // ---- Window chrome ----
        Title = "RAD·kit — Output & Log";
        Width = _savedWidth;
        Height = _savedHeight;
        MinWidth = 460;
        MinHeight = NormalMinHeight;
        ShowInTaskbar = false;
        SetResourceReference(BackgroundProperty, "RadBackgroundBrush");

        // Custom title bar (WindowChrome) so a Keep-on-top pin can sit beside maximise and close,
        // applying to both the Output and Log tabs (see .claude/rules/wpf.md).
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.CanResize;
        WindowChrome.SetWindowChrome(this, new WindowChrome
        {
            CaptionHeight = 32,
            ResizeBorderThickness = new Thickness(6),
            CornerRadius = new CornerRadius(0),
            GlassFrameThickness = new Thickness(0),
            UseAeroCaptionButtons = false,
        });

        if (!double.IsNaN(_savedLeft) && !double.IsNaN(_savedTop))
        {
            Left = _savedLeft;
            Top = _savedTop;
        }

        // ---- Outer border ----
        var outerBorder = new Border { BorderThickness = new Thickness(1) };
        outerBorder.SetResourceReference(Border.BorderBrushProperty, "RadBorderBrush");

        // ---- Build tab content first ----
        // Each pane self-prefills from the buffered model and subscribes for its own lifetime,
        // releasing via Detach() from OnClosed (never Unloaded — SwitchTab removes the inactive
        // pane from the visual tree, which would fire Unloaded on every tab switch).
        _outputTabContent = _outputTabView = new OutputTabView();
        _logTabContent = _logPane = new LogPane();

        // ---- Manual tab strip ----
        _outputHeaderBorder = MakeTabHeader("Output", active: true, out _outputHeaderText);
        _logHeaderBorder = MakeTabHeader("Log", active: false, out _logHeaderText);

        _outputHeaderBorder.MouseLeftButtonDown += (_, _) => SwitchTab(0);
        _logHeaderBorder.MouseLeftButtonDown += (_, _) => SwitchTab(1);

        var tabStrip = new StackPanel { Orientation = Orientation.Horizontal };
        tabStrip.SetResourceReference(StackPanel.BackgroundProperty, "RadBackgroundBrush");
        tabStrip.Children.Add(_outputHeaderBorder);
        tabStrip.Children.Add(_logHeaderBorder);

        var stripSep = new Border { Height = 1 };
        stripSep.SetResourceReference(Border.BackgroundProperty, "RadBorderBrush");

        _tabContent = new Border();
        _tabContent.SetResourceReference(Border.BackgroundProperty, "RadBackgroundBrush");
        _tabContent.Child = _outputTabContent;

        var mainDock = new DockPanel { LastChildFill = true };
        var titleBar = BuildTitleBar();
        DockPanel.SetDock(titleBar, Dock.Top);
        mainDock.Children.Add(titleBar);
        DockPanel.SetDock(tabStrip, Dock.Top);
        mainDock.Children.Add(tabStrip);
        DockPanel.SetDock(stripSep, Dock.Top);
        mainDock.Children.Add(stripSep);
        mainDock.Children.Add(_tabContent);
        _body.AddRange([tabStrip, stripSep, _tabContent]);

        outerBorder.Child = mainDock;
        Content = outerBorder;

        // WindowChrome maximises over the work area but content can overflow by the resize border;
        // inset the root when maximised, and swap the maximise/restore glyph.
        StateChanged += (_, _) =>
        {
            outerBorder.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
            if (_maxButton is not null)
                _maxButton.Content = DialogChrome.Icon(
                    WindowState == WindowState.Maximized ? MaterialIconKind.WindowRestore : MaterialIconKind.WindowMaximize, 14);
        };

        // ---- Persist bounds within this session ----
        LocationChanged += (_, _) => SaveBounds();
        SizeChanged += (_, _) => SaveBounds();

        Closed += OnClosed;
    }

    // -----------------------------------------------------------------------
    // Custom title bar (WindowChrome) — title + Keep-on-top pin + min/max/close
    // -----------------------------------------------------------------------

    private FrameworkElement BuildTitleBar()
    {
        var grid = new Grid { Height = 32 };
        grid.SetResourceReference(Panel.BackgroundProperty, "RadBackgroundBrush");
        grid.ColumnDefinitions.Add(new ColumnDefinition());                                  // title fills
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });        // caption buttons

        var title = new TextBlock
        {
            Text = "RAD·kit — Output & Log",
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(10, 0, 0, 0),
            FontWeight = FontWeights.SemiBold,
        };
        title.SetResourceReference(TextBlock.ForegroundProperty, "RadForegroundBrush");
        Grid.SetColumn(title, 0);
        grid.Children.Add(title);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        Grid.SetColumn(buttons, 1);

        // Keep-on-top pin — applies to the whole window (both Output and Log tabs).
        // Two-state icon: Pin when keeping on top, PinOff when not.
        var pin = MakeCaptionToggle(MaterialIconKind.PinOff, "Keep window on top");
        pin.Checked += (_, _) => { Topmost = true; pin.Content = DialogChrome.Icon(MaterialIconKind.Pin, 14); };
        pin.Unchecked += (_, _) => { Topmost = false; pin.Content = DialogChrome.Icon(MaterialIconKind.PinOff, 14); };
        buttons.Children.Add(pin);

        // No Minimise button (TASK-133, owner decision A): an owned tool window with no taskbar entry is easily lost
        // once minimised, and Revit's own modeless palettes don't minimise. Win+Down still can; WindowRecovery brings
        // it back. The roll-up below takes its place (TASK-343).

        // Roll-up (TASK-343) where Minimise was: the window stays where it is, down to its title bar.
        _rollToggle = MakeCaptionToggle(MaterialIconKind.ChevronUp, "Roll up");
        System.Windows.Automation.AutomationProperties.SetName(_rollToggle, "Roll up");
        _rollToggle.Checked += (_, _) => RollUp();
        _rollToggle.Unchecked += (_, _) => RollDown();
        buttons.Children.Add(_rollToggle);

        _maxButton = MakeCaptionButton(MaterialIconKind.WindowMaximize, "Maximise / Restore");
        _maxButton.Click += (_, _) =>
        {
            RollDown(); // a rolled-up window maximises to its whole self
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        };
        buttons.Children.Add(_maxButton);

        var close = MakeCaptionButton(MaterialIconKind.WindowClose, "Close", isClose: true);
        close.Click += (_, _) => Close();
        buttons.Children.Add(close);

        grid.Children.Add(buttons);
        return grid;
    }

    private static Button MakeCaptionButton(MaterialIconKind kind, string tip, bool isClose = false)
    {
        var btn = new Button
        {
            Width = 44,
            Height = 32,
            ToolTip = tip,
            Focusable = false,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Content = DialogChrome.Icon(kind, 14),
            Template = CaptionControlTemplate(typeof(Button), isClose),
        };
        WindowChrome.SetIsHitTestVisibleInChrome(btn, true);
        return btn;
    }

    private static ToggleButton MakeCaptionToggle(MaterialIconKind kind, string tip)
    {
        var tgl = new ToggleButton
        {
            Width = 44,
            Height = 32,
            ToolTip = tip,
            Focusable = false,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Content = DialogChrome.Icon(kind, 14),
            Template = CaptionControlTemplate(typeof(ToggleButton), isClose: false),
        };
        WindowChrome.SetIsHitTestVisibleInChrome(tgl, true);
        return tgl;
    }

    /// <summary>
    /// Code-built caption-button template: a Border + centred ContentPresenter with a themed
    /// hover (red for the close button). State of the pin toggle is shown by its icon, not a
    /// background tint (an accent fill had poor icon contrast in light mode).
    /// </summary>
    private static ControlTemplate CaptionControlTemplate(Type targetType, bool isClose)
    {
        var border = new FrameworkElementFactory(typeof(Border)) { Name = "bg" };
        border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        var cp = new FrameworkElementFactory(typeof(ContentPresenter));
        cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        border.AppendChild(cp);

        var template = new ControlTemplate(targetType) { VisualTree = border };

        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        object hoverBrush = isClose
            ? new SolidColorBrush(Color.FromRgb(0xC4, 0x2B, 0x1C))
            : new DynamicResourceExtension("RadBorderBrush");
        hover.Setters.Add(new Setter(Border.BackgroundProperty, hoverBrush, "bg"));
        template.Triggers.Add(hover);

        return template;
    }

    // -----------------------------------------------------------------------
    // Manual tab strip helpers
    // -----------------------------------------------------------------------

    private static Border MakeTabHeader(string text, bool active, out TextBlock tb)
    {
        var border = new Border
        {
            Padding = new Thickness(14, 7, 14, 7),
            Margin = new Thickness(0, 0, 2, 0),
            Cursor = Cursors.Hand,
            BorderThickness = active ? new Thickness(0, 0, 0, 2) : new Thickness(0),
        };
        border.SetResourceReference(Border.BackgroundProperty, "RadBackgroundBrush");
        border.SetResourceReference(Border.BorderBrushProperty, "RadAccentBrush");

        tb = new TextBlock
        {
            Text = text,
            FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal,
        };
        tb.SetResourceReference(TextBlock.ForegroundProperty, "RadForegroundBrush");
        border.Child = tb;
        return border;
    }

    private void SwitchTab(int index)
    {
        _outputHeaderBorder.BorderThickness = index == 0 ? new Thickness(0, 0, 0, 2) : new Thickness(0);
        _outputHeaderText.FontWeight = index == 0 ? FontWeights.SemiBold : FontWeights.Normal;
        _logHeaderBorder.BorderThickness = index == 1 ? new Thickness(0, 0, 0, 2) : new Thickness(0);
        _logHeaderText.FontWeight = index == 1 ? FontWeights.SemiBold : FontWeights.Normal;

        _tabContent.Child = index == 0 ? _outputTabContent : _logTabContent;
    }

    // The Output tab content lives in OutputTabView (master list + OutputPane, TASK-30/31) and the
    // Log tab content in LogPane (TASK-49); the window just hosts them. The shared WPF-UI toolbar
    // button factory and the dark-mode ComboBox template live in DialogChrome, reused by both panes.

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    private void SaveBounds()
    {
        _savedLeft = Left;
        _savedTop = Top;
        _savedWidth = Width;
        if (!IsRolledUp)
            _savedHeight = Height; // a window reopened this session comes back at its rolled-down height
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _outputTabView.Detach();
        _logPane.Detach();
        _instance = null;
    }
}
