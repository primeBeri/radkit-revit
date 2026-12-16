using System.Collections.Generic;
using System.Linq;
using RadKit.Revit.Core.Ribbon;
using RadKit.Revit.SDK.Config;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Pins <see cref="RibbonSyncPlanner"/>, the Revit-free half of a ribbon hot reload (TASK-192): one test per
/// <c>.claude/rules/ribbon.md</c> › Hot-reload sync rule, plus the panel-level rules. The slot-name resolver and the
/// live-item snapshot are fakes here; in production they are <c>RibbonBuilder.GetLivePanelItemNames</c> and
/// <c>RibbonPanel.GetItems()</c>, both behind the RevitAPIUI load wall.
/// </summary>
public class RibbonSyncPlannerTests
{
    private const string Tab = "Tab";

    private static ButtonConfig Push(string name) => new() { Type = ButtonType.Push, Name = name, Command = "Cmd" };

    private static ButtonConfig Stack(string name, params ButtonConfig[] children) =>
        new() { Type = ButtonType.Stack, Name = name, Stacked = [.. children] };

    private static ButtonConfig Pulldown(string name) => new() { Type = ButtonType.Pulldown, Name = name };

    private static ButtonConfig Marker(ButtonType type) => new() { Type = type };

    private static PanelConfig Panel(string name, params ButtonConfig[] buttons) => new() { Name = name, Buttons = [.. buttons] };

    private static List<RibbonConfig> Ribbon(params PanelConfig[] panels) => [new RibbonConfig { Tab = Tab, Panels = [.. panels] }];

    private static PanelKey Key(string panel, string tab = Tab) => new(tab, panel);

    /// <summary>The fake resolver: a push owns "panel/name", a stack its children's names, a pulldown its face, a marker nothing.</summary>
    private static IReadOnlyList<string> Names(string panel, ButtonConfig button) => button.Type switch
    {
        ButtonType.Push => [$"{panel}/{button.Name}"],
        ButtonType.Stack => [.. button.Stacked.SelectMany(c => Names(panel, c))],
        ButtonType.Pulldown => [$"{panel}/{button.Name}#face"],
        _ => [],
    };

    private static RibbonSyncPlan Plan(
        Dictionary<PanelKey, MaterialisedPanel> built,
        List<RibbonConfig> declared,
        params string[] liveItems)
        => RibbonSyncPlanner.Plan(built, declared, Names, _ => liveItems.ToHashSet());

    private static Dictionary<PanelKey, MaterialisedPanel> Built(params PanelConfig[] panels)
        => panels.ToDictionary(p => Key(p.Name), p => new MaterialisedPanel(p, Shown: true));

    // ── Button rules (ribbon.md › Hot-reload sync) ─────────────────────────────────────────────

    [Fact]
    public void RemovedKey_HidesEveryNameItOwns()
    {
        var plan = Plan(Built(Panel("P", Push("A"), Stack("S", Push("S1"), Push("S2")))), Ribbon(Panel("P", Push("A"))),
            "P/A", "P/S1", "P/S2");

        var hide = Assert.Single(plan.Buttons);
        Assert.Equal(ButtonSyncKind.Hide, hide.Kind);
        Assert.Equal("S", hide.Button.Name);
        Assert.Equal(["P/S1", "P/S2"], hide.ItemNames);
        Assert.Equal((RibbonSyncTier.Applied, "removed"), (hide.Tier, hide.Reason));
    }

    [Fact]
    public void RemovedKey_ThatOwnsNoLiveItem_IsLeftAlone()
    {
        // A gate-failed button or an unbuildable stack materialised nothing, so there is nothing to hide (this fake's
        // Names gives a resource link none, as the real one does for a button its gate refused).
        var gated = new ButtonConfig { Type = ButtonType.ResourceLink, Name = "L" };
        var plan = Plan(Built(Panel("P", Push("A"), gated)), Ribbon(Panel("P", Push("A"))), "P/A");

        Assert.Empty(plan.Buttons);
    }

    [Fact]
    public void AddedKey_WhoseNamesAreAllLive_IsRestored()
    {
        // Hidden earlier this session: Revit's name registry is append-only, so it must be shown, never rebuilt.
        var plan = Plan(Built(Panel("P", Push("A"))), Ribbon(Panel("P", Push("A"), Stack("S", Push("S1"), Push("S2")))),
            "P/A", "P/S1", "P/S2");

        var restore = Assert.Single(plan.Buttons);
        Assert.Equal(ButtonSyncKind.Restore, restore.Kind);
        Assert.Equal(["P/S1", "P/S2"], restore.ItemNames);
        Assert.Equal((RibbonSyncTier.Applied, "restored"), (restore.Tier, restore.Reason));
    }

    [Fact]
    public void AddedKey_WithNoLiveName_IsBuilt_AtThePanelEnd()
    {
        var plan = Plan(Built(Panel("P", Push("A"))), Ribbon(Panel("P", Push("A"), Push("B"))), "P/A");

        var build = Assert.Single(plan.Buttons);
        Assert.Equal(ButtonSyncKind.Build, build.Kind);
        Assert.Equal("B", build.Button.Name);
        Assert.Equal(["P/B"], build.ItemNames);
        Assert.Equal(RibbonSyncTier.ApproximatelyPlaced, build.Tier);
        Assert.Equal("added at the end of the panel — its declared position applies after a restart", build.Reason);
    }

    [Fact]
    public void AddedKey_InAPanelThatDeclaresASlideout_SaysItLandsInTheSlideout()
    {
        var plan = Plan(Built(Panel("P", Push("A"), Marker(ButtonType.Slideout))),
            Ribbon(Panel("P", Push("A"), Marker(ButtonType.Slideout), Push("B"))), "P/A");

        var build = Assert.Single(plan.Buttons);
        Assert.Equal(ButtonSyncKind.Build, build.Kind);
        Assert.Equal("added into the panel's slideout — its declared position applies after a restart", build.Reason);
    }

    [Fact]
    public void AddedKey_WhoseNamesArePartlyLive_NeedsARestart_AndIsNotBuilt()
    {
        // Building it would collide with the live names in Revit's append-only registry.
        var plan = Plan(Built(Panel("P", Push("A"))), Ribbon(Panel("P", Push("A"), Stack("S", Push("S1"), Push("S2")))),
            "P/A", "P/S1");

        var partial = Assert.Single(plan.Buttons);
        Assert.Equal(ButtonSyncKind.PartialMatch, partial.Kind);
        Assert.Equal(RibbonSyncTier.RestartRequired, partial.Tier);
        Assert.Equal("partially matches items already registered this session — cannot be rebuilt in-session", partial.Reason);
    }

    [Fact]
    public void SurvivingKey_WhoseContentChanged_HidesStaleNames_RestoresLiveOnes_AndCountsUnbuildableOnes()
    {
        var plan = Plan(
            Built(Panel("P", Stack("S", Push("Old"), Push("Kept")))),
            Ribbon(Panel("P", Stack("S", Push("Kept"), Push("Back"), Push("New")))),
            "P/Old", "P/Kept", "P/Back");

        Assert.Collection(plan.Buttons,
            a => Assert.Equal((ButtonSyncKind.HideStaleItem, "P/Old", RibbonSyncTier.Applied, "stale item hidden"),
                (a.Kind, a.ItemNames.Single(), a.Tier, a.Reason)),
            a => Assert.Equal((ButtonSyncKind.RestoreItem, "P/Back", RibbonSyncTier.Applied, "item restored"),
                (a.Kind, a.ItemNames.Single(), a.Tier, a.Reason)),
            a => Assert.Equal((ButtonSyncKind.UnbuildableItems, RibbonSyncTier.RestartRequired,
                    "1 new item(s) inside an existing stack/composite cannot be added in-session"),
                (a.Kind, a.Tier, a.Reason)));
    }

    [Fact]
    public void SurvivingKey_WhoseStaleNameIsNotLive_HasNothingToHide()
    {
        var plan = Plan(Built(Panel("P", Stack("S", Push("Old"), Push("Kept")))),
            Ribbon(Panel("P", Stack("S", Push("Kept"), Push("Kept2")))), "P/Kept", "P/Kept2");

        Assert.Equal([ButtonSyncKind.RestoreItem], plan.Buttons.Select(a => a.Kind));
    }

    [Fact]
    public void SurvivingDropdown_IsReconciledInsideItsFace_ButNotWhenItsTypeChanged()
    {
        var split = new ButtonConfig { Type = ButtonType.SplitButton, Name = "D" };
        var same = Plan(Built(Panel("P", Pulldown("D"))), Ribbon(Panel("P", Pulldown("D"))), "P/D#face");
        var changed = Plan(Built(Panel("P", Pulldown("D"))), Ribbon(Panel("P", split)), "P/D#face");

        var sync = Assert.Single(same.Buttons);
        Assert.Equal(ButtonSyncKind.SyncDropdown, sync.Kind);
        Assert.Equal("D", sync.OldButton!.Name);
        Assert.Null(sync.Reason);   // SyncDropdownContents reports each dropdown item itself
        Assert.DoesNotContain(changed.Buttons, a => a.Kind == ButtonSyncKind.SyncDropdown);
    }

    [Fact]
    public void ButtonActions_HideBeforeTheyAdd_AndAddBeforeTheyDiffSurvivors()
    {
        // The executor hides while the panels are still hidden (no flicker), then shows them and adds.
        var plan = Plan(
            Built(Panel("P", Push("Gone"), Stack("S", Push("S1"), Push("S2")))),
            Ribbon(Panel("P", Stack("S", Push("S1"), Push("S3")), Push("New"))),
            "P/Gone", "P/S1", "P/S2");

        Assert.Equal([ButtonSyncKind.Hide, ButtonSyncKind.Build, ButtonSyncKind.HideStaleItem, ButtonSyncKind.UnbuildableItems],
            plan.Buttons.Select(a => a.Kind));
    }

    // ── Panel rules (TASK-192) ─────────────────────────────────────────────────────────────────

    [Fact]
    public void NothingChanged_ShowsEveryPanel_AndPlansNoButtonWork()
    {
        var plan = Plan(Built(Panel("P", Push("A")), Panel("Q", Push("B"))),
            Ribbon(Panel("P", Push("A")), Panel("Q", Push("B"))), "P/A", "Q/B");

        Assert.Equal([(PanelSyncKind.Show, Key("P")), (PanelSyncKind.Show, Key("Q"))], plan.Panels.Select(p => (p.Kind, p.Key)));
        Assert.All(plan.Panels, p => Assert.True(p.WasShown));
        Assert.Empty(plan.Buttons);
    }

    [Fact]
    public void APanelRefusedForARevitLimit_IsNotPlanned_AtALaterSync()
    {
        // TASK-306: Revit's tab and panel limits never lift in-session, so a refused panel tried at every sync only
        // logged an error and claimed a restart would cure it. Its note on the module's row already says why.
        var plan = RibbonSyncPlanner.Plan(
            Built(Panel("P", Push("A"))),
            Ribbon(Panel("P", Push("A")), Panel("Refused", Push("B")), Panel("New", Push("C"))),
            Names,
            _ => new HashSet<string> { "P/A" },
            refused: new HashSet<PanelKey> { Key("Refused") });

        Assert.Equal([(PanelSyncKind.Show, Key("P")), (PanelSyncKind.Build, Key("New"))], plan.Panels.Select(p => (p.Kind, p.Key)));
        Assert.Empty(plan.Buttons);
    }

    [Fact]
    public void ANewPanel_IsBuilt_OnItsOwn()
    {
        var plan = Plan(Built(Panel("P", Push("A"))), Ribbon(Panel("P", Push("A")), Panel("New", Push("B"))), "P/A");

        Assert.Equal([(PanelSyncKind.Show, Key("P")), (PanelSyncKind.Build, Key("New"))], plan.Panels.Select(p => (p.Kind, p.Key)));
        Assert.Equal("New", plan.Panels[1].Config.Name);
        Assert.Empty(plan.Buttons);   // its buttons are built with it, not diffed
    }

    [Fact]
    public void ARemovedPanel_IsHiddenWhole_AndItsButtonsAreLeftAsTheyAre()
    {
        var plan = Plan(Built(Panel("P", Push("A")), Panel("Gone", Push("B"))), Ribbon(Panel("P", Push("A"))), "P/A", "Gone/B");

        var hide = Assert.Single(plan.Panels, p => p.Kind == PanelSyncKind.Hide);
        Assert.Equal(Key("Gone"), hide.Key);
        Assert.True(hide.WasShown);
        Assert.Empty(plan.Buttons);
    }

    [Fact]
    public void APanelRemovedEarlier_StaysHidden_WithoutBeingReportedAgain()
    {
        var built = Built(Panel("P", Push("A")));
        built[Key("Gone")] = new MaterialisedPanel(Panel("Gone", Push("B")), Shown: false);

        var plan = Plan(built, Ribbon(Panel("P", Push("A"))), "P/A");

        var hide = Assert.Single(plan.Panels, p => p.Kind == PanelSyncKind.Hide);
        Assert.False(hide.WasShown);
    }

    [Fact]
    public void ARemovedPanelThatComesBack_IsShownAgain_AndDiffedAgainstWhatItWasHiddenWith()
    {
        var built = new Dictionary<PanelKey, MaterialisedPanel>
        {
            [Key("Back")] = new(Panel("Back", Push("A"), Push("B")), Shown: false),
        };

        var plan = Plan(built, Ribbon(Panel("Back", Push("A"), Push("C"))), "Back/A", "Back/B");

        var show = Assert.Single(plan.Panels);
        Assert.Equal((PanelSyncKind.Show, false), (show.Kind, show.WasShown));
        Assert.Equal([(ButtonSyncKind.Hide, "B"), (ButtonSyncKind.Build, "C")], plan.Buttons.Select(a => (a.Kind, a.Button.Name)));
    }

    [Fact]
    public void APanelMovedToAnotherTab_HidesTheOld_AndBuildsTheNew()
    {
        var declared = new List<RibbonConfig> { new() { Tab = "Other", Panels = [Panel("P", Push("A"))] } };

        var plan = Plan(Built(Panel("P", Push("A"))), declared, "P/A");

        Assert.Equal([(PanelSyncKind.Hide, Key("P")), (PanelSyncKind.Build, Key("P", "Other"))],
            plan.Panels.Select(p => (p.Kind, p.Key)));
    }

    [Fact]
    public void NothingBuiltYet_BuildsEveryDeclaredPanel()
    {
        // A module disabled at startup, enabled later (TASK-210): nothing materialised, so everything is new.
        var plan = Plan([], Ribbon(Panel("P", Push("A")), Panel("Q", Push("B"))));

        Assert.Equal([PanelSyncKind.Build, PanelSyncKind.Build], plan.Panels.Select(p => p.Kind));
        Assert.Empty(plan.Buttons);
    }

    [Fact]
    public void APanelDeclaredTwiceInATab_IsOnePanel_WithBothDeclarationsButtons()
    {
        // Legal (only button names must be unique in a panel), and the builder builds both into the one live panel.
        var first = Panel("P", Push("A"));
        first.Order = 7;
        var plan = Plan([], Ribbon(first, Panel("P", Push("B"))));

        var build = Assert.Single(plan.Panels);
        Assert.Equal(["A", "B"], build.Config.Buttons.Select(b => b.Name));
        Assert.Equal(7, build.Config.Order);
    }

    [Fact]
    public void APanelDeclaredTwice_IsDiffedAsOne_SoAButtonInItsSecondDeclarationIsKept()
    {
        var built = Built(Panel("P", Push("A"), Push("B")));

        var plan = Plan(built, Ribbon(Panel("P", Push("A")), Panel("P", Push("B"))), "P/A", "P/B");

        Assert.Empty(plan.Buttons);
    }

    [Fact]
    public void ThePanelNameInTwoTabs_IsTwoPanels()
    {
        var declared = new List<RibbonConfig>
        {
            new() { Tab = Tab, Panels = [Panel("P", Push("A"))] },
            new() { Tab = "Other", Panels = [Panel("P", Push("B"))] },
        };

        var plan = Plan(Built(Panel("P", Push("A"))), declared, "P/A");

        Assert.Equal([(PanelSyncKind.Show, Key("P")), (PanelSyncKind.Build, Key("P", "Other"))],
            plan.Panels.Select(p => (p.Kind, p.Key)));
        Assert.Empty(plan.Buttons);
    }

    // ---- TASK-361: markers are keyed by type and occurrence, not by the blank name they share ----

    [Fact]
    public void ASecondSeparator_IsBuilt_ThoughOneWasThereAlready()
    {
        var plan = Plan(Built(Panel("P", Push("A"), Marker(ButtonType.Separator))),
            Ribbon(Panel("P", Marker(ButtonType.Separator), Push("A"), Marker(ButtonType.Separator))), "P/A");

        var build = Assert.Single(plan.Buttons);
        Assert.Equal((ButtonSyncKind.Build, ButtonType.Separator), (build.Kind, build.Button.Type));
    }

    [Fact]
    public void ARemovedSeparator_IsReportedForTheNextRestart()
    {
        // It has no name or API item, so it cannot be hidden: it stays drawn until a restart.
        var plan = Plan(Built(Panel("P", Push("A"), Marker(ButtonType.Separator), Push("B"))),
            Ribbon(Panel("P", Push("A"), Push("B"))), "P/A", "P/B");

        var removed = Assert.Single(plan.Buttons);
        Assert.Equal((ButtonSyncKind.AfterRestart, RibbonSyncTier.RestartRequired, "a separator was removed — it goes after a restart"),
            (removed.Kind, removed.Tier, removed.Reason));
        Assert.Empty(removed.ItemNames);
    }

    [Fact]
    public void ASlideoutAdded_ToAPanelWithASeparator_IsReportedForTheNextRestart()
    {
        var plan = Plan(Built(Panel("P", Push("A"), Marker(ButtonType.Separator), Push("B"))),
            Ribbon(Panel("P", Push("A"), Marker(ButtonType.Separator), Push("B"), Marker(ButtonType.Slideout))), "P/A", "P/B");

        var added = Assert.Single(plan.Buttons);
        Assert.Equal((ButtonSyncKind.AfterRestart, "a slideout was added"), (added.Kind, added.Reason));
    }

    [Fact]
    public void ARemovedSlideout_IsReportedForTheNextRestart()
    {
        // Its buttons stay behind the panel's expand arrow until the panel is built again.
        var plan = Plan(Built(Panel("P", Push("A"), Marker(ButtonType.Slideout), Push("B"))),
            Ribbon(Panel("P", Push("A"), Push("B"))), "P/A", "P/B");

        var removed = Assert.Single(plan.Buttons);
        Assert.Equal((ButtonSyncKind.AfterRestart, RibbonSyncTier.RestartRequired,
            "the slideout was removed — its buttons leave it after a restart"), (removed.Kind, removed.Tier, removed.Reason));
    }

    [Fact]
    public void ASlideoutSwappedForASeparator_ReportsBoth()
    {
        var plan = Plan(Built(Panel("P", Push("A"), Marker(ButtonType.Slideout), Push("B"))),
            Ribbon(Panel("P", Push("A"), Marker(ButtonType.Separator), Push("B"))), "P/A", "P/B");

        Assert.Equal([(ButtonSyncKind.AfterRestart, ButtonType.Slideout), (ButtonSyncKind.Build, ButtonType.Separator)],
            plan.Buttons.Select(a => (a.Kind, a.Button.Type)));
    }

    [Fact]
    public void UnchangedMarkers_PlanNothing()
    {
        var panel = Panel("P", Push("A"), Marker(ButtonType.Separator), Push("B"), Marker(ButtonType.Separator),
            Marker(ButtonType.Slideout), Push("C"));

        Assert.Empty(Plan(Built(panel), Ribbon(panel), "P/A", "P/B", "P/C").Buttons);
    }

    [Fact]
    public void AnAddedTopLevelSeparator_IsBuilt_AtTheEndOfThePanel()
    {
        // TASK-362: a top-level separator is drawn (RibbonPanel.AddSeparator), so one added to a kept panel is built like
        // any new item: appended at the panel end, with no live item name of its own. (TASK-305 planned nothing while it
        // was never drawn.)
        var plan = Plan(Built(Panel("P", Push("A"))), Ribbon(Panel("P", Push("A"), Marker(ButtonType.Separator))), "P/A");

        var build = Assert.Single(plan.Buttons);
        Assert.Equal((ButtonSyncKind.Build, ButtonType.Separator, RibbonSyncTier.ApproximatelyPlaced),
            (build.Kind, build.Button.Type, build.Tier));
        Assert.Empty(build.ItemNames);
        Assert.StartsWith("a separator was added at the end of the panel", build.Reason);
    }

    [Fact]
    public void AnAddedSlideout_IsReportedForTheNextRestart_AndNothingIsBuilt()
    {
        // TASK-305: the slideout is made only while a panel is built (AddSlideOut), so one added to a kept panel takes effect
        // at the next start; the buttons after it stay where they are until then.
        var plan = Plan(Built(Panel("P", Push("A"))), Ribbon(Panel("P", Push("A"), Marker(ButtonType.Slideout))), "P/A");

        var action = Assert.Single(plan.Buttons);
        Assert.Equal((ButtonSyncKind.AfterRestart, ButtonType.Slideout, RibbonSyncTier.RestartRequired),
            (action.Kind, action.Button.Type, action.Tier));
        Assert.Equal("a slideout was added", action.Reason);
        Assert.Empty(action.ItemNames);
    }

    [Fact]
    public void AnAddedSlideout_IsNoticed_UnderAppliesAfterARestart()
    {
        var report = new RibbonSyncReport("m");
        report.Add(RibbonSyncTier.RestartRequired, "Tools", string.Empty, "a slideout was added");

        Assert.Equal(["Applies only after a Revit restart:", "  • panel 'Tools' — a slideout was added"],
            RibbonSyncReport.ComposeNoticeLines([report]));
    }

    [Fact]
    public void EachPanelIsDiffedAgainstItsOwnLiveItems()
    {
        var plan = RibbonSyncPlanner.Plan(
            Built(Panel("P", Push("A")), Panel("Q", Push("A"))),
            Ribbon(Panel("P", Push("A"), Push("X")), Panel("Q", Push("A"), Push("X"))),
            Names,
            key => key.Panel == "P" ? new HashSet<string> { "P/A", "P/X" } : new HashSet<string> { "Q/A" });

        Assert.Equal([("P", ButtonSyncKind.Restore), ("Q", ButtonSyncKind.Build)],
            plan.Buttons.Select(a => (a.Panel.Panel, a.Kind)));
    }

    // ---- TASK-307: a button that failed to build is left out of the panel's baseline, so the next sync tries it again ----

    [Fact]
    public void Built_LeavesOutTheButtonsThatFailed_AndKeepsTheRest()
    {
        var config = new PanelConfig { Name = "P", Order = 7, Buttons = [Push("A"), Push("B"), Push("C")] };

        var built = RibbonSyncPlanner.Built(config, ["B"]);

        Assert.Equal(("P", 7), (built.Name, built.Order));
        Assert.Equal(["A", "C"], built.Buttons.Select(b => b.Name));
        Assert.Equal(["A", "B", "C"], config.Buttons.Select(b => b.Name));   // the manifest's config is not changed
    }

    [Fact]
    public void Built_WithNothingFailed_IsTheConfigItself()
    {
        var config = Panel("P", Push("A"));

        Assert.Same(config, RibbonSyncPlanner.Built(config, []));
    }

    [Fact]
    public void Built_CopiesEveryPropertyOfPanelConfig()
    {
        // Built copies a PanelConfig by hand: a new property must be copied there too, or the baseline loses it.
        Assert.Equal(["Buttons", "Name", "Order"], typeof(PanelConfig).GetProperties().Select(p => p.Name).Order());
    }

    [Fact]
    public void AButtonLeftOutOfTheBaseline_IsBuiltByTheNextSync()
    {
        // The next sync sees it as added: nothing of it is live, so it is built (appended at the panel end).
        var plan = Plan(Built(RibbonSyncPlanner.Built(Panel("P", Push("A"), Push("B")), ["B"])),
            Ribbon(Panel("P", Push("A"), Push("B"))), "P/A");

        var build = Assert.Single(plan.Buttons);
        Assert.Equal((ButtonSyncKind.Build, "B"), (build.Kind, build.Button.Name));
    }
}
