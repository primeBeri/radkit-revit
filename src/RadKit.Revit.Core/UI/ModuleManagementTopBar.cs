using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Material.Icons;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// Module Management's top bar, laid out as the owner asked (TASK-366): the sorts on the left; Add, Reload all and Update
/// all on the right. Add is one button whose menu holds the two ways to add a module. Names no Revit or <c>App</c> type,
/// so headless tests build it; the dialog passes its own actions in.
/// </summary>
internal static class ModuleManagementTopBar
{
    /// <summary>The icon of every update action: the bar's Update all, a row's Update and the ribbon's Update all, whose
    /// PNGs are named after it (<c>CorePanelLayout</c>). An arrow over a bar, the closest Material.Icons glyph to Google's
    /// <c>upgrade</c>, which the owner chose and Material.Icons lacks.</summary>
    internal const MaterialIconKind UpdateIcon = MaterialIconKind.Upload;

    internal const string AddFromZipFileText = "Add from zip file…";
    internal const string AddFromSourcesText = "Add from sources…";

    /// <summary>What each of the bar's buttons and menu items does.</summary>
    internal sealed record Actions(
        Action SortByName, Action SortByState, Action AddFromZipFile, Action AddFromSources, Action ReloadAll, Action UpdateAll);

    /// <summary>A two-column grid: the sorts in an Auto column, and Add, Reload all and Update all right-aligned in the
    /// rest of the row.</summary>
    public static Grid Build(Actions actions)
    {
        var bar = new Grid();
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var sorts = new StackPanel { Orientation = Orientation.Horizontal };
        sorts.Children.Add(IconButton(MaterialIconKind.SortAlphabeticalAscending, "Sort by name",
            "Sort by name: list the modules by name", actions.SortByName, leftGap: 0));
        sorts.Children.Add(IconButton(MaterialIconKind.SortVariant, "Sort by state",
            "Sort by state: group the modules by their state", actions.SortByState, leftGap: 8));
        Grid.SetColumn(sorts, 0);
        bar.Children.Add(sorts);

        var manage = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var add = IconButton(MaterialIconKind.Plus, "Add",
            $"Add a module: {AddFromZipFileText} or {AddFromSourcesText}", onClick: null, leftGap: 16);
        // The button's own ContextMenu, built now: a left-click opens it below the button, and a right-click, Shift+F10 or
        // the Apps key opens it too, from the first press on.
        add.ContextMenu = AddMenu(actions);
        add.ContextMenu.PlacementTarget = add;
        add.ContextMenu.Placement = PlacementMode.Bottom;
        add.Click += (_, _) => add.ContextMenu.IsOpen = true;
        manage.Children.Add(add);
        // Reload all and Update all (TASK-346): the ribbon's Modules menu items, where modules are managed.
        manage.Children.Add(IconButton(MaterialIconKind.Reload, "Reload all",
            "Reload all: unload every module, rescan the modules folder and load them again. Save your model first.",
            actions.ReloadAll, leftGap: 8));
        manage.Children.Add(IconButton(UpdateIcon, "Update all…",
            "Update all…: open Update Modules with every available update ticked", actions.UpdateAll, leftGap: 8));
        Grid.SetColumn(manage, 1);
        bar.Children.Add(manage);

        return bar;
    }

    private static ContextMenu AddMenu(Actions actions)
    {
        var menu = new ContextMenu();
        // Install from file (TASK-168): a module zip from a local, UNC or downloaded location.
        menu.Items.Add(NewMenuItem(AddFromZipFileText, "Install a module from its zip file", actions.AddFromZipFile));
        // Available modules (TASK-174): what the configured sources offer that is not installed.
        menu.Items.Add(NewMenuItem(AddFromSourcesText, "Install a module that your update sources offer", actions.AddFromSources));
        return menu;
    }

    /// <summary>The menu takes WPF-UI's ContextMenu and MenuItem styles from the window scope (Pattern A, wpf.md),
    /// found through its placement target.</summary>
    private static MenuItem NewMenuItem(string header, string help, Action onClick)
    {
        var item = new MenuItem { Header = header };
        AutomationProperties.SetHelpText(item, help);
        item.Click += (_, _) => onClick();
        return item;
    }

    /// <summary>An icon button (TASK-347); <paramref name="leftGap"/> separates it from the button before it.</summary>
    private static Wpf.Ui.Controls.Button IconButton(MaterialIconKind icon, string name, string tooltip, Action? onClick, double leftGap)
    {
        var button = new Wpf.Ui.Controls.Button { Margin = new Thickness(leftGap, 0, 0, 8), Padding = new Thickness(8, 6, 8, 6) };
        DialogChrome.SetAppearance(button, Wpf.Ui.Controls.ControlAppearance.Secondary);
        DialogChrome.SetIcon(button, icon, name, tooltip);
        if (onClick is not null)
            button.Click += (_, _) => onClick();
        return button;
    }
}
