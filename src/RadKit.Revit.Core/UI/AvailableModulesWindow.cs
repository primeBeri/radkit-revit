using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using RadKit.Revit.Core.Updates;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// The Available modules window (TASK-174): each module the configured sources offer that is not installed, with its
/// version, source and release notes, and Install, or why it cannot be installed. Install records the choice in
/// <see cref="Chosen"/> and closes; <see cref="Commands.InstallAvailableFlow"/> downloads and installs it.
/// </summary>
internal sealed class AvailableModulesWindow : Window
{
    private readonly ResourceDictionary _controls;

    /// <summary>The module whose Install was pressed; null when the window was closed without one.</summary>
    public AvailableModule? Chosen { get; private set; }

    public AvailableModulesWindow(IReadOnlyList<AvailableModule> modules, string header)
    {
        // In the constructor: a field initialiser runs before Window's constructor registers the pack:// scheme.
        _controls = DialogChrome.NewControlsDictionary();

        Title = "Available modules";
        Width = 720;
        Height = 480;
        MinWidth = 480;
        MinHeight = 280;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        SetResourceReference(BackgroundProperty, "RadBackgroundBrush");
        SetResourceReference(ForegroundProperty, "RadForegroundBrush");

        var body = new DockPanel { LastChildFill = true, Margin = new Thickness(12) };
        var outer = new Border { BorderThickness = new Thickness(1), Child = body };
        outer.SetResourceReference(Border.BorderBrushProperty, "RadBorderBrush");
        Content = outer;

        var heading = DialogChrome.Text(header);
        heading.TextWrapping = TextWrapping.Wrap;
        heading.Margin = new Thickness(0, 0, 0, 10);
        DockPanel.SetDock(heading, Dock.Top);
        body.Children.Add(heading);

        var close = DialogChrome.Button("Close", Wpf.Ui.Controls.ControlAppearance.Secondary, 80, _controls);
        close.HorizontalAlignment = HorizontalAlignment.Right;
        close.Margin = new Thickness(0, 10, 0, 0);
        close.IsCancel = true;
        close.Click += (_, _) => Close();
        DockPanel.SetDock(close, Dock.Bottom);
        body.Children.Add(close);

        var grid = new Grid();
        foreach (var width in new[] { GridLength.Auto, GridLength.Auto, GridLength.Auto, new GridLength(1, GridUnitType.Star) })
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = width });
        AddRow(grid, Header("Module"), Header("Version"), Header("Source"), Header(string.Empty));
        foreach (var module in modules)
        {
            AddRow(grid, Cell(module.Id), Cell(module.Version), Cell(module.SourceName), Action(module));
            var notes = ReleaseNotesView.Build(module.Notes, module.Id, _controls);
            notes.Margin = new Thickness(0, 0, 14, 10);
            Grid.SetColumnSpan(notes, grid.ColumnDefinitions.Count);
            AddRow(grid, notes);
        }
        body.Children.Add(new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = grid,
        });
    }

    private FrameworkElement Action(AvailableModule module)
    {
        if (module.Refusal is { } refusal)
        {
            var why = DialogChrome.Text(refusal, dimmed: true);
            why.TextWrapping = TextWrapping.Wrap;
            return why;
        }

        var install = DialogChrome.Button("Install", Wpf.Ui.Controls.ControlAppearance.Info, 80, _controls);
        install.HorizontalAlignment = HorizontalAlignment.Left;
        AutomationProperties.SetName(install, $"Install {module.Id}");
        install.Click += (_, _) =>
        {
            Chosen = module;
            Close();
        };
        return install;
    }

    private static TextBlock Header(string text) => DialogChrome.Text(text, dimmed: true);

    private static TextBlock Cell(string text)
    {
        var block = DialogChrome.Text(text);
        block.VerticalAlignment = VerticalAlignment.Center;
        return block;
    }

    private static void AddRow(Grid grid, params FrameworkElement[] cells)
    {
        var row = grid.RowDefinitions.Count;
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        for (var column = 0; column < cells.Length; column++)
        {
            var cell = cells[column];
            if (cell.Margin == default)
                cell.Margin = new Thickness(0, 3, 14, 3);
            Grid.SetRow(cell, row);
            Grid.SetColumn(cell, column);
            grid.Children.Add(cell);
        }
    }
}
