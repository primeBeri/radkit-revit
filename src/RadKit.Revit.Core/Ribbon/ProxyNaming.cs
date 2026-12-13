using System;

namespace RadKit.Revit.Core.Ribbon;

/// <summary>
/// Revit-free composite-name formats for ribbon items that do NOT carry a proxy-slot type name
/// (TASK-076, QC-09). The exhausted-placeholder name is both produced (when a slot pool runs out —
/// see <c>RibbonBuilder.BuildExhaustedPlaceholder</c>, TASK-036) and reconstructed by consumers
/// matching live Revit item names on hot-reload (the icon/highlight maps). Producer and consumers
/// MUST agree byte-for-byte or exhausted buttons silently drop out of icon/highlight tracking —
/// so the format lives here, once, and is pinned by a headless test (<c>ProxyNamingTests</c>).
/// </summary>
internal static class ProxyNaming
{
    /// <summary>
    /// The slot-free composite name for a pool-exhausted placeholder button. Deliberately
    /// slot-free so rendering a placeholder costs zero proxy slots, and unique per
    /// (module, panel, button) so it never collides in Revit's append-only button-name registry.
    /// </summary>
    public static string ExhaustedProxyName(Guid moduleGuid, string panelName, string buttonName)
        => $"{moduleGuid:N}_Exhausted_{panelName}_{buttonName}";

    /// <summary>
    /// The live item name of a pulldown button's composite parent face (no proxy slot of its own).
    /// Shared by the build path (<c>CreateButtonData</c>) and the hot-reload diff's hide/restore
    /// (TASK-098) — producer and consumer must agree byte-for-byte.
    /// </summary>
    public static string PulldownFaceName(Guid moduleGuid, string panelName, string buttonName)
        => $"{moduleGuid:N}_Pulldown_{panelName}_{buttonName}";

    /// <summary>Split-button counterpart of <see cref="PulldownFaceName"/>.</summary>
    public static string SplitFaceName(Guid moduleGuid, string panelName, string buttonName)
        => $"{moduleGuid:N}_Split_{panelName}_{buttonName}";
}
