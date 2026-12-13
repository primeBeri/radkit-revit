using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using RadKit.Revit.Core.Logging;
using RadKit.Revit.Core.Output;
using RadKit.Revit.SDK;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// The Log tab content — a plain <see cref="DataGrid"/> bound via <see cref="ICollectionView"/>
/// over the <see cref="OutputState.LogEntries"/> ring buffer, plus its filter bar (level / text /
/// module / command), severity-badge column, auto-scroll coalescing, and Open-Log-File button.
/// Extracted from <see cref="OutputWindow"/> (TASK-49) to finish the Phase 3 god-object
/// decomposition, mirroring the earlier <see cref="OutputPane"/> extraction (TASK-30).
/// </summary>
/// <remarks>
/// Constructed entirely in code (no XAML), like every RAD·kit window. Unlike <see cref="OutputPane"/>
/// — whose <see cref="OutputHistory"/> subscriptions are owned by <see cref="OutputTabView"/> — this
/// pane owns its <see cref="OutputState.LogEntries"/> subscription <b>directly</b>, so
/// <see cref="Detach"/> actually unsubscribes.
///
/// <para><b>Unsubscribe via <see cref="Detach"/> from <see cref="OutputWindow.OnClosed"/>, never
/// <c>Unloaded</c>.</b> <see cref="OutputWindow.SwitchTab"/> swaps the tab-content host's child, so
/// the inactive pane is removed from the visual tree and <c>Unloaded</c> fires on every tab switch —
/// releasing there would silently stop capturing log entries while the Output tab is shown. The pane
/// keeps its subscription for the whole window lifetime. Same rule as <see cref="OutputPane"/>.</para>
///
/// <para>Plain WPF controls are used (not WPF-UI derived types): merging the WPF-UI
/// ControlsDictionary at pane/window scope applies implicit styles to ALL standard WPF controls and
/// crashes the filter <see cref="ComboBox"/>/<see cref="TextBox"/> templates in Revit's WPF host.
/// The grid is themed via <see cref="ApplyDataGridThemeOptionB"/> (TASK-1.12). See
/// <c>.claude/rules/wpf-templates.md</c> for the full gotcha.</para>
/// </remarks>
internal sealed class LogPane : DockPanel
{
    // -----------------------------------------------------------------------
    // Severity badge brushes (frozen literals — theme-independent)
    // See .claude/rules/wpf.md for rationale: badge colours are content-level,
    // not Rad*Brush keys and not ControlAppearance.
    // -----------------------------------------------------------------------

    private static readonly SolidColorBrush _brushVrb = MakeFrozenBrush(0x9E, 0x9E, 0x9E); // grey
    private static readonly SolidColorBrush _brushDbg = MakeFrozenBrush(0xB0, 0xBE, 0xC5); // silver
    private static readonly SolidColorBrush _brushInf = MakeFrozenBrush(0x4C, 0x8B, 0xF5); // blue
    private static readonly SolidColorBrush _brushWrn = MakeFrozenBrush(0xFF, 0xA7, 0x26); // orange/amber
    private static readonly SolidColorBrush _brushErr = MakeFrozenBrush(0xEF, 0x53, 0x50); // red
    private static readonly SolidColorBrush _brushFat = MakeFrozenBrush(0xFF, 0x17, 0x44); // bright red

    private static SolidColorBrush MakeFrozenBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    // -----------------------------------------------------------------------
    // Log filter state
    // -----------------------------------------------------------------------

    /// <summary>What shows, and the module and command choices offered (TASK-198: tested headless).</summary>
    private readonly LogFilterModel _filter = new();

    /// <summary>Module filter ComboBox — "All" at index 0, then distinct module IDs.</summary>
    private ComboBox _logModuleCombo = null!;
    /// <summary>Command filter ComboBox — "All" at index 0, then distinct command names.</summary>
    private ComboBox _logCommandCombo = null!;

    // -----------------------------------------------------------------------
    // Log pane DataGrid
    // -----------------------------------------------------------------------

    /// <summary>DataGrid for the Log pane. Bound via <see cref="_logView"/>.</summary>
    private DataGrid _logGrid = null!;

    /// <summary>Filtered view over <see cref="OutputState.LogEntries"/> for the DataGrid.</summary>
    private ICollectionView _logView = null!;

    /// <summary>
    /// True while an auto-scroll-to-newest callback is already queued on the dispatcher.
    /// Coalesces bursts of appends into a single scroll so a flood of log entries cannot
    /// saturate the dispatcher and "stick" the grid to the bottom. See
    /// <see cref="QueueScrollLogToNewest"/>.
    /// </summary>
    private bool _logScrollQueued;

    /// <summary>
    /// TASK-134: the text filter refreshes the whole view, so it waits for typing to pause (Enter
    /// applies it at once); the combos stay immediate. Stopped in <see cref="Detach"/>.
    /// </summary>
    private readonly Debouncer _textFilterDebounce;

    /// <summary>Quiet period before the text filter applies (TASK-134).</summary>
    private static readonly TimeSpan TextFilterDelay = TimeSpan.FromMilliseconds(350);

    // -----------------------------------------------------------------------
    // Construction
    // -----------------------------------------------------------------------

    public LogPane()
    {
        LastChildFill = true;
        _textFilterDebounce = new Debouncer(TextFilterDelay, PopulateLogPane);

        // Top row: filter controls (star column) + Open Log File button (auto column).
        // Grid keeps the WPF-UI button and the plain ComboBox/TextBox controls in
        // separate columns — cleaner than DockPanel nesting.
        var topRow = new Grid { Margin = new Thickness(8, 8, 8, 4) };
        SetDock(topRow, Dock.Top);
        topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        // Filter bar — fills the left column.
        var filterBar = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
        };
        Grid.SetColumn(filterBar, 0);
        topRow.Children.Add(filterBar);

        // Action buttons — right column. A horizontal stack so DEBUG builds can add
        // developer tools (e.g. the demo-log generator) without disturbing the Release
        // layout, which holds only the Open Log File button.
        var rightButtons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
        };
        Grid.SetColumn(rightButtons, 1);
        topRow.Children.Add(rightButtons);

#if DEBUG
        // DEBUG-only developer aid: floods the Log pane with synthetic entries to exercise
        // the ring buffer, filter combos, and auto-scroll. Compiled out of Release builds.
        var genBtn = DialogChrome.MakeToolbarButton("Generate 1000 (debug)", minWidth: 140);
        genBtn.Click += (_, _) => GenerateDemoLogEntries(1000);
        rightButtons.Children.Add(genBtn);
#endif

        // Open Log File button (TASK-1.9).
        var openLogBtn = DialogChrome.MakeToolbarButton("Open Log File", minWidth: 96);
        openLogBtn.Margin = new Thickness(8, 0, 0, 0);
        openLogBtn.VerticalAlignment = VerticalAlignment.Center;
        openLogBtn.Click += (_, _) => OpenLogFileClicked();
        rightButtons.Children.Add(openLogBtn);

        Children.Add(topRow);

        // Filter controls (plain WPF — no WPF-UI here; see .claude/rules/wpf.md Pattern B).
        var levelLabel = new TextBlock
        {
            Text = "Level:",
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 4, 0),
        };
        levelLabel.SetResourceReference(TextBlock.ForegroundProperty, "RadForegroundBrush");

        var levelCombo = new ComboBox { Width = 124, Margin = new Thickness(0, 0, 12, 0) };
        DialogChrome.ApplyComboBoxTheme(levelCombo);
        foreach (var choice in LogFilterModel.LevelChoices)
            levelCombo.Items.Add(choice);
        levelCombo.SelectedIndex = 0;
        levelCombo.SelectionChanged += (_, _) =>
        {
            _filter.MinLevel = LogFilterModel.LevelAt(levelCombo.SelectedIndex);
            PopulateLogPane();
        };

        var textLabel = new TextBlock
        {
            Text = "Filter:",
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 4, 0),
        };
        textLabel.SetResourceReference(TextBlock.ForegroundProperty, "RadForegroundBrush");

        var textBox = new TextBox { Width = 180, VerticalAlignment = VerticalAlignment.Center };
        textBox.SetResourceReference(Control.ForegroundProperty, "RadForegroundBrush");
        textBox.SetResourceReference(Control.BackgroundProperty, "RadBackgroundBrush");
        textBox.SetResourceReference(Control.BorderBrushProperty, "RadBorderBrush");
        textBox.TextChanged += (_, _) =>
        {
            _filter.Text = textBox.Text;
            _textFilterDebounce.Trigger();
        };
        textBox.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter)
                return;
            _textFilterDebounce.Flush();
            e.Handled = true;
        };

        var moduleLabel = new TextBlock
        {
            Text = "Module:",
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 4, 0),
        };
        moduleLabel.SetResourceReference(TextBlock.ForegroundProperty, "RadForegroundBrush");

        _logModuleCombo = new ComboBox { Width = 120, Margin = new Thickness(0, 0, 12, 0) };
        DialogChrome.ApplyComboBoxTheme(_logModuleCombo);
        _logModuleCombo.Items.Add("All");
        _logModuleCombo.SelectedIndex = 0;
        _logModuleCombo.SelectionChanged += (_, _) =>
        {
            _filter.SelectModule(_logModuleCombo.SelectedIndex);
            PopulateLogPane();
        };

        var commandLabel = new TextBlock
        {
            Text = "Command:",
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 4, 0),
        };
        commandLabel.SetResourceReference(TextBlock.ForegroundProperty, "RadForegroundBrush");

        _logCommandCombo = new ComboBox { Width = 120 };
        DialogChrome.ApplyComboBoxTheme(_logCommandCombo);
        _logCommandCombo.Items.Add("All");
        _logCommandCombo.SelectedIndex = 0;
        _logCommandCombo.SelectionChanged += (_, _) =>
        {
            _filter.SelectCommand(_logCommandCombo.SelectedIndex);
            PopulateLogPane();
        };

        filterBar.Children.Add(levelLabel);
        filterBar.Children.Add(levelCombo);
        filterBar.Children.Add(textLabel);
        filterBar.Children.Add(textBox);
        filterBar.Children.Add(moduleLabel);
        filterBar.Children.Add(_logModuleCombo);
        filterBar.Children.Add(commandLabel);
        filterBar.Children.Add(_logCommandCombo);

        var sep = new Border { Height = 1 };
        sep.SetResourceReference(Border.BackgroundProperty, "RadBorderBrush");
        SetDock(sep, Dock.Top);
        Children.Add(sep);

        _logGrid = BuildLogDataGrid();
        Children.Add(_logGrid);

        // ---- Pre-fill from buffered entries, then subscribe for the pane lifetime ----
        RefreshLogFilterChoices();
        PopulateLogPane();
        OutputState.Instance.LogEntries.CollectionChanged += OnLogEntriesChanged;
    }

    /// <summary>
    /// Releases the <see cref="OutputState.LogEntries"/> subscription. Called from
    /// <see cref="OutputWindow.OnClosed"/> — <b>never</b> from <c>Unloaded</c>, which fires on every
    /// tab switch (see the class remarks).
    /// </summary>
    public void Detach()
    {
        OutputState.Instance.LogEntries.CollectionChanged -= OnLogEntriesChanged;
        _textFilterDebounce.Stop();
    }

#if DEBUG
    // Synthetic sources cycled through so the Module/Command filter combos populate
    // with several distinct values when demo entries are generated.
    private static readonly string[] _demoModules =
        { "Core", "acme.roomsync", "acme.sheettools", "acme.qa" };
    private static readonly string[] _demoCommands =
        { "", "SyncRooms", "RenumberSheets", "ValidateModel", "ExportSchedule" };

    /// <summary>
    /// DEBUG-only developer aid. Appends <paramref name="count"/> synthetic
    /// <see cref="LogEntry"/> rows spread across several modules, commands, and severity
    /// levels to exercise the Log pane's ring buffer, filters, and auto-scroll under a
    /// burst. Wired to the "Generate 1000 (debug)" toolbar button in the constructor.
    /// Not compiled into Release builds.
    /// </summary>
    private static void GenerateDemoLogEntries(int count)
    {
        var now = DateTimeOffset.Now;
        for (var i = 0; i < count; i++)
        {
            var level = (RadKitLogLevel)(i % 6);                  // Verbose..Fatal
            var module = _demoModules[i % _demoModules.Length];
            var command = _demoCommands[i % _demoCommands.Length];
            OutputState.Instance.AppendLog(new LogEntry(
                now.AddMilliseconds(i),
                level,
                module,
                command,
                $"Demo log entry #{i + 1} of {count} — synthetic {level} message for UI testing."));
        }
    }
#endif

    // -----------------------------------------------------------------------
    // Log pane DataGrid factory (TASK-1.12 spike)
    // -----------------------------------------------------------------------

    /// <summary>
    /// Builds the <see cref="DataGrid"/>-based Log pane and wires its <see cref="ICollectionView"/>
    /// filter. Called from the constructor.
    /// Uses a plain <see cref="DataGrid"/> themed via <see cref="ApplyDataGridThemeOptionB"/>.
    /// <see cref="Wpf.Ui.Controls.DataGrid"/> was tested (TASK-1.12) and is not viable — its
    /// internal templates use <c>StaticResource</c> for WPF-UI brush keys, which crash on
    /// first measure in Revit's WPF host (<c>0xe0434352</c>). See <c>.claude/rules/wpf-templates.md</c>.
    /// </summary>
    private DataGrid BuildLogDataGrid()
    {
        var grid = new DataGrid();

        grid.AutoGenerateColumns = false;
        grid.CanUserAddRows = false;
        grid.CanUserDeleteRows = false;
        grid.CanUserReorderColumns = false;
        grid.IsReadOnly = true;
        grid.SelectionMode = DataGridSelectionMode.Extended;
        grid.SelectionUnit = DataGridSelectionUnit.FullRow;
        grid.HeadersVisibility = DataGridHeadersVisibility.Column;
        grid.GridLinesVisibility = DataGridGridLinesVisibility.None;
        grid.CanUserSortColumns = true;
        grid.EnableRowVirtualization = true;
        grid.EnableColumnVirtualization = false;
        grid.FontFamily = new FontFamily("Consolas");
        VirtualizingPanel.SetIsVirtualizing(grid, true);
        VirtualizingPanel.SetVirtualizationMode(grid, VirtualizationMode.Recycling);
        ScrollViewer.SetCanContentScroll(grid, true);

        // Columns: Time | Lvl | Module | Command | Message
        grid.Columns.Add(new DataGridTextColumn
        {
            Header = "Time",
            Binding = new Binding(nameof(LogEntry.Timestamp)) { StringFormat = "HH:mm:ss" },
            Width = new DataGridLength(65),
            MinWidth = ColumnMinWidth,
        });
        grid.Columns.Add(BuildLevelColumn());
        grid.Columns.Add(new DataGridTextColumn
        {
            Header = "Module",
            Binding = new Binding(nameof(LogEntry.ModuleId)),
            Width = new DataGridLength(140),
            MinWidth = ColumnMinWidth,
        });
        grid.Columns.Add(new DataGridTextColumn
        {
            Header = "Command",
            Binding = new Binding(nameof(LogEntry.CommandName)),
            Width = new DataGridLength(110),
            MinWidth = ColumnMinWidth,
        });
        grid.Columns.Add(new DataGridTextColumn
        {
            Header = "Message",
            Binding = new Binding(nameof(LogEntry.Message)),
            Width = new DataGridLength(1, DataGridLengthUnitType.Star),
            MinWidth = MessageColumnMinWidth, // stays the fill column; can't be squeezed away
        });

        ApplyDataGridThemeOptionB(grid);

        // Bind via ICollectionView so the filter is live and incremental.
        // The ListCollectionView auto-tracks ObservableCollection changes — no Refresh() on
        // new entries. Refresh() is called only when filter state changes (via PopulateLogPane).
        var cvs = new CollectionViewSource { Source = OutputState.Instance.LogEntries };
        _logView = cvs.View;
        _logView.Filter = o => _filter.Passes((LogEntry)o);
        grid.ItemsSource = _logView;

        return grid;
    }

    /// <summary>
    /// Builds the <see cref="DataGridTemplateColumn"/> for the severity badge.
    /// Uses <see cref="FrameworkElementFactory"/> to bind badge text and frozen foreground brush
    /// per row via the existing <see cref="LevelBadge"/> and <see cref="LevelBrush"/> helpers.
    /// <see cref="DataGridColumn.SortMemberPath"/> sorts by numeric enum value, not badge string.
    /// </summary>
    private static DataGridTemplateColumn BuildLevelColumn()
    {
        var factory = new FrameworkElementFactory(typeof(TextBlock));
        factory.SetBinding(TextBlock.TextProperty,
            new Binding(nameof(LogEntry.Level)) { Converter = LevelBadgeConverter.Instance });
        factory.SetBinding(TextBlock.ForegroundProperty,
            new Binding(nameof(LogEntry.Level)) { Converter = LevelBrushConverter.Instance });
        factory.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
        factory.SetValue(TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        factory.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);

        return new DataGridTemplateColumn
        {
            Header = "Lvl",
            Width = new DataGridLength(44),
            MinWidth = ColumnMinWidth,
            CellTemplate = new DataTemplate { VisualTree = factory },
            SortMemberPath = nameof(LogEntry.Level),
        };
    }

    /// <summary>
    /// Themes a plain <see cref="DataGrid"/> using <c>Rad*Brush</c> keys (Option B).
    /// <see cref="Setter"/> values use <see cref="DynamicResourceExtension"/> so brushes
    /// repaint automatically when the app-scope RadKit theme dictionary is swapped on toggle.
    /// Must NOT call <see cref="ThemeManager.ApplyWpfUiControls"/> — the Log tab's
    /// <see cref="ComboBox"/>/<see cref="TextBox"/> controls crash under WPF-UI implicit styles.
    /// Accepted partial chrome: system selection highlight, default sort glyph.
    /// See <c>.claude/rules/wpf-templates.md</c>.
    /// </summary>
    private static void ApplyDataGridThemeOptionB(DataGrid grid)
    {
        grid.SetResourceReference(Control.BackgroundProperty, "RadBackgroundBrush");
        grid.SetResourceReference(Control.ForegroundProperty, "RadForegroundBrush");
        grid.SetResourceReference(Control.BorderBrushProperty, "RadBorderBrush");
        grid.SetResourceReference(DataGrid.RowBackgroundProperty, "RadBackgroundBrush");
        grid.SetResourceReference(DataGrid.AlternatingRowBackgroundProperty, "RadBackgroundBrush");
        grid.SetResourceReference(DataGrid.HorizontalGridLinesBrushProperty, "RadBorderBrush");
        grid.BorderThickness = new Thickness(0);
        grid.RowHeaderWidth = 0;

        // ColumnHeaderStyle includes a full ControlTemplate (BuildColumnHeaderTemplate) so that
        // the sort indicator (▲/▼) renders correctly in the themed dark/light background.
        // Without an explicit Template, the default Aero2 template's sort arrow fill (#444) is
        // invisible on our dark RadBackgroundBrush (#2D2D2D). See .claude/rules/wpf-templates.md.
        var headerStyle = new Style(typeof(DataGridColumnHeader));
        headerStyle.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("RadBackgroundBrush")));
        headerStyle.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("RadForegroundBrush")));
        headerStyle.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("RadBorderBrush")));
        headerStyle.Setters.Add(new Setter(TextElement.FontWeightProperty, FontWeights.SemiBold));
        headerStyle.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.Hand));
        headerStyle.Setters.Add(new Setter(Control.TemplateProperty, BuildColumnHeaderTemplate()));
        grid.ColumnHeaderStyle = headerStyle;

        var cellStyle = new Style(typeof(DataGridCell));
        cellStyle.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("RadBackgroundBrush")));
        cellStyle.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("RadForegroundBrush")));
        cellStyle.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
        cellStyle.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(0)));
        grid.CellStyle = cellStyle;

        var rowStyle = new Style(typeof(DataGridRow));
        rowStyle.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("RadBackgroundBrush")));
        grid.RowStyle = rowStyle;
    }

    /// <summary>
    /// Builds a <see cref="ControlTemplate"/> for <see cref="DataGridColumnHeader"/> that renders
    /// a theme-aware sort indicator (▲/▼) via <see cref="Trigger"/>s on
    /// <see cref="DataGridColumnHeader.SortDirectionProperty"/>.
    /// The default Aero2 template's sort arrow uses a hardcoded dark fill (#444) that is invisible
    /// on <c>RadBackgroundBrush</c> (#2D2D2D) in dark mode — this template uses
    /// <c>TemplateBinding Foreground</c> for the indicator so it always contrasts correctly.
    /// </summary>
    internal static ControlTemplate BuildColumnHeaderTemplate()
    {
        // Root border — carries the bottom-edge divider line.
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BorderThicknessProperty, new Thickness(0, 0, 0, 1));
        border.SetValue(Border.SnapsToDevicePixelsProperty, true);
        border.SetBinding(Border.BackgroundProperty,
            new Binding
            {
                RelativeSource = RelativeSource.TemplatedParent,
                Path = new PropertyPath(Control.BackgroundProperty)
            });
        border.SetBinding(Border.BorderBrushProperty,
            new Binding
            {
                RelativeSource = RelativeSource.TemplatedParent,
                Path = new PropertyPath(Control.BorderBrushProperty)
            });

        // DockPanel: sort-arrow TextBlock docked right; ContentPresenter fills the rest.
        var dock = new FrameworkElementFactory(typeof(DockPanel));
        dock.SetValue(FrameworkElement.MarginProperty, new Thickness(6, 2, 4, 2));

        var arrow = new FrameworkElementFactory(typeof(TextBlock));
        arrow.Name = "SortArrow";
        arrow.SetValue(DockPanel.DockProperty, Dock.Right);
        arrow.SetValue(TextBlock.FontSizeProperty, 9.0);
        arrow.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        arrow.SetValue(FrameworkElement.MarginProperty, new Thickness(2, 0, 0, 0));
        arrow.SetValue(TextBlock.VisibilityProperty, Visibility.Collapsed);
        arrow.SetBinding(TextBlock.ForegroundProperty,
            new Binding
            {
                RelativeSource = RelativeSource.TemplatedParent,
                Path = new PropertyPath(Control.ForegroundProperty)
            });

        var content = new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        content.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);

        dock.AppendChild(arrow);
        dock.AppendChild(content);
        border.AppendChild(dock);

        // TASK-135: DataGridColumnHeader resizes columns only through these two named Thumb parts
        // (it hooks their drag events in OnApplyTemplate). Replacing the Aero2 template dropped them,
        // so no column could be resized. Transparent strips over the header's edges, above the border.
        var root = new FrameworkElementFactory(typeof(Grid));
        root.AppendChild(border);
        root.AppendChild(BuildHeaderGripper("PART_LeftHeaderGripper", HorizontalAlignment.Left));
        root.AppendChild(BuildHeaderGripper("PART_RightHeaderGripper", HorizontalAlignment.Right));

        var template = new ControlTemplate(typeof(DataGridColumnHeader));
        template.VisualTree = root;

        // Show ▲ when the column is sorted ascending.
        var ascTrigger = new Trigger
        {
            Property = DataGridColumnHeader.SortDirectionProperty,
            Value = ListSortDirection.Ascending,
        };
        ascTrigger.Setters.Add(new Setter(TextBlock.VisibilityProperty, Visibility.Visible, "SortArrow"));
        ascTrigger.Setters.Add(new Setter(TextBlock.TextProperty, "▲", "SortArrow"));
        template.Triggers.Add(ascTrigger);

        // Show ▼ when the column is sorted descending.
        var descTrigger = new Trigger
        {
            Property = DataGridColumnHeader.SortDirectionProperty,
            Value = ListSortDirection.Descending,
        };
        descTrigger.Setters.Add(new Setter(TextBlock.VisibilityProperty, Visibility.Visible, "SortArrow"));
        descTrigger.Setters.Add(new Setter(TextBlock.TextProperty, "▼", "SortArrow"));
        template.Triggers.Add(descTrigger);

        return template;
    }

    /// <summary>Minimum width for the fixed Log columns, so a drag cannot hide one (TASK-135).</summary>
    private const double ColumnMinWidth = 32;

    /// <summary>Minimum width for the Message fill column (TASK-135).</summary>
    private const double MessageColumnMinWidth = 120;

    /// <summary>
    /// A transparent, 8 px <see cref="Thumb"/> on one edge of a column header with a resize cursor.
    /// The template is code-built (no <c>StaticResource</c>), so it needs a template of its own: a
    /// plain Border, or the default Aero2 thumb chrome would paint over the themed header.
    /// </summary>
    private static FrameworkElementFactory BuildHeaderGripper(string name, HorizontalAlignment edge)
    {
        var thumbVisual = new FrameworkElementFactory(typeof(Border));
        thumbVisual.SetValue(Border.BackgroundProperty, Brushes.Transparent);

        var thumb = new FrameworkElementFactory(typeof(Thumb));
        thumb.Name = name;
        thumb.SetValue(FrameworkElement.WidthProperty, 8.0);
        thumb.SetValue(FrameworkElement.HorizontalAlignmentProperty, edge);
        thumb.SetValue(FrameworkElement.CursorProperty, Cursors.SizeWE);
        thumb.SetValue(Control.TemplateProperty, new ControlTemplate(typeof(Thumb)) { VisualTree = thumbVisual });
        return thumb;
    }

    // -----------------------------------------------------------------------
    // Collection-changed handler
    // -----------------------------------------------------------------------

    private void OnLogEntriesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add && e.NewItems is not null)
            RefreshLogFilterChoices(e.NewItems.OfType<LogEntry>());
        else
            RefreshLogFilterChoices();   // Reset/Remove (ring-buffer eviction): full reconcile

        // The ICollectionView auto-tracks ObservableCollection changes — no full rebuild needed.
        QueueScrollLogToNewest();
    }

    /// <summary>
    /// Scrolls the Log grid to the newest row, coalescing bursts. A rapid burst of appends
    /// (a module logging in a loop, or the debug demo generator) raises many CollectionChanged
    /// events in quick succession. Enqueuing a ScrollIntoView per event floods the dispatcher
    /// with background callbacks that each yank the grid to the bottom, so the view "sticks" to
    /// the end and fights user scrolling until the queue drains. Keeping at most one pending
    /// callback collapses the whole burst into a single scroll to the newest buffered row when
    /// it finally runs; reading the buffer's last entry by index (rather than materialising the
    /// filtered view) keeps the callback O(1) per plan 005. ScrollIntoView no-ops when that
    /// entry is filtered out of the current view.
    /// </summary>
    private void QueueScrollLogToNewest()
    {
        if (_logScrollQueued) return;
        _logScrollQueued = true;

        Dispatcher.InvokeAsync(() =>
        {
            _logScrollQueued = false;
            var entries = OutputState.Instance.LogEntries;
            if (entries.Count > 0) _logGrid.ScrollIntoView(entries[entries.Count - 1]);
        }, DispatcherPriority.Background);
    }

    // -----------------------------------------------------------------------
    // Filtering
    // -----------------------------------------------------------------------

    private void PopulateLogPane()
    {
        // Re-evaluate the ICollectionView filter predicate across all buffered entries.
        _logView.Refresh();
    }

    private static string LevelBadge(RadKitLogLevel level) => level switch
    {
        RadKitLogLevel.Verbose => "VRB",
        RadKitLogLevel.Debug => "DBG",
        RadKitLogLevel.Information => "INF",
        RadKitLogLevel.Warning => "WRN",
        RadKitLogLevel.Error => "ERR",
        RadKitLogLevel.Fatal => "FAT",
        _ => "???",
    };

    private static SolidColorBrush LevelBrush(RadKitLogLevel level) => level switch
    {
        RadKitLogLevel.Verbose => _brushVrb,
        RadKitLogLevel.Debug => _brushDbg,
        RadKitLogLevel.Information => _brushInf,
        RadKitLogLevel.Warning => _brushWrn,
        RadKitLogLevel.Error => _brushErr,
        RadKitLogLevel.Fatal => _brushFat,
        _ => _brushInf,
    };

    // -----------------------------------------------------------------------
    // Open Log File handler (TASK-1.9)
    // -----------------------------------------------------------------------

    private static void OpenLogFileClicked()
    {
        try
        {
            // The exact file this Revit writes (TASK-100), never a guess by name: another Revit's file, or a rolled
            // _001, would sort newer.
            var file = AppLog.CurrentLogFile;
            if (file is not null && File.Exists(file))
            {
                Process.Start(new ProcessStartInfo { FileName = file, UseShellExecute = true });
            }
            else if (AppLog.CurrentLogDirectory is { } dir && Directory.Exists(dir))
            {
                // Nothing written yet: the folder.
                Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = dir, UseShellExecute = true });
            }
            else
            {
                MessageBox.Show(
                    "The log file is not yet available.\n" +
                    "Ensure 'log-to-file' is enabled in config.huml and Revit has been running for a moment.",
                    "RAD·kit — Log File",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Could not open the log file:\n{ex.Message}",
                "RAD·kit — Log File",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    // -----------------------------------------------------------------------
    // Log filter combo refresh
    // -----------------------------------------------------------------------

    /// <summary>
    /// Offers the Module and Command choices of every buffered entry not offered yet, and keeps each drop-down on its
    /// filter, or on "All" when the filter is no longer offered (<see cref="LogFilterModel"/>). Choices are never removed:
    /// the buffer is bounded, so a stale one merely shows nothing. Must be called on the UI thread.
    /// </summary>
    private void RefreshLogFilterChoices() => RefreshLogFilterChoices(OutputState.Instance.LogEntries);

    private void RefreshLogFilterChoices(IEnumerable<LogEntry> newEntries)
    {
        var (modules, commands) = _filter.Observe(newEntries);
        foreach (var module in modules)
            _logModuleCombo.Items.Add(module);
        foreach (var command in commands)
            _logCommandCombo.Items.Add(command);

        var (moduleIndex, commandIndex) = _filter.RestoreSelections();
        if (_logModuleCombo.SelectedIndex != moduleIndex)
            _logModuleCombo.SelectedIndex = moduleIndex;
        if (_logCommandCombo.SelectedIndex != commandIndex)
            _logCommandCombo.SelectedIndex = commandIndex;
    }

    // -----------------------------------------------------------------------
    // Value converters for the DataGrid Level column (TASK-1.12)
    // -----------------------------------------------------------------------

    private sealed class LevelBadgeConverter : IValueConverter
    {
        public static readonly LevelBadgeConverter Instance = new();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is RadKitLogLevel level ? LevelBadge(level) : string.Empty;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }

    private sealed class LevelBrushConverter : IValueConverter
    {
        public static readonly LevelBrushConverter Instance = new();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is RadKitLogLevel level ? (object)LevelBrush(level) : Brushes.Transparent;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}
