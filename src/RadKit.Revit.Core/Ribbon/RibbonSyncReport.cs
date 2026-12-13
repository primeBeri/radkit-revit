using System;
using System.Collections.Generic;
using System.Linq;

namespace RadKit.Revit.Core.Ribbon;

/// <summary>
/// Honesty tier of one hot-reload/update ribbon outcome (TASK-106). The three tiers deserve
/// different messaging — do not overstate tier 2 as restart-required (the button WORKS now).
/// </summary>
internal enum RibbonSyncTier
{
    /// <summary>Applied cleanly in-session — no user notice needed.</summary>
    Applied,

    /// <summary>
    /// Works now, but placed approximately (appended at the panel end / landed in the slideout —
    /// the TASK-104 platform constraint). The declared position applies after a restart.
    /// </summary>
    ApproximatelyPlaced,

    /// <summary>Genuinely restart-bound — the change is not usable until Revit restarts.</summary>
    RestartRequired,
}

/// <summary>One classified outcome of a ribbon sync.</summary>
internal sealed record RibbonSyncItem(RibbonSyncTier Tier, string PanelName, string ButtonName, string Reason);

/// <summary>
/// Structured outcome of one module's <c>RibbonBuilder.SyncModuleButtons</c> pass (TASK-106).
/// The ribbon layer only CLASSIFIES; presentation is entirely caller-owned (the dev-reload
/// batch, the Module Management dialog, Reload Modules, and the RV1-F updater all decide
/// how/whether to surface it — AC#3). Keep this type Revit-free (headless-tested in
/// <c>RibbonSyncReportTests</c>).
/// </summary>
internal sealed class RibbonSyncReport
{
    private readonly List<RibbonSyncItem> _items = new();

    public RibbonSyncReport(string moduleId) => ModuleId = moduleId;

    public string ModuleId { get; }

    public IReadOnlyList<RibbonSyncItem> Items => _items;

    /// <summary>True when anything needs a user-facing advisory (tier 2 or 3 present).</summary>
    public bool HasAdvisories => _items.Any(i => i.Tier != RibbonSyncTier.Applied);

    public void Add(RibbonSyncTier tier, string panelName, string buttonName, string reason)
        => _items.Add(new RibbonSyncItem(tier, panelName, buttonName, reason));

    /// <summary>
    /// Composes ONE coalesced notice for a reload batch, or null when every item in every report
    /// applied cleanly (tier 1 only → no notice at all, AC#2). Wording deliberately separates
    /// "works now, final position after a restart" from "applies only after a restart".
    /// Module ids prefix the lines only when the batch spans more than one module.
    /// </summary>
    public static IReadOnlyList<string>? ComposeNoticeLines(IReadOnlyList<RibbonSyncReport> reports)
    {
        var advisories = reports
            .SelectMany(r => r.Items
                .Where(i => i.Tier != RibbonSyncTier.Applied)
                .Select(i => (r.ModuleId, Item: i)))
            .ToList();

        if (advisories.Count == 0)
            return null;

        var multiModule = reports.Count(r => r.HasAdvisories) > 1;
        var lines = new List<string>();

        string Describe((string ModuleId, RibbonSyncItem Item) a)
        {
            var target = string.IsNullOrEmpty(a.Item.ButtonName)
                ? $"panel '{a.Item.PanelName}'"
                : $"'{a.Item.ButtonName}' ({a.Item.PanelName})";
            var prefix = multiModule ? $"[{a.ModuleId}] " : string.Empty;
            return $"  • {prefix}{target} — {a.Item.Reason}";
        }

        var approximate = advisories.Where(a => a.Item.Tier == RibbonSyncTier.ApproximatelyPlaced).ToList();
        if (approximate.Count > 0)
        {
            lines.Add("Working now — final position applies after a Revit restart:");
            lines.AddRange(approximate.Select(Describe));
        }

        var restartBound = advisories.Where(a => a.Item.Tier == RibbonSyncTier.RestartRequired).ToList();
        if (restartBound.Count > 0)
        {
            lines.Add("Applies only after a Revit restart:");
            lines.AddRange(restartBound.Select(Describe));
        }

        return lines;
    }
}
