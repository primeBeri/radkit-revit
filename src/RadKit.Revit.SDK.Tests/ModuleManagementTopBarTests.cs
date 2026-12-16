using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using RadKit.Revit.Core.Ribbon;
using RadKit.Revit.Core.UI;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-366, the owner's layout for Module Management's top bar: the sorts on the left; Add, Reload all and Update all on
/// the right. Add is one button whose menu holds the two ways to add a module. In the WPF Application group: Show creates
/// the process's Application when there is none, and Add's menu needs mouse capture, which a window that another test
/// activates in parallel can take, closing the menu as it opens.
/// </summary>
[Collection(WpfApplicationTestGroup.Name)]
public sealed class ModuleManagementTopBarTests
{
    private const string ControlsUri = "pack://application:,,,/Wpf.Ui;component/Resources/Wpf.Ui.xaml";

    [StaFact]
    public void TheSortsSitLeft_AndAddReloadAndUpdateSitRight()
    {
        var bar = ModuleManagementTopBar.Build(Recorder(new List<string>()));

        Assert.Equal(["Sort by name", "Sort by state"], Names(Group(bar, column: 0)));
        var right = Group(bar, column: 1);
        Assert.Equal(["Add", "Reload all", "Update all…"], Names(right));
        Assert.Equal(HorizontalAlignment.Right, right.HorizontalAlignment);
        Assert.Equal(GridUnitType.Star, bar.ColumnDefinitions[1].Width.GridUnitType); // the right group takes the rest of the row
    }

    [StaFact]
    public void Add_OpensAMenu_WithTheTwoWaysToAddAModule()
    {
        var calls = new List<string>();
        var window = Show(ModuleManagementTopBar.Build(Recorder(calls)), out var bar);
        try
        {
            var add = Button(bar, "Add");
            add.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

            var menu = Assert.IsType<ContextMenu>(add.ContextMenu);
            Assert.True(menu.IsOpen, "Add's menu did not open.");
            Assert.Equal(PlacementMode.Bottom, menu.Placement);
            menu.UpdateLayout();
            // Themed: WPF-UI's styles from the window scope, not Aero2's light SystemColors menu (wpf-templates.md).
            Assert.NotNull(menu.Style);
            var items = menu.Items.OfType<MenuItem>().ToList();
            Assert.All(items, i => Assert.NotNull(i.Style));
            Assert.Equal(["Add from zip file…", "Add from sources…"], items.Select(i => (string)i.Header));
            Assert.All(items, i => Assert.False(string.IsNullOrEmpty(AutomationProperties.GetHelpText(i)), $"{i.Header} has no help text."));

            items[0].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            items[1].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Assert.Equal(["zip", "sources"], calls);
            menu.IsOpen = false;
        }
        finally { window.Close(); }
    }

    [StaFact]
    public void EachButton_RunsItsOwnAction()
    {
        var calls = new List<string>();
        var bar = ModuleManagementTopBar.Build(Recorder(calls));

        foreach (var name in new[] { "Sort by name", "Sort by state", "Reload all", "Update all…" })
            Button(bar, name).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

        Assert.Equal(["name", "state", "reload", "update"], calls);
    }

    [Fact]
    public void TheRibbonsUpdateAll_UsesTheWindowsUpdateIcon()
    {
        // The owner: the window's Update and the ribbon's Update all show one icon. The ribbon names its PNGs by the glyph.
        var updateAll = CorePanelLayout.Items.SelectMany(i => i.Items).Single(i => i.Name == "UpdateModules");

        Assert.Equal(ModuleManagementTopBar.UpdateIcon.ToString().ToLowerInvariant(), updateAll.Icon);
    }

    private static ModuleManagementTopBar.Actions Recorder(List<string> calls) => new(
        SortByName: () => calls.Add("name"),
        SortByState: () => calls.Add("state"),
        AddFromZipFile: () => calls.Add("zip"),
        AddFromSources: () => calls.Add("sources"),
        ReloadAll: () => calls.Add("reload"),
        UpdateAll: () => calls.Add("update"));

    private static Panel Group(Grid bar, int column) =>
        bar.Children.OfType<Panel>().Single(p => Grid.GetColumn(p) == column);

    private static IEnumerable<string> Names(Panel group) =>
        group.Children.OfType<Wpf.Ui.Controls.Button>().Select(AutomationProperties.GetName);

    private static Wpf.Ui.Controls.Button Button(Grid bar, string name) =>
        bar.Children.OfType<Panel>().SelectMany(p => p.Children.OfType<Wpf.Ui.Controls.Button>())
            .Single(b => AutomationProperties.GetName(b) == name);

    /// <summary>The bar in a shown window with WPF-UI's controls at window scope, as Module Management has them (Pattern A).</summary>
    private static Window Show(Grid content, out Grid bar)
    {
        if (Application.Current is null)
            _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var window = new Window { Width = 600, Height = 200, ShowInTaskbar = false, WindowStyle = WindowStyle.None };
        window.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri(ControlsUri, UriKind.Absolute) });
        window.Content = content;
        window.Show();
        window.UpdateLayout();
        bar = content;
        return window;
    }
}
