using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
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

    private readonly StackPanel _listPanel = new();
    private readonly Dictionary<Row, Border> _rowBorders = new();
    private readonly Dictionary<Row, CheckBox> _rowChecks = new();

    private Row? _singleSelected;
    private Row? _anchorRow;   // for Shift-click range selection (multi-select)
    private TextBox? _filterBox;
    private TextBlock? _placeholder;
    private bool _regexMode;
    private MaterialIcon? _regexIcon;
    private Wpf.Ui.Controls.Button? _regexToggle;

    // Group drop-down state (only built when the model carries groups).
    private const string AllGroupsLabel = "All";
    private IReadOnlyList<string> _groups = Array.Empty<string>();
    private string? _selectedGroup;   // null = "All"

    /// <summary>The rows the user confirmed (checked rows, or the single selected row). Empty until OK.</summary>
    public IReadOnlyList<Row> SelectedRows { get; private set; } = Array.Empty<Row>();

    public SelectFromListWindow(
        SelectionListModel model, string title, string? prompt, string buttonText,
        bool multiSelect, bool showFilter,
        string? groupSelectorTitle = null, string? defaultGroup = null)
    {
        _model = model;
        _multiSelect = multiSelect;

        Title = title;
        Width = 540;
        Height = 580;
        MinWidth = 380;
        MinHeight = 340;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        SetResourceReference(BackgroundProperty, "RadBackgroundBrush");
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

        BuildRows();
        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = _listPanel,
        };
        var listBorder = new Border { BorderThickness = new Thickness(1), Child = scroll };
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

        // Index 0 is "All" (no group filter); index i+1 is _groups[i].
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
        _filterBox.TextChanged += (_, _) => { UpdatePlaceholder(); ApplyFilter(); };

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
            _model.SetVisibleChecked(decide);
            foreach (var row in _model.Rows)
                if (_rowChecks.TryGetValue(row, out var cb))
                    cb.IsChecked = row.Checked;
        };
        return btn;
    }

    // -----------------------------------------------------------------------
    // Rows: [check (multi)] [selectable label + sub-label, fills] [locate (if element)]
    // -----------------------------------------------------------------------

    private void BuildRows()
    {
        foreach (var row in _model.Rows)
        {
            var rowBorder = new Border { Padding = new Thickness(6, 3, 6, 3) };
            var content = new DockPanel { LastChildFill = true };

            if (_multiSelect)
            {
                var cb = new CheckBox { IsChecked = row.Checked, VerticalAlignment = VerticalAlignment.Center };
                cb.SetResourceReference(Control.ForegroundProperty, "RadForegroundBrush");
                var capturedRow = row;
                cb.Checked += (_, _) => capturedRow.Checked = true;
                cb.Unchecked += (_, _) => capturedRow.Checked = false;
                // Click fires after IsChecked toggles — handle Shift-click range selection here.
                cb.Click += (_, _) => OnRowCheckClicked(capturedRow, cb);
                _rowChecks[row] = cb;
                DockPanel.SetDock(cb, Dock.Left);
                content.Children.Add(cb);
            }
            else
            {
                rowBorder.Cursor = Cursors.Hand;
                var capturedRow = row;
                rowBorder.MouseLeftButtonUp += (_, _) =>
                {
                    _singleSelected = capturedRow;
                    UpdateSingleSelectionVisuals();
                };
            }

            if (row.ElementIdValue is not null)
            {
                var idValue = row.ElementIdValue;
                var locate = DialogChrome.Button(string.Empty, Wpf.Ui.Controls.ControlAppearance.Secondary, minWidth: 28);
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
            _rowBorders[row] = rowBorder;
            _listPanel.Children.Add(rowBorder);
        }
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
            var visible = _model.Rows.Where(r => r.Visible).ToList();
            int a = visible.IndexOf(_anchorRow);
            int b = visible.IndexOf(row);
            if (a >= 0 && b >= 0)
            {
                for (int i = Math.Min(a, b); i <= Math.Max(a, b); i++)
                    if (_rowChecks.TryGetValue(visible[i], out var rcb))
                        rcb.IsChecked = newState; // cascades to Row.Checked via Checked/Unchecked
            }
        }

        _anchorRow = row;
    }

    private void ApplyFilter()
    {
        _model.ApplyFilter(_filterBox?.Text, _regexMode, _selectedGroup);
        foreach (var row in _model.Rows)
            if (_rowBorders.TryGetValue(row, out var border))
                border.Visibility = row.Visible ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateSingleSelectionVisuals()
    {
        foreach (var (row, border) in _rowBorders)
        {
            if (ReferenceEquals(row, _singleSelected))
                border.SetResourceReference(Border.BackgroundProperty, "RadBorderBrush");
            else
                border.ClearValue(Border.BackgroundProperty);
        }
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
}
