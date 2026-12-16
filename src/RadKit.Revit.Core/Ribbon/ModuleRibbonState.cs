using System.Collections.Generic;
using Autodesk.Revit.UI;
using RadKit.Revit.Core.Icons;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.SDK.Config;

namespace RadKit.Revit.Core.Ribbon;

/// <summary>
/// Revit ribbon-presentation state for a single module, owned by the ribbon layer.
/// Extracted from the loader's <see cref="RadKit.Revit.Core.Loader.ModuleRecordState"/> so the
/// loader record stays free of Autodesk.Revit.UI types (and therefore loadable in a headless
/// test process — see <c>.claude/rules/loader.md</c>). Held by <see cref="ModuleRibbonRegistry"/>,
/// keyed by the module's original directory path, and reused across reload/disable/enable cycles.
/// </summary>
internal sealed class ModuleRibbonState
{
    private readonly Dictionary<PanelKey, RibbonPanel> _panels = new();
    private readonly Dictionary<PanelKey, MaterialisedPanel> _materialised = new();

    /// <summary>
    /// Revit ribbon panels owned by this module, hidden ones included. Built by <see cref="RibbonBuilder.BuildAll"/>
    /// at startup or <see cref="RibbonBuilder.BuildModuleRibbon(ModuleRecordState, UIApplication)"/> later, and reused
    /// by every reload, disable and enable: Revit cannot remove a panel, so they persist for the whole session.
    /// </summary>
    public IReadOnlyList<RibbonPanel> OwnedPanels => [.. _panels.Values];

    /// <summary>
    /// The hot-reload diff's baseline (TASK-192): for each owned panel, the config its live items reflect and whether
    /// it is shown. Written only where a panel is built or synced, so a sync diffs against what was built, not against
    /// whatever manifest the module last parsed. A panel Revit refused is not here, so the next sync tries it again,
    /// unless it was refused for a limit (<see cref="Refused"/>).
    /// Written only through <see cref="Own"/>, <see cref="MarkShown"/> and <see cref="MarkHidden"/>.
    /// </summary>
    public IReadOnlyDictionary<PanelKey, MaterialisedPanel> Materialised => _materialised;

    private readonly HashSet<PanelKey> _refused = new();

    /// <summary>
    /// Panels Revit refused for its tab or panel limit (TASK-306). Revit never removes a tab or panel in-session, so a
    /// sync does not try them again; the module's note says why.
    /// </summary>
    public IReadOnlySet<PanelKey> Refused => _refused;

    /// <summary>Records that <paramref name="key"/> was refused for a limit.</summary>
    public void Refuse(PanelKey key) => _refused.Add(key);

    /// <summary>The live panel for <paramref name="key"/>, or null when the module does not own one.</summary>
    public RibbonPanel? PanelFor(PanelKey key) => _panels.GetValueOrDefault(key);

    /// <summary>Records a panel built from <paramref name="config"/>: owned, shown, and the baseline of the next sync.</summary>
    public void Own(PanelKey key, RibbonPanel panel, PanelConfig config)
    {
        _panels[key] = panel;
        MarkShown(key, config);
    }

    /// <summary>Records that a kept panel now reflects <paramref name="config"/> and is shown.</summary>
    public void MarkShown(PanelKey key, PanelConfig config) => _materialised[key] = new MaterialisedPanel(config, Shown: true);

    /// <summary>Records that a panel no longer declared was hidden with its items as <paramref name="config"/> built them.</summary>
    public void MarkHidden(PanelKey key, PanelConfig config) => _materialised[key] = new MaterialisedPanel(config, Shown: false);

    /// <summary>
    /// Buttons tracked for live theme updates (push buttons and pulldown faces, TASK-199). Populated by <see cref="RibbonBuilder"/> when
    /// buttons are built. Used by <see cref="RibbonBuilder.SyncModuleButtons"/> to re-populate
    /// ThemeManager after a reload or enable, since ThemeManager.ClearModule() removes all tracking
    /// entries and a surviving button is not built again.
    /// </summary>
    public List<(RibbonButton Button, string IconName, string ModuleIconDir)> TrackedButtons { get; } = new();

    /// <summary>
    /// Tracks <paramref name="button"/> for live theme updates, in <see cref="ThemeManager"/> and once in
    /// <see cref="TrackedButtons"/>. By reference: a panel's copy on another tab carries the same item names.
    /// </summary>
    public void Track(RibbonButton button, string iconName, string moduleIconDir)
    {
        ThemeManager.Track(button, iconName, moduleIconDir);
        Untrack(button);
        TrackedButtons.Add((button, iconName, moduleIconDir));
    }

    /// <summary>Stops tracking <paramref name="item"/> (by reference, as <see cref="Track"/> adds it).</summary>
    public void Untrack(RibbonItem item) => TrackedButtons.RemoveAll(t => ReferenceEquals(t.Button, item));
}
