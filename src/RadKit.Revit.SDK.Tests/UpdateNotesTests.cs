using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.UI;
using RadKit.Revit.Core.Updates;
using RadKit.Revit.Core.Versioning;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-170: what an update changes, before it is applied. Each row of the Updates window carries the release notes,
/// collapsed until asked for, and the start-up notice prints their first line, for Core as for modules.
/// </summary>
public sealed class UpdateNotesTests
{
    private static UpdateRow CoreRow(string? notes) => new()
    {
        Name = UpdatePlanner.CoreName,
        InstalledVersion = "1.0.0",
        OfferedVersion = "1.1.0",
        SourceName = "share",
        Core = new CoreBundleEntry
        {
            Version = SemVersion.Parse("1.1.0"),
            AssetRef = "RADkit.bundle-1.1.0.zip",
            SourceName = "share",
            Notes = notes,
        },
    };

    private static UpdateRow ModuleRow(string id, string? notes) => new()
    {
        Name = id,
        InstalledVersion = "1.0.0",
        OfferedVersion = "1.1.0",
        SourceName = "github",
        Module = new AvailableUpdate(id, "1.0.0", new ModuleCatalogueEntry
        {
            Id = id,
            Version = SemVersion.Parse("1.1.0"),
            RevitYear = 2026,
            AssetRef = $"{id}-1.1.0-revit2026.zip",
            SourceName = "github",
            Notes = notes,
        }, Guid.NewGuid(), ModuleState.Active),
    };

    [Fact]
    public void ARowsNotes_AreItsModulesOrItsCores_Trimmed()
    {
        Assert.Equal("Faster sync.", ModuleRow("alpha", "  Faster sync.\r\n").Notes);
        Assert.Equal("Quicker start-up.", CoreRow("Quicker start-up.").Notes);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \r\n ")]
    public void ARowWithoutNotes_SaysSo(string? notes)
    {
        Assert.Null(CoreRow(notes).Notes);
        Assert.Equal("No release notes", CoreRow(notes).NotesText);
        Assert.Null(CoreRow(notes).FirstNotesLine);
    }

    [Fact]
    public void TheFirstNotesLine_IsTheFirstLineWithText()
    {
        var row = ModuleRow("alpha", "\r\n## What changed\r\n- Faster sync\r\n- Fewer prompts");

        Assert.Equal("## What changed", row.FirstNotesLine);
        Assert.Equal("## What changed\r\n- Faster sync\r\n- Fewer prompts", row.NotesText);
    }

    // ---- The Updates window (AC#1) ----

    private static UpdatesWindow Open(params UpdateRow[] rows) =>
        new(new UpdateSelection(new UpdatePlan(rows, Array.Empty<string>(), ModulesCompared: true)), "Updates found",
            _ => Array.Empty<UpdateItemResult>());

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

    [StaFact]
    public void EachRowsNotes_AreCollapsed_UntilItsToggleIsPressed()
    {
        var window = Open(CoreRow("Quicker start-up."), ModuleRow("alpha", "Faster sync."));

        var notes = All<TextBlock>(window).Single(t => t.Text == "Faster sync.");
        Assert.Equal(Visibility.Collapsed, notes.Visibility);

        var toggle = All<ButtonBase>(window).Single(b => AutomationProperties.GetName(b) == "Release notes for alpha");
        toggle.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Assert.Equal(Visibility.Visible, notes.Visibility);
        Assert.Equal(Visibility.Collapsed, All<TextBlock>(window).Single(t => t.Text == "Quicker start-up.").Visibility);

        toggle.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Assert.Equal(Visibility.Collapsed, notes.Visibility);
    }

    [StaFact]
    public void ARowWithoutNotes_SaysSo_AndHasNoToggle()
    {
        var window = Open(CoreRow(null), ModuleRow("alpha", "Faster sync."));

        Assert.Single(All<TextBlock>(window), t => t.Text == "No release notes");
        Assert.DoesNotContain(All<ButtonBase>(window), b => AutomationProperties.GetName(b) == $"Release notes for {UpdatePlanner.CoreName}");
    }
}
