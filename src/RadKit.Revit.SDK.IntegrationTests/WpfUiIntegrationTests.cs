using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using NUnit.Framework;
using RadKit.Revit.Core.Icons;
using RadKit.Revit.Core.UI;

namespace RadKit.Revit.SDK.IntegrationTests;

/// <summary>
/// TASK-298: in Revit, a RAD·kit window under WPF-UI's controls dictionary whose content overflows built a ScrollBar,
/// whose arrow icons read <c>DefaultIconFontSize</c> from Revit's application resources, found nothing, and threw inside
/// layout: Revit ended when Module Management listed enough modules to scroll. In-Revit tier: only Revit's own
/// Application (with WPF-UI's theme merged at its scope) reproduces it. Opens and closes a hidden window; read-only.
/// </summary>
public class WpfUiIntegrationTests
{
    [Test]
    public void AWindowUsingApplyWpfUiControls_ThatScrolls_LaysOut()
    {
        // Whatever start-up did, the window's own set-up must be enough.
        Application.Current.Resources.Remove(WpfUiIconFontSize.Key);
        var window = new Window { Width = 300, Height = 200, ShowInTaskbar = false, ShowActivated = false };
        ThemeManager.ApplyWpfUiControls(window);
        window.Content = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = new Border { Height = 2000 },
        };
        try
        {
            Assert.DoesNotThrow(() =>
            {
                window.Show();
                window.UpdateLayout();
            });
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// TASK-299: plain ComboBox, TextBox and DataGrid controls under WPF-UI's controls dictionary at window scope threw
    /// XamlParseException on first measure (a tab switch) in Revit, which is why Pattern B (wpf.md) exists. The cause was
    /// WPF-UI's DefaultIconFontSize missing at app scope (TASK-298): without it, this layout threw from SymbolIcon's
    /// constructor ("'' is not a valid value for property 'FontSize'") on 2026; seeded by the window's own set-up, it
    /// lays out on every year.
    /// </summary>
    [Test]
    public void PlainComboBoxTextBoxAndDataGrid_UnderWpfUiControls_LayOutOnATabSwitch()
    {
        Application.Current.Resources.Remove(WpfUiIconFontSize.Key);
        var window = new Window { Width = 500, Height = 300, ShowInTaskbar = false, ShowActivated = false };
        ThemeManager.ApplyWpfUiControls(window);
        var combo = new ComboBox { ItemsSource = new[] { "One", "Two", "Three" }, SelectedIndex = 0 };
        var text = new TextBox { Text = "Some text" };
        var grid = new DataGrid { ItemsSource = new[] { new { Name = "A", Value = 1 }, new { Name = "B", Value = 2 } } };
        var tabs = new TabControl();
        tabs.Items.Add(new TabItem { Header = "First", Content = new TextBlock { Text = "first" } });
        tabs.Items.Add(new TabItem { Header = "Second", Content = new StackPanel { Children = { combo, text } } });
        tabs.Items.Add(new TabItem { Header = "Third", Content = grid });
        window.Content = tabs;
        try
        {
            Assert.DoesNotThrow(() =>
            {
                window.Show();
                window.UpdateLayout();
                tabs.SelectedIndex = 1; // the first measure of the ComboBox and the TextBox
                window.UpdateLayout();
                combo.IsDropDownOpen = true;
                window.UpdateLayout();
                combo.IsDropDownOpen = false;
                tabs.SelectedIndex = 2; // and of the DataGrid
                window.UpdateLayout();
            });
            Assert.That(new[] { combo.ActualHeight, text.ActualHeight }, Has.All.GreaterThan(0));
            Assert.That(grid.ActualHeight, Is.GreaterThan(0));
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>TASK-366: Module Management's Add menu is a ContextMenu with MenuItems, laid out with WPF-UI's templates
    /// from the window scope only when it opens. Pattern B's failure (a template that throws on first measure in Revit's
    /// host) would end Revit at the first click on Add, so the menu is opened and laid out here.</summary>
    [Test]
    public void ModuleManagementsAddMenu_Opens_AndLaysOut_UnderWpfUiControls()
    {
        var window = new Window { Width = 600, Height = 200, ShowInTaskbar = false, ShowActivated = false };
        ThemeManager.ApplyWpfUiControls(window);
        static void Nothing() { }
        var bar = ModuleManagementTopBar.Build(new ModuleManagementTopBar.Actions(Nothing, Nothing, Nothing, Nothing, Nothing, Nothing));
        window.Content = bar;
        try
        {
            var add = ((Panel)bar.Children[1]).Children.OfType<Button>()
                .Single(b => System.Windows.Automation.AutomationProperties.GetName(b) == "Add");
            Assert.DoesNotThrow(() =>
            {
                window.Show();
                window.UpdateLayout();
                add.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                add.ContextMenu!.UpdateLayout();
            });
            var menu = add.ContextMenu!;
            Assert.That(menu.IsOpen, Is.True);
            Assert.That(menu.Items.OfType<MenuItem>().Select(i => i.ActualHeight), Has.All.GreaterThan(0));
            menu.IsOpen = false;
        }
        finally
        {
            window.Close();
        }
    }
}
