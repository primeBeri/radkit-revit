using System.Collections.Generic;
using System.Linq;
using RadKit.Revit.Core.Ribbon;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-145 (V1-06): the Revit-free panel plan behind <c>RibbonBuilder.BuildAll</c>. One bad or
/// over-limit declaration is skipped with a reason naming the Revit limit; the panels after it are
/// still built.
/// </summary>
public sealed class PanelPlanTests
{
    private sealed record Decl(string Tab, string Panel, int Order = 0, string Module = "m");

    private static readonly string[] CoreTab = { "RAD·kit" };

    private static List<PanelPlanEntry<Decl>> Plan(
        IEnumerable<Decl> decls, IReadOnlyCollection<string>? existing = null, PanelOwnership? ownership = null)
        => PanelPlan.Create(decls, d => d.Tab, d => d.Order, d => d.Panel, d => ("guid-" + d.Module, d.Module),
            existing ?? CoreTab, ownership ?? new PanelOwnership());

    [Fact]
    public void ValidDeclarations_AllBuild_InPanelOrderingSequence()
    {
        var plan = Plan(new[] { new Decl("B", "p2", 2), new Decl("A", "p1"), new Decl("B", "p1", 1) });

        Assert.All(plan, e => Assert.True(e.Build));
        Assert.Equal(new[] { "A/p1", "B/p1", "B/p2" }, plan.Select(e => $"{e.TabName}/{e.PanelName}"));
    }

    [Theory]
    [InlineData("", "p")]
    [InlineData("  ", "p")]
    [InlineData("T", "")]
    [InlineData("T", " ")]
    public void ABlankTabOrPanel_IsSkipped_AndTheNextPanelStillBuilds(string tab, string panel)
    {
        var plan = Plan(new[] { new Decl(tab, panel), new Decl("Z", "after") });

        Assert.False(plan.Single(e => e.Item.Panel == panel && e.Item.Tab == tab).Build);
        Assert.Contains("blank", plan.Single(e => e.Item.Panel == panel && e.Item.Tab == tab).SkipReason);
        Assert.True(plan.Single(e => e.PanelName == "after").Build);
    }

    [Fact]
    public void ATabBeyondTheCustomTabLimit_IsSkipped_NamingTheLimit_AndExistingTabsStillBuild()
    {
        // Core's tab is one of the 20; 19 module tabs fit, the 20th module tab does not.
        var decls = Enumerable.Range(1, 20).Select(i => new Decl($"Tab{i:00}", "p"))
            .Append(new Decl("RAD·kit", "module panel on Core's tab"))
            .ToList();

        var plan = Plan(decls);

        var refused = plan.Where(e => !e.Build).ToList();
        var entry = Assert.Single(refused);
        Assert.Equal("Tab20", entry.TabName);
        Assert.Contains("20 custom tabs", entry.SkipReason);
        Assert.True(plan.Single(e => e.TabName == "RAD·kit").Build);
    }

    [Fact]
    public void EveryPanelOfARefusedTab_IsSkipped()
    {
        var decls = Enumerable.Range(1, 19).Select(i => new Decl($"Tab{i:00}", "p"))
            .Append(new Decl("Tab20", "first")).Append(new Decl("Tab20", "second"))
            .ToList();

        var plan = Plan(decls);

        Assert.All(plan.Where(e => e.TabName == "Tab20"), e => Assert.False(e.Build));
        Assert.Equal(19, plan.Count(e => e.Build));
    }

    [Fact]
    public void ALimitReason_IsOneText_WhereverTheRefusalIsFound_AndIsTheOnlyLastingOne()
    {
        // TASK-306: the plan's own skip and Revit's refusal at build time note the same text, so the module's row carries
        // one note per panel; and only a limit is remembered for the session (a conflict is cured by a rename).
        Assert.Contains("other add-ins' tabs count against it", PanelPlan.TabLimitReason("T"));
        Assert.Contains("another add-in's panels count against it", PanelPlan.PanelLimitReason("T"));
        Assert.True(PanelPlan.IsLimitReason("T", PanelPlan.TabLimitReason("T")));
        Assert.True(PanelPlan.IsLimitReason("T", PanelPlan.PanelLimitReason("T")));
        Assert.False(PanelPlan.IsLimitReason("T", PanelPlan.TabLimitReason("Other")));
        Assert.False(PanelPlan.IsLimitReason("T", "the tab name is blank"));
        Assert.False(PanelPlan.IsLimitReason("T", "Revit refused to create tab 'T' (boom)"));
    }

    [Fact]
    public void APanelBeyondThePanelLimit_IsSkipped_NamingTheLimit()
    {
        var decls = Enumerable.Range(1, 101).Select(i => new Decl("T", $"p{i:000}", i)).ToList();

        var plan = Plan(decls);

        var entry = Assert.Single(plan, e => !e.Build);
        Assert.Equal("p101", entry.PanelName);
        Assert.Contains("100 panels", entry.SkipReason);
    }

    [Fact]
    public void TheSamePanelDeclaredTwiceByOneModule_CountsOnceAgainstThePanelLimit()
    {
        var decls = Enumerable.Range(1, 100).Select(i => new Decl("T", $"p{i:000}", i))
            .Append(new Decl("T", "p001", 1))
            .ToList();

        Assert.All(Plan(decls), e => Assert.True(e.Build));
    }

    // decision-016: a panel belongs to one module.

    [Fact]
    public void ASecondModulesPanelOfTheSameName_IsSkippedAsAConflict_NamingBothModules()
    {
        var plan = Plan(new[]
        {
            new Decl("Shared", "Tools", 1, Module: "acme.first"),
            new Decl("Shared", "Tools", 1, Module: "acme.second"),
            new Decl("Shared", "After", 2, Module: "acme.second"),
        });

        var first = plan.Single(e => e.Item.Module == "acme.first");
        var second = plan.Single(e => e.Item.Module == "acme.second" && e.PanelName == "Tools");
        Assert.True(first.Build);
        Assert.False(second.Build);
        Assert.True(second.Conflict);
        Assert.Contains("acme.first", second.SkipReason);
        Assert.Contains("acme.second", second.SkipReason);
        Assert.True(plan.Single(e => e.PanelName == "After").Build); // the tab is still shared
    }

    [Fact]
    public void TheSamePanelNameInDifferentTabs_BelongsToEachModule()
    {
        var plan = Plan(new[] { new Decl("A", "Tools", Module: "one"), new Decl("B", "Tools", Module: "two") });

        Assert.All(plan, e => Assert.True(e.Build));
    }

    [Fact]
    public void LimitSkips_AreNotConflicts()
    {
        var plan = Plan(new[] { new Decl("", "p") });

        Assert.False(plan.Single().Build);
        Assert.False(plan.Single().Conflict);
    }

    [Fact]
    public void ThePlanClaimsInTheSessionOwnership_SoALaterModuleIsRefused()
    {
        var ownership = new PanelOwnership();
        Plan(new[] { new Decl("Shared", "Tools", Module: "first") }, ownership: ownership);

        Assert.Null(ownership.Claim("Shared", "Tools", "guid-first", "first")); // its owner, again (reload)
        var refused = ownership.Claim("Shared", "Tools", "guid-later", "later");
        Assert.NotNull(refused);
        Assert.Contains("'first'", refused);
        Assert.Contains("'later'", refused);
        Assert.Null(ownership.Claim("Shared", "Other", "guid-later", "later")); // a new name is free
    }

    [Fact]
    public void TheOwnersNewIdAfterAnUpdate_IsWhatLaterMessagesName()
    {
        var ownership = new PanelOwnership();
        ownership.Claim("T", "P", "guid-a", "old-id");
        ownership.Claim("T", "P", "guid-a", "new-id"); // same GUID, renamed id (an update)

        var refused = ownership.Claim("T", "P", "guid-b", "other");

        Assert.Contains("'new-id'", refused);
        Assert.DoesNotContain("old-id", refused);
        Assert.Contains("until Revit restarts", refused);
    }

    [Fact]
    public void ForATie_TheFirstInInputOrderKeepsThePanel()
    {
        // BuildAll orders modules by id before planning; the plan's stable sort keeps that order for ties.
        var plan = Plan(new[] { new Decl("T", "P", 1, Module: "a.first"), new Decl("T", "P", 1, Module: "b.second") });

        Assert.True(plan.Single(e => e.Item.Module == "a.first").Build);
        Assert.True(plan.Single(e => e.Item.Module == "b.second").Conflict);
    }
}