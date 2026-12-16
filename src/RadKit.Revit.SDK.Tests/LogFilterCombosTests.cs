using System;
using System.Linq;
using System.Windows.Controls;
using RadKit.Revit.Core.Output;
using RadKit.Revit.Core.UI;
using RadKit.Revit.SDK;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-054: the Log pane's Module and Command drop-downs narrow each other. Rebuilding one drop-down's items changes its
/// selection, which raises its SelectionChanged; that must not re-apply the filter or loop, so each user choice
/// re-filters the Log once.
/// </summary>
public sealed class LogFilterCombosTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    private static LogEntry Entry(string module, string command) =>
        new(Now, RadKitLogLevel.Information, module, command, "message");

    private sealed class Harness
    {
        public readonly LogFilterModel Model = new();
        public readonly ComboBox Modules = new();
        public readonly ComboBox Commands = new();
        public int Applied;
        public readonly LogFilterCombos Combos;

        public Harness()
        {
            Combos = new LogFilterCombos(Model, Modules, Commands, () => Applied++);
            Combos.Observe(new[]
            {
                Entry("rad.a", "Hello"), Entry("rad.b", "Sync"), Entry("rad.a", "Export"), Entry("rad.b", "Hello"),
            });
        }

        public static string[] Items(ComboBox combo) => combo.Items.Cast<string>().ToArray();

        public void Pick(ComboBox combo, string value) => combo.SelectedIndex = Array.IndexOf(Items(combo), value);
    }

    [StaFact]
    public void TheDropDowns_StartWithAll_AndEverythingSeen()
    {
        var h = new Harness();

        Assert.Equal(new[] { "All", "rad.a", "rad.b" }, Harness.Items(h.Modules));
        Assert.Equal(new[] { "All", "Hello", "Sync", "Export" }, Harness.Items(h.Commands));
        Assert.Equal(0, h.Modules.SelectedIndex);
        Assert.Equal(0, h.Commands.SelectedIndex);
        Assert.Equal(0, h.Applied); // seeing entries filters nothing anew
    }

    [StaFact]
    public void PickingAModule_NarrowsTheCommands_AndFiltersOnce()
    {
        var h = new Harness();

        h.Pick(h.Modules, "rad.a");

        Assert.Equal(new[] { "All", "Hello", "Export" }, Harness.Items(h.Commands));
        Assert.Equal("rad.a", h.Modules.SelectedItem);
        Assert.Equal(0, h.Commands.SelectedIndex);
        Assert.Equal(1, h.Applied);
    }

    [StaFact]
    public void PickingACommand_NarrowsTheModules_KeepingAStillValidModule()
    {
        var h = new Harness();
        h.Pick(h.Modules, "rad.b");

        h.Pick(h.Commands, "Hello");

        Assert.Equal(new[] { "All", "rad.a", "rad.b" }, Harness.Items(h.Modules)); // both logged Hello
        Assert.Equal("rad.b", h.Modules.SelectedItem);
        Assert.Equal("Hello", h.Commands.SelectedItem);
        Assert.Equal(("rad.b", "Hello"), (h.Model.Module, h.Model.Command));
        Assert.Equal(2, h.Applied);
    }

    [StaFact]
    public void BackToAll_OffersEverythingAgain()
    {
        var h = new Harness();
        h.Pick(h.Modules, "rad.a");

        h.Pick(h.Modules, "All");

        Assert.Equal(new[] { "All", "Hello", "Sync", "Export" }, Harness.Items(h.Commands));
        Assert.Equal(2, h.Applied);
    }

    [StaFact]
    public void NewEntries_JoinANarrowedList_WithoutFiltering()
    {
        var h = new Harness();
        h.Pick(h.Modules, "rad.b");

        h.Combos.Observe(new[] { Entry("rad.b", "Export"), Entry("rad.c", "Other") });

        Assert.Equal(new[] { "All", "Hello", "Sync", "Export" }, Harness.Items(h.Commands)); // rad.b's, in first-seen order
        Assert.Equal(new[] { "All", "rad.a", "rad.b", "rad.c" }, Harness.Items(h.Modules));
        Assert.Equal("rad.b", h.Modules.SelectedItem);
        Assert.Equal(1, h.Applied);
    }
}
