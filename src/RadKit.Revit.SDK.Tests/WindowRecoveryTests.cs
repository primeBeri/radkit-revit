using System.Windows;
using RadKit.Revit.Core.UI;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-133: the Output window is an owned tool window with no taskbar entry, so once minimised (its caption button or
/// Win+Down) only RAD·kit can bring it back. Every way of surfacing it goes through <see cref="WindowRecovery"/>.
/// </summary>
public sealed class WindowRecoveryTests
{
    private static Window ShowMinimised(WindowState before = WindowState.Normal)
    {
        var w = new Window { Width = 300, Height = 200, ShowInTaskbar = false, ShowActivated = false };
        w.Show();
        w.WindowState = before;
        w.WindowState = WindowState.Minimized;
        Assert.Equal(WindowState.Minimized, w.WindowState);
        return w;
    }

    [StaFact]
    public void Surface_AMinimisedWindow_IsRestored()
    {
        var w = ShowMinimised();
        try
        {
            WindowRecovery.Surface(w, activate: true);
            Assert.Equal(WindowState.Normal, w.WindowState);
        }
        finally { w.Close(); }
    }

    [StaFact]
    public void Surface_AWindowMinimisedFromMaximised_ComesBackMaximised()
    {
        var w = ShowMinimised(WindowState.Maximized);
        try
        {
            WindowRecovery.Surface(w, activate: true);
            Assert.Equal(WindowState.Maximized, w.WindowState);
        }
        finally { w.Close(); }
    }

    [StaFact]
    public void Surface_WithoutActivating_RestoresAMinimisedWindow_AndLeavesItInactive()
    {
        var w = ShowMinimised();
        try
        {
            WindowRecovery.Surface(w, activate: false);
            Assert.Equal(WindowState.Normal, w.WindowState);
            Assert.True(w.IsVisible);
            Assert.False(w.IsActive, "Output written while Revit has focus must not take it (TASK-133 AC#4).");
        }
        finally { w.Close(); }
    }

    [StaTheory]
    [InlineData(WindowState.Normal)]
    [InlineData(WindowState.Maximized)]
    public void Surface_WithoutActivating_LeavesAnOpenWindowAsItIs(WindowState state)
    {
        var w = new Window { Width = 300, Height = 200, ShowInTaskbar = false, ShowActivated = false };
        w.Show();
        w.WindowState = state;
        try
        {
            WindowRecovery.Surface(w, activate: false);
            Assert.Equal(state, w.WindowState);
        }
        finally { w.Close(); }
    }
}
