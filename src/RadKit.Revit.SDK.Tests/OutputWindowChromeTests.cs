using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using RadKit.Revit.Core.UI;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-133, owner decision A: the Output &amp; Log window has no Minimise button. It is an owned tool window with no
/// taskbar entry, so a minimised one is easily lost, and Revit's own modeless palettes do not minimise either.
/// </summary>
public sealed class OutputWindowChromeTests
{
    private static IEnumerable<Button> Buttons(DependencyObject root)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
        {
            if (child is Button button) yield return button;
            foreach (var nested in Buttons(child)) yield return nested;
        }
    }

    [StaFact]
    public void TheTitleBar_OffersPinMaximiseAndClose_ButNoMinimise()
    {
        var window = (Window)Activator.CreateInstance(typeof(OutputWindow), nonPublic: true)!;
        try
        {
            var tips = Buttons(window).Select(b => b.ToolTip as string).Where(t => t is not null).ToList();
            Assert.Contains("Close", tips);
            Assert.Contains("Maximise / Restore", tips);
            Assert.DoesNotContain(tips, t => t!.Contains("Minimi", StringComparison.OrdinalIgnoreCase));
        }
        finally { window.Close(); }
    }

    // TASK-343: the roll-up the owner asked for in place of Minimise. It collapses the window to its title bar in place,
    // and every path that surfaced a minimised window (TASK-133) unrolls it.

    private static OutputWindow NewWindow() => (OutputWindow)Activator.CreateInstance(typeof(OutputWindow), nonPublic: true)!;

    private static ToggleButton RollToggle(DependencyObject root) =>
        Toggles(root).Single(t => AutomationProperties.GetName(t) == "Roll up");

    private static IEnumerable<ToggleButton> Toggles(DependencyObject root)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
        {
            if (child is ToggleButton toggle) yield return toggle;
            foreach (var nested in Toggles(child)) yield return nested;
        }
    }

    [StaFact]
    public void RollingUp_LeavesOnlyTheTitleBar_AndRollingDownBringsTheWindowBack()
    {
        var window = NewWindow();
        try
        {
            window.Height = 500;
            var toggle = RollToggle(window);

            toggle.IsChecked = true;

            Assert.True(window.IsRolledUp);
            Assert.Equal(OutputWindow.RolledUpHeight, window.Height);
            Assert.Equal(ResizeMode.NoResize, window.ResizeMode);
            Assert.True(window.MinHeight <= OutputWindow.RolledUpHeight);

            toggle.IsChecked = false;

            Assert.False(window.IsRolledUp);
            Assert.Equal(500, window.Height);
            Assert.Equal(ResizeMode.CanResize, window.ResizeMode);
            Assert.Equal(320, window.MinHeight);
        }
        finally { window.Close(); }
    }

    [StaFact]
    public void RollingUpAMaximisedWindow_RestoresItFirst()
    {
        var window = NewWindow();
        try
        {
            window.WindowState = WindowState.Maximized;

            RollToggle(window).IsChecked = true;

            Assert.Equal(WindowState.Normal, window.WindowState);
            Assert.Equal(OutputWindow.RolledUpHeight, window.Height);
        }
        finally { window.Close(); }
    }

    [StaTheory]
    [InlineData(true)]  // the ribbon button, a command's traceback
    [InlineData(false)] // new output
    public void SurfacingARolledUpWindow_RollsItDown(bool activate)
    {
        var window = NewWindow();
        try
        {
            window.Height = 450;
            var toggle = RollToggle(window);
            toggle.IsChecked = true;

            window.Surface(activate);

            Assert.False(window.IsRolledUp);
            Assert.False(toggle.IsChecked);
            Assert.Equal(450, window.Height);
        }
        finally { window.Close(); }
    }
}
