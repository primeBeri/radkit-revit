using System;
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
/// host does not populate with dark-theme values. Likewise the title bar is NOT a WPF-UI
/// <c>FluentWindow</c> — that merges the WPF-UI ControlsDictionary at window scope and would crash
/// the Log tab's plain <see cref="ComboBox"/> controls in Revit's host. See
/// <c>.claude/rules/wpf.md</c>.</para>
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
            WindowRecovery.Surface(_instance, activate: true); // minimised included (TASK-133)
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

    /// <summary>1 while an <see cref="EnsureVisibleCore"/> is posted and has not run yet.</summary>
    private static int _ensurePosted;

    private static void EnsureVisibleCore()
    {
        if (_instance is not null && _instance.IsLoaded)
        {
            // Already open: restore it if minimised, never activate it, so Revit keeps focus (TASK-133).
            WindowRecovery.Surface(_instance, activate: false);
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
        // ---- Window chrome ----
        Title = "RAD·kit — Output & Log";
        Width = _savedWidth;
        Height = _savedHeight;
        MinWidth = 460;
        MinHeight = 320;
        ShowInTaskbar = false;
        SetResourceReference(BackgroundProperty, "RadBackgroundBrush");

        // Custom title bar (WindowChrome) so a Keep-on-top pin can sit beside maximise and close,
        // applying to both the Output and Log tabs. NOT a WPF-UI FluentWindow — that merges the
        // WPF-UI ControlsDictionary at window scope and would crash the Log tab's plain
        // ComboBoxes in Revit's WPF host (see .claude/rules/wpf-templates.md).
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
        // it back. A roll-up to the title bar is TASK-343.

        _maxButton = MakeCaptionButton(MaterialIconKind.WindowMaximize, "Maximise / Restore");
        _maxButton.Click += (_, _) =>
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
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
        _savedHeight = Height;
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _outputTabView.Detach();
        _logPane.Detach();
        _instance = null;
    }
}
