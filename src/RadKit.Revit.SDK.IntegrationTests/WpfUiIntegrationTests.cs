using System.Windows;
using System.Windows.Controls;
using NUnit.Framework;
using RadKit.Revit.Core.Icons;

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
}
