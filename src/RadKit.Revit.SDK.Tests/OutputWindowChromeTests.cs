using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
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
}
