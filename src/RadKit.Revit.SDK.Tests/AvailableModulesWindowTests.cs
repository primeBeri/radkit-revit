using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using RadKit.Revit.Core.UI;
using RadKit.Revit.Core.Updates;
using RadKit.Revit.Core.Versioning;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>TASK-174 AC#1: the Available modules window lists each module with its version, source and notes, offers
/// Install where it can be installed, and says why where it cannot.</summary>
public sealed class AvailableModulesWindowTests
{
    private static AvailableModule M(string id, string? refusal = null, string? notes = null) => new(new ModuleCatalogueEntry
    {
        Id = id,
        Version = SemVersion.Parse("1.2.0"),
        RevitYear = 2026,
        AssetRef = $"{id}-1.2.0-revit2026.zip",
        SourceName = "Office share",
        Notes = notes,
    }, refusal);

    private static IEnumerable<T> All<T>(DependencyObject root) where T : DependencyObject
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
        {
            if (child is T match)
                yield return match;
            foreach (var deeper in All<T>(child))
                yield return deeper;
        }
    }

    private static ButtonBase Named(Window window, string name) =>
        All<ButtonBase>(window).Single(b => AutomationProperties.GetName(b) == name);

    [StaFact]
    public void EachRow_ShowsVersionSourceAndNotes_AndInstallChoosesIt()
    {
        var survey = M("survey", notes: "First release.");
        var window = new AvailableModulesWindow(new[] { survey, M("rooms") }, "Offered");

        Assert.Contains(All<TextBlock>(window), t => t.Text == "1.2.0");
        Assert.Contains(All<TextBlock>(window), t => t.Text == "Office share");
        Assert.Equal(Visibility.Collapsed, All<TextBlock>(window).Single(t => t.Text == "First release.").Visibility);
        Assert.Single(All<TextBlock>(window), t => t.Text == UpdateRow.NoNotes); // rooms has none

        Named(window, "Install survey").RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

        Assert.Same(survey, window.Chosen);
    }

    [StaFact]
    public void ARefusedRow_SaysWhy_AndHasNoInstall()
    {
        var window = new AvailableModulesWindow(new[] { M("survey", refusal: "share and partner offer different modules") }, "x");

        Assert.Contains(All<TextBlock>(window), t => t.Text == "share and partner offer different modules");
        Assert.DoesNotContain(All<ButtonBase>(window), b => AutomationProperties.GetName(b) == "Install survey");
        Assert.Null(window.Chosen);
    }
}
