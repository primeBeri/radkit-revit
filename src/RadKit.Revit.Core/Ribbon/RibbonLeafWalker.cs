using System.Collections.Generic;
using RadKit.Revit.SDK.Config;

namespace RadKit.Revit.Core.Ribbon;

/// <summary>
/// Revit-free enumeration of exactly the ribbon leaves the build path materialises as live
/// Revit items — Push buttons with a non-blank <c>command:</c> and ResourceLink buttons with a
/// non-blank <c>url:</c>, at the top level, inside a Stack, or as Pulldown/SplitButton dropdown
/// items (TASK-064, QC-03). Since TASK-088 (QC-07) this is the ONLY manifest walk: the icon and
/// highlight maps, the proxy/URL re-registration pass (<c>RibbonBuilder.RegisterModuleButtons</c>),
/// and the hot-reload planner (<c>RibbonSyncPlanner</c>) and <c>RibbonBuilder.GetLivePanelItemNames</c> are all
/// projections over this walker.
/// </summary>
/// <remarks>
/// The presence gates here MUST stay identical to the build path's
/// (<c>RibbonBuilder.CreateButtonData</c>/<c>BuildPulldownItem</c>): a leaf this walker yields is
/// a leaf the builder gives a proxy slot; a leaf it skips (e.g. a push button with no command —
/// warned and soft-skipped by the builder) must never reach <c>ProxyTypePool.Assign*</c>, because
/// those pooled assignments are permanent and a skipped button would silently drain the finite
/// pools toward the TASK-036 exhaustion threshold. The single type-switch in
/// <see cref="VisitButton"/> is the one place those gates live.
/// This type stays free of <c>Autodesk.Revit.*</c>/<c>System.Windows.*</c> so the gates are
/// pinned by headless tests (<c>RibbonLeafWalkerTests</c>) — see <c>.claude/rules/testing.md</c>.
/// </remarks>
internal static class RibbonLeafWalker
{
    /// <summary>Which proxy pool the leaf draws from when built.</summary>
    internal enum LeafKind
    {
        /// <summary>Push button — consumes a command proxy slot.</summary>
        Command,

        /// <summary>Resource-link button — consumes a link proxy slot.</summary>
        Link,
    }

    /// <summary>
    /// A buildable ribbon leaf projected to the fields its consumers need. No reference to the
    /// underlying <see cref="ButtonConfig"/>/<see cref="PulldownItem"/> so consumers cannot
    /// accidentally re-diverge on per-type field access. <see cref="Command"/> is non-blank
    /// exactly when <see cref="Kind"/> is <see cref="LeafKind.Command"/>; <see cref="Url"/>
    /// non-blank exactly when <see cref="LeafKind.Link"/> (the gates guarantee it).
    /// </summary>
    internal readonly record struct RibbonLeaf(
        string PanelName,
        string Name,
        LeafKind Kind,
        string? Icon,
        ModuleHighlightMode? Highlight,
        string? Command,
        string? Url,
        string? Availability,
        OutputPresentation? Output = null);

    /// <summary>
    /// The tab → panel level of the shared traversal: every panel with its tab, in declaration order,
    /// a panel declared twice included. The hot-reload planner's panel universe (TASK-192).
    /// </summary>
    public static IEnumerable<(string Tab, PanelConfig Panel)> EnumeratePanels(IEnumerable<RibbonConfig> ribbon)
    {
        foreach (var tab in ribbon)
            foreach (var panel in tab.Panels)
                yield return (tab.Tab, panel);
    }

    /// <summary>
    /// One panel's TOP-LEVEL buttons in declaration order, with no recursion and no gates —
    /// composites (Stack/Pulldown/SplitButton) and markers (Separator/Slideout) included. The
    /// hot-reload diff's key universe for a panel (<c>RibbonSyncPlanner</c>).
    /// </summary>
    public static IEnumerable<ButtonConfig> EnumerateTopLevel(PanelConfig panel) => panel.Buttons;

    /// <summary>
    /// The shared tab → panel → button traversal: every TOP-LEVEL button of every panel in
    /// declaration order, as <see cref="EnumerateTopLevel(PanelConfig)"/> yields them per panel; use
    /// <see cref="EnumerateBuildableLeaves"/> for the slot-consuming leaf set.
    /// </summary>
    public static IEnumerable<(string PanelName, ButtonConfig Button)> EnumerateTopLevel(
        List<RibbonConfig> ribbon)
    {
        foreach (var (_, panel) in EnumeratePanels(ribbon))
            foreach (var button in EnumerateTopLevel(panel))
                yield return (panel.Name, button);
    }

    /// <summary>
    /// Yields every leaf the build path would materialise for <paramref name="ribbon"/>, in
    /// declaration order (tabs → panels → buttons; Stack children and Pulldown/SplitButton items
    /// in place of their composite parent). Slot-assignment order equals this enumeration order.
    /// </summary>
    public static IEnumerable<RibbonLeaf> EnumerateBuildableLeaves(List<RibbonConfig> ribbon)
    {
        foreach (var (panelName, button) in EnumerateTopLevel(ribbon))
            foreach (var leaf in VisitButton(panelName, button))
                yield return leaf;
    }

    /// <summary>
    /// Every pulldown face the build path makes, top-level or in a buildable stack, in declaration order (TASK-199). A face
    /// is not a leaf (no proxy slot; its name is <c>ProxyNaming.PulldownFaceName</c>) but carries an icon of its own,
    /// which must switch theme. A split button's face is left out: it shows its current dropdown item, a tracked leaf.
    /// </summary>
    public static IEnumerable<(string PanelName, string Name, string? Icon)> EnumeratePulldownFaces(List<RibbonConfig> ribbon)
    {
        foreach (var (panelName, button) in EnumerateTopLevel(ribbon))
        {
            if (button.Type == ButtonType.Pulldown)
                yield return (panelName, button.Name, button.Icon);
            else if (button.Type == ButtonType.Stack && StackIsBuildable(button.Stacked))
                foreach (var child in button.Stacked.Where(c => c.Type == ButtonType.Pulldown))
                    yield return (panelName, child.Name, child.Icon);
        }
    }

    /// <summary>
    /// Leaves of a SINGLE top-level button — same gates and declaration order as
    /// <see cref="EnumerateBuildableLeaves"/>, scoped to one button. Used by the hot-reload
    /// content diff to compare a surviving composite's old vs new insides (TASK-102).
    /// </summary>
    public static IEnumerable<RibbonLeaf> EnumerateButtonLeaves(string panelName, ButtonConfig button)
        => VisitButton(panelName, button);

    /// <summary>
    /// Projects a single TOP-LEVEL button to its direct leaf, or null when the button is not
    /// itself a live proxy-named item: composites (Stack/Pulldown/SplitButton — their children are
    /// leaves, the parent face is not), markers, and gate-failing Push/ResourceLink buttons all
    /// return null. This is the hot-reload diff's per-key projection
    /// (<c>RibbonBuilder.GetLivePanelItemNames</c>) — the diff treats composites as opaque.
    /// </summary>
    public static RibbonLeaf? TryProjectDirectLeaf(string panelName, ButtonConfig button)
    {
        if (button.Type is not (ButtonType.Push or ButtonType.ResourceLink))
            return null;

        foreach (var leaf in VisitButton(panelName, button))
            return leaf; // a direct Push/ResourceLink yields at most one leaf — itself.

        return null; // gate-failed (no command/url) — the builder soft-skipped it.
    }

    private static IEnumerable<RibbonLeaf> VisitButton(string panelName, ButtonConfig button)
    {
        switch (button.Type)
        {
            case ButtonType.Push when !string.IsNullOrWhiteSpace(button.Command):
                yield return new RibbonLeaf(panelName, button.Name, LeafKind.Command, button.Icon,
                    button.Highlight, button.Command, null, button.Availability, button.Output);
                break;

            case ButtonType.ResourceLink when !string.IsNullOrWhiteSpace(button.Url):
                yield return new RibbonLeaf(panelName, button.Name, LeafKind.Link, button.Icon,
                    button.Highlight, null, button.Url, button.Availability);
                break;

            // Stack children are full ButtonConfigs — recurse, but only when the stack itself is
            // buildable: BuildStack requires 2–3 children and aborts the WHOLE stack when any
            // child produces no button data (all-or-nothing), so a gate-passing sibling of an
            // invalid child is never materialised either and must not reach Assign* (the walker's
            // gate-parity invariant; pre-RV1-B this mismatch leaked phantom slot assignments).
            case ButtonType.Stack:
                if (!StackIsBuildable(button.Stacked)) break;
                foreach (var child in button.Stacked)
                    foreach (var leaf in VisitButton(panelName, child))
                        yield return leaf;
                break;

            // SplitButton shares the dropdown-items shape with Pulldown. The composite parent face
            // itself is not a leaf (different naming scheme, no proxy slot of its own).
            case ButtonType.Pulldown:
            case ButtonType.SplitButton:
                foreach (var item in button.Items)
                {
                    if (item.Type == ButtonType.Push && !string.IsNullOrWhiteSpace(item.Command))
                        yield return new RibbonLeaf(panelName, item.Name, LeafKind.Command, item.Icon,
                            item.Highlight, item.Command, null, item.Availability, item.Output);
                    else if (item.Type == ButtonType.ResourceLink && !string.IsNullOrWhiteSpace(item.Url))
                        yield return new RibbonLeaf(panelName, item.Name, LeafKind.Link, item.Icon,
                            item.Highlight, null, item.Url, item.Availability);
                }
                break;

                // Separator / Slideout: markers, never materialised as trackable items.
        }
    }

    /// <summary>
    /// Mirrors <c>RibbonBuilder.BuildStack</c>'s stack-level gates: 2–3 children, and every child
    /// must produce button data (Push with command / ResourceLink with url / Pulldown / SplitButton
    /// — matching <c>CreateButtonData</c>'s non-null cases; pool exhaustion still yields data via
    /// the placeholder, so it does not invalidate a child). One invalid child aborts the whole
    /// stack in the builder, so it must yield no leaves here either. Internal because the
    /// hot-reload diff's live-item-name projection needs the same gate (TASK-098).
    /// </summary>
    internal static bool StackIsBuildable(List<ButtonConfig> children)
    {
        if (children.Count is < 2 or > 3) return false;

        foreach (var child in children)
        {
            var valid = child.Type switch
            {
                ButtonType.Push => !string.IsNullOrWhiteSpace(child.Command),
                ButtonType.ResourceLink => !string.IsNullOrWhiteSpace(child.Url),
                ButtonType.Pulldown or ButtonType.SplitButton => true,
                _ => false, // nested Stack / Separator / Slideout — CreateButtonData returns null.
            };
            if (!valid) return false;
        }

        return true;
    }
}
