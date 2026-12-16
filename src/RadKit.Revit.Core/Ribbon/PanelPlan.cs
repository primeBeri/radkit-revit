using System;
using System.Collections.Generic;

namespace RadKit.Revit.Core.Ribbon;

/// <summary>
/// One planned panel: its tab and name, the caller's item, and why it is skipped (null = build it).
/// <see cref="Conflict"/> marks a skip because another module owns the panel (decision-016), which is
/// logged as a Warning; the other skips are Errors.
/// </summary>
internal sealed record PanelPlanEntry<T>(string TabName, string PanelName, T Item, string? SkipReason, bool Conflict = false)
{
    /// <summary>True when the panel should be built.</summary>
    public bool Build => SkipReason is null;
}

/// <summary>
/// The Revit-free per-panel decisions behind <c>RibbonBuilder.BuildAll</c> (TASK-145, V1-06): the
/// <see cref="PanelOrdering"/> sequence, with each panel marked to build or to skip with a reason, so
/// one module's bad declaration never aborts the panels after it. It also applies decision-016: a panel
/// belongs to one module, so a second module's panel of the same name in the same tab is skipped, and the
/// first module in plan order keeps it.
/// </summary>
/// <remarks>
/// The plan sees only RAD·kit's own declarations. Revit's tab limit is shared with every other add-in
/// in the session, so <c>BuildAll</c> still catches per tab and per panel at build time; the plan
/// pre-flags only what RAD·kit itself is certain to exceed.
/// </remarks>
internal static class PanelPlan
{
    /// <summary>Revit's limit on custom tabs per session, across all add-ins (<c>CreateRibbonTab</c>).</summary>
    public const int MaxCustomTabs = 20;

    /// <summary>Revit's limit on panels per tab (<c>CreateRibbonPanel</c>).</summary>
    public const int MaxPanelsPerTab = 100;

    /// <summary>The skip reason for a tab beyond <see cref="MaxCustomTabs"/>.</summary>
    public static string TabLimitReason(string tabName)
        => $"tab '{tabName}' would exceed Revit's limit of {MaxCustomTabs} custom tabs per session (other add-ins' tabs count against it)";

    /// <summary>The skip reason for a panel beyond <see cref="MaxPanelsPerTab"/>.</summary>
    public static string PanelLimitReason(string tabName)
        => $"tab '{tabName}' already holds Revit's limit of {MaxPanelsPerTab} panels (or another add-in's panels count against it)";

    /// <summary>
    /// True when <paramref name="reason"/> is a limit skip of <paramref name="tabName"/>, from this plan or from Revit at
    /// build time (one text for both). Revit never removes a tab or panel in-session, so it lasts the session (TASK-306).
    /// </summary>
    public static bool IsLimitReason(string tabName, string reason)
        => reason == TabLimitReason(tabName) || reason == PanelLimitReason(tabName);

    /// <summary>
    /// Orders the panels by <see cref="PanelOrdering"/> and decides each one.
    /// </summary>
    /// <param name="owner">The declaring module: its key (GUID) and its name (<c>id</c>) for messages.</param>
    /// <param name="existingTabs">
    /// Custom tabs RAD·kit has already created this session (Core's own tab). A panel on one of these
    /// tabs needs no new tab; each existing tab counts against <see cref="MaxCustomTabs"/>.
    /// </param>
    /// <param name="ownership">Where each built panel's owner is claimed (<see cref="PanelOwnership.Session"/>).</param>
    public static List<PanelPlanEntry<T>> Create<T>(
        IEnumerable<T> items,
        Func<T, string> tabName,
        Func<T, int> panelOrder,
        Func<T, string> panelName,
        Func<T, (string Key, string Name)> owner,
        IReadOnlyCollection<string> existingTabs,
        PanelOwnership ownership)
    {
        var ordered = PanelOrdering.Sort(items, tabName, panelOrder, panelName);
        var plan = new List<PanelPlanEntry<T>>(ordered.Count);

        var tabs = new HashSet<string>(existingTabs, StringComparer.Ordinal);
        var panelsPerTab = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        foreach (var item in ordered)
        {
            var tab = tabName(item);
            var panel = panelName(item);
            var limit = Decide(tab, panel);
            if (limit is not null)
            {
                plan.Add(new PanelPlanEntry<T>(tab, panel, item, limit));
                continue;
            }

            var (key, name) = owner(item);
            var conflict = ownership.Claim(tab, panel, key, name);
            plan.Add(new PanelPlanEntry<T>(tab, panel, item, conflict, Conflict: conflict is not null));
        }

        return plan;

        string? Decide(string tab, string panel)
        {
            // Validation rejects these (the module lands in Error); kept as a guard so a record that
            // bypassed validation can never abort the build.
            if (string.IsNullOrWhiteSpace(tab)) return "the tab name is blank";
            if (string.IsNullOrWhiteSpace(panel)) return $"the panel name in tab '{tab}' is blank";

            // A refused tab is never added and the count never falls, so every later panel of a refused
            // tab is refused here too.
            if (!tabs.Contains(tab))
            {
                if (tabs.Count >= MaxCustomTabs) return TabLimitReason(tab);
                tabs.Add(tab);
            }

            if (!panelsPerTab.TryGetValue(tab, out var panels))
                panelsPerTab[tab] = panels = new HashSet<string>(StringComparer.Ordinal);
            // A second declaration of the same panel name reuses the live panel (TryGetOrCreateModulePanel) when it
            // is the same module's; another module's is refused by the ownership claim after this.
            if (panels.Contains(panel)) return null;
            if (panels.Count >= MaxPanelsPerTab) return PanelLimitReason(tab);
            panels.Add(panel);
            return null;
        }
    }
}
