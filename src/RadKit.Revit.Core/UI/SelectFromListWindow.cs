using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Material.Icons;
using Material.Icons.WPF;
using Row = RadKit.Revit.Core.UI.SelectionListModel.Row;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// Themed, code-only checkbox-list picker — the window behind
/// <see cref="RadKitUiService.SelectFromList{T}"/> (PyRevit <c>forms.SelectFromList</c> equivalent).
/// Rows carry opaque <see cref="object"/> items so a module-private item type never has to be
/// named by Core, keeping the collectible module ALC unpinned.
/// </summary>
internal sealed class SelectFromListWindow : Window
{
    private readonly SelectionListModel _model;
    private readonly bool _multiSelect;

    /// <summary>The rows that pass the filter, virtualised: only those in view are built (TASK-193).</summary>
    private readonly RowList _list;

    /// <summary>
    /// One WPF-UI controls dictionary for every row's Locate button. A dictionary per button, parsed once each, was most
    /// of the 21 s that 2,000 rows took to open in Revit (TASK-193). Made in the constructor body, not a field
    /// initialiser: those run before <see cref="Window"/>'s constructor, which registers the <c>pack://</c> scheme.
    /// </summary>
    private readonly ResourceDictionary _rowButtonControls;

    /// <summary>Applies the typed filter once the typing pauses for <see cref="FilterDelay"/> (TASK-193).</summary>
    private readonly Debouncer _filterDelay;

    internal static readonly TimeSpan FilterDelay = TimeSpan.FromMilliseconds(150);

    private Row? _singleSelected;
    private Row? _anchorRow;   // for Shift-click range selection (multi-select)
    private TextBox? _filterBox;
    private TextBlock? _placeholder;
    private bool _regexMode;
    private MaterialIcon? _regexIcon;
    private Wpf.Ui.Controls.Button? _regexToggle;

    // Group drop-down state (only built when the model carries groups).
    // Not "All": a real group may be named that, and would then appear twice (TASK-048).
    private const string AllGroupsLabel = "(All groups)";
    private IReadOnlyList<string> _groups = Array.Empty<string>();
    private string? _selectedGroup;   // null = every group

    /// <summary>The rows the user confirmed (checked rows, or the single selected row). Empty until OK.</summary>
    public IReadOnlyList<Row> SelectedRows { get; private set; } = Array.Empty<Row>();

    public SelectFromListWindow(
        SelectionListModel model, string title, string? prompt, string buttonText,
        bool multiSelect, bool showFilter,
        string? groupSelectorTitle = null, string? defaultGroup = null)
    {
        _model = model;
        _multiSelect = multiSelect;
        _rowButtonControls = DialogChrome.NewControlsDictionary();
        _filterDelay = new Debouncer(FilterDelay, ApplyFilter);
        Closed += (_, _) => _filterDelay.Stop();

        Title = title;
        Width = 540;
        Height = 580;
        MinWidth = 380;
        MinHeight = 340;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        SetResourceReference(BackgroundProperty, "RadBackgroundBrush");
        DialogChrome.ThemeScrollBars(this); // Aero2's scrollbar stays light in the dark theme (TASK-277)
        SetResourceReference(ForegroundProperty, "RadForegroundBrush");

        var outer = new Border { BorderThickness = new Thickness(1) };
        outer.SetResourceReference(Border.BorderBrushProperty, "RadBorderBrush");

        // DockPanel: prompt (top), filter (top), buttons (bottom), list fills the remainder (added last).
        var dock = new DockPanel { LastChildFill = true, Margin = new Thickness(10) };

        if (!string.IsNullOrEmpty(prompt))
        {
            var promptText = DialogChrome.Text(prompt!);
            promptText.Margin = new Thickness(0, 0, 0, 8);
            DockPanel.SetDock(promptText, Dock.Top);
            dock.Children.Add(promptText);
        }

        if (model.Groups().Count > 0)
        {
            var groupBar = BuildGroupBar(groupSelectorTitle, defaultGroup);
            DockPanel.SetDock(groupBar, Dock.Top);
            dock.Children.Add(groupBar);
        }

        if (showFilter)
        {
            var filterBar = BuildFilterBar();
            DockPanel.SetDock(filterBar, Dock.Top);
            dock.Children.Add(filterBar);
        }

        var buttons = BuildButtonRows(buttonText);
        DockPanel.SetDock(buttons, Dock.Bottom);
        dock.Children.Add(buttons);

        // A single-select row is chosen by a click on its border, which UI Automation cannot make: the list's peer
        // offers the same choice as a SelectionItem (TASK-382).
        _list = new RowList(BuildRow, _multiSelect ? null : Select) { ItemsSource = _model.VisibleRows() };
        var listBorder = new Border { BorderThickness = new Thickness(1), Child = _list };
        listBorder.SetResourceReference(Border.BorderBrushProperty, "RadBorderBrush");
        dock.Children.Add(listBorder);

        outer.Child = dock;
        Content = outer;

        // Apply the initial filter so a non-default group (or pre-set filter state) takes effect
        // before the user interacts.
        if (_selectedGroup is not null)
            ApplyFilter();

        PreviewKeyDown += OnPreviewKeyDown;
    }

    // -----------------------------------------------------------------------
    // Group bar: [ optional caption ][ group drop-down (All + distinct groups) ]
    // -----------------------------------------------------------------------

    private FrameworkElement BuildGroupBar(string? groupSelectorTitle, string? defaultGroup)
    {
        var bar = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 0, 0, 8) };

        if (!string.IsNullOrEmpty(groupSelectorTitle))
        {
            var caption = DialogChrome.Text(groupSelectorTitle!);
            caption.Margin = new Thickness(0, 0, 8, 0);
            DockPanel.SetDock(caption, Dock.Left);
            bar.Children.Add(caption);
        }

        _groups = _model.Groups();

        var combo = DialogChrome.ThemedComboBox();
        combo.Items.Add(AllGroupsLabel);
        foreach (var g in _groups)
            combo.Items.Add(g);

        // Index 0 is AllGroupsLabel (no group filter); index i+1 is _groups[i].
        int defaultIdx = 0;
        if (defaultGroup is not null)
        {
            for (int i = 0; i < _groups.Count; i++)
                if (_groups[i] == defaultGroup) { defaultIdx = i + 1; break; }
        }
        combo.SelectedIndex = defaultIdx;
        _selectedGroup = combo.SelectedIndex <= 0 ? null : _groups[combo.SelectedIndex - 1];

        combo.SelectionChanged += (_, _) =>
        {
            _selectedGroup = combo.SelectedIndex <= 0 ? null : _groups[combo.SelectedIndex - 1];
            ApplyFilter();
        };

        bar.Children.Add(combo);
        return bar;
    }

    // -----------------------------------------------------------------------
    // Filter bar: [ search box (fills, with grey placeholder) ][ regex toggle (right) ]
    // -----------------------------------------------------------------------

    private FrameworkElement BuildFilterBar()
    {
        var bar = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 0, 0, 8) };

        // Regex/fuzzy toggle docked to the RIGHT of the box (power-user affordance).
        _regexIcon = DialogChrome.Icon(MaterialIconKind.Magnify, 14);
        _regexToggle = DialogChrome.Button(string.Empty, Wpf.Ui.Controls.ControlAppearance.Secondary, minWidth: 34);
        _regexToggle.Content = _regexIcon;
        _regexToggle.Padding = new Thickness(2);
        _regexToggle.Margin = new Thickness(6, 0, 0, 0);
        _regexToggle.ToolTip = "Toggle fuzzy / regular-expression filtering";
        _regexToggle.Click += (_, _) =>
        {
            _regexMode = !_regexMode;
            DialogChrome.SetAppearance(_regexToggle, _regexMode
                ? Wpf.Ui.Controls.ControlAppearance.Info
                : Wpf.Ui.Controls.ControlAppearance.Secondary);
            _regexIcon.Kind = _regexMode ? MaterialIconKind.Regex : MaterialIconKind.Magnify;
            UpdatePlaceholder();
            ApplyFilter();
        };
        DockPanel.SetDock(_regexToggle, Dock.Right);
        bar.Children.Add(_regexToggle);

        // Search box with an overlaid grey placeholder (the Aero2 TextBox has no PlaceholderText).
        _filterBox = DialogChrome.TextBox();
        _filterBox.TextChanged += (_, _) =>
        {
            UpdatePlaceholder();
            _filterDelay.Trigger(); // the filter applies once the typing pauses
        };

        _placeholder = new TextBlock
        {
            Text = "Search",
            IsHitTestVisible = false,
            Margin = new Thickness(6, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        _placeholder.SetResourceReference(TextBlock.ForegroundProperty, "RadDimmedForegroundBrush");

        var boxGrid = new Grid();
        boxGrid.Children.Add(_filterBox);
        boxGrid.Children.Add(_placeholder);
        bar.Children.Add(boxGrid);
        return bar;
    }

    private void UpdatePlaceholder()
    {
        if (_placeholder is null) return;
        _placeholder.Text = _regexMode ? "Reg-ex Search" : "Search";
        _placeholder.Visibility = string.IsNullOrEmpty(_filterBox?.Text) ? Visibility.Visible : Visibility.Collapsed;
    }

    // -----------------------------------------------------------------------
    // Two stacked button rows: bulk actions (multi only), then OK/Cancel right-aligned.
    // -----------------------------------------------------------------------

    private FrameworkElement BuildButtonRows(string buttonText)
    {
        var stack = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };

        if (_multiSelect)
        {
            var bulkRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            bulkRow.Children.Add(BulkButton(MaterialIconKind.CheckboxMarked, "Check all", _ => true));
            bulkRow.Children.Add(BulkButton(MaterialIconKind.CheckboxBlankOutline, "Uncheck all", _ => false));
            bulkRow.Children.Add(BulkButton(MaterialIconKind.MinusBox, "Toggle all", r => !r.Checked));
            stack.Children.Add(bulkRow);
        }

        var okRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        var cancelBtn = DialogChrome.Button("Cancel", Wpf.Ui.Controls.ControlAppearance.Secondary, 80);
        cancelBtn.Margin = new Thickness(0, 0, 6, 0);
        cancelBtn.Click += (_, _) => { DialogResult = false; Close(); };
        var okBtn = DialogChrome.Button(buttonText, Wpf.Ui.Controls.ControlAppearance.Info, 110);
        okBtn.Click += (_, _) => Confirm();
        okRow.Children.Add(cancelBtn);
        okRow.Children.Add(okBtn);
        stack.Children.Add(okRow);

        return stack;
    }

    private Wpf.Ui.Controls.Button BulkButton(MaterialIconKind icon, string tooltip, Func<Row, bool> decide)
    {
        var btn = DialogChrome.Button(string.Empty, Wpf.Ui.Controls.ControlAppearance.Secondary, minWidth: 34);
        btn.Content = DialogChrome.Icon(icon, 16);
        btn.Padding = new Thickness(4);
        btn.Margin = new Thickness(0, 0, 6, 0);
        btn.ToolTip = tooltip;
        btn.Click += (_, _) =>
        {
            // Act on the filter as typed, not on the rows shown before the debounce applies it.
            if (_filterDelay.IsPending)
                _filterDelay.Flush();
            _model.SetVisibleChecked(decide); // the rows in view follow through their bindings
        };
        return btn;
    }

    // -----------------------------------------------------------------------
    // Rows: [check (multi)] [selectable label + sub-label, fills] [locate (if element)]
    // -----------------------------------------------------------------------

    private FrameworkElement BuildRow(Row row)
    {
        var rowBorder = new Border { Padding = new Thickness(6, 3, 6, 3), DataContext = row, Style = _rowStyle };
        var content = new DockPanel { LastChildFill = true };

        if (_multiSelect)
        {
            var cb = new CheckBox { VerticalAlignment = VerticalAlignment.Center };
            cb.SetResourceReference(Control.ForegroundProperty, "RadForegroundBrush");
            cb.SetBinding(ToggleButton.IsCheckedProperty, new Binding(nameof(Row.Checked)) { Mode = BindingMode.TwoWay });
            // Click fires after IsChecked toggles — handle Shift-click range selection here.
            cb.Click += (_, _) => OnRowCheckClicked(row, cb);
            DockPanel.SetDock(cb, Dock.Left);
            content.Children.Add(cb);
        }
        else
        {
            rowBorder.Cursor = Cursors.Hand;
            rowBorder.MouseLeftButtonUp += (_, _) => Select(row);
        }

        if (row.ElementIdValue is not null)
        {
            var idValue = row.ElementIdValue;
            var locate = DialogChrome.Button(string.Empty, Wpf.Ui.Controls.ControlAppearance.Secondary, minWidth: 28,
                controls: _rowButtonControls);
            locate.Content = DialogChrome.Icon(MaterialIconKind.CrosshairsGps, 14);
            locate.Padding = new Thickness(2);
            locate.Margin = new Thickness(6, 0, 0, 0);
            locate.ToolTip = "Cancel command and select element in Revit document";
            locate.Click += (_, _) =>
            {
                RevitElementSelection.SelectAndShow(idValue);
                DialogResult = false;
                Close();
            };
            DockPanel.SetDock(locate, Dock.Right);
            content.Children.Add(locate);
        }

        content.Children.Add(BuildLabelPanel(row, selectable: _multiSelect));

        rowBorder.Child = content;
        return rowBorder;
    }

    /// <summary>A row's border: transparent, so the whole row takes a click; highlighted while it is the chosen row. One
    /// per window, not static: a Style belongs to the thread that made it until first use seals it (TASK-371).</summary>
    private readonly Style _rowStyle = BuildRowStyle();

    private static Style BuildRowStyle()
    {
        var style = new Style(typeof(Border));
        style.Setters.Add(new Setter(Border.BackgroundProperty, Brushes.Transparent));
        var selected = new DataTrigger { Binding = new Binding(nameof(Row.IsSelected)), Value = true };
        selected.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("RadBorderBrush")));
        style.Triggers.Add(selected);
        return style;
    }

    private static FrameworkElement BuildLabelPanel(Row row, bool selectable)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

        if (selectable)
        {
            // Read-only borderless transparent TextBox so the label is selectable / copyable.
            var box = new TextBox
            {
                Text = row.Label,
                IsReadOnly = true,
                IsTabStop = false,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0),
                Background = Brushes.Transparent,
                VerticalContentAlignment = VerticalAlignment.Center,
            };
            box.SetResourceReference(Control.ForegroundProperty, "RadForegroundBrush");
            sp.Children.Add(box);
        }
        else
        {
            var label = new TextBlock { Text = row.Label, VerticalAlignment = VerticalAlignment.Center };
            label.SetResourceReference(TextBlock.ForegroundProperty, "RadForegroundBrush");
            sp.Children.Add(label);
        }

        if (!string.IsNullOrEmpty(row.SubLabel))
        {
            var sub = new TextBlock
            {
                Text = "   " + row.SubLabel,
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center,
            };
            sub.SetResourceReference(TextBlock.ForegroundProperty, "RadDimmedForegroundBrush");
            sp.Children.Add(sub);
        }

        return sp;
    }

    // -----------------------------------------------------------------------
    // Behaviour
    // -----------------------------------------------------------------------

    /// <summary>
    /// Handles a checkbox click. With Shift held, applies the just-set state to every visible row
    /// between the anchor (the previously clicked row) and this one — PyRevit-style range select.
    /// </summary>
    private void OnRowCheckClicked(Row row, CheckBox cb)
    {
        var newState = cb.IsChecked ?? false;

        if ((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift && _anchorRow is not null)
        {
            var visible = _model.VisibleRows();
            int a = visible.Count == 0 ? -1 : IndexOf(visible, _anchorRow);
            int b = IndexOf(visible, row);
            if (a >= 0 && b >= 0)
            {
                for (int i = Math.Min(a, b); i <= Math.Max(a, b); i++)
                    visible[i].Checked = newState; // the rows in view follow through their bindings
            }
        }

        _anchorRow = row;
    }

    private static int IndexOf(IReadOnlyList<Row> rows, Row row)
    {
        for (var i = 0; i < rows.Count; i++)
            if (ReferenceEquals(rows[i], row))
                return i;
        return -1;
    }

    private void ApplyFilter()
    {
        _filterDelay.Stop();
        _model.ApplyFilter(_filterBox?.Text, _regexMode, _selectedGroup);
        _list.ItemsSource = _model.VisibleRows();
    }

    private void Select(Row row)
    {
        if (_singleSelected is not null)
            _singleSelected.IsSelected = false;
        _singleSelected = row;
        row.IsSelected = true;
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            Confirm();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            DialogResult = false;
            Close();
            e.Handled = true;
        }
    }

    private void Confirm()
    {
        SelectedRows = _multiSelect
            ? _model.CheckedRows()
            : _singleSelected is null ? Array.Empty<Row>() : new[] { _singleSelected };
        DialogResult = true;
        Close();
    }

    /// <summary>
    /// The list: a virtualising <see cref="ItemsControl"/> whose rows the window builds in code as they come into view
    /// (no XAML template, so the rows keep <see cref="DialogChrome"/>'s buttons and the Pattern B scoping). Only the rows
    /// in view exist: 2,000 rows built up front took 21 s to open (TASK-193).
    /// </summary>
    private sealed class RowList : ItemsControl
    {
        private readonly Func<Row, FrameworkElement> _build;

        public RowList(Func<Row, FrameworkElement> build, Action<Row>? select)
        {
            _build = build;
            SelectRow = select;
            Focusable = false;
            ItemsPanel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(VirtualizingStackPanel)));
            VirtualizingPanel.SetIsVirtualizing(this, true);
            VirtualizingPanel.SetVirtualizationMode(this, VirtualizationMode.Standard);

            var scroll = new FrameworkElementFactory(typeof(ScrollViewer));
            scroll.SetValue(ScrollViewer.CanContentScrollProperty, true); // the panel scrolls itself, so it can virtualise
            scroll.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled);
            scroll.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
            scroll.SetValue(FocusableProperty, false);
            scroll.AppendChild(new FrameworkElementFactory(typeof(ItemsPresenter)));
            Template = new ControlTemplate(typeof(ItemsControl)) { VisualTree = scroll };
        }

        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
            => ((ContentPresenter)element).Content = _build((Row)item);

        protected override void ClearContainerForItemOverride(DependencyObject element, object item)
            => ((ContentPresenter)element).Content = null;

        /// <summary>Chooses a row in a single-select list, as a click does; null in a multi-select list.</summary>
        public Action<Row>? SelectRow { get; }

        protected override AutomationPeer OnCreateAutomationPeer() => new RowListPeer(this);
    }

    /// <summary>
    /// The list as UI Automation sees it (TASK-382): a List whose items are <see cref="RowPeer"/>s. WPF's default item
    /// peer is named after the item's type and has no selection, so a screen reader read <c>SelectionListModel+Row</c>
    /// and an automated smoke could not choose a row. A peer, not a ListBox: the rows stay as TASK-193 built them.
    /// </summary>
    private sealed class RowListPeer(RowList owner) : ItemsControlAutomationPeer(owner), ISelectionProvider
    {
        private RowList List => (RowList)Owner;

        protected override ItemAutomationPeer CreateItemAutomationPeer(object item) => new RowPeer(item, this);

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.List;

        protected override string GetClassNameCore() => nameof(RowList);

        public override object GetPattern(PatternInterface patternInterface)
            => patternInterface == PatternInterface.Selection && List.SelectRow is not null ? this : base.GetPattern(patternInterface);

        public bool CanSelectMultiple => false;

        /// <summary>True: as with a click, a chosen row can be replaced by another but never cleared.</summary>
        public bool IsSelectionRequired => true;

        public IRawElementProviderSimple[] GetSelection()
            => (GetChildren() ?? []).OfType<RowPeer>().Where(p => p.Row.IsSelected).Select(ProviderFromPeer).ToArray();

        /// <summary>Chooses <paramref name="row"/> as a click on it does.</summary>
        public void Select(Row row) => List.SelectRow?.Invoke(row);
    }

    /// <summary>One row: a ListItem named with its label, with its sub-label as help text; in a single-select list it
    /// can be chosen (a multi-select row is checked through its check box, which has its own Toggle).</summary>
    private sealed class RowPeer(object item, RowListPeer list) : ItemAutomationPeer(item, list), ISelectionItemProvider
    {
        public Row Row => (Row)Item;

        protected override string GetNameCore() => Row.Label;

        protected override string GetHelpTextCore() => Row.SubLabel ?? string.Empty;

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;

        protected override string GetClassNameCore() => "SelectionRow";

        public override object GetPattern(PatternInterface patternInterface)
            => patternInterface == PatternInterface.SelectionItem && list.GetPattern(PatternInterface.Selection) is not null
                ? this
                : base.GetPattern(patternInterface);

        public bool IsSelected => Row.IsSelected;

        public IRawElementProviderSimple SelectionContainer => ProviderFromPeer(list);

        public void Select() => list.Select(Row);

        /// <summary>Only one row is ever chosen: adding a second one throws, as WPF's own ListBoxItem peer does.</summary>
        public void AddToSelection()
        {
            if (list.GetSelection().Length > 0 && !Row.IsSelected)
                throw new InvalidOperationException("Only one row can be chosen: select this row instead.");
            list.Select(Row);
        }

        /// <summary>The chosen row cannot be cleared (<see cref="RowListPeer.IsSelectionRequired"/>); choose another row.</summary>
        public void RemoveFromSelection()
        {
            if (Row.IsSelected)
                throw new InvalidOperationException("The chosen row cannot be cleared: choose another row instead.");
        }
    }
}
