using System.Collections.Generic;
using System.Linq;
using RadKit.Revit.Core.Ribbon;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Pins the user-visible ribbon panel creation order — (Tab, Order, Name), stable on full ties —
/// now that the rule lives in the Revit-free <see cref="PanelOrdering"/> (TASK-075, QC-21).
/// Revit has no post-creation reorder API, so this sort IS the ribbon layout.
/// </summary>
public class PanelOrderingTests
{
    private sealed record Entry(string Tab, int Order, string Name, string ModuleTag);

    private static List<Entry> Sort(params Entry[] entries) =>
        PanelOrdering.Sort(entries, e => e.Tab, e => e.Order, e => e.Name);

    [Fact]
    public void SortsByTabFirst_RegardlessOfOrderValues()
    {
        var sorted = Sort(
            new Entry("Zeta Tab", 1, "A", "m1"),
            new Entry("Alpha Tab", 99, "Z", "m2"));

        Assert.Equal(["Alpha Tab", "Zeta Tab"], sorted.Select(e => e.Tab));
    }

    [Fact]
    public void WithinTab_SortsByOrderAscending()
    {
        var sorted = Sort(
            new Entry("Tab", 30, "C", "m1"),
            new Entry("Tab", 10, "A", "m1"),
            new Entry("Tab", 20, "B", "m1"));

        Assert.Equal([10, 20, 30], sorted.Select(e => e.Order));
    }

    [Fact]
    public void EqualOrder_TieBrokenByPanelNameAlphabetically()
    {
        var sorted = Sort(
            new Entry("Tab", 10, "Zulu", "m1"),
            new Entry("Tab", 10, "Alpha", "m2"),
            new Entry("Tab", 10, "Mike", "m3"));

        Assert.Equal(["Alpha", "Mike", "Zulu"], sorted.Select(e => e.Name));
    }

    [Fact]
    public void FullTie_IsStable_KeepsSourceSequenceOrder()
    {
        // Two modules contributing the same (tab, order, name) — e.g. a shared panel — must keep
        // their scan order (LINQ OrderBy is stable); a non-stable sort would shuffle shared-panel
        // contributions between sessions.
        var sorted = Sort(
            new Entry("Tab", 10, "Shared", "first-scanned"),
            new Entry("Tab", 10, "Shared", "second-scanned"));

        Assert.Equal(["first-scanned", "second-scanned"], sorted.Select(e => e.ModuleTag));
    }

    [Fact]
    public void CrossTabGrouping_PanelsOfSameTabStayContiguous()
    {
        var sorted = Sort(
            new Entry("B Tab", 10, "P1", "m1"),
            new Entry("A Tab", 20, "P2", "m2"),
            new Entry("B Tab", 5, "P3", "m3"),
            new Entry("A Tab", 10, "P4", "m4"));

        Assert.Equal(["A Tab", "A Tab", "B Tab", "B Tab"], sorted.Select(e => e.Tab));
        Assert.Equal(["P4", "P2", "P3", "P1"], sorted.Select(e => e.Name));
    }
}
