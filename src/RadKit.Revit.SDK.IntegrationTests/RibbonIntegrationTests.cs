using System;
using System.IO;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Events;
using NUnit.Framework;
using RadKit.Revit.Core.Commands;
using RadKit.Revit.Core.Icons;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Ribbon;
using RadKit.Revit.SDK.Testing;
using static RadKit.Revit.SDK.IntegrationTests.IntegrationTestSupport;

namespace RadKit.Revit.SDK.IntegrationTests;

/// <summary>
/// In-Revit coverage of the ribbon + cross-ALC command-dispatch path (TASK-027): ribbon construction,
/// proxy dispatch to the correct module command, availability gating per preset, and proxy-slot
/// stability across hot-reload. Complements the loader tests (TASK-026) and runs in viewer mode.
/// </summary>
public class RibbonIntegrationTests
{
    private static readonly Guid RibbonGuid = Guid.Parse("a0270000-0000-0000-0000-000000000001");
    private static readonly Guid AvailGuid = Guid.Parse("a0270000-0000-0000-0000-0000000000a0");
    private const string CommandClass = "RadKit.Fixtures.RibbonFixtureModule.PingCommand";
    private const string CoreTab = "RAD·kit";   // created at startup by the production Core add-in (App.cs)
    private const string Panel = "RAD·kit IntegTest";
    private const string Button = "Ping";
    private static readonly Guid LateTabGuid = Guid.Parse("a0270000-0000-0000-0000-0000000000b0");
    private const string LateTab = "RAD·kit LateTab";       // created by no one at startup
    private const string LatePanel = "RAD·kit LatePanel";
    // TASK-219: each test that builds a fixture ribbon uses its own GUID and panel. Revit's item-name registry is
    // append-only, so a second build of the same identity fails on every button (logged, not thrown).
    private static readonly Guid CompositeGuid = Guid.Parse("a0270000-0000-0000-0000-0000000000c0");
    private const string CompositePanel = "RAD·kit IntegComposite";
    // TASK-192: panel-level reloads, each on its own identity too.
    private static readonly Guid PanelsGuid = Guid.Parse("a0270000-0000-0000-0000-0000000000d0");
    private const string PanelsPanel = "RAD·kit IntegPanels";
    private const string PanelsExtra = "RAD·kit IntegPanels2";
    private static readonly Guid MovedGuid = Guid.Parse("a0270000-0000-0000-0000-0000000000e0");
    private const string MovedPanel = "RAD·kit IntegMoved";
    private const string MovedTab = "RAD·kit MovedTab";
    private static readonly Guid EnableGuid = Guid.Parse("a0270000-0000-0000-0000-0000000000f0");
    private const string EnablePanel = "RAD·kit IntegEnable";
    private static readonly Guid FaultGuid = Guid.Parse("a0270000-0000-0000-0000-000000000100");
    private const string FaultPanel = "RAD·kit IntegFault";
    // TASK-307: a button that fails inside a panel built after start-up.
    private static readonly Guid RetryGuid = Guid.Parse("a0270000-0000-0000-0000-000000000130");
    private const string RetryPanel = "RAD·kit IntegRetry";
    private const string RetryExtra = "RAD·kit IntegRetry2";
    // TASK-362: top-level separators, built with their panel and added in a reload.
    private static readonly Guid SeparatorGuid = Guid.Parse("a0270000-0000-0000-0000-000000000140");
    private const string SeparatorPanel = "RAD·kit IntegSeparator";
    private const string SeparatorBuilt = "RAD·kit IntegSeparator2";
    private const string SeparatorAdded = "RAD·kit IntegSeparator3";
    // TASK-309: a module folder renamed while Revit runs.
    private static readonly Guid RenameGuid = Guid.Parse("a0270000-0000-0000-0000-000000000150");
    private const string RenamePanel = "RAD·kit IntegRenamed";
    // TASK-228: a panel another add-in made, under the name a module declares.
    private static readonly Guid ForeignGuid = Guid.Parse("a0270000-0000-0000-0000-000000000110");
    private const string ForeignTab = "RAD·kit ForeignTab";
    private const string ForeignPanel = "RAD·kit IntegForeign";
    // TASK-345: the fixture's buttons that declare no icon show the RAD·kit mark.
    private static readonly Guid MarkGuid = Guid.Parse("a0270000-0000-0000-0000-000000000120");
    private const string MarkPanel = "RAD·kit IntegMark";
    private static readonly Guid UnIconGuid = Guid.Parse("a0270000-0000-0000-0000-000000000121");
    private const string UnIconPanel = "RAD·kit IntegUnIcon";

    // A 1x1 PNG: any image that is not the mark.
    private static readonly byte[] OnePixelPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");

    private UIApplication _uiapp = null!;

    [OneTimeSetUp]
    public void Setup(UIApplication uiapp) => _uiapp = uiapp;

    [Test]
    public void Ribbon_BuildsPanelAndButton_AndKeepsProxySlotAcrossReload()
    {
        // The fixture builds into the production add-in's "RAD·kit" tab, so that tab is a precondition: it
        // proves Core started. Its absence fails the test (03 CQ-08): an ignored test hides a Core that
        // did not load, which is exactly what this tier exists to catch.
        AssertCoreTabPresent();

        var dir = BuildModulesDir("RibbonFixtureModule");
        var loader = new ModuleLoader();
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            var record = loader.SnapshotModules().Single();
            Assert.That(record.State, Is.EqualTo(ModuleState.Active));

            RibbonBuilder.BuildModuleRibbon(record, _uiapp);

            // AC #1 — the declared panel + button exist under the RAD·kit tab.
            var panel = _uiapp.GetRibbonPanels(CoreTab).FirstOrDefault(p => p.Name == Panel);
            Assert.That(panel, Is.Not.Null, "the declared panel should be created under the RAD·kit tab");
            Assert.That(ModuleRibbonRegistry.GetOrCreate(record).OwnedPanels, Does.Contain(panel));

            // The push button is named by its proxy slot's full type name.
            var slotBefore = ProxyTypePool.AssignCommandSlot(RibbonGuid, Panel, Button);
            Assert.That(slotBefore, Is.Not.Null, "the command pool should not be exhausted in this fixture");
            var buttonBefore = panel!.GetItems().FirstOrDefault(i => i.Name == slotBefore!.FullName);
            Assert.That(buttonBefore, Is.Not.Null, "the declared push button should exist");
            Assert.That(buttonBefore, Is.InstanceOf<PushButton>());

            // AC #4 — hot-reload keeps the same proxy slot and the button stays present + visible.
            loader.ReloadModule(RibbonGuid, _uiapp);

            var slotAfter = ProxyTypePool.AssignCommandSlot(RibbonGuid, Panel, Button);
            Assert.That(slotAfter, Is.SameAs(slotBefore), "the button must keep its proxy slot across reload");

            var panelAfter = _uiapp.GetRibbonPanels(CoreTab).First(p => p.Name == Panel);
            var buttonAfter = panelAfter.GetItems().FirstOrDefault(i => i.Name == slotAfter!.FullName);
            Assert.That(buttonAfter, Is.Not.Null, "the button must survive reload");
            Assert.That(buttonAfter!.Visible, Is.True, "the button must be visible after reload");
        }
        finally { CleanUp(loader, dir); }
    }

    [Test]
    public void Ribbon_CompositeButtons_SurviveReloadWithoutErrors()
    {
        // TASK-5 AC #6 — split / stack / slideout buttons must build and survive a hot-reload
        // without throwing (Revit's button-name registry is append-only — re-adding a name throws).
        AssertCoreTabPresent();

        var dir = RetargetedRibbonFixture(CompositeGuid, CompositePanel);
        var loader = new ModuleLoader();
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            var record = loader.SnapshotModules().Single();
            Assert.That(record.State, Is.EqualTo(ModuleState.Active));

            RibbonBuilder.BuildModuleRibbon(record, _uiapp);

            var panel = _uiapp.GetRibbonPanels(CoreTab).First(p => p.Name == CompositePanel);

            // Stacked children are real push buttons named by their command proxy slot full-name and
            // appear among the panel's items. (The split's dropdown items live inside the SplitButton.)
            var stackSlot = ProxyTypePool.AssignCommandSlot(CompositeGuid, CompositePanel, "StackPingA");
            var stackBtnBefore = panel.GetItems().FirstOrDefault(i => i.Name == stackSlot!.FullName);
            Assert.That(stackBtnBefore, Is.Not.Null, "stacked child button should be created");
            Assert.That(stackBtnBefore, Is.InstanceOf<PushButton>());

            // The slideout button is an ordinary top-level item — it must build too.
            var slideoutSlot = ProxyTypePool.AssignCommandSlot(CompositeGuid, CompositePanel, "SlideoutPing");
            Assert.That(panel.GetItems().FirstOrDefault(i => i.Name == slideoutSlot!.FullName), Is.Not.Null,
                "slideout button should be created");

            // TASK-097 — a dropdown resource-link item honours its `availability:` preset.
            AssertDropdownLinkAvailability(panel, CompositeGuid, CompositePanel, "after build");

            // AC #6 — reload must not throw, and the composite children must persist with their slots.
            Assert.DoesNotThrow(() => loader.ReloadModule(CompositeGuid, _uiapp));

            var stackSlotAfter = ProxyTypePool.AssignCommandSlot(CompositeGuid, CompositePanel, "StackPingA");
            Assert.That(stackSlotAfter, Is.SameAs(stackSlot), "stacked child keeps its proxy slot across reload");

            var panelAfter = _uiapp.GetRibbonPanels(CoreTab).First(p => p.Name == CompositePanel);
            var stackBtnAfter = panelAfter.GetItems().FirstOrDefault(i => i.Name == stackSlotAfter!.FullName);
            Assert.That(stackBtnAfter, Is.Not.Null, "stacked child must survive reload");
            Assert.That(stackBtnAfter!.Visible, Is.True, "stacked child must be visible after reload");

            AssertDropdownLinkAvailability(panelAfter, CompositeGuid, CompositePanel, "after reload");
        }
        finally { CleanUp(loader, dir); }
    }

    [Test]
    public void Ribbon_ATabThatDoesNotExistYet_IsCreatedAfterStartup_WithTheModulesPanel()
    {
        // TASK-210: a module disabled at startup, then enabled, is built by BuildModuleRibbon (via the
        // sync, as nothing was built for it). When it owns the only panel on its tab, nothing created that tab at
        // startup, and its ribbon used to be skipped until the next restart.
        var dir = RetargetedRibbonFixture(LateTabGuid, LatePanel, LateTab);
        var loader = new ModuleLoader();
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            var record = loader.SnapshotModules().Single();
            Assert.That(record.State, Is.EqualTo(ModuleState.Active), record.ErrorMessage);
            Assert.That(TabExists(LateTab), Is.False, $"precondition: no tab '{LateTab}' before the build");

            RibbonBuilder.BuildModuleRibbon(record, _uiapp);

            Assert.That(TabExists(LateTab), Is.True, "the missing tab should be created after startup");
            var panel = _uiapp.GetRibbonPanels(LateTab).FirstOrDefault(p => p.Name == LatePanel);
            Assert.That(panel, Is.Not.Null, "the module's panel should be built on its new tab");
            Assert.That(ModuleRibbonRegistry.GetOrCreate(record).OwnedPanels, Does.Contain(panel));
            var slot = ProxyTypePool.AssignCommandSlot(LateTabGuid, LatePanel, Button);
            Assert.That(panel!.GetItems().Any(i => i.Name == slot!.FullName), Is.True,
                "the panel's push button should be built too");
        }
        finally { CleanUp(loader, dir); }
    }

    [Test]
    public void Ribbon_APanelAnotherAddInMade_IsNotBuiltInto_NorHiddenOnDisable()
    {
        // TASK-228: Revit lists every add-in's panels on a tab, so the module used to adopt another add-in's panel of
        // the same name: its buttons landed there and its disable hid that panel. Made here through UIApplication, not
        // RAD·kit, as another add-in would make it.
        try { _uiapp.CreateRibbonTab(ForeignTab); }
        catch (Autodesk.Revit.Exceptions.ArgumentException) { }   // a rerun in the same session
        var foreign = _uiapp.GetRibbonPanels(ForeignTab).FirstOrDefault(p => p.Name == ForeignPanel)
                      ?? _uiapp.CreateRibbonPanel(ForeignTab, ForeignPanel);
        var itemsBefore = foreign.GetItems().Count;
        var dir = RetargetedRibbonFixture(ForeignGuid, ForeignPanel, ForeignTab);
        var loader = new ModuleLoader();
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            var record = loader.SnapshotModules().Single();
            Assert.That(record.State, Is.EqualTo(ModuleState.Active), record.ErrorMessage);

            var outcome = RibbonBuilder.BuildModuleRibbon(record, _uiapp).Single();

            Assert.That(outcome.SkipReason, Does.Contain("another add-in").And.Contain(ForeignPanel));
            Assert.That(outcome.Conflict, Is.True, "renaming the panel fixes it, not a restart");
            Assert.That(foreign.GetItems(), Has.Count.EqualTo(itemsBefore), "no button may land in the other add-in's panel");
            Assert.That(ModuleRibbonRegistry.GetOrCreate(record).OwnedPanels, Does.Not.Contain(foreign));
            RibbonBuilder.HideModulePanels(record);
            Assert.That(foreign.Visible, Is.True, "disabling the module must not hide the other add-in's panel");
        }
        finally { CleanUp(loader, dir); }
    }

    /// <summary>
    /// The names of the buttons a module's ribbon state tracks for the theme. By name, not by a typed match on the
    /// tuple: NUnit's <c>Matches&lt;T&gt;</c> throws, rather than fails, when an item is not a <c>T</c> (TASK-352).
    /// </summary>
    private static List<string> TrackedButtonNames(ModuleRecordState record) =>
        ModuleRibbonRegistry.GetOrCreate(record).TrackedButtons.Select(t => t.Button.Name).ToList();

    [Test]
    public void Ribbon_AButtonWithNoIcon_ShowsTheRadKitMark_AndIsTrackedForTheTheme_AcrossReload()
    {
        // TASK-345: the fixture's Ping button, its split button's items and its stacked buttons declare no icon. Each
        // shows the RAD·kit mark (IconResolver.Fallback) and is tracked, so a theme switch repaints it like any icon.
        AssertCoreTabPresent();

        var dir = RetargetedRibbonFixture(MarkGuid, MarkPanel);
        var loader = new ModuleLoader();
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            var record = loader.SnapshotModules().Single();
            Assert.That(record.State, Is.EqualTo(ModuleState.Active), record.ErrorMessage);
            RibbonBuilder.BuildModuleRibbon(record, _uiapp);
            AssertMarked(record, "after build");

            loader.ReloadModule(MarkGuid, _uiapp);
            AssertMarked(record, "after reload");
        }
        finally { CleanUp(loader, dir); }
    }

    [Test]
    public void Reload_AnIconRemovedFromTheManifest_ShowsTheMark_NotTheOldImage()
    {
        // TASK-345: a reload re-resolves every surviving button from the new manifest. A button whose icon: was removed
        // kept its last image before; it now shows the mark and stays tracked for the theme.
        AssertCoreTabPresent();

        var dir = RetargetedRibbonFixture(UnIconGuid, UnIconPanel);
        var huml = Path.Combine(dir, "RibbonFixtureModule", "module.huml");
        var original = File.ReadAllText(huml);
        var nl = original.Contains("\r\n") ? "\r\n" : "\n";
        const string pingTooltip = "tooltip: \"Integration-test ping command\"";
        Assert.That(original.Split(pingTooltip).Length, Is.EqualTo(2), "the fixture's Ping button changed shape: update this test");
        File.WriteAllText(huml, original.Replace(pingTooltip, $"{pingTooltip}{nl}            icon: \"ping-icon\""));
        var icons = Directory.CreateDirectory(Path.Combine(dir, "RibbonFixtureModule", "icons")).FullName;
        foreach (var variant in new[] { "16_D", "16_L", "32_D", "32_L" })
            File.WriteAllBytes(Path.Combine(icons, $"ping-icon_{variant}.png"), OnePixelPng);

        var loader = new ModuleLoader();
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            var record = loader.SnapshotModules().Single();
            Assert.That(record.State, Is.EqualTo(ModuleState.Active), record.ErrorMessage);
            RibbonBuilder.BuildModuleRibbon(record, _uiapp);
            var isDark = UIThemeManager.CurrentTheme == UITheme.Dark;
            var slot = ProxyTypePool.AssignCommandSlot(UnIconGuid, UnIconPanel, Button)!.FullName;
            PushButton Ping() => (PushButton)PanelOn(CoreTab, UnIconPanel).GetItems().Single(i => i.Name == slot);
            Assert.That(Ping().Image, Is.Not.Null.And.Not.SameAs(IconResolver.Fallback(16, isDark)), "precondition: Ping shows its own icon");

            File.WriteAllText(huml, original);
            loader.ReloadModule(UnIconGuid, _uiapp);

            Assert.That(Ping().Image, Is.SameAs(IconResolver.Fallback(16, isDark)), "after reload: Ping's icon was removed, so it shows the mark");
            Assert.That(Ping().LargeImage, Is.SameAs(IconResolver.Fallback(32, isDark)), "after reload: and the 32 px mark");
            Assert.That(TrackedButtonNames(record), Does.Contain(slot), "after reload: Ping is still tracked, so a theme switch repaints its mark");
        }
        finally { CleanUp(loader, dir); }
    }

    private void AssertMarked(ModuleRecordState record, string when)
    {
        var isDark = UIThemeManager.CurrentTheme == UITheme.Dark;
        var panel = PanelOn(CoreTab, MarkPanel);
        PushButton Named(string name) =>
            (PushButton)panel.GetItems().Single(i => i.Name == ProxyTypePool.AssignCommandSlot(MarkGuid, MarkPanel, name)!.FullName);

        var ping = Named(Button);
        Assert.That(ping.Image, Is.SameAs(IconResolver.Fallback(16, isDark)), $"{when}: Ping (no icon) should show the 16 px mark");
        Assert.That(ping.LargeImage, Is.SameAs(IconResolver.Fallback(32, isDark)), $"{when}: Ping (no icon) should show the 32 px mark");

        var stacked = Named("StackPingA");
        Assert.That(stacked.Image, Is.SameAs(IconResolver.Fallback(16, isDark)), $"{when}: a stacked button with no icon should show the 16 px mark");

        var splitItems = panel.GetItems().OfType<SplitButton>().Single().GetItems();
        Assert.That(splitItems, Is.Not.Empty);
        Assert.That(splitItems.Select(i => i.Image).ToList(), Is.All.SameAs(IconResolver.Fallback(16, isDark)),
            $"{when}: a split button's items with no icon should show the 16 px mark");

        var tracked = TrackedButtonNames(record);
        foreach (var name in new[] { ping.Name, stacked.Name }.Concat(splitItems.Select(i => i.Name)))
            Assert.That(tracked, Does.Contain(name), $"{when}: {name} (no icon) should be tracked, so a theme switch repaints its mark");
    }

    [Test]
    public void Reload_ANewPanel_IsBuiltOnItsOwn_ARemovedOne_IsHidden_AndDeclaredAgain_IsShownAgain()
    {
        // TASK-192 AC#4: a reload diffs panels against what was built. Before it, a new panel re-entered every built
        // panel (BuildModuleRibbon on the whole module) and a removed one stayed shown, empty.
        AssertCoreTabPresent();

        var dir = RetargetedRibbonFixture(PanelsGuid, PanelsPanel);
        var huml = Path.Combine(dir, "RibbonFixtureModule", "module.huml");
        var original = File.ReadAllText(huml);
        var loader = new ModuleLoader();
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            var record = loader.SnapshotModules().Single();
            Assert.That(record.State, Is.EqualTo(ModuleState.Active), record.ErrorMessage);
            RibbonBuilder.BuildModuleRibbon(record, _uiapp);
            var firstSlot = ProxyTypePool.AssignCommandSlot(PanelsGuid, PanelsPanel, Button)!;

            // Added: built on its own, the first panel untouched.
            File.WriteAllText(huml, original + ExtraPanel(PanelsExtra));
            var added = loader.ReloadModule(PanelsGuid, _uiapp)!;

            Assert.That(added.Items, Has.Some.Matches<RibbonSyncItem>(i =>
                i.PanelName == PanelsExtra && i.Tier == RibbonSyncTier.Applied && i.Reason == "new panel built"),
                "the new panel should be reported as built");
            Assert.That(added.Items.Where(i => i.Tier == RibbonSyncTier.RestartRequired), Is.Empty,
                "nothing in this change needs a restart");
            var extraSlot = ProxyTypePool.AssignCommandSlot(PanelsGuid, PanelsExtra, Button)!;
            var extra = PanelOn(CoreTab, PanelsExtra);
            Assert.That(extra.Visible, Is.True);
            Assert.That(extra.GetItems().Any(i => i.Name == extraSlot.FullName && i.Visible), Is.True,
                "the new panel's button should be built and visible");
            Assert.That(CommandRegistry.TryGetEntry(extraSlot.FullName!, out _), Is.True,
                "the new panel's button should dispatch");
            Assert.That(TrackedButtonNames(record), Does.Contain(extraSlot.FullName),
                "the new panel's button (it declares an icon) should be tracked for the theme");
            var first = PanelOn(CoreTab, PanelsPanel);
            Assert.That(first.Visible, Is.True);
            Assert.That(first.GetItems().Count(i => i.Name == firstSlot.FullName), Is.EqualTo(1),
                "the first panel must not be built again");

            // Removed: hidden whole, its button kept for when it comes back.
            File.WriteAllText(huml, original);
            var removed = loader.ReloadModule(PanelsGuid, _uiapp)!;

            Assert.That(removed.Items, Has.Some.Matches<RibbonSyncItem>(i =>
                i.PanelName == PanelsExtra && i.Reason == "panel removed"));
            Assert.That(PanelOn(CoreTab, PanelsExtra).Visible, Is.False, "a removed panel should be hidden");
            Assert.That(PanelOn(CoreTab, PanelsPanel).Visible, Is.True);
            Assert.That(CommandRegistry.TryGetEntry(extraSlot.FullName!, out _), Is.False,
                "a removed panel's button should not dispatch");

            // Declared again: shown, not rebuilt (Revit's item-name registry is append-only).
            File.WriteAllText(huml, original + ExtraPanel(PanelsExtra));
            var back = loader.ReloadModule(PanelsGuid, _uiapp)!;

            Assert.That(back.Items, Has.Some.Matches<RibbonSyncItem>(i =>
                i.PanelName == PanelsExtra && i.Reason == "panel shown again"));
            Assert.That(back.Items.Where(i => i.Tier == RibbonSyncTier.RestartRequired), Is.Empty);
            var again = PanelOn(CoreTab, PanelsExtra);
            Assert.That(again.Visible, Is.True);
            Assert.That(again.GetItems().Count(i => i.Name == extraSlot.FullName && i.Visible), Is.EqualTo(1));
            Assert.That(CommandRegistry.TryGetEntry(extraSlot.FullName!, out _), Is.True);
            Assert.That(TrackedButtonNames(record), Does.Contain(extraSlot.FullName),
                "a panel shown again should have its buttons tracked for the theme again");
            // Tracking is dropped and re-added by reference: Revit must hand back the item objects it built.
            var tracked = ModuleRibbonRegistry.GetOrCreate(record).TrackedButtons
                .Where(t => t.Button.Name == extraSlot.FullName).ToList();
            Assert.That(tracked, Has.Count.EqualTo(1), "a button shown again should be tracked once");
            Assert.That(ReferenceEquals(tracked[0].Button, again.GetItems().Single(i => i.Name == extraSlot.FullName)), Is.True,
                "RibbonPanel.GetItems() should return the objects AddItem built (removal by reference relies on it)");
        }
        finally { CleanUp(loader, dir); }
    }

    [Test]
    public void Reload_APanelMovedToAnotherTab_IsBuiltThere_AndHiddenWhereItWas()
    {
        AssertCoreTabPresent();

        var dir = RetargetedRibbonFixture(MovedGuid, MovedPanel);
        var huml = Path.Combine(dir, "RibbonFixtureModule", "module.huml");
        var loader = new ModuleLoader();
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            var record = loader.SnapshotModules().Single();
            RibbonBuilder.BuildModuleRibbon(record, _uiapp);

            File.WriteAllText(huml, File.ReadAllText(huml).Replace($"tab: \"{CoreTab}\"", $"tab: \"{MovedTab}\""));
            var moved = loader.ReloadModule(MovedGuid, _uiapp)!;

            var slot = ProxyTypePool.AssignCommandSlot(MovedGuid, MovedPanel, Button)!;
            Assert.That(PanelOn(CoreTab, MovedPanel).Visible, Is.False, "the panel should be hidden on its old tab");
            var there = PanelOn(MovedTab, MovedPanel);
            Assert.That(there.Visible, Is.True);
            // Revit's item-name registry is per panel, not per session: the moved panel's button is built on its new
            // tab under the same name (seen on 2025, 2026 and 2027). If this fails, ribbon.md's platform limits are wrong.
            Assert.That(there.GetItems().Any(i => i.Name == slot.FullName && i.Visible), Is.True,
                "the moved panel's button should be built on its new tab under the same name");
            Assert.That(moved.Items, Has.Some.Matches<RibbonSyncItem>(i =>
                i.PanelName == MovedPanel && i.Tier == RibbonSyncTier.Applied && i.Reason == "new panel built"));
            Assert.That(moved.Items.Where(i => i.Tier == RibbonSyncTier.RestartRequired), Is.Empty);
        }
        finally { CleanUp(loader, dir); }
    }

    [Test]
    public void Enable_AfterAnEditWhileDisabled_HidesTheRemovedButton_AndBuildsTheNewOne()
    {
        // TASK-192 AC#3: Enable used to re-show what was built (RebuildModule), whatever the manifest now said.
        AssertCoreTabPresent();

        var dir = RetargetedRibbonFixture(EnableGuid, EnablePanel);
        var huml = Path.Combine(dir, "RibbonFixtureModule", "module.huml");
        var loader = new ModuleLoader(disabledStore: new FileDisabledModulesStore(Path.Combine(dir, "disabled-modules.txt")));
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            RibbonBuilder.BuildModuleRibbon(loader.SnapshotModules().Single(), _uiapp);
            var pingSlot = ProxyTypePool.AssignCommandSlot(EnableGuid, EnablePanel, Button)!;
            loader.DisableModule(EnableGuid);

            var edited = File.ReadAllText(huml).Replace("name: \"Ping\"", "name: \"Pong\"");
            Assert.That(edited, Does.Contain("name: \"Pong\""), "the fixture manifest changed shape: update this test");
            File.WriteAllText(huml, edited);
            var report = loader.EnableModule(EnableGuid, _uiapp)!;

            Assert.That(loader.SnapshotModules().Single().State, Is.EqualTo(ModuleState.Active));
            var pongSlot = ProxyTypePool.AssignCommandSlot(EnableGuid, EnablePanel, "Pong")!;
            var panel = PanelOn(CoreTab, EnablePanel);
            Assert.That(panel.Visible, Is.True);
            Assert.That(panel.GetItems().Single(i => i.Name == pingSlot.FullName).Visible, Is.False,
                "the button removed while disabled should be hidden");
            Assert.That(panel.GetItems().Any(i => i.Name == pongSlot.FullName && i.Visible), Is.True,
                "the button added while disabled should be built");
            Assert.That(report.Items, Has.Some.Matches<RibbonSyncItem>(i => i.ButtonName == "Pong"));
        }
        finally { CleanUp(loader, dir); }
    }

    [Test]
    public void Reload_WhenOneChangeThrows_TheRestApply_AndTheNextSyncDiffsFromTheVersionBeingApplied()
    {
        // TASK-192 review: a sync that threw part-way left the kept panel's baseline at the old version, so a rollback
        // diffed the old version against itself and left the removed button hidden and the new one unregistered.
        AssertCoreTabPresent();

        var dir = RetargetedRibbonFixture(FaultGuid, FaultPanel);
        var huml = Path.Combine(dir, "RibbonFixtureModule", "module.huml");
        var original = File.ReadAllText(huml);
        var loader = new ModuleLoader();
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            RibbonBuilder.BuildModuleRibbon(loader.SnapshotModules().Single(), _uiapp);
            var pingSlot = ProxyTypePool.AssignCommandSlot(FaultGuid, FaultPanel, Button)!;

            // v2 renames Ping to Pong, and building Pong throws.
            var edited = original.Replace("name: \"Ping\"", "name: \"Pong\"");
            Assert.That(edited, Does.Contain("name: \"Pong\""), "the fixture manifest changed shape: update this test");
            File.WriteAllText(huml, edited);
            RibbonBuilder.FaultForTest = (_, button) =>
            {
                if (button == "Pong") throw new InvalidOperationException("Injected sync failure.");
            };
            RibbonSyncReport broken;
            try { broken = loader.ReloadModule(FaultGuid, _uiapp)!; }
            finally { RibbonBuilder.FaultForTest = null; }

            Assert.That(broken.Items, Has.Some.Matches<RibbonSyncItem>(i =>
                i.ButtonName == "Pong" && i.Tier == RibbonSyncTier.RestartRequired), "the failed change should be reported");
            var panel = PanelOn(CoreTab, FaultPanel);
            Assert.That(panel.GetItems().Single(i => i.Name == pingSlot.FullName).Visible, Is.False,
                "the change before the failure should still apply");

            // Back to v1, as a rollback would: Ping is shown again.
            File.WriteAllText(huml, original);
            loader.ReloadModule(FaultGuid, _uiapp);

            Assert.That(panel.GetItems().Single(i => i.Name == pingSlot.FullName).Visible, Is.True,
                "the next sync should diff from the version the failed one was applying");
            Assert.That(CommandRegistry.TryGetEntry(pingSlot.FullName!, out _), Is.True);
        }
        finally
        {
            RibbonBuilder.FaultForTest = null;
            CleanUp(loader, dir);
        }
    }

    [Test]
    public void ANewPanelsButtonThatFails_IsReported_AndTheNextSyncBuildsIt()
    {
        // TASK-307: BuildPanel only logged a failed button, the panel was reported 'new panel built', and its baseline
        // recorded the button as built, so no later sync tried it again.
        AssertCoreTabPresent();

        var dir = RetargetedRibbonFixture(RetryGuid, RetryPanel);
        var huml = Path.Combine(dir, "RibbonFixtureModule", "module.huml");
        var original = File.ReadAllText(huml);
        var loader = new ModuleLoader();
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            RibbonBuilder.BuildModuleRibbon(loader.SnapshotModules().Single(), _uiapp);

            File.WriteAllText(huml, original + ExtraPanel(RetryExtra));
            RibbonBuilder.FaultForTest = (panel, button) =>
            {
                if (panel == RetryExtra && button == Button) throw new InvalidOperationException("Injected build failure.");
            };
            RibbonSyncReport failed;
            try { failed = loader.ReloadModule(RetryGuid, _uiapp)!; }
            finally { RibbonBuilder.FaultForTest = null; }

            var extraSlot = ProxyTypePool.AssignCommandSlot(RetryGuid, RetryExtra, Button)!;
            var extra = PanelOn(CoreTab, RetryExtra);
            Assert.That(extra.GetItems().Any(i => i.Name == extraSlot.FullName), Is.False, "the failed button was not built");
            Assert.That(failed.Items, Has.Some.Matches<RibbonSyncItem>(i =>
                i.PanelName == RetryExtra && i.ButtonName == Button && i.Tier == RibbonSyncTier.RestartRequired),
                "the failed button should be reported, not only the panel as built");

            // The same manifest again, nothing failing: the button is built now.
            var retried = loader.ReloadModule(RetryGuid, _uiapp)!;

            Assert.That(extra.GetItems().Any(i => i.Name == extraSlot.FullName && i.Visible), Is.True,
                "the next sync should build the button that failed");
            Assert.That(retried.Items, Has.Some.Matches<RibbonSyncItem>(i =>
                i.PanelName == RetryExtra && i.ButtonName == Button && i.Tier == RibbonSyncTier.ApproximatelyPlaced));
            Assert.That(CommandRegistry.TryGetEntry(extraSlot.FullName!, out _), Is.True, "the built button should dispatch");
        }
        finally
        {
            RibbonBuilder.FaultForTest = null;
            CleanUp(loader, dir);
        }
    }

    [Test]
    public void ATopLevelSeparator_IsDrawn_WithItsPanel_AndWhenAReloadAddsOne()
    {
        // TASK-362: BuildButton skipped a top-level separator, so module.huml accepted it and nothing was drawn.
        AssertCoreTabPresent();

        var dir = RetargetedRibbonFixture(SeparatorGuid, SeparatorPanel);
        var huml = Path.Combine(dir, "RibbonFixtureModule", "module.huml");
        var original = File.ReadAllText(huml);
        var loader = new ModuleLoader();
        try
        {
            File.WriteAllText(huml, original + TwoButtonPanel(SeparatorBuilt, separated: true)
                + TwoButtonPanel(SeparatorAdded, separated: false));
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            var record = loader.SnapshotModules().Single();
            Assert.That(record.State, Is.EqualTo(ModuleState.Active), record.ErrorMessage);
            RibbonBuilder.BuildModuleRibbon(record, _uiapp);

            var built = AdWindowsBridge.ItemKinds(PanelOn(CoreTab, SeparatorBuilt)) ?? [];
            Assert.That(built.Select(k => k == "RibbonSeparator"), Is.EqualTo(new[] { false, true, false }),
                $"the separator should be drawn between the two buttons; items: {string.Join(", ", built)}");

            // A reload adds one between the second panel's buttons: appended at the panel end, after both.
            File.WriteAllText(huml, original + TwoButtonPanel(SeparatorBuilt, separated: true)
                + TwoButtonPanel(SeparatorAdded, separated: true));
            var report = loader.ReloadModule(SeparatorGuid, _uiapp)!;

            Assert.That(report.Items, Has.Some.Matches<RibbonSyncItem>(i => i.PanelName == SeparatorAdded
                && i.Tier == RibbonSyncTier.ApproximatelyPlaced && i.Reason.StartsWith("a separator was added")));
            var added = AdWindowsBridge.ItemKinds(PanelOn(CoreTab, SeparatorAdded))!;
            Assert.That(added.Count(k => k == "RibbonSeparator"), Is.EqualTo(1),
                $"the reload should draw the added separator; items: {string.Join(", ", added)}");
        }
        finally { CleanUp(loader, dir); }
    }

    [Test]
    public void AModuleFolderRenamedInSession_ShowsItsPanelAgain_OnReloadAll()
    {
        // TASK-309: ribbon state was keyed by folder, so the renamed folder started with none, built into its own hidden
        // panel ('The name already exists' for every button, the panel left hidden). Keyed by GUID, it shows and diffs.
        AssertCoreTabPresent();

        var dir = RetargetedRibbonFixture(RenameGuid, RenamePanel);
        var loader = new ModuleLoader();
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            RibbonBuilder.BuildModuleRibbon(loader.SnapshotModules().Single(), _uiapp);
            var slot = ProxyTypePool.AssignCommandSlot(RenameGuid, RenamePanel, Button)!;

            // Modules load from a shadow copy, so the folder can be renamed while Revit runs.
            Directory.Move(Path.Combine(dir, "RibbonFixtureModule"), Path.Combine(dir, "RibbonFixtureRenamed"));
            var reports = loader.ReloadAll(dir, _uiapp);

            var record = loader.SnapshotModules().Single();
            Assert.That(record.State, Is.EqualTo(ModuleState.Active), record.ErrorMessage);
            Assert.That(Path.GetFileName(record.DirectoryPath), Is.EqualTo("RibbonFixtureRenamed"));
            var panel = PanelOn(CoreTab, RenamePanel);
            Assert.That(panel.Visible, Is.True, "the panel should be shown again, not left hidden");
            Assert.That(panel.GetItems().Count(i => i.Name == slot.FullName), Is.EqualTo(1), "its button should not be built twice");
            Assert.That(panel.GetItems().Single(i => i.Name == slot.FullName).Visible, Is.True);
            Assert.That(CommandRegistry.TryGetEntry(slot.FullName!, out _), Is.True, "its button should dispatch");
            Assert.That(reports.SelectMany(r => r.Items).Where(i => i.Tier == RibbonSyncTier.RestartRequired), Is.Empty,
                "nothing should need a restart");
        }
        finally { CleanUp(loader, dir); }
    }

    /// <summary>A panel of two push buttons for the fixture's tab, a separator between them when
    /// <paramref name="separated"/>, appended to its manifest (the panel list is the file's last block).</summary>
    private static string TwoButtonPanel(string name, bool separated)
    {
        string[] Push(string button) =>
        [
            "          - ::",
            "            type: \"push\"",
            $"            name: \"{button}\"",
            $"            text: \"{button}\"",
            $"            command: \"{CommandClass}\"",
        ];
        string[] lines =
        [
            "",
            "      - ::",
            $"        name: \"{name}\"",
            "        order: 902",
            "        buttons::",
            .. Push(Button),
            .. separated ? new[] { "          - ::", "            type: \"separator\"" } : [],
            .. Push("Pong"),
            "",
        ];
        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>A second panel for the fixture's tab, appended to its manifest (the panel list is the file's last block).</summary>
    private static string ExtraPanel(string name) => $"""

              - ::
                name: "{name}"
                order: 901
                buttons::
                  - ::
                    type: "push"
                    name: "{Button}"
                    text: "Ping"
                    command: "{CommandClass}"
                    icon: "sync"

        """;

    private RibbonPanel PanelOn(string tab, string panel)
    {
        var found = _uiapp.GetRibbonPanels(tab).FirstOrDefault(p => p.Name == panel);
        Assert.That(found, Is.Not.Null, $"panel '{panel}' should exist on tab '{tab}'");
        return found!;
    }

    /// <summary>
    /// A copy of RibbonFixtureModule under another identity: its GUID, panel and (optionally) tab rewritten, so a
    /// test builds buttons no other test in the session has built (TASK-219).
    /// </summary>
    private static string RetargetedRibbonFixture(Guid guid, string panel, string tab = CoreTab)
    {
        var dir = BuildModulesDir("RibbonFixtureModule");
        var huml = Path.Combine(dir, "RibbonFixtureModule", "module.huml");
        var original = File.ReadAllText(huml);
        var retargeted = original
            .Replace(RibbonGuid.ToString("D"), guid.ToString("D"))
            .Replace($"tab: \"{CoreTab}\"", $"tab: \"{tab}\"")
            .Replace($"name: \"{Panel}\"", $"name: \"{panel}\"");
        Assert.That(retargeted, Does.Contain(guid.ToString("D")).And.Contain($"name: \"{panel}\""),
            "the fixture manifest changed shape: update RetargetedRibbonFixture");
        File.WriteAllText(huml, retargeted);
        return dir;
    }

    private bool TabExists(string tab)
    {
        try { _uiapp.GetRibbonPanels(tab); return true; }
        catch (Autodesk.Revit.Exceptions.ArgumentException) { return false; }
    }

    [Test]
    public void Dispatch_ResolvesCorrectModuleCommand_AndReturnsItsResult()
    {
        var dir = BuildModulesDir("RibbonFixtureModule");
        var loader = new ModuleLoader();
        const string proxyKey = "RadKit.Revit.Core.Commands.RadKitProxy_Test0027";
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            Assert.That(loader.SnapshotModules().Single().State, Is.EqualTo(ModuleState.Active));

            // Register a proxy mapping WITHOUT building the ribbon (avoids Revit's append-only button
            // registry). This is the same registry the real proxy reads at dispatch time.
            CommandRegistry.RegisterProxy(proxyKey, RibbonGuid, CommandClass, Button, outputOpensWindow: false);

            Assert.That(CommandRegistry.TryGetEntry(proxyKey, out var entry), Is.True);
            Assert.That(CommandRegistry.TryGetModuleAlc(RibbonGuid, out var moduleInfo), Is.True);

            // Drive the REAL cross-ALC resolution the proxy uses (it can't be invoked directly — its
            // Execute dereferences the unconstructable ExternalCommandData).
            var command = RadKitCommandProxy.ResolveAndInitialize(entry, moduleInfo, _uiapp, CommandModifierKeys.None, out _);

            Assert.That(command, Is.Not.Null);
            Assert.That(command.GetType().FullName, Is.EqualTo(CommandClass),
                "dispatch must resolve to the module's PingCommand");

            // PingCommand ignores command-data/elements and returns its sentinel Result.
            var message = string.Empty;
            var result = command.Execute(null!, ref message, null!);
            Assert.That(result, Is.EqualTo(Result.Cancelled), "the resolved command's own Result must be returned");
        }
        finally
        {
            CommandRegistry.UnregisterModule(RibbonGuid);
            CleanUp(loader, dir);
        }
    }

    [Test]
    public void Dispatch_WithTheModulesServicesMissing_FailsInsteadOfRunningSilently()
    {
        // TASK-389: without its module's services a RadKitCommandBase command would run uninitialised, writing to a null
        // Output with a null context ("No active document." to nowhere, then Cancelled): a click that does nothing.
        var dir = BuildModulesDir("RibbonFixtureModule");
        var loader = new ModuleLoader();
        const string proxyKey = "RadKit.Revit.Core.Commands.RadKitProxy_Test0389";
        const string plainKey = "RadKit.Revit.Core.Commands.RadKitProxy_Test0390";
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            Assert.That(loader.SnapshotModules().Single().State, Is.EqualTo(ModuleState.Active));
            CommandRegistry.RegisterProxy(proxyKey, RibbonGuid, "RadKit.Fixtures.RibbonFixtureModule.KeysProbeCommand", "KeysProbe", outputOpensWindow: false);
            CommandRegistry.RegisterProxy(plainKey, RibbonGuid, CommandClass, Button, outputOpensWindow: false);
            CommandRegistry.RegisterModuleServices(RibbonGuid, null!);
            Assert.That(CommandRegistry.TryGetEntry(proxyKey, out var entry), Is.True);
            Assert.That(CommandRegistry.TryGetEntry(plainKey, out var plainEntry), Is.True);
            Assert.That(CommandRegistry.TryGetModuleAlc(RibbonGuid, out var moduleInfo), Is.True);

            var ex = Assert.Throws<InvalidOperationException>(() =>
                RadKitCommandProxy.ResolveAndInitialize(entry, moduleInfo, _uiapp, CommandModifierKeys.None, out _));
            Assert.That(ex!.Message, Does.Contain("KeysProbe").And.Contain("services"),
                "the message the proxy shows must name the button and the cause");

            // A plain IExternalCommand needs no services and still runs.
            var plain = RadKitCommandProxy.ResolveAndInitialize(plainEntry, moduleInfo, _uiapp, CommandModifierKeys.None, out _);
            Assert.That(plain.GetType().FullName, Is.EqualTo(CommandClass));
        }
        finally
        {
            CommandRegistry.UnregisterModule(RibbonGuid);
            CleanUp(loader, dir);
        }
    }

    [Test]
    public void Dispatch_HandsTheKeysReadAtTheClick_ToTheCommandsContext()
    {
        // TASK-351: the keys Execute reads go through ResolveAndInitialize into Context.ModifierKeys; a refactor that
        // dropped them (a hard-coded None) would otherwise pass every tier but the smoke leg.
        var dir = BuildModulesDir("RibbonFixtureModule");
        var loader = new ModuleLoader();
        const string proxyKey = "RadKit.Revit.Core.Commands.RadKitProxy_Test0351";
        const string probeClass = "RadKit.Fixtures.RibbonFixtureModule.KeysProbeCommand";
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            Assert.That(loader.SnapshotModules().Single().State, Is.EqualTo(ModuleState.Active));
            CommandRegistry.RegisterProxy(proxyKey, RibbonGuid, probeClass, "KeysProbe", outputOpensWindow: false);
            Assert.That(CommandRegistry.TryGetEntry(proxyKey, out var entry), Is.True);
            Assert.That(CommandRegistry.TryGetModuleAlc(RibbonGuid, out var moduleInfo), Is.True);

            var command = RadKitCommandProxy.ResolveAndInitialize(entry, moduleInfo, _uiapp,
                CommandModifierKeys.Shift | CommandModifierKeys.Control, out _);
            var message = string.Empty;
            Assert.That(command.Execute(null!, ref message, null!), Is.EqualTo(Result.Succeeded), message);

            // The probe's type lives in the module's load context: read its static by reflection.
            var seen = command.GetType().GetField("Seen")!.GetValue(null);
            Assert.That(seen, Is.EqualTo("Control, Shift"), "the command's context must report the keys the proxy read");
        }
        finally
        {
            CommandRegistry.UnregisterModule(RibbonGuid);
            CleanUp(loader, dir);
        }
    }

    [Test]
    public void Availability_GatesPerPreset_AcrossDocumentState()
    {
        var (proxy, key) = MakeAvailabilityProxy("avail");

        // Phase 1 — no document open (the harness launches doc-less and no earlier test opens one):
        // doc-dependent presets are disabled, doc-free ones enabled.
        if (_uiapp.ActiveUIDocument is null)
        {
            Assert.That(IsAvailable(proxy, key, AvailabilityPreset.Always), Is.True, "always → enabled");
            Assert.That(IsAvailable(proxy, key, AvailabilityPreset.NoDocument), Is.True, "no-document → enabled (no doc)");
            Assert.That(IsAvailable(proxy, key, AvailabilityPreset.DocumentOpen), Is.False, "document-open → disabled (no doc)");
            Assert.That(IsAvailable(proxy, key, AvailabilityPreset.Selection), Is.False, "selection → disabled (no doc)");
        }

        // Phase 2 — open the shared sample model and re-check the document-dependent presets. Viewer
        // mode cannot create+activate a new document, so we open an existing .rvt (SDK.Testing's
        // SampleModels, which module repositories use too: TASK-184). The active document cannot be
        // closed from the API ("active document may not be closed"), so it stays open for the rest of
        // the session — harmless, as no later test requires a doc-less state.
        var samplePath = SampleModels.Basic;

        // The sample model may raise modal dialogs on open (e.g. unresolved external references),
        // which would block the headless run. Auto-dismiss them for the duration of the open.
        UIDocument uidoc = null!;
        _uiapp.DialogBoxShowing += DismissOpenDialogs;
        try { uidoc = _uiapp.OpenAndActivateDocument(samplePath); }
        finally { _uiapp.DialogBoxShowing -= DismissOpenDialogs; }
        Assert.That(uidoc?.Document, Is.Not.Null, "the sample model should open as the active document");

        Assert.That(IsAvailable(proxy, key, AvailabilityPreset.DocumentOpen), Is.True, "document-open → enabled");
        Assert.That(IsAvailable(proxy, key, AvailabilityPreset.NoDocument), Is.False, "no-document → disabled");
        Assert.That(IsAvailable(proxy, key, AvailabilityPreset.ActiveView),
            Is.EqualTo(uidoc!.ActiveGraphicalView is not null), "active-view tracks the active graphical view");

        // Selection: disabled with nothing selected, enabled after selecting an element.
        Assert.That(IsAvailable(proxy, key, AvailabilityPreset.Selection), Is.False, "selection → disabled (empty)");

        var elementId = new FilteredElementCollector(uidoc.Document)
            .WhereElementIsNotElementType()
            .FirstElementId();
        if (elementId != ElementId.InvalidElementId)
        {
            uidoc.Selection.SetElementIds(new[] { elementId });
            Assert.That(IsAvailable(proxy, key, AvailabilityPreset.Selection), Is.True, "selection → enabled (selected)");
            uidoc.Selection.SetElementIds(Array.Empty<ElementId>());
        }
    }

    // ---- helpers ----

    /// <summary>
    /// Auto-dismisses modal dialogs raised while opening the sample model so the headless run never
    /// blocks: "ignore and continue" for the unresolved-external-references prompt, cancel otherwise.
    /// </summary>
    private static void DismissOpenDialogs(object? sender, DialogBoxShowingEventArgs e)
    {
        if (e is TaskDialogShowingEventArgs { DialogId: "TaskDialog_Unresolved_References" })
            e.OverrideResult((int)TaskDialogResult.CommandLink1); // ignore the missing refs and continue opening
        else
            e.OverrideResult((int)TaskDialogResult.Cancel);
    }

    /// <summary>
    /// Fails, never ignores, when the production "RAD·kit" tab is missing (TASK-110 AC#11, 03 CQ-08): the
    /// tier runs inside a Revit where RAD·kit is installed, so a missing tab means Core did not start.
    /// </summary>
    private void AssertCoreTabPresent()
    {
        Exception? failure = null;
        try { _uiapp.GetRibbonPanels(CoreTab); }
        catch (Exception ex) { failure = ex; }
        Assert.That(failure, Is.Null,
            $"Precondition: the production '{CoreTab}' ribbon tab must exist, so RAD·kit Core must have started in " +
            $"this Revit (check the RAD·kit log for 'Core startup complete'). Revit said: {failure?.Message}");
    }

    /// <summary>
    /// TASK-097: the split button's resource-link item (SplitLink, <c>availability: "no-document"</c>)
    /// must carry its pooled availability proxy as <c>AvailabilityClassName</c>, as a top-level link
    /// or a dropdown push item does, with the preset registered. Before the fix the field was
    /// silently ignored: the item got Revit's default availability.
    /// </summary>
    private static void AssertDropdownLinkAvailability(RibbonPanel panel, Guid guid, string panelName, string when)
    {
        var split = panel.GetItems().OfType<SplitButton>()
            .FirstOrDefault(i => i.Name == ProxyNaming.SplitFaceName(guid, panelName, "FxSplit"));
        Assert.That(split, Is.Not.Null, $"the split button should exist ({when})");

        var linkSlot = ProxyTypePool.AssignLinkSlot(guid, panelName, "SplitLink");
        Assert.That(linkSlot, Is.Not.Null, "the link pool should not be exhausted in this fixture");
        var link = split!.GetItems().FirstOrDefault(i => i.Name == linkSlot!.FullName);
        Assert.That(link, Is.Not.Null, $"the split button's resource-link item should exist ({when})");

        var availSlot = ProxyTypePool.AssignAvailabilitySlot(guid, panelName, "SplitLink");
        Assert.That(availSlot, Is.Not.Null, "the availability pool should not be exhausted in this fixture");
        Assert.That(link!.AvailabilityClassName, Is.EqualTo(availSlot!.FullName),
            $"a dropdown link item's `availability:` must reach Revit as its AvailabilityClassName ({when})");
        Assert.That(CommandRegistry.TryGetAvailability(availSlot.FullName!, out var preset), Is.True);
        Assert.That(preset, Is.EqualTo(AvailabilityPreset.NoDocument), $"the item's preset ({when})");
    }

    /// <summary>
    /// Instantiates a pre-compiled availability proxy slot and returns it plus its registry key.
    /// `tag` distinguishes the slot per call so presets registered in one test do not bleed into another.
    /// </summary>
    private static (IExternalCommandAvailability proxy, string key) MakeAvailabilityProxy(string tag)
    {
        var slot = ProxyTypePool.AssignAvailabilitySlot(AvailGuid, "AvailTest", tag);
        Assert.That(slot, Is.Not.Null, "the availability pool should not be exhausted in this fixture");
        var proxy = (IExternalCommandAvailability)Activator.CreateInstance(slot!)!;
        return (proxy, slot!.FullName!);
    }

    private bool IsAvailable(IExternalCommandAvailability proxy, string key, AvailabilityPreset preset)
    {
        CommandRegistry.RegisterAvailability(key, preset);
        return proxy.IsCommandAvailable(_uiapp, null);
    }
}
