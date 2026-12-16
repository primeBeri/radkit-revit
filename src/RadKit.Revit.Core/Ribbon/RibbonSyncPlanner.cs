using System;
using System.Collections.Generic;
using System.Linq;
using RadKit.Revit.SDK.Config;

namespace RadKit.Revit.Core.Ribbon;

/// <summary>
/// Decides a module's ribbon sync (TASK-192): diffs the declared ribbon against what was built, panel by panel,
/// and returns every keep, hide, restore and build decision as a <see cref="RibbonSyncPlan"/>.
/// <c>RibbonBuilder.SyncModuleButtons</c> only carries the plan out. The rules are <c>.claude/rules/ribbon.md</c> ›
/// Hot-reload sync.
/// </summary>
/// <remarks>
/// Revit-free, so each rule is pinned by a headless test (<c>RibbonSyncPlannerTests</c>). The two inputs that need
/// Revit are injected: the slot-name resolver (production: <c>RibbonBuilder.GetLivePanelItemNames</c>, which
/// resolves proxy slots) and the names of a panel's live items (production: <c>RibbonPanel.GetItems()</c>).
/// </remarks>
internal static class RibbonSyncPlanner
{
    /// <param name="built">What was built for the module, per panel (<c>ModuleRibbonState.Materialised</c>).</param>
    /// <param name="declared">The module's current ribbon.</param>
    /// <param name="liveNamesOf">The live panel-item names a top-level button owns once built, given its panel name.</param>
    /// <param name="liveItemsOf">The names of a built panel's items as they are now, hidden ones included.</param>
    /// <param name="refused">Panels Revit refused for a limit (<c>ModuleRibbonState.Refused</c>): never built again (TASK-306).</param>
    public static RibbonSyncPlan Plan(
        IReadOnlyDictionary<PanelKey, MaterialisedPanel> built,
        IReadOnlyList<RibbonConfig> declared,
        Func<string, ButtonConfig, IReadOnlyList<string>> liveNamesOf,
        Func<PanelKey, IReadOnlyCollection<string>> liveItemsOf,
        IReadOnlySet<PanelKey>? refused = null)
    {
        var declaredPanels = DeclaredPanels(declared);
        var declaredKeys = declaredPanels.Select(p => p.Key).ToHashSet();

        var panels = new List<PanelSyncAction>();
        foreach (var (key, panel) in built)
            if (!declaredKeys.Contains(key))
                panels.Add(new PanelSyncAction(PanelSyncKind.Hide, key, panel.Config, panel.Shown));

        var hides = new List<ButtonSyncAction>();
        var adds = new List<ButtonSyncAction>();
        var survivors = new List<ButtonSyncAction>();
        foreach (var (key, config) in declaredPanels)
        {
            if (!built.TryGetValue(key, out var builtPanel))
            {
                if (refused?.Contains(key) == true)
                    continue;   // a limit never lifts in-session; the module's row already says why
                panels.Add(new PanelSyncAction(PanelSyncKind.Build, key, config, WasShown: false));
                continue;   // its buttons are built with it
            }

            panels.Add(new PanelSyncAction(PanelSyncKind.Show, key, config, builtPanel.Shown));
            var diff = new PanelDiff(key, liveNamesOf, liveItemsOf(key));
            diff.Removed(builtPanel.Config, config, hides);
            diff.Added(builtPanel.Config, config, adds);
            diff.Surviving(builtPanel.Config, config, survivors);
        }

        return new RibbonSyncPlan(panels, [.. hides, .. adds, .. survivors]);
    }

    /// <summary>
    /// What a panel's build made of <paramref name="config"/>: the config without the buttons that failed to build
    /// (TASK-307). Kept as the panel's baseline, it makes the next sync see those buttons as added and build them again;
    /// with the whole config they would count as built and never be tried again. <paramref name="config"/> itself when
    /// nothing failed.
    /// </summary>
    public static PanelConfig Built(PanelConfig config, IReadOnlyCollection<string> failed) =>
        failed.Count == 0
            ? config
            : new PanelConfig
            {
                Name = config.Name,
                Order = config.Order,
                Buttons = [.. config.Buttons.Where(b => !failed.Contains(b.Name))],
            };

    /// <summary>
    /// The declared panels by (tab, panel), in declaration order. A panel declared twice in a tab is legal (only its
    /// button names must be unique) and the builder builds both declarations into the one live panel, so they are
    /// merged here into one config: the first's order, every declaration's buttons in turn.
    /// </summary>
    public static List<(PanelKey Key, PanelConfig Config)> DeclaredPanels(IReadOnlyList<RibbonConfig> declared)
    {
        var panels = new List<(PanelKey Key, PanelConfig Config)>();
        var index = new Dictionary<PanelKey, int>();
        foreach (var (tab, panel) in RibbonLeafWalker.EnumeratePanels(declared))
        {
            var key = new PanelKey(tab, panel.Name);
            if (!index.TryGetValue(key, out var at))
            {
                index[key] = panels.Count;
                panels.Add((key, panel));
                continue;
            }

            var first = panels[at].Config;
            panels[at] = (key, new PanelConfig
            {
                Name = first.Name,
                Order = first.Order,
                Buttons = [.. RibbonLeafWalker.EnumerateTopLevel(first), .. RibbonLeafWalker.EnumerateTopLevel(panel)],
            });
        }

        return panels;
    }

    /// <summary>One kept panel's button diff: its top-level button names are the keys, the first of a name wins. Markers
    /// share the blank name, so each is keyed by its type and occurrence instead (TASK-361).</summary>
    private sealed class PanelDiff(
        PanelKey key,
        Func<string, ButtonConfig, IReadOnlyList<string>> liveNamesOf,
        IReadOnlyCollection<string> liveItems)
    {
        public void Removed(PanelConfig before, PanelConfig after, List<ButtonSyncAction> actions)
        {
            var kept = Keys(after);
            foreach (var (_, button) in Keyed(before).Where(k => !kept.Contains(k.Key)))
            {
                // Neither marker can be taken out of a live panel: a separator has no item to hide (AddSeparator returns
                // nothing), and the slideout is made only while a panel is built (TASK-361).
                if (button.Type == ButtonType.Separator)
                {
                    actions.Add(Action(ButtonSyncKind.AfterRestart, button, [], RibbonSyncTier.RestartRequired,
                        "a separator was removed — it goes after a restart"));
                    continue;
                }
                if (button.Type == ButtonType.Slideout)
                {
                    actions.Add(Action(ButtonSyncKind.AfterRestart, button, [], RibbonSyncTier.RestartRequired,
                        "the slideout was removed — its buttons leave it after a restart"));
                    continue;
                }

                var names = liveNamesOf(key.Panel, button);
                if (names.Count == 0) continue;   // a marker, a gate failure or an unbuildable stack: nothing materialised
                actions.Add(Action(ButtonSyncKind.Hide, button, names, RibbonSyncTier.Applied, "removed"));
            }
        }

        public void Added(PanelConfig before, PanelConfig after, List<ButtonSyncAction> actions)
        {
            var existed = Keys(before);
            foreach (var (_, button) in Keyed(after).Where(k => !existed.Contains(k.Key)))
            {
                // The slideout is made only while a panel is built, so it appears at the next start (TASK-305). A separator
                // is built like any new item (TASK-362), with no live name of its own.
                if (button.Type == ButtonType.Slideout)
                {
                    actions.Add(Action(ButtonSyncKind.AfterRestart, button, [], RibbonSyncTier.RestartRequired,
                        "a slideout was added"));
                    continue;
                }

                var names = liveNamesOf(key.Panel, button);
                var live = names.Count(liveItems.Contains);
                if (names.Count > 0 && live == names.Count)
                {
                    // Everything it owns exists already (hidden earlier this session): Revit's name registry is
                    // append-only, so it is shown again, never rebuilt.
                    actions.Add(Action(ButtonSyncKind.Restore, button, names, RibbonSyncTier.Applied, "restored"));
                }
                else if (live > 0)
                {
                    actions.Add(Action(ButtonSyncKind.PartialMatch, button, names, RibbonSyncTier.RestartRequired,
                        "partially matches items already registered this session — cannot be rebuilt in-session"));
                }
                else
                {
                    // No insert-position API: an in-session add appends at the panel end, which is the slideout once
                    // the panel declares one (TASK-104).
                    // A separator is reported against its panel (it has no name), so the reason says what was added.
                    var intoSlideout = RibbonLeafWalker.EnumerateTopLevel(after).Any(b => b.Type == ButtonType.Slideout);
                    var what = button.Type == ButtonType.Separator ? "a separator was " : string.Empty;
                    actions.Add(Action(ButtonSyncKind.Build, button, names, RibbonSyncTier.ApproximatelyPlaced,
                        intoSlideout
                            ? $"{what}added into the panel's slideout — its declared position applies after a restart"
                            : $"{what}added at the end of the panel — its declared position applies after a restart"));
                }
            }
        }

        /// <summary>
        /// A key in both can still change inside (TASK-102): a renamed stack child left the old item visible but
        /// unregistered. Stale items are hidden, re-appearing ones restored; new stack children cannot be added to a
        /// live stack. Dropdown contents are reconciled inside the live face.
        /// </summary>
        public void Surviving(PanelConfig before, PanelConfig after, List<ButtonSyncAction> actions)
        {
            var old = Keyed(before).ToDictionary(k => k.Key, k => k.Button, StringComparer.Ordinal);
            foreach (var (buttonKey, button) in Keyed(after))
            {
                // A marker has nothing inside to reconcile.
                if (button.Type is ButtonType.Separator or ButtonType.Slideout) continue;
                if (!old.TryGetValue(buttonKey, out var oldButton)) continue;

                var oldNames = liveNamesOf(key.Panel, oldButton);
                var newNames = liveNamesOf(key.Panel, button);
                if (!oldNames.SequenceEqual(newNames, StringComparer.Ordinal))
                {
                    foreach (var name in oldNames.Except(newNames, StringComparer.Ordinal).Where(liveItems.Contains))
                        actions.Add(Action(ButtonSyncKind.HideStaleItem, button, [name], RibbonSyncTier.Applied, "stale item hidden"));

                    var unbuildable = new List<string>();
                    foreach (var name in newNames.Except(oldNames, StringComparer.Ordinal))
                    {
                        if (liveItems.Contains(name))
                            actions.Add(Action(ButtonSyncKind.RestoreItem, button, [name], RibbonSyncTier.Applied, "item restored"));
                        else
                            unbuildable.Add(name);
                    }

                    if (unbuildable.Count > 0)
                        actions.Add(Action(ButtonSyncKind.UnbuildableItems, button, unbuildable, RibbonSyncTier.RestartRequired,
                            $"{unbuildable.Count} new item(s) inside an existing stack/composite cannot be added in-session"));
                }

                if (button.Type is ButtonType.Pulldown or ButtonType.SplitButton && oldButton.Type == button.Type)
                    actions.Add(Action(ButtonSyncKind.SyncDropdown, button, newNames, RibbonSyncTier.Applied, null) with
                    {
                        OldButton = oldButton,
                    });
            }
        }

        private ButtonSyncAction Action(
            ButtonSyncKind kind, ButtonConfig button, IReadOnlyList<string> names, RibbonSyncTier tier, string? reason)
            => new(kind, key, button, names, tier, reason);

        /// <summary>
        /// A panel's top-level buttons by key: a button's name, the first of each name winning; a marker's type and
        /// occurrence (the second separator is <c>\u0001separator#2</c>), which no name can be, since markers share the
        /// blank name (TASK-361).
        /// </summary>
        private static IEnumerable<(string Key, ButtonConfig Button)> Keyed(PanelConfig panel)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var markers = new Dictionary<ButtonType, int>();
            foreach (var button in RibbonLeafWalker.EnumerateTopLevel(panel))
            {
                if (button.Type is ButtonType.Separator or ButtonType.Slideout)
                {
                    markers[button.Type] = markers.GetValueOrDefault(button.Type) + 1;
                    yield return ($"\u0001{button.Type.ToString().ToLowerInvariant()}#{markers[button.Type]}", button);
                }
                else if (seen.Add(button.Name))
                {
                    yield return (button.Name, button);
                }
            }
        }

        private static HashSet<string> Keys(PanelConfig panel)
            => Keyed(panel).Select(k => k.Key).ToHashSet(StringComparer.Ordinal);
    }
}
