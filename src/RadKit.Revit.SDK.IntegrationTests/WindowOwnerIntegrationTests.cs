using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using Autodesk.Revit.UI;
using NUnit.Framework;
using RadKit.Revit.Core.UI;

namespace RadKit.Revit.SDK.IntegrationTests;

/// <summary>
/// TASK-250: Core's windows are owned by Revit's frame. On Revit 2027, Process.MainWindowHandle was at times a
/// short-lived untitled window, and a window it owned closed with it, so RAD·kit > Modules opened nothing. In-Revit
/// tier: only a live Revit has the frame. Read-only, so it runs in Viewer mode.
/// </summary>
public class WindowOwnerIntegrationTests
{
    private UIApplication _uiapp = null!;

    [OneTimeSetUp]
    public void Setup(UIApplication uiapp) => _uiapp = uiapp;

    [Test]
    public void Handle_WithAUIApplication_IsRevitsFrame()
    {
        var handle = RevitWindowOwner.Handle(_uiapp);

        Assert.That(handle, Is.EqualTo(_uiapp.MainWindowHandle));
        Assert.That(TitleOf(handle), Does.StartWith("Autodesk Revit"));
    }

    [Test]
    public void FindFrameByTitle_WithoutAUIApplication_FindsTheSameFrame()
    {
        Assert.That(RevitWindowOwner.FindFrameByTitle(), Is.EqualTo(_uiapp.MainWindowHandle));
    }

    [Test]
    public void Apply_GivesTheWindowRevitsFrameAsOwner()
    {
        var window = new Window();

        RevitWindowOwner.Apply(window, _uiapp);

        Assert.That(new WindowInteropHelper(window).Owner, Is.EqualTo(_uiapp.MainWindowHandle));
    }

    private static string TitleOf(IntPtr hwnd)
    {
        var text = new StringBuilder(512);
        GetWindowText(hwnd, text, text.Capacity);
        return text.ToString();
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int maxCount);
}
