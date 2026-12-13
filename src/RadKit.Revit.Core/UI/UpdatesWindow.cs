using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;
using Material.Icons;
using RadKit.Revit.Core.Updates;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// The Updates window (TASK-160): Core and each module as a checkable row with its installed and new versions, source
/// and state; Update applies the checked rows, then the window turns into one result row per item. A thin shell over
/// <see cref="UpdateSelection"/> (headless-tested). Pattern B (<c>wpf.md</c>): plain check boxes, WPF-UI buttons merged
/// per element. Shown with <see cref="Window.ShowDialog"/> inside the command, so <c>apply</c> runs in Revit's API
/// context on the UI thread, as <see cref="ModuleManagementDialog"/>'s actions do.
/// </summary>
internal sealed class UpdatesWindow : Window
{
    private readonly UpdateSelection _selection;
    private readonly Func<IReadOnlyList<UpdateRow>, IReadOnlyList<UpdateItemResult>> _apply;
    private readonly Dictionary<UpdateSelection.Item, CheckBox> _checks = new();
    private readonly DockPanel _body = new() { LastChildFill = true, Margin = new Thickness(12) };
    private TextBlock? _unloadText;
    private Wpf.Ui.Controls.Button? _updateButton;

    /// <summary>The results, once Update has run; null when the user cancelled.</summary>
    public IReadOnlyList<UpdateItemResult>? Results { get; private set; }

    // One WPF-UI controls dictionary for every row's notes toggle, not one parsed per button (TASK-193). Created in the
    // constructor: a field initialiser runs before Window's constructor registers the pack:// scheme.
    private readonly ResourceDictionary _toggleControls;

    /// <param name="header">What the check found, above the rows (the summary, a staged Core, notes, failed sources).</param>
    public UpdatesWindow(UpdateSelection selection, string header,
        Func<IReadOnlyList<UpdateRow>, IReadOnlyList<UpdateItemResult>> apply)
    {
        _selection = selection;
        _apply = apply;
        _toggleControls = DialogChrome.NewControlsDictionary();

        Title = "Update Modules";
        Width = 760;
        Height = 520;
        MinWidth = 520;
        MinHeight = 320;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        SetResourceReference(BackgroundProperty, "RadBackgroundBrush");
        SetResourceReference(ForegroundProperty, "RadForegroundBrush");

        var outer = new Border { BorderThickness = new Thickness(1), Child = _body };
        outer.SetResourceReference(Border.BorderBrushProperty, "RadBorderBrush");
        Content = outer;

        ShowChoices(header);
    }

    // ---- Before: the choices ----

    private void ShowChoices(string header)
    {
        AddDocked(Heading(DialogChrome.Text(header)), Dock.Top);

        var buttons = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
        var bulk = new StackPanel { Orientation = Orientation.Horizontal };
        bulk.Children.Add(BulkButton(MaterialIconKind.CheckboxMarked, "Check all", () => _selection.SetAll(true)));
        bulk.Children.Add(BulkButton(MaterialIconKind.CheckboxBlankOutline, "Uncheck all", () => _selection.SetAll(false)));
        DockPanel.SetDock(bulk, Dock.Left);
        buttons.Children.Add(bulk);

        var right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var cancel = DialogChrome.Button("Cancel", Wpf.Ui.Controls.ControlAppearance.Secondary, 80);
        cancel.Margin = new Thickness(0, 0, 6, 0);
        cancel.IsCancel = true; // Esc or a click: DialogResult false, as the old confirmation defaulted to Cancel
        _updateButton = DialogChrome.Button("Update", Wpf.Ui.Controls.ControlAppearance.Info, 100);
        _updateButton.Click += (_, _) => RunUpdate();
        right.Children.Add(cancel);
        right.Children.Add(_updateButton);
        buttons.Children.Add(right);
        AddDocked(buttons, Dock.Bottom);

        _unloadText = DialogChrome.Text(string.Empty, dimmed: true);
        _unloadText.Margin = new Thickness(0, 8, 0, 0);
        AddDocked(_unloadText, Dock.Bottom);

        var grid = NewGrid("", "Item", "Installed → new", "Source", "State", "When");
        foreach (var item in _selection.Items)
        {
            var check = new CheckBox
            {
                IsChecked = item.Checked,
                IsEnabled = item.Checkable,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0),
            };
            check.SetResourceReference(Control.ForegroundProperty, "RadForegroundBrush");
            // Checked/Unchecked, not Click: UI Automation's Toggle sets IsChecked without a Click (the AC#2 leg uses it).
            var captured = item;
            check.Checked += (_, _) => { _selection.Set(captured, true); Refresh(); };
            check.Unchecked += (_, _) => { _selection.Set(captured, false); Refresh(); };
            AutomationProperties.SetName(check, item.Row.Name);
            _checks[item] = check;

            var row = item.Row;
            var state = row.IsCore ? string.Empty : row.State?.ToString() ?? string.Empty;
            AddRow(grid, check, dimmed: !item.Checkable,
                row.Name, $"{row.InstalledVersion} → {row.OfferedVersion}", row.SourceName, state, row.Timing);
            AddNotesRow(grid, row);
        }
        _body.Children.Add(Scroll(grid));
        Refresh();
    }

    private Wpf.Ui.Controls.Button BulkButton(MaterialIconKind icon, string tooltip, Action change)
    {
        var button = DialogChrome.Button(string.Empty, Wpf.Ui.Controls.ControlAppearance.Secondary, minWidth: 34);
        button.Content = DialogChrome.Icon(icon, 16);
        button.Padding = new Thickness(4);
        button.Margin = new Thickness(0, 0, 6, 0);
        button.ToolTip = tooltip;
        AutomationProperties.SetName(button, tooltip);
        button.Click += (_, _) => { change(); Refresh(); };
        return button;
    }

    /// <summary>Re-reads the model: check boxes, the unload line and whether Update can run. Setting a box raises its
    /// Checked handler, which sets the model to the value it already has and calls this again: the second pass changes
    /// no box, so it ends there.</summary>
    private void Refresh()
    {
        foreach (var (item, check) in _checks)
            check.IsChecked = item.Checked;
        if (_unloadText is not null)
            _unloadText.Text = _selection.UnloadsActiveModules
                ? "Save your model first. Active modules are unloaded and reloaded during the update."
                : "Nothing is unloaded now.";
        if (_updateButton is not null)
            _updateButton.IsEnabled = _selection.Selected.Count > 0;
    }

    // ---- After: the results ----

    private void RunUpdate()
    {
        // One run. The apply holds the UI thread (the downloads before it pump messages under their own modal progress
        // window), so clicks made meanwhile queue; re-enabling at ContextIdle, below Input, lets them reach a disabled
        // window and be dropped instead of landing on Close in the results.
        IsEnabled = false;
        try
        {
            Results = _apply(_selection.Selected);
            ShowResults(Results);
        }
        finally
        {
            Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, () => IsEnabled = true);
        }
    }

    private void ShowResults(IReadOnlyList<UpdateItemResult> results)
    {
        _body.Children.Clear();
        _checks.Clear();
        _unloadText = null;
        _updateButton = null;

        AddDocked(Heading(DialogChrome.Text(UpdateResults.Summary(results) + ". The same lines are in the Output window.")),
            Dock.Top);

        var close = DialogChrome.Button("Close", Wpf.Ui.Controls.ControlAppearance.Secondary, 80);
        close.HorizontalAlignment = HorizontalAlignment.Right;
        close.Margin = new Thickness(0, 10, 0, 0);
        close.IsCancel = true; // Esc closes the results too
        close.Click += (_, _) => DialogResult = true; // closes the dialog
        AddDocked(close, Dock.Bottom);

        var grid = NewGrid("Item", "Result", "Detail");
        foreach (var result in results)
            AddRow(grid, null, dimmed: false, result.Name, result.Label, result.Detail);
        _body.Children.Add(Scroll(grid));
    }

    // ---- Layout helpers ----

    private void AddDocked(UIElement element, Dock dock)
    {
        DockPanel.SetDock(element, dock);
        _body.Children.Add(element);
    }

    private static FrameworkElement Heading(TextBlock text)
    {
        text.TextWrapping = TextWrapping.Wrap;
        text.Margin = new Thickness(0, 0, 0, 10);
        return text;
    }

    private static Grid NewGrid(params string[] headers)
    {
        var grid = new Grid();
        for (var i = 0; i < headers.Length; i++)
        {
            // The last column takes the rest and wraps (Detail, State); the others size to their content.
            grid.ColumnDefinitions.Add(new ColumnDefinition
            {
                Width = i == headers.Length - 1 ? new GridLength(1, GridUnitType.Star) : GridLength.Auto,
            });
        }
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        for (var i = 0; i < headers.Length; i++)
        {
            var header = DialogChrome.Text(headers[i], dimmed: true);
            header.Margin = new Thickness(0, 0, 14, 6);
            Grid.SetColumn(header, i);
            grid.Children.Add(header);
        }
        return grid;
    }

    private static void AddRow(Grid grid, CheckBox? check, bool dimmed, params string[] cells)
    {
        var rowIndex = grid.RowDefinitions.Count;
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var column = 0;
        if (check is not null)
            Place(grid, check, rowIndex, column++);
        foreach (var text in cells)
        {
            var block = DialogChrome.Text(text, dimmed);
            block.Margin = new Thickness(0, 3, 14, 3);
            block.VerticalAlignment = VerticalAlignment.Center;
            block.TextWrapping = TextWrapping.Wrap;
            Place(grid, block, rowIndex, column++);
        }
    }

    /// <summary>
    /// The row's release notes beneath it, across every column but the check box's (TASK-170): collapsed behind a toggle,
    /// or "No release notes". Not an <see cref="Expander"/>: its stock template paints from SystemColors, which Revit's
    /// theme never changes (wpf-templates.md).
    /// </summary>
    private void AddNotesRow(Grid grid, UpdateRow row)
    {
        var rowIndex = grid.RowDefinitions.Count;
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var panel = new StackPanel { Margin = new Thickness(0, 0, 14, 8) };
        if (row.Notes is not { } notes)
        {
            panel.Children.Add(DialogChrome.Text(UpdateRow.NoNotes, dimmed: true));
        }
        else
        {
            var text = DialogChrome.Text(notes);
            text.TextWrapping = TextWrapping.Wrap;
            text.Margin = new Thickness(0, 4, 0, 0);
            text.Visibility = Visibility.Collapsed;
            var toggle = DialogChrome.Button(ShowNotes, Wpf.Ui.Controls.ControlAppearance.Secondary, minWidth: 0,
                controls: _toggleControls);
            toggle.Padding = new Thickness(8, 2, 8, 2);
            toggle.HorizontalAlignment = HorizontalAlignment.Left;
            AutomationProperties.SetName(toggle, $"Release notes for {row.Name}");
            toggle.Click += (_, _) =>
            {
                var show = text.Visibility != Visibility.Visible;
                text.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
                toggle.Content = show ? HideNotes : ShowNotes;
            };
            panel.Children.Add(toggle);
            panel.Children.Add(text);
        }
        Grid.SetColumnSpan(panel, grid.ColumnDefinitions.Count - 1);
        Place(grid, panel, rowIndex, 1);
    }

    private const string ShowNotes = "Show release notes";
    private const string HideNotes = "Hide release notes";

    private static void Place(Grid grid, UIElement element, int row, int column)
    {
        Grid.SetRow(element, row);
        Grid.SetColumn(element, column);
        grid.Children.Add(element);
    }

    private static ScrollViewer Scroll(Grid grid) => new()
    {
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        Content = grid,
    };
}
