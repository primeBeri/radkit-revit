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
