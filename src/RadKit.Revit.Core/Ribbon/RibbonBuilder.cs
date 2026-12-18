using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Reflection;
using Autodesk.Revit.UI;
using RadKit.Revit.Core.Commands;
using RadKit.Revit.Core.Icons;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Output;
using RadKit.Revit.SDK.Config;
using Serilog;

namespace RadKit.Revit.Core.Ribbon;

/// <summary>
/// Assembles and maintains Revit ribbon tabs, panels, and buttons from module manifests.
/// Module developers write zero C# ribbon construction code — everything comes from module.huml.
/// </summary>
internal static class RibbonBuilder
{
    /// <summary>
    /// Builds all module ribbon content after initial module load.
    /// Must be called after ModuleLoader.LoadAllWithoutStartup() and before DispatchRevitStartup().
    /// Sorts all panels by (Tab, Order, Name) before any CreateRibbonPanel calls — Revit has no
    /// post-creation panel reorder API, so ordering must happen at creation time (RIBN-02).
    /// Button proxy types come from the pre-compiled <see cref="ProxyTypePool"/> in Core.dll,
    /// so assemblyPath = Core.dll and no runtime assembly generation is required.
    /// </summary>
    /// <param name="existingTabs">Custom tabs RAD·kit created before this call (Core's own tab), counted
    /// against Revit's tab limit by the <see cref="PanelPlan"/>.</param>
    public static void BuildAll(
        IReadOnlyList<ModuleRecordState> modules,
        UIControlledApplication app,
        IReadOnlyCollection<string> existingTabs)
    {
        // Ordering and the per-panel build/skip decisions live in the Revit-free PanelPlan
        // (headless-tested — TASK-075, TASK-145).
        var plan = PanelPlan.Create(
            modules
                .Where(m => m.State == ModuleState.Active && m.Manifest?.Ribbon is { Count: > 0 })
                // PanelOrdering's sort is stable: for two modules' panels with the same tab, order and name,
                // the module id decides which comes first and so keeps the panel (decision-016).
                .OrderBy(m => m.Manifest!.Id, StringComparer.Ordinal)
                .SelectMany(m => m.Manifest!.Ribbon
                    .SelectMany(tab => tab.Panels
                        .Select(panel => (TabName: tab.Tab, Panel: panel, Record: m)))),
            x => x.TabName,
            x => x.Panel.Order,
            x => x.Panel.Name,
            x => OwnerOf(x.Record.Manifest!),
            existingTabs,
            PanelOwnership.Session);

        Log.Information("RibbonBuilder.BuildAll: {PanelCount} panels across {ModuleCount} active modules",
            plan.Count,
            plan.Select(x => x.Item.Record.Manifest?.Guid).Distinct().Count());

        var assemblyPath = Assembly.GetExecutingAssembly().Location;
        var failedTabs = new Dictionary<string, string>(StringComparer.Ordinal);
        var skipped = 0;

        // Every tab and every panel is isolated (TASK-145, V1-06): one module's bad declaration, or a
        // Revit limit reached, skips only what it affects and never the panels after it or the rest of
        // startup.
        // Each module's panels by (tab, panel), merged where declared twice: the baseline Own records (TASK-192).
        var declaredByModule = new Dictionary<string, Dictionary<PanelKey, PanelConfig>>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in plan)
        {
            var (tabName, panelConfig, record) = entry.Item;
            var moduleId = record.Manifest?.Id;

            if (entry.Conflict)
            {
                // decision-016: warn and skip; the owning module's panel is unaffected.
                skipped++;
                Log.Warning("Ribbon: skipped panel {PanelName} of module {ModuleId}: {Reason}",
                    panelConfig.Name, moduleId, entry.SkipReason);
                NoteSkippedPanel(record, tabName, panelConfig.Name, entry.SkipReason!);
                continue;
            }

            var reason = entry.SkipReason ?? failedTabs.GetValueOrDefault(tabName);
            if (reason is not null)
            {
                skipped++;
                Log.Error("Ribbon: skipped panel {PanelName} of module {ModuleId}: {Reason}",
                    panelConfig.Name, moduleId, reason);
                NoteSkippedPanel(record, tabName, panelConfig.Name, reason);
                continue;
            }

            if (!TryEnsureTabExists(app.CreateRibbonTab, tabName, moduleId, out var tabError))
            {
                failedTabs[tabName] = tabError;
                skipped++;
                NoteSkippedPanel(record, tabName, panelConfig.Name, tabError);
                continue;
            }

            RibbonPanel? ribbonPanel = null;
            try
            {
                if (!TryGetOrCreateModulePanel(app.GetRibbonPanels, app.CreateRibbonPanel, tabName, panelConfig.Name,
                        moduleId, out ribbonPanel, out var foreign))
                {
                    skipped++;
                    Log.Warning("Ribbon: skipped panel {PanelName} of module {ModuleId}: {Reason}",
                        panelConfig.Name, moduleId, foreign);
                    NoteSkippedPanel(record, tabName, panelConfig.Name, foreign);
                    continue;
                }

                // The baseline of the module's next sync (TASK-192); a panel declared twice is one, merged config.
                var key = new PanelKey(tabName, panelConfig.Name);
                if (!declaredByModule.TryGetValue(record.DirectoryPath, out var declared))
                    declaredByModule[record.DirectoryPath] = declared = RibbonSyncPlanner.DeclaredPanels(record.Manifest!.Ribbon)
                        .ToDictionary(p => p.Key, p => p.Config);
                var state = ModuleRibbonRegistry.GetOrCreate(record);
                state.Own(key, ribbonPanel, declared[key]);

                // A button that failed stays out of the baseline, so a reload tries it again (TASK-307).
                var failed = BuildPanel(ribbonPanel, panelConfig, record, assemblyPath);
                if (failed.Count > 0)
                    state.MarkShown(key, RibbonSyncPlanner.Built(declared[key], failed));
            }
            catch (Autodesk.Revit.Exceptions.InvalidOperationException ex) when (ribbonPanel is null)
            {
                // Only CreateRibbonPanel's refusal names the limit; a later failure is a build failure.
                skipped++;
                var limit = PanelPlan.PanelLimitReason(tabName);
                Log.Error(ex, "Ribbon: skipped panel {PanelName} of module {ModuleId}: {Reason}",
                    panelConfig.Name, moduleId, limit);
                NoteSkippedPanel(record, tabName, panelConfig.Name, limit);
            }
            catch (Exception ex)
            {
                skipped++;
                Log.Error(ex, "Ribbon: failed to build panel {PanelName} in tab {TabName} of module {ModuleId}; continuing",
                    panelConfig.Name, tabName, moduleId);
                NoteSkippedPanel(record, tabName, panelConfig.Name, $"it could not be built ({ex.Message}); see the log");
            }
        }

        ProxyTypePool.LogUtilisation(guid => modules.FirstOrDefault(m => m.Manifest?.Guid == guid)?.Manifest?.Id);
        if (skipped > 0)
            Log.Warning("RibbonBuilder.BuildAll complete: {Skipped} of {PanelCount} panels skipped (see the warnings and errors above)",
                skipped, plan.Count);
        else
            Log.Information("RibbonBuilder.BuildAll complete");
    }

    /// <summary>
    /// Hides all ribbon panels owned by the given module.
    /// Called by ModuleLoader.ReloadAll() before unloading the module's ALC.
    /// Panels cannot be removed from the Revit ribbon — hiding is the only supported approach.
    /// </summary>
    public static void HideModulePanels(ModuleRecordState record)
    {
        foreach (var panel in ModuleRibbonRegistry.GetOrCreate(record).OwnedPanels)
            panel.Visible = false;
    }

    /// <summary>
    /// Creates a module's ribbon panels and their buttons after startup: every declared panel, or only
    /// <paramref name="only"/>. Used to build the panels of a module disabled at startup, and the new panels of a sync,
    /// so it never re-enters a panel already built. A tab that does not exist yet is created (TASK-210: a module
    /// disabled at startup may own the only panel on its tab, so nothing created it then). A tab Revit refuses skips
    /// that tab's panels, with one error, as at startup.
    /// Each built panel is recorded as the module's baseline (<see cref="ModuleRibbonState.Own"/>).
    /// </summary>
    /// <returns>One outcome per panel it tried, declaration order.</returns>
    public static IReadOnlyList<PanelBuildOutcome> BuildModuleRibbon(
        ModuleRecordState record, UIApplication app, IReadOnlySet<PanelKey>? only = null)
        => BuildModuleRibbon(record, RibbonHost.Of(app)!, only);

    /// <summary>
    /// The three ribbon calls a build makes, from the start-up <see cref="UIControlledApplication"/> or the later
    /// <see cref="UIApplication"/>: both create tabs and panels, and throw the same exceptions. A start-up rollback syncs
    /// with the former, during <c>OnStartup</c>, so it builds the restored version's new panels at once (TASK-310).
    /// </summary>
    private sealed record RibbonHost(
        Action<string> CreateTab,
        Func<string, IEnumerable<RibbonPanel>> GetPanels,
        Func<string, string, RibbonPanel> CreatePanel)
    {
        /// <summary>The calls of <paramref name="revitApplication"/>, or null when it is neither application.</summary>
        public static RibbonHost? Of(object revitApplication) => revitApplication switch
        {
            UIApplication app => new(app.CreateRibbonTab, app.GetRibbonPanels, app.CreateRibbonPanel),
            UIControlledApplication app => new(app.CreateRibbonTab, app.GetRibbonPanels, app.CreateRibbonPanel),
            _ => null,
        };
    }

    private static IReadOnlyList<PanelBuildOutcome> BuildModuleRibbon(
        ModuleRecordState record, RibbonHost app, IReadOnlySet<PanelKey>? only)
    {
        var outcomes = new List<PanelBuildOutcome>();
        if (record.Manifest?.Ribbon is null) return outcomes;

        var ribbonState = ModuleRibbonRegistry.GetOrCreate(record);
        var assemblyPath = Assembly.GetExecutingAssembly().Location;
        var (ownerKey, ownerName) = OwnerOf(record.Manifest);
        var declared = RibbonSyncPlanner.DeclaredPanels(record.Manifest.Ribbon)
            .ToDictionary(p => p.Key, p => p.Config);
        var tabs = new Dictionary<string, string?>(StringComparer.Ordinal);   // tab → null when ready, else why not

        // One outcome per panel: a panel declared twice is tried twice, and skipped for the same reason.
        void Skip(PanelKey key, string reason, bool conflict = false)
        {
            if (outcomes.Any(o => o.Key == key)) return;
            NoteSkippedPanel(record, key.Tab, key.Panel, reason);
            outcomes.Add(new PanelBuildOutcome(key, reason, conflict));
        }

        foreach (var (tabName, panelConfig) in RibbonLeafWalker.EnumeratePanels(record.Manifest.Ribbon))
        {
            var key = new PanelKey(tabName, panelConfig.Name);
            if (only is not null && !only.Contains(key))
                continue;

            // decision-016: the panel may already belong to another module (a session-long claim). A claim
            // stands even if the tab turns out not to exist below: that panel could not be built anyway.
            var conflict = PanelOwnership.Session.Claim(tabName, panelConfig.Name, ownerKey, ownerName);
            if (conflict is not null)
            {
                Log.Warning("Ribbon: skipped panel {PanelName} of module {ModuleId}: {Reason}",
                    panelConfig.Name, record.Manifest.Id, conflict);
                Skip(key, conflict, conflict: true);
                continue;
            }

            // Ensured once per tab, and only when a panel is about to be built.
            if (!tabs.TryGetValue(tabName, out var tabError))
                tabs[tabName] = tabError =
                    TryEnsureTabExists(app.CreateTab, tabName, record.Manifest.Id, out var error) ? null : error;
            if (tabError is not null)
            {
                Skip(key, tabError);   // the reason is already logged, once per tab
                continue;
            }

            RibbonPanel ribbonPanel;
            try
            {
                if (!TryGetOrCreateModulePanel(app.GetPanels, app.CreatePanel, tabName, panelConfig.Name,
                        record.Manifest.Id, out var panel, out var foreign))
                {
                    Log.Warning("Ribbon: skipped panel {PanelName} of module {ModuleId}: {Reason}",
                        panelConfig.Name, record.Manifest.Id, foreign);
                    Skip(key, foreign, conflict: true);   // like another module's claim: renaming fixes it, not a restart
                    continue;
                }
                ribbonPanel = panel;
            }
            catch (Autodesk.Revit.Exceptions.ArgumentException ex)
            {
                Log.Warning(ex,
                    "BuildModuleRibbon: Revit refused panel '{PanelName}' on tab '{TabName}' for module {ModuleId}",
                    panelConfig.Name, tabName, record.Manifest.Id);
                Skip(key, $"Revit refused it ({ex.Message})");
                continue;
            }
            catch (Autodesk.Revit.Exceptions.InvalidOperationException ex)
            {
                var limit = PanelPlan.PanelLimitReason(tabName);
                Log.Error(ex, "Ribbon: skipped panel {PanelName} of module {ModuleId}: {Reason}",
                    panelConfig.Name, record.Manifest.Id, limit);
                Skip(key, limit);
                continue;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "BuildModuleRibbon: failed to get or create panel '{PanelName}'", panelConfig.Name);
                Skip(key, $"it could not be created ({ex.Message}); see the log");
                continue;
            }

            // A panel declared twice is one panel (RibbonSyncPlanner.DeclaredPanels): its baseline is the merged config.
            ribbonState.Own(key, ribbonPanel, declared[key]);
            var failed = BuildPanel(ribbonPanel, panelConfig, record, assemblyPath);
            if (failed.Count > 0)
                ribbonState.MarkShown(key, RibbonSyncPlanner.Built(declared[key], failed));   // tried again next sync (TASK-307)
            if (outcomes.FirstOrDefault(o => o.Key == key) is { } earlier)
                outcomes[outcomes.IndexOf(earlier)] = earlier with { FailedButtons = [.. earlier.FailedButtons ?? [], .. failed] };
            else
                outcomes.Add(new PanelBuildOutcome(key, SkipReason: null, Conflict: false, failed));
        }

        Log.Information("BuildModuleRibbon complete for module {ModuleId}", record.Manifest.Id);
        return outcomes;
    }

    /// <summary>Test seam (in-Revit tier): called with each planned action's panel and button name before it is carried
    /// out, and with each button's before a panel builds it, so a test can make one throw. Null in production.</summary>
    internal static Action<string, string>? FaultForTest;

    /// <summary>
    /// Carries out a module's ribbon sync after a reload, an update, an enable or a retry (TASK-192):
    /// <see cref="RibbonSyncPlanner"/> diffs the module's current manifest against what was built
    /// (<see cref="ModuleRibbonState.Materialised"/>) and decides every change; this method makes them, in an order
    /// that avoids flicker and keeps Revit's append-only name registry intact:
    /// <list type="number">
    ///   <item>panels no longer declared, and buttons removed from kept panels, are hidden while the panels are still
    ///   hidden;</item>
    ///   <item>kept panels are shown and the module's proxies re-registered;</item>
    ///   <item>added buttons are restored or built, surviving ones diffed, and new items re-laid out (TASK-104);</item>
    ///   <item>surviving buttons are re-iconed from the current manifest;</item>
    ///   <item>new panels are built (<see cref="BuildModuleRibbon(ModuleRecordState, UIApplication, IReadOnlySet{PanelKey})"/>),
    ///   from either application (TASK-310); a panel Revit refuses needs a restart.</item>
    /// </list>
    /// With nothing built yet it builds the whole ribbon; with nothing changed it re-shows, re-registers and re-icons.
    /// </summary>
    public static RibbonSyncReport SyncModuleButtons(ModuleRecordState record, object revitApplication)
    {
        // TASK-106: every outcome is classified into the report; presentation is entirely the CALLER's job.
        var report = new RibbonSyncReport(record.Manifest?.Id ?? string.Empty);
        if (record.Manifest is not { } manifest) return report;

        var ribbon = manifest.Ribbon ?? [];
        var moduleGuid = manifest.Guid;
        var ribbonState = ModuleRibbonRegistry.GetOrCreate(record);
        var assemblyPath = Assembly.GetExecutingAssembly().Location;
        var moduleIconDir = Path.Combine(record.DirectoryPath, "icons");

        ThemeManager.ClearModule(moduleIconDir);

        var plan = RibbonSyncPlanner.Plan(
            ribbonState.Materialised,
            ribbon,
            (panelName, button) => GetLivePanelItemNames(button, panelName, moduleGuid),
            key => ribbonState.PanelFor(key)?.GetItems().Select(i => i.Name).ToHashSet(StringComparer.Ordinal) ?? [],
            ribbonState.Refused);

        // Each action is guarded (Guard): one that throws is reported and the rest go on. Whatever happens, the kept
        // panels' baseline becomes the current manifest (finally): every action re-applies safely against the live
        // items, so the next sync, a rollback's included, diffs from the version this sync was applying.
        try
        {
            // 1. Panels no longer declared are hidden whole; their items stay as they are, for when they come back.
            foreach (var action in plan.Panels.Where(a => a.Kind == PanelSyncKind.Hide))
                Guard(action.Key.Panel, string.Empty, () =>
                {
                    if (ribbonState.PanelFor(action.Key) is { } panel)
                        panel.Visible = false;
                    ribbonState.MarkHidden(action.Key, action.Config);
                    if (!action.WasShown) return;   // hidden by an earlier sync: reported then
                    Log.Information("SyncModuleButtons: hid panel '{PanelName}' on tab '{TabName}': no longer declared",
                        action.Key.Panel, action.Key.Tab);
                    report.Add(RibbonSyncTier.Applied, action.Key.Panel, string.Empty, "panel removed");
                });

            // 2. Buttons removed from a kept panel are hidden, never removed: Revit's item-name registry is append-only
            // for the session, so a later re-add of the name could not be built, only shown again.
            foreach (var action in plan.Buttons.Where(a => a.Kind == ButtonSyncKind.Hide))
                Guard(action.Panel.Panel, action.Button.Name, () =>
                {
                    if (ribbonState.PanelFor(action.Panel) is not { } panel) return;
                    var panelItems = panel.GetItems();
                    foreach (var name in action.ItemNames)
                    {
                        var item = panelItems.FirstOrDefault(i => i.Name == name);
                        if (item is not null)
                        {
                            item.Visible = false;
                            ribbonState.Untrack(item);
                            Log.Debug("SyncModuleButtons: hid item '{ItemName}' of button '{ButtonName}' in '{PanelName}'",
                                name, action.Button.Name, action.Panel.Panel);
                        }
                        else
                        {
                            Log.Warning("SyncModuleButtons: item '{ItemName}' of button '{ButtonName}' not found in panel '{PanelName}' — cannot hide",
                                name, action.Button.Name, action.Panel.Panel);
                        }
                    }
                    report.Add(action.Tier, action.Panel.Panel, action.Button.Name, action.Reason!);
                });

            // 3. Kept panels are shown. One hidden by an earlier sync comes back with its items as they were.
            var shownAgain = new List<RibbonPanel>();
            foreach (var action in plan.Panels.Where(a => a.Kind == PanelSyncKind.Show))
                Guard(action.Key.Panel, string.Empty, () =>
                {
                    if (ribbonState.PanelFor(action.Key) is not { } panel) return;
                    panel.Visible = true;
                    if (action.WasShown) return;
                    shownAgain.Add(panel);
                    Log.Information("SyncModuleButtons: showed panel '{PanelName}' on tab '{TabName}' again: declared again",
                        action.Key.Panel, action.Key.Tab);
                    report.Add(RibbonSyncTier.Applied, action.Key.Panel, string.Empty, "panel shown again");
                });

            // 4. Re-register every proxy and URL of the current manifest (the reload cleared the registry).
            RegisterModuleButtons(ribbon, record);

            // Snapshot the tracked buttons BEFORE adding new ones: new buttons are tracked inside BuildButton.
            var existingTracked = ribbonState.TrackedButtons.ToList();
            var isDark = UIThemeManager.CurrentTheme == UITheme.Dark;
            var newIconsByProxyName = BuildProxyNameToIconMap(ribbon, moduleGuid);

            // A panel shown again lost its items' tracking when it was hidden (step 7 of that sync): re-icon what shows.
            foreach (var panel in shownAgain)
                foreach (var item in panel.GetItems().Where(i => i.Visible))
                    RestoreItemIconAndTracking(item, newIconsByProxyName, isDark, moduleIconDir, ribbonState);

            // 5. Added and surviving buttons of kept panels, as planned.
            var panelsWithNewItems = new Dictionary<RibbonPanel, List<string>>();
            foreach (var action in plan.Buttons.Where(a => a.Kind != ButtonSyncKind.Hide))
            {
                if (ribbonState.PanelFor(action.Panel) is not { } panel) continue;
                var ctx = new ButtonBuildContext(
                    action.Panel.Panel, moduleGuid, assemblyPath, isDark, moduleIconDir, ribbonState, manifest.Output);
                Guard(action.Panel.Panel, action.Button.Name,
                    () => ApplyButtonAction(action, panel, ctx, newIconsByProxyName, panelsWithNewItems, report));
            }

            // 6. Force an AdWindows re-layout on panels that received genuinely NEW items (TASK-104): a post-startup
            // panel.AddItem lands in Revit's API model but the AW presentation does not pick it up until the panel's
            // visibility is toggled. The AW-presence probe logs whether the item reached the AW model at all.
            foreach (var (panel, addedNames) in panelsWithNewItems)
            {
                panel.Visible = false;
                panel.Visible = true;
                foreach (var name in addedNames)
                    Log.Information("SyncModuleButtons: AW panel '{PanelName}' contains new item '{ItemName}' after refresh: {Present}",
                        panel.Name, name, AdWindowsBridge.PanelContainsItem(panel, name));
            }

            // 7. Re-populate ThemeManager for buttons that survived, re-deriving each icon from the CURRENT manifest: a
            // surviving button whose `icon:` was edited must pick up the new icon (TASK-037 follow-up).
            foreach (var (btn, _, iconDir) in existingTracked)
            {
                ribbonState.Untrack(btn);

                if (!newIconsByProxyName.TryGetValue(btn.Name, out var freshIcon))
                    continue; // the button is gone from the manifest: drop tracking (no icon maps to "", the RAD·kit mark)

                btn.Image = IconResolver.Resolve(freshIcon, 16, isDark, iconDir);
                btn.LargeImage = IconResolver.Resolve(freshIcon, 32, isDark, iconDir);
                ribbonState.Track(btn, freshIcon, iconDir);
            }
        }
        finally
        {
            foreach (var action in plan.Panels.Where(a => a.Kind == PanelSyncKind.Show))
                ribbonState.MarkShown(action.Key, action.Config);
        }

        // 8. New panels, built one by one (BuildModuleRibbon records each as built).
        var toBuild = plan.Panels.Where(a => a.Kind == PanelSyncKind.Build).Select(a => a.Key).ToHashSet();
        if (toBuild.Count > 0)
            BuildNewPanels(record, revitApplication, toBuild, report);

        // Re-apply the module highlight badge (the manifest may have toggled it). Map built once — TASK-064.
        ApplyModuleHighlight(ribbonState.OwnedPanels, record);

        Log.Information("SyncModuleButtons complete for module {ModuleId}", manifest.Id);
        return report;

        void Guard(string panelName, string buttonName, Action change)
        {
            try
            {
                FaultForTest?.Invoke(panelName, buttonName);
                change();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "SyncModuleButtons: could not change '{ButtonName}' in '{PanelName}' in-session",
                    buttonName, panelName);
                report.Add(RibbonSyncTier.RestartRequired, panelName, buttonName,
                    "could not be changed in-session — restart Revit to apply");
            }
        }
    }

    // -----------------------------------------------------------------------
    // Private helpers
    // -----------------------------------------------------------------------

    /// <summary>
    /// Carries out one planned change to an added or surviving button of a kept panel (step 5 of
    /// <see cref="SyncModuleButtons"/>). An item built here is noted in <paramref name="newItems"/> for the re-layout.
    /// </summary>
    private static void ApplyButtonAction(
        ButtonSyncAction action,
        RibbonPanel panel,
        ButtonBuildContext ctx,
        Dictionary<string, string> icons,
        Dictionary<RibbonPanel, List<string>> newItems,
        RibbonSyncReport report)
    {
        var panelName = ctx.PanelName;
        var buttonName = action.Button.Name;
        switch (action.Kind)
        {
            case ButtonSyncKind.Restore:
                {
                    var panelItems = panel.GetItems();
                    foreach (var item in action.ItemNames.Select(n => panelItems.FirstOrDefault(i => i.Name == n)).OfType<RibbonItem>())
                    {
                        item.Visible = true;
                        RestoreItemIconAndTracking(item, icons, ctx.IsDark, ctx.ModuleIconDir, ctx.RibbonState);
                    }
                    Log.Debug("SyncModuleButtons: restored button '{ButtonName}' ({ItemCount} items) in '{PanelName}'",
                        buttonName, action.ItemNames.Count, panelName);
                    report.Add(action.Tier, panelName, buttonName, action.Reason!);
                    break;
                }

            case ButtonSyncKind.PartialMatch:
                {
                    var panelItems = panel.GetItems();
                    var liveCount = action.ItemNames.Count(n => panelItems.Any(i => i.Name == n));
                    Log.Warning("SyncModuleButtons: button '{ButtonName}' in '{PanelName}' matches " +
                                "{Existing}/{Total} already-registered ribbon items — cannot rebuild a " +
                                "partial composite in-session; restart Revit to apply this change",
                        buttonName, panelName, liveCount, action.ItemNames.Count);
                    report.Add(action.Tier, panelName, buttonName, action.Reason!);
                    break;
                }

            case ButtonSyncKind.Build:
                try
                {
                    BuildButton(panel, action.Button, ctx);
                    // The placement caveat (TASK-104) is the planned reason: appended at the panel end, which is
                    // the slideout once the panel declares one, so say it or the button looks missing.
                    Log.Information("SyncModuleButtons: added new button '{ButtonName}' in '{PanelName}': {Placement}",
                        buttonName, panelName, action.Reason);
                    if (action.ItemNames.Count > 0)
                    {
                        if (!newItems.TryGetValue(panel, out var names))
                            newItems[panel] = names = new List<string>();
                        names.AddRange(action.ItemNames);
                    }
                    report.Add(action.Tier, panelName, buttonName, action.Reason!);
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "SyncModuleButtons: failed to add new button '{ButtonName}' in '{PanelName}'",
                        buttonName, panelName);
                    report.Add(RibbonSyncTier.RestartRequired, panelName, buttonName,
                        "could not be added in-session — restart Revit to apply");
                }
                break;

            case ButtonSyncKind.HideStaleItem:
                {
                    var name = action.ItemNames[0];
                    if (FindItem(panel, name) is not { } item) break;
                    item.Visible = false;
                    ctx.RibbonState.Untrack(item);
                    Log.Information("SyncModuleButtons: hid stale item '{ItemName}' of changed button '{ButtonName}' in '{PanelName}'",
                        name, buttonName, panelName);
                    report.Add(action.Tier, panelName, buttonName, action.Reason!);
                    break;
                }

            case ButtonSyncKind.RestoreItem:
                {
                    var name = action.ItemNames[0];
                    if (FindItem(panel, name) is not { } item) break;
                    item.Visible = true;
                    RestoreItemIconAndTracking(item, icons, ctx.IsDark, ctx.ModuleIconDir, ctx.RibbonState);
                    Log.Information("SyncModuleButtons: restored item '{ItemName}' of changed button '{ButtonName}' in '{PanelName}'",
                        name, buttonName, panelName);
                    report.Add(action.Tier, panelName, buttonName, action.Reason!);
                    break;
                }

            case ButtonSyncKind.UnbuildableItems:
                Log.Warning("SyncModuleButtons: button '{ButtonName}' in '{PanelName}' changed inside an " +
                            "existing stack/composite — {Count} new item(s) cannot be added in-session " +
                            "(Revit's ribbon item registry is append-only); restart Revit to apply",
                    buttonName, panelName, action.ItemNames.Count);
                report.Add(action.Tier, panelName, buttonName, action.Reason!);
                break;

            case ButtonSyncKind.SyncDropdown:
                // Dropdown contents live INSIDE the composite face (not panel items) — reconcile there.
                SyncDropdownContents(panel, action.OldButton!, action.Button, ctx, icons, report);
                break;

            case ButtonSyncKind.AfterRestart:
                Log.Information("SyncModuleButtons: in '{PanelName}', {Change}", panelName, action.Reason);
                report.Add(action.Tier, panelName, buttonName, action.Reason!);
                break;
        }
    }

    /// <summary>
    /// Builds a sync's new panels (step 8 of <see cref="SyncModuleButtons"/>). A panel Revit refuses (its tab, the panel
    /// limit) needs a restart, not "built" (TASK-229); one another module owns is on the module's row (decision-016,
    /// TASK-214), which a restart does not change. Without a Revit application none can be built.
    /// </summary>
    private static void BuildNewPanels(
        ModuleRecordState record, object revitApplication, IReadOnlySet<PanelKey> toBuild, RibbonSyncReport report)
    {
        if (RibbonHost.Of(revitApplication) is { } app)
        {
            foreach (var outcome in BuildModuleRibbon(record, app, toBuild))
            {
                if (outcome.SkipReason is null)
                {
                    Log.Information("SyncModuleButtons: built new panel '{PanelName}' on tab '{TabName}'",
                        outcome.Key.Panel, outcome.Key.Tab);
                    report.Add(RibbonSyncTier.Applied, outcome.Key.Panel, string.Empty, "new panel built");
                    foreach (var button in outcome.FailedButtons ?? [])
                        report.Add(RibbonSyncTier.RestartRequired, outcome.Key.Panel, button,
                            "could not be added in-session — restart Revit to apply");
                }
                else if (!outcome.Conflict)
                {
                    Log.Warning("SyncModuleButtons: new panel '{PanelName}' on tab '{TabName}' was not built: {Reason}",
                        outcome.Key.Panel, outcome.Key.Tab, outcome.SkipReason);
                    report.Add(RibbonSyncTier.RestartRequired, outcome.Key.Panel, string.Empty, outcome.SkipReason);
                }
            }
        }
        else
        {
            Log.Warning("SyncModuleButtons: new panels in module.huml for {ModuleId} cannot be created " +
                        "without a Revit application — panels will appear after Revit restart", record.Manifest!.Id);
            foreach (var key in toBuild)
                report.Add(RibbonSyncTier.RestartRequired, key.Panel, string.Empty,
                    "new panel cannot be created in this context");
        }
    }

    /// <summary>The panel item named <paramref name="name"/>, hidden or not, or null.</summary>
    private static RibbonItem? FindItem(RibbonPanel panel, string name) => panel.GetItems().FirstOrDefault(i => i.Name == name);

    /// <summary>
    /// Reconciles a surviving pulldown/split-button's DROPDOWN contents on hot-reload (TASK-102):
    /// stale items (removed/renamed away in the new manifest) are hidden and untracked; new items
    /// are restored when a hidden same-named item already exists, else built into the live face —
    /// a <see cref="PulldownButton"/> accepts <c>AddPushButton</c> post-startup, unlike
    /// panel-level stacked items. Newly built items append at the END of the dropdown regardless
    /// of their declared position (reordering needs a restart). Removed separators are not
    /// leaves and cannot be hidden — they linger until restart.
    /// </summary>
    private static void SyncDropdownContents(
        RibbonPanel owningPanel,
        ButtonConfig oldButton,
        ButtonConfig newButton,
        ButtonBuildContext ctx,
        Dictionary<string, string> iconsByProxyName,
        RibbonSyncReport report)
    {
        var faceName = newButton.Type == ButtonType.SplitButton
            ? ProxyNaming.SplitFaceName(ctx.ModuleGuid, ctx.PanelName, newButton.Name)
            : ProxyNaming.PulldownFaceName(ctx.ModuleGuid, ctx.PanelName, newButton.Name);

        if (FindItem(owningPanel, faceName) is not PulldownButton face)
            return;

        var oldLeafNames = RibbonLeafWalker.EnumerateButtonLeaves(ctx.PanelName, oldButton)
            .Select(l => ResolveLeafProxyName(l, ctx.ModuleGuid))
            .ToList();
        var newLeaves = RibbonLeafWalker.EnumerateButtonLeaves(ctx.PanelName, newButton).ToList();
        var newLeafNames = newLeaves.Select(l => ResolveLeafProxyName(l, ctx.ModuleGuid)).ToList();

        if (oldLeafNames.SequenceEqual(newLeafNames, StringComparer.Ordinal)) return;

        var children = face.GetItems();

        foreach (var name in oldLeafNames.Except(newLeafNames, StringComparer.Ordinal))
        {
            var child = children.FirstOrDefault(c => c.Name == name);
            if (child is null) continue;
            child.Visible = false;
            ctx.RibbonState.Untrack(child);
            Log.Information("SyncModuleButtons: hid stale dropdown item '{ItemName}' of '{ButtonName}' in '{PanelName}'",
                name, newButton.Name, ctx.PanelName);
            report.Add(RibbonSyncTier.Applied, ctx.PanelName, newButton.Name, "stale dropdown item hidden");
        }

        for (var i = 0; i < newLeaves.Count; i++)
        {
            var name = newLeafNames[i];
            if (oldLeafNames.Contains(name, StringComparer.Ordinal)) continue;

            var existingChild = children.FirstOrDefault(c => c.Name == name);
            if (existingChild is not null)
            {
                existingChild.Visible = true;
                RestoreItemIconAndTracking(existingChild, iconsByProxyName, ctx.IsDark, ctx.ModuleIconDir, ctx.RibbonState);
                Log.Information("SyncModuleButtons: restored dropdown item '{ItemName}' of '{ButtonName}' in '{PanelName}'",
                    name, newButton.Name, ctx.PanelName);
                continue;
            }

            // Genuinely new dropdown item — build into the live face. Match the leaf back to its
            // PulldownItem config by item name (the walker preserves Items order for gated items).
            var itemConfig = newButton.Items.FirstOrDefault(it => it.Name == newLeaves[i].Name);
            if (itemConfig is null) continue;

            try
            {
                BuildPulldownItem(face, itemConfig, ctx);
                Log.Information("SyncModuleButtons: added new dropdown item '{ItemName}' to '{ButtonName}' in '{PanelName}'",
                    newLeaves[i].Name, newButton.Name, ctx.PanelName);
                // Tier 1 by design (TASK-106): a new dropdown item works immediately and hides
                // inside the flyout — the append-at-end placement is not worth a user notice.
                report.Add(RibbonSyncTier.Applied, ctx.PanelName, newButton.Name,
                    $"dropdown item '{newLeaves[i].Name}' added");
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "SyncModuleButtons: could not add new dropdown item '{ItemName}' to '{ButtonName}' " +
                                "in '{PanelName}' — restart Revit to apply", newLeaves[i].Name, newButton.Name, ctx.PanelName);
                report.Add(RibbonSyncTier.RestartRequired, ctx.PanelName, newButton.Name,
                    $"dropdown item '{newLeaves[i].Name}' could not be added in-session");
            }
        }
    }

    /// <summary>
    /// Re-applies the current-manifest icon to a restored ribbon item and re-enrols it for live
    /// theming (TASK-098). A restored pulldown/split face recurses into its dropdown children —
    /// their tracking was dropped when the composite was removed (step 7's "not in the new map"
    /// branch on that earlier reload), so restoring visibility alone would leave them stuck on
    /// the last-rendered theme. An item with no icon gets the RAD·kit mark (TASK-345).
    /// </summary>
    private static void RestoreItemIconAndTracking(
        RibbonItem item,
        Dictionary<string, string> iconsByProxyName,
        bool isDark,
        string moduleIconDir,
        ModuleRibbonState ribbonState)
    {
        switch (item)
        {
            // SplitButton derives from PulldownButton — one case covers both composite faces. A pulldown's own face has an
            // icon too (TASK-199); a split button's shows its current item, so its name is never in the map.
            case PulldownButton pulldown:
                if (iconsByProxyName.TryGetValue(pulldown.Name, out var faceIcon))
                {
                    pulldown.Image = IconResolver.Resolve(faceIcon, 16, isDark, moduleIconDir);
                    pulldown.LargeImage = IconResolver.Resolve(faceIcon, 32, isDark, moduleIconDir);
                    ribbonState.Track(pulldown, faceIcon, moduleIconDir);
                }
                foreach (var child in pulldown.GetItems())
                    RestoreItemIconAndTracking(child, iconsByProxyName, isDark, moduleIconDir, ribbonState);
                break;

            case PushButton push when iconsByProxyName.TryGetValue(push.Name, out var icon):
                push.Image = IconResolver.Resolve(icon, 16, isDark, moduleIconDir);
                push.LargeImage = IconResolver.Resolve(icon, 32, isDark, moduleIconDir);
                ribbonState.Track(push, icon, moduleIconDir);
                break;
        }
    }

    /// <summary>
    /// Every live PANEL item name a top-level button owns once built: the proxy-slot (or
    /// exhausted-placeholder) name for a direct push/resource-link; the composite face name for a
    /// pulldown/split-button; each child's name for a stack (stacked children are panel items in
    /// their own right — a stacked pulldown contributes its face name). Empty for markers,
    /// gate-failing leaves, and unbuildable stacks — those never materialise. Drives the
    /// hot-reload diff's hide/restore (TASK-098): a diff key maps to a SET of names, so
    /// composites are no longer opaque to the diff (pre-TASK-098 they were never hidden on
    /// removal, and a re-add collided with Revit's append-only session name registry).
    /// </summary>
    private static List<string> GetLivePanelItemNames(ButtonConfig button, string panelName, Guid moduleGuid)
    {
        var names = new List<string>();
        CollectLivePanelItemNames(button, panelName, moduleGuid, names);
        return names;
    }

    private static void CollectLivePanelItemNames(
        ButtonConfig button, string panelName, Guid moduleGuid, List<string> names)
    {
        switch (button.Type)
        {
            case ButtonType.Push:
            case ButtonType.ResourceLink:
                // An exhausted-pool leaf resolves to its placeholder composite name (TASK-088 —
                // previously null), so the diff can hide/restore placeholders like any other
                // button, consistent with the icon/highlight maps.
                var leaf = RibbonLeafWalker.TryProjectDirectLeaf(panelName, button);
                if (leaf is not null)
                    names.Add(ResolveLeafProxyName(leaf.Value, moduleGuid));
                break;

            case ButtonType.Pulldown:
                names.Add(ProxyNaming.PulldownFaceName(moduleGuid, panelName, button.Name));
                break;

            case ButtonType.SplitButton:
                names.Add(ProxyNaming.SplitFaceName(moduleGuid, panelName, button.Name));
                break;

            case ButtonType.Stack:
                // All-or-nothing, mirroring BuildStack via the walker's shared gate: an
                // unbuildable stack materialised nothing, so it owns no live items.
                if (!RibbonLeafWalker.StackIsBuildable(button.Stacked)) break;
                foreach (var child in button.Stacked)
                    CollectLivePanelItemNames(child, panelName, moduleGuid, names);
                break;

                // Separator / Slideout: markers — no live item of their own.
        }
    }

    /// <summary>
    /// Maps every trackable button's live Revit item name (proxy-slot full name, or the
    /// slot-free exhausted-placeholder composite name — see <see cref="BuildExhaustedPlaceholder"/>)
    /// to its CURRENT icon from <paramref name="ribbon"/>. Used to refresh a survived button's icon
    /// from the latest manifest on hot-reload, instead of trusting a stale tracked snapshot
    /// (TASK-037 follow-up — see .claude/rules/icons.md). Only Push/ResourceLink buttons are
    /// trackable (mirrors <see cref="FinishButton"/>'s switch); Stack children and pulldown/
    /// split-button dropdown <c>Items</c> are visited recursively since they are tracked
    /// individually too (TASK-057 — dropdown items gained icon tracking). A button with no icon maps to an empty name,
    /// which resolves to the RAD·kit mark, so it stays tracked and switches theme like any icon (TASK-345).
    /// </summary>
    private static Dictionary<string, string> BuildProxyNameToIconMap(
        List<SDK.Config.RibbonConfig> ribbon, Guid moduleGuid)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);

        // RibbonLeafWalker applies the build path's command/url presence gates, so a soft-skipped
        // button (push without command) never reaches Assign* here — those assignments permanently
        // reserve pooled slots (TASK-064, QC-03).
        foreach (var leaf in RibbonLeafWalker.EnumerateBuildableLeaves(ribbon))
            map[ResolveLeafProxyName(leaf, moduleGuid)] = leaf.Icon ?? string.Empty;

        // A pulldown's face has its own icon (TASK-199); its name never collides with a leaf's (ProxyNaming).
        foreach (var (panelName, name, icon) in RibbonLeafWalker.EnumeratePulldownFaces(ribbon))
            map[ProxyNaming.PulldownFaceName(moduleGuid, panelName, name)] = icon ?? string.Empty;

        return map;
    }

    /// <summary>
    /// Resolves a buildable leaf's live Revit item name: its proxy-slot full name (idempotent
    /// re-assignment of the slot the build path already gave it), or the slot-free
    /// exhausted-placeholder composite name when the pool ran out (TASK-036).
    /// </summary>
    private static string ResolveLeafProxyName(RibbonLeafWalker.RibbonLeaf leaf, Guid moduleGuid)
    {
        var slot = leaf.Kind == RibbonLeafWalker.LeafKind.Command
            ? ProxyTypePool.AssignCommandSlot(moduleGuid, leaf.PanelName, leaf.Name)
            : ProxyTypePool.AssignLinkSlot(moduleGuid, leaf.PanelName, leaf.Name);
        return slot?.FullName ?? ProxyNaming.ExhaustedProxyName(moduleGuid, leaf.PanelName, leaf.Name);
    }

    /// <summary>
    /// Maps every buildable leaf's live Revit item name (proxy-slot full name, or the
    /// slot-free exhausted-placeholder composite name) to its EFFECTIVE highlight badge —
    /// the button's own <c>highlight:</c> override if set, else <paramref name="moduleDefault"/>
    /// (TASK-058). Shares <see cref="RibbonLeafWalker"/> with <see cref="BuildProxyNameToIconMap"/>,
    /// so the command/url presence gates are identical to the build path's (TASK-064, QC-03) —
    /// a soft-skipped button has no live Revit item to badge and must not reserve a proxy slot.
    /// Every buildable leaf gets an entry (as in the icon map); here it is needed because an
    /// explicit <see cref="ModuleHighlightMode.None"/> override must be distinguishable downstream
    /// from "inherits the module default". Composite Pulldown/SplitButton parent faces are NOT
    /// individually addressable (their live item name uses a different naming scheme — see
    /// <see cref="BuildButton"/>'s Pulldown/SplitButton case) and are not visited here; they keep
    /// inheriting <paramref name="moduleDefault"/> via <see cref="AdWindowsBridge.ApplyResolvedHighlight"/>'s
    /// fallback, unchanged from pre-TASK-058 behaviour.
    /// </summary>
    private static Dictionary<string, ModuleHighlightMode> BuildProxyNameToHighlightMap(
        List<SDK.Config.RibbonConfig> ribbon, Guid moduleGuid, ModuleHighlightMode moduleDefault)
    {
        var map = new Dictionary<string, ModuleHighlightMode>(StringComparer.Ordinal);

        foreach (var leaf in RibbonLeafWalker.EnumerateBuildableLeaves(ribbon))
            map[ResolveLeafProxyName(leaf, moduleGuid)] = leaf.Highlight ?? moduleDefault;

        return map;
    }

    /// <summary>
    /// Notes a panel that is missing from the ribbon on its module's record, beside the log line, so Module Management
    /// shows it on the module's row (TASK-214). The module stays Active. A limit is remembered, so later syncs leave the
    /// panel alone (TASK-306): Revit never lifts it in-session.
    /// </summary>
    private static void NoteSkippedPanel(ModuleRecordState record, string tabName, string panelName, string reason)
    {
        record.AddNote($"Panel '{panelName}' on tab '{tabName}' was not added to the ribbon: {reason}.");
        if (PanelPlan.IsLimitReason(tabName, reason))
            ModuleRibbonRegistry.GetOrCreate(record).Refuse(new PanelKey(tabName, panelName));
    }

    /// <summary>
    /// Creates the tab unless it exists. Returns false, with the error already logged, when Revit
    /// refuses it: beyond its 20-custom-tab limit (shared with every add-in in the session), or for
    /// any other reason.
    /// </summary>
    /// <param name="createTab">
    /// <see cref="UIControlledApplication.CreateRibbonTab"/> at startup, <see cref="UIApplication.CreateRibbonTab"/>
    /// afterwards (TASK-210): both throw the same exceptions.
    /// </param>
    private static bool TryEnsureTabExists(Action<string> createTab, string tabName, string? moduleId, [NotNullWhen(false)] out string? error)
    {
        error = null;
        try
        {
            createTab(tabName);
            return true;
        }
        catch (Autodesk.Revit.Exceptions.ArgumentException)
        {
            // Tab already exists — expected on reload or multi-module shared tab. (Blank names never
            // get here: validation rejects them and the PanelPlan skips them.)
            return true;
        }
        catch (Autodesk.Revit.Exceptions.InvalidOperationException ex)
        {
            error = PanelPlan.TabLimitReason(tabName);
            Log.Error(ex, "Ribbon: could not create tab {TabName} for module {ModuleId}: {Reason}", tabName, moduleId, error);
            return false;
        }
        catch (Exception ex)
        {
            error = $"Revit refused to create tab '{tabName}' ({ex.Message})";
            Log.Error(ex, "Ribbon: could not create tab {TabName} for module {ModuleId}", tabName, moduleId);
            return false;
        }
    }

    /// <summary>A module's panel-ownership identity: its GUID as the key, its <c>id</c> for messages.</summary>
    private static (string Key, string Name) OwnerOf(RadKit.Revit.SDK.ModuleManifest manifest)
        => (manifest.Guid.ToString("N"), manifest.Id);

    /// <summary>
    /// The module's panel: the one RAD·kit made earlier this session under that name (a reload, or a panel declared
    /// twice), or a new one, recorded as made. False, with the reason, when the tab already has a panel of that name
    /// that another add-in made (TASK-228): a module never builds into it, nor hides it on disable. Revit's refusals
    /// propagate, with <paramref name="panel"/> null.
    /// </summary>
    /// <param name="getPanels">The tab's panels: <c>GetRibbonPanels</c> of the start-up or the later application.</param>
    /// <param name="createPanel"><c>CreateRibbonPanel</c> of the same application.</param>
    private static bool TryGetOrCreateModulePanel(
        Func<string, IEnumerable<RibbonPanel>> getPanels,
        Func<string, string, RibbonPanel> createPanel,
        string tabName,
        string panelName,
        string? moduleId,
        [NotNullWhen(true)] out RibbonPanel? panel,
        [NotNullWhen(false)] out string? foreignReason)
    {
        panel = null;
        foreignReason = null;
        var existing = getPanels(tabName).FirstOrDefault(p => p.Name == panelName);
        if (existing is not null)
        {
            foreignReason = PanelOwnership.Session.ForeignPanelReason(tabName, panelName, moduleId ?? "(unnamed)");
            if (foreignReason is not null)
                return false;
            panel = existing;
            return true;
        }

        panel = createPanel(tabName, panelName);
        PanelOwnership.Session.RecordMade(tabName, panelName);
        return true;
    }

    /// <returns>The names of the buttons that could not be built (TASK-307); a panel whose context could not be derived
    /// built none of them.</returns>
    private static List<string> BuildPanel(
        RibbonPanel ribbonPanel,
        PanelConfig panelConfig,
        ModuleRecordState record,
        string assemblyPath)
    {
        var slideoutAdded = false;
        var failed = new List<string>();

        // Context derivation stays inside a catch so a bad record never aborts the whole ribbon
        // build — pre-TASK-077 these derivations ran per button under the loop's catch (T-03-08).
        ButtonBuildContext ctx;
        try
        {
            ctx = ButtonBuildContext.For(record, panelConfig.Name, assemblyPath);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to derive build context for panel {PanelName} — skipping its buttons",
                panelConfig.Name);
            return [.. panelConfig.Buttons.Select(b => b.Name)];
        }

        foreach (var button in panelConfig.Buttons)
        {
            try
            {
                FaultForTest?.Invoke(panelConfig.Name, button.Name);

                // Slideout is a marker, not a button: calling AddSlideOut() once moves every
                // subsequently-added item into the panel's expandable slideout area.
                if (button.Type == ButtonType.Slideout)
                {
                    if (slideoutAdded)
                    {
                        Log.Warning("Panel {PanelName}: ignoring extra slideout marker (only one allowed)",
                            panelConfig.Name);
                        continue;
                    }

                    ribbonPanel.AddSlideOut();
                    slideoutAdded = true;
                    continue;
                }

                BuildButton(ribbonPanel, button, ctx);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to build button {ButtonName} in panel {PanelName}",
                    button.Name, panelConfig.Name);
                failed.Add(button.Name);
                // Continue building remaining buttons — one bad button must not block others (T-03-08)
            }
        }

        ApplyModuleHighlight(ribbonPanel, record);
        return failed;
    }

    private static void BuildButton(
        RibbonPanel ribbonPanel,
        ButtonConfig button,
        ButtonBuildContext ctx)
    {
        switch (button.Type)
        {
            case ButtonType.Push:
            case ButtonType.ResourceLink:
            case ButtonType.Pulldown:
            case ButtonType.SplitButton:
                {
                    var data = CreateButtonData(button, ctx, small: false);
                    if (data is null) break;

                    var item = ribbonPanel.AddItem(data);
                    if (item is null)
                    {
                        Log.Warning("AddItem returned null for {ButtonType} button {ButtonName} in {PanelName}",
                            button.Type, button.Name, ctx.PanelName);
                        break;
                    }

                    FinishButton(item, button, ctx);
                    Log.Debug("Added {ButtonType} button {ButtonName}", button.Type, button.Name);
                    break;
                }

            case ButtonType.Stack:
                BuildStack(ribbonPanel, button, ctx);
                break;

            case ButtonType.Slideout:
                // Slideout is a panel-level marker handled in BuildPanel. If it reaches here (e.g.
                // via a sync that plans it as a new key) it is a harmless no-op.
                Log.Debug("Slideout marker in {PanelName} reached BuildButton — no-op (handled by BuildPanel)",
                    ctx.PanelName);
                break;

            case ButtonType.Separator:
                // Drawn only once the panel has an item before it (Revit's AddSeparator remark). It has no name, so it
                // can never be hidden: removing one takes a restart (TASK-362).
                ribbonPanel.AddSeparator();
                break;

            default:
                Log.Warning("Unknown ButtonType {ButtonType} for {ButtonName} in {PanelName} — skipping",
                    button.Type, button.Name, ctx.PanelName);
                break;
        }
    }

    /// <summary>
    /// Builds the <see cref="RibbonItemData"/> for a leaf-or-parent button (push, resource-link,
    /// pulldown, or split), assigning proxy/link slots and registering them in the
    /// <see cref="CommandRegistry"/>. Does NOT add the item to a panel and does NOT add pulldown/
    /// split children — those need the live <see cref="RibbonItem"/> (see <see cref="FinishButton"/>).
    /// Returns null for types that cannot be a standalone item (Stack/Slideout/Separator) or when
    /// a required field (command/url) is missing. <paramref name="small"/> uses the 16px icon only
    /// (for stacked children).
    /// </summary>
    private static RibbonItemData? CreateButtonData(
        ButtonConfig button,
        ButtonBuildContext ctx,
        bool small)
    {
        switch (button.Type)
        {
            case ButtonType.Push:
                {
                    if (string.IsNullOrWhiteSpace(button.Command))
                    {
                        Log.Warning("Skipping push button {ButtonName} in {PanelName}: Command is null or empty",
                            button.Name, ctx.PanelName);
                        return null;
                    }

                    var proxyType = ProxyTypePool.AssignCommandSlot(ctx.ModuleGuid, ctx.PanelName, button.Name);
                    if (proxyType is null)
                        return BuildExhaustedPlaceholder("command", button.Name, button.Text, button.Icon, ctx, small);

                    CommandRegistry.RegisterProxy(proxyType.FullName!, ctx.ModuleGuid, button.Command, button.Name,
                        OutputPresentationPolicy.OpensWindow(button.Output, ctx.ModuleOutput));

                    var data = new PushButtonData(proxyType.FullName!, button.Text ?? button.Name, ctx.AssemblyPath, proxyType.FullName!)
                    {
                        ToolTip = button.Tooltip ?? string.Empty,
                        LongDescription = button.TooltipLong ?? string.Empty,
                        AvailabilityClassName = ResolveAvailability(button.Availability, ctx.ModuleGuid, ctx.PanelName, button.Name),
                    };
                    ApplyIcons(data, button.Icon, ctx.IsDark, ctx.ModuleIconDir, small);
                    ApplyHelpUrl(data, button.HelpUrl, button.Name);
                    return data;
                }

            case ButtonType.ResourceLink:
                {
                    if (string.IsNullOrWhiteSpace(button.Url))
                    {
                        Log.Warning("Skipping resource-link button {ButtonName} in {PanelName}: Url is null or empty",
                            button.Name, ctx.PanelName);
                        return null;
                    }

                    var linkType = ProxyTypePool.AssignLinkSlot(ctx.ModuleGuid, ctx.PanelName, button.Name);
                    if (linkType is null)
                        return BuildExhaustedPlaceholder("link", button.Name, button.Text, button.Icon, ctx, small);

                    CommandRegistry.RegisterUrl(linkType.FullName!, button.Url);

                    var data = new PushButtonData(linkType.FullName!, button.Text ?? button.Name, ctx.AssemblyPath, linkType.FullName!)
                    {
                        ToolTip = button.Tooltip ?? string.Empty,
                        LongDescription = button.TooltipLong ?? string.Empty,
                        AvailabilityClassName = ResolveAvailability(button.Availability, ctx.ModuleGuid, ctx.PanelName, button.Name),
                    };
                    ApplyIcons(data, button.Icon, ctx.IsDark, ctx.ModuleIconDir, small);
                    ApplyHelpUrl(data, button.HelpUrl, button.Name);
                    return data;
                }

            case ButtonType.Pulldown:
                {
                    var data = new PulldownButtonData(
                        ProxyNaming.PulldownFaceName(ctx.ModuleGuid, ctx.PanelName, button.Name), button.Text ?? button.Name)
                    {
                        ToolTip = button.Tooltip ?? string.Empty,
                    };
                    ApplyIcons(data, button.Icon, ctx.IsDark, ctx.ModuleIconDir, small);
                    ApplyHelpUrl(data, button.HelpUrl, button.Name);
                    return data;
                }

            case ButtonType.SplitButton:
                {
                    var data = new SplitButtonData(
                        ProxyNaming.SplitFaceName(ctx.ModuleGuid, ctx.PanelName, button.Name), button.Text ?? button.Name)
                    {
                        ToolTip = button.Tooltip ?? string.Empty,
                    };
                    ApplyIcons(data, button.Icon, ctx.IsDark, ctx.ModuleIconDir, small);
                    ApplyHelpUrl(data, button.HelpUrl, button.Name);
                    return data;
                }

            default:
                Log.Warning("Cannot create button data for {ButtonType} {ButtonName} in {PanelName}",
                    button.Type, button.Name, ctx.PanelName);
                return null;
        }
    }

    /// <summary>
    /// Builds a disabled "pool exhausted" placeholder button when a command/link proxy slot pool is
    /// full (TASK-036, AC #3). The placeholder shares the standalone <see cref="PoolExhaustedCommand"/>
    /// class and is kept permanently greyed via <see cref="NeverAvailable"/>, so it consumes <b>zero</b>
    /// proxy slots — letting every other button and module continue to load (AC #4). Its name is a
    /// slot-free composite, so it never collides in Revit's append-only button-name registry.
    /// </summary>
    private static PushButtonData BuildExhaustedPlaceholder(
        string poolName,
        string buttonName,
        string? text,
        string? icon,
        ButtonBuildContext ctx,
        bool small)
    {
        Log.Warning(
            "RAD·kit {Pool} slot pool exhausted — rendering disabled placeholder for button " +
            "{ButtonName} in panel {PanelName} (module {ModuleGuid})",
            poolName, buttonName, ctx.PanelName, ctx.ModuleGuid);

        var data = new PushButtonData(
            ProxyNaming.ExhaustedProxyName(ctx.ModuleGuid, ctx.PanelName, buttonName),
            text ?? buttonName,
            ctx.AssemblyPath,
            typeof(PoolExhaustedCommand).FullName)
        {
            ToolTip = "RAD·kit: proxy-slot pool exhausted — this button is unavailable.",
            AvailabilityClassName = typeof(NeverAvailable).FullName,
        };
        ApplyIcons(data, icon, ctx.IsDark, ctx.ModuleIconDir, small);
        return data;
    }

    /// <summary>
    /// Wires up a freshly-added <see cref="RibbonItem"/>: tracks push/resource-link icons for live
    /// theming, and populates pulldown/split dropdown children (which require the live button, G-03).
    /// Dropdown children get the same live-theming treatment via <see cref="BuildPulldownItem"/>
    /// (TASK-057) through the shared <see cref="ButtonBuildContext"/>.
    /// </summary>
    private static void FinishButton(
        RibbonItem item,
        ButtonConfig button,
        ButtonBuildContext ctx)
    {
        switch (button.Type)
        {
            case ButtonType.Push:
            case ButtonType.ResourceLink:
                // Tracked with or without an icon: no icon is the RAD·kit mark, which switches theme too (TASK-345).
                if (item is PushButton pushButton)
                    ctx.RibbonState.Track(pushButton, button.Icon ?? string.Empty, ctx.ModuleIconDir);
                break;

            case ButtonType.Pulldown:
            case ButtonType.SplitButton:
                // SplitButton derives from PulldownButton, so both share the AddPushButton API.
                if (item is PulldownButton pulldown)
                {
                    // A pulldown's face switches theme like a button (TASK-199); a split button's face shows its current item.
                    if (button.Type == ButtonType.Pulldown)
                        ctx.RibbonState.Track(pulldown, button.Icon ?? string.Empty, ctx.ModuleIconDir);

                    foreach (var child in button.Items)
                    {
                        try
                        {
                            BuildPulldownItem(pulldown, child, ctx);
                        }
                        catch (Exception ex)
                        {
                            Log.Error(ex, "Failed to build dropdown item {ItemName} in {PanelName}",
                                child.Name, ctx.PanelName);
                        }
                    }

                    // Sync the split button's primary face to the last-clicked dropdown item.
                    if (item is SplitButton split)
                    {
                        try { split.IsSynchronizedWithCurrentItem = true; }
                        catch (Exception ex) { Log.Debug(ex, "Could not sync split button {ButtonName}", button.Name); }
                    }
                }
                break;
        }
    }

    /// <summary>
    /// Builds a stacked column of 2 or 3 small buttons via <see cref="RibbonPanel.AddStackedItems(RibbonItemData, RibbonItemData)"/>.
    /// Per G-03, the live button references are read from the AddStackedItems return value (a cast on
    /// the *Data before the call returns null). Stacked buttons use the 16px icon.
    /// </summary>
    private static void BuildStack(
        RibbonPanel ribbonPanel,
        ButtonConfig button,
        ButtonBuildContext ctx)
    {
        var children = button.Stacked;
        if (children.Count is < 2 or > 3)
        {
            Log.Warning("Skipping stack {ButtonName} in {PanelName}: requires 2 or 3 stacked children (got {Count})",
                button.Name, ctx.PanelName, children.Count);
            return;
        }

        var datas = new List<RibbonItemData>(children.Count);
        foreach (var child in children)
        {
            var data = CreateButtonData(child, ctx, small: true);
            if (data is null)
            {
                Log.Warning("Skipping stack {ButtonName} in {PanelName}: child {ChildName} produced no button data",
                    button.Name, ctx.PanelName, child.Name);
                return; // AddStackedItems requires every child to be valid.
            }
            datas.Add(data);
        }

        var items = datas.Count == 2
            ? ribbonPanel.AddStackedItems(datas[0], datas[1])
            : ribbonPanel.AddStackedItems(datas[0], datas[1], datas[2]);

        for (var i = 0; i < items.Count && i < children.Count; i++)
        {
            if (items[i] is null) continue;
            FinishButton(items[i], children[i], ctx);
        }

        Log.Debug("Added stack {ButtonName} with {Count} children in {PanelName}", button.Name, items.Count, ctx.PanelName);
    }

    /// <summary>
    /// Sets the 16px (and, unless <paramref name="small"/>, 32px) icons on a button data. With no icon, the RAD·kit mark
    /// (TASK-345).
    /// </summary>
    private static void ApplyIcons(ButtonData data, string? icon, bool isDark, string moduleIconDir, bool small)
    {
        data.Image = IconResolver.Resolve(icon, 16, isDark, moduleIconDir);
        if (!small)
            data.LargeImage = IconResolver.Resolve(icon, 32, isDark, moduleIconDir);
    }

    /// <summary>
    /// Wires a help URL to Revit's built-in tooltip help link via
    /// <see cref="RibbonItemData.SetContextualHelp"/>. Only absolute http/https URLs are accepted.
    /// </summary>
    private static void ApplyHelpUrl(RibbonItemData data, string? helpUrl, string buttonName)
    {
        if (string.IsNullOrWhiteSpace(helpUrl)) return;

        if (Uri.TryCreate(helpUrl, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            data.SetContextualHelp(new ContextualHelp(ContextualHelpType.Url, helpUrl));
        }
        else
        {
            Log.Warning("Ignoring invalid help-url '{HelpUrl}' on button {ButtonName} — must be an absolute http/https URL",
                helpUrl, buttonName);
        }
    }

    /// <summary>
    /// Applies each button's effective highlight badge to a panel (TASK-058), degrading to no-op
    /// on failure. A button's own <c>highlight:</c> override wins for that button; everything else
    /// (including composite Pulldown/SplitButton parent faces, which aren't individually
    /// addressable) falls back to the module-level default. Fast-paths to a no-op when nothing is
    /// highlighted anywhere for this module — the overwhelmingly common case — preserving the
    /// pre-TASK-058 zero-cost behaviour for modules that never touch <c>highlight</c>.
    /// KNOWN LIMITATION (accepted, see .claude/rules/ribbon-highlight.md): a shared panel's items belonging to a
    /// DIFFERENT module are not distinguishable from this module's own items at the AW-item level
    /// (proxy-slot names don't embed the owning module's GUID), so a module with at least one
    /// per-button override can, in a shared-panel scenario, fall back to `None` for a sibling
    /// module's items it doesn't recognise — clearing that sibling's badge. Not solved here.
    /// </summary>
    private static void ApplyModuleHighlight(RibbonPanel panel, ModuleRecordState record)
        => ApplyModuleHighlight(new[] { panel }, record);

    /// <summary>
    /// Multi-panel overload — the reload paths apply the badge to every owned panel; the highlight
    /// map (whose slot resolutions and AW-item matching are the expensive part) is built ONCE per
    /// module here, not per panel (TASK-064).
    /// </summary>
    private static void ApplyModuleHighlight(IReadOnlyList<RibbonPanel> panels, ModuleRecordState record)
    {
        var moduleDefault = record.Manifest?.Highlight ?? ModuleHighlightMode.None;

        // Ribbon is null only for a module with no ribbon config at all — nothing to badge.
        if (record.Manifest?.Ribbon is null) return;

        // Fast path FIRST, on the Revit-free walker — nothing highlighted anywhere for this module
        // means no AW walk and, critically, no proxy-slot resolution at all: the map builder calls
        // ProxyTypePool.Assign*, and the overwhelmingly common no-highlight case must keep its
        // pre-TASK-058 zero-cost (and zero-slot) behaviour.
        if (moduleDefault == ModuleHighlightMode.None &&
            RibbonLeafWalker.EnumerateBuildableLeaves(record.Manifest.Ribbon)
                .All(l => (l.Highlight ?? moduleDefault) == ModuleHighlightMode.None))
            return;

        var highlightByProxyName = BuildProxyNameToHighlightMap(record.Manifest.Ribbon, record.Manifest.Guid, moduleDefault);

        foreach (var panel in panels)
        {
            try
            {
                AdWindowsBridge.ApplyPanelHighlight(panel, highlightByProxyName, moduleDefault);
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Failed to apply highlight for {ModuleId} on panel {PanelName}",
                    record.Manifest?.Id, panel.Name);
            }
        }
    }

    /// <summary>
    /// Builds and adds a single dropdown item to a pulldown/split-button menu. Icons are applied and
    /// tracked identically to top-level Push/ResourceLink buttons (TASK-057), reached through the
    /// shared <see cref="ButtonBuildContext"/>.
    /// </summary>
    private static void BuildPulldownItem(
        PulldownButton pulldown,
        PulldownItem item,
        ButtonBuildContext ctx)
    {
        switch (item.Type)
        {
            case ButtonType.Push:
                {
                    if (string.IsNullOrWhiteSpace(item.Command))
                    {
                        Log.Warning("Skipping pulldown push item {ItemName} in {PanelName}: Command is null",
                            item.Name, ctx.PanelName);
                        return;
                    }

                    var proxyType = ProxyTypePool.AssignCommandSlot(ctx.ModuleGuid, ctx.PanelName, item.Name);
                    if (proxyType is null)
                    {
                        var placeholder = BuildExhaustedPlaceholder("command", item.Name, item.Text,
                            item.Icon, ctx, small: false);
                        var placeholderButton = pulldown.AddPushButton(placeholder);
                        TrackPulldownItem(placeholderButton, item.Icon, ctx.ModuleIconDir, ctx.RibbonState);
                        break;
                    }

                    CommandRegistry.RegisterProxy(proxyType.FullName!, ctx.ModuleGuid, item.Command, item.Name,
                        OutputPresentationPolicy.OpensWindow(item.Output, ctx.ModuleOutput));

                    var childData = new PushButtonData(
                        proxyType.FullName!,
                        item.Text ?? item.Name,
                        ctx.AssemblyPath,
                        proxyType.FullName!)
                    {
                        ToolTip = item.Tooltip ?? string.Empty,
                        AvailabilityClassName = ResolveAvailability(item.Availability, ctx.ModuleGuid, ctx.PanelName, item.Name),
                    };
                    ApplyIcons(childData, item.Icon, ctx.IsDark, ctx.ModuleIconDir, small: false);
                    ApplyHelpUrl(childData, item.HelpUrl, item.Name);
                    var childButton = pulldown.AddPushButton(childData);
                    TrackPulldownItem(childButton, item.Icon, ctx.ModuleIconDir, ctx.RibbonState);
                    break;
                }

            case ButtonType.ResourceLink:
                {
                    if (string.IsNullOrWhiteSpace(item.Url))
                    {
                        Log.Warning("Skipping pulldown resource-link item {ItemName} in {PanelName}: Url is null",
                            item.Name, ctx.PanelName);
                        return;
                    }

                    var linkType = ProxyTypePool.AssignLinkSlot(ctx.ModuleGuid, ctx.PanelName, item.Name);
                    if (linkType is null)
                    {
                        var placeholder = BuildExhaustedPlaceholder("link", item.Name, item.Text,
                            item.Icon, ctx, small: false);
                        var placeholderButton = pulldown.AddPushButton(placeholder);
                        TrackPulldownItem(placeholderButton, item.Icon, ctx.ModuleIconDir, ctx.RibbonState);
                        break;
                    }

                    CommandRegistry.RegisterUrl(linkType.FullName!, item.Url);

                    var childData = new PushButtonData(
                        linkType.FullName!,
                        item.Text ?? item.Name,
                        ctx.AssemblyPath,
                        linkType.FullName!)
                    {
                        ToolTip = item.Tooltip ?? string.Empty,
                        // TASK-097: honour `availability:` as the push case and top-level links do.
                        AvailabilityClassName = ResolveAvailability(item.Availability, ctx.ModuleGuid, ctx.PanelName, item.Name),
                    };
                    ApplyIcons(childData, item.Icon, ctx.IsDark, ctx.ModuleIconDir, small: false);
                    ApplyHelpUrl(childData, item.HelpUrl, item.Name);
                    var childButton = pulldown.AddPushButton(childData);
                    TrackPulldownItem(childButton, item.Icon, ctx.ModuleIconDir, ctx.RibbonState);
                    break;
                }

            case ButtonType.Separator:
                pulldown.AddSeparator();
                break;

            default:
                Log.Warning("Unknown pulldown item type {ItemType} for {ItemName} — skipping",
                    item.Type, item.Name);
                break;
        }
    }

    /// <summary>
    /// Registers a dropdown item's live button for theme-aware icon tracking, mirroring how
    /// <see cref="FinishButton"/> tracks top-level Push/ResourceLink buttons (TASK-057). Called for
    /// both the real-slot and exhausted-placeholder paths in <see cref="BuildPulldownItem"/> so a
    /// dropdown item's icon behaves identically to a top-level button's regardless of slot-pool
    /// exhaustion. An item with no icon is tracked too: it shows the RAD·kit mark (TASK-345). No-ops when Revit did not
    /// return a PushButton.
    /// </summary>
    private static void TrackPulldownItem(RibbonItem? item, string? icon, string moduleIconDir, ModuleRibbonState ribbonState)
    {
        if (item is not PushButton button) return;
        ribbonState.Track(button, icon ?? string.Empty, moduleIconDir);
    }

    /// <summary>
    /// Re-registers proxy and URL entries for every buildable leaf of a module's ribbon during
    /// module rebuild. Does NOT add new ribbon items — the ribbon items already exist from the
    /// initial build. One projection over the shared walker (TASK-088): slot assignment is
    /// idempotent per (module, panel, name) key and the walker enumerates in declaration order,
    /// so ordering matches the initial build exactly.
    /// </summary>
    private static void RegisterModuleButtons(List<SDK.Config.RibbonConfig> ribbon, ModuleRecordState record)
    {
        var moduleGuid = record.Manifest!.Guid;

        foreach (var leaf in RibbonLeafWalker.EnumerateBuildableLeaves(ribbon))
        {
            switch (leaf.Kind)
            {
                case RibbonLeafWalker.LeafKind.Command:
                    {
                        // Null slot = this leaf was rendered as an exhausted placeholder at first build
                        // and owns no proxy slot — nothing to re-register (TASK-036).
                        var proxyType = ProxyTypePool.AssignCommandSlot(moduleGuid, leaf.PanelName, leaf.Name);
                        if (proxyType is null) break;
                        CommandRegistry.RegisterProxy(proxyType.FullName!, moduleGuid, leaf.Command!, leaf.Name,
                            OutputPresentationPolicy.OpensWindow(leaf.Output, record.Manifest.Output));
                        // Re-register availability — AvailabilityEntries are not cleared by UnregisterModule
                        // (slot names carry no GUID), so this overwrites with the same value; harmless.
                        _ = ResolveAvailability(leaf.Availability, moduleGuid, leaf.PanelName, leaf.Name);
                        break;
                    }

                case RibbonLeafWalker.LeafKind.Link:
                    {
                        var linkType = ProxyTypePool.AssignLinkSlot(moduleGuid, leaf.PanelName, leaf.Name);
                        if (linkType is null) break;
                        CommandRegistry.RegisterUrl(linkType.FullName!, leaf.Url!);
                        _ = ResolveAvailability(leaf.Availability, moduleGuid, leaf.PanelName, leaf.Name);
                        break;
                    }
            }
        }
    }

    /// <summary>
    /// Parses an availability preset string, assigns a pooled <see cref="CommandAvailabilityProxy"/>
    /// slot, registers the preset in <see cref="CommandRegistry"/>, and returns the slot's full
    /// type name for use as <c>PushButtonData.AvailabilityClassName</c>.
    /// Always registers a proxy — even for <see cref="AvailabilityPreset.Always"/> — because
    /// Revit's own built-in default greys buttons when no document is open, overriding explicit
    /// intent. Only the proxy's <c>return true</c> guarantees the button stays lit.
    /// </summary>
    private static string ResolveAvailability(
        string? availability,
        Guid moduleGuid,
        string panelName,
        string buttonName)
    {
        if (!AvailabilityPresetParser.TryParse(availability, out var preset))
        {
            Log.Warning(
                "Unknown availability preset '{Preset}' on button {ButtonName} in panel {PanelName} — defaulting to document-open",
                availability, buttonName, panelName);
        }

        var slotType = ProxyTypePool.AssignAvailabilitySlot(moduleGuid, panelName, buttonName);
        if (slotType is null)
        {
            // Availability pool exhausted: keep the button working with Revit's default availability
            // (empty AvailabilityClassName) rather than greying it — availability is a secondary
            // attribute (TASK-036). No slot is consumed.
            Log.Warning(
                "RAD·kit availability slot pool exhausted — button {ButtonName} in panel {PanelName} " +
                "(module {ModuleGuid}) will use Revit's default availability",
                buttonName, panelName, moduleGuid);
            return string.Empty;
        }

        CommandRegistry.RegisterAvailability(slotType.FullName!, preset);
        return slotType.FullName!;
    }
}
