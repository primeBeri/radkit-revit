using System.Collections.Generic;
using RadKit.Revit.SDK.Config;

namespace RadKit.Revit.Core.Ribbon;

/// <summary>A module's ribbon panel: its tab and its name. The panel name alone is not unique across tabs.</summary>
internal readonly record struct PanelKey(string Tab, string Panel);

/// <summary>
/// One panel the ribbon layer built for a module (TASK-192): the panel config its live items now reflect, and
/// whether it is shown as far as the manifest goes. <see cref="Shown"/> is false only for a panel hidden because
/// the manifest no longer declares it; a disable or unload hides every panel for a while without changing it. Such
/// a panel stays here with the config it was hidden with: Revit cannot remove a panel, and when the panel comes back
/// it is diffed against that config.
/// </summary>
internal sealed record MaterialisedPanel(PanelConfig Config, bool Shown);

/// <summary>What a sync does to one panel.</summary>
internal enum PanelSyncKind
{
    /// <summary>Hide it: it was built, and the manifest no longer declares it.</summary>
    Hide,

    /// <summary>Show it and diff its buttons: it was built, and the manifest still declares it.</summary>
    Show,

    /// <summary>Build it: the manifest declares it, and it was never built.</summary>
    Build,
}

/// <param name="Config">The declared config (Show, Build), or the config it was built from (Hide).</param>
/// <param name="WasShown">For Hide and Show: whether the panel was shown before this sync. False for Build.</param>
internal sealed record PanelSyncAction(PanelSyncKind Kind, PanelKey Key, PanelConfig Config, bool WasShown);

/// <summary>What a sync does to one top-level button of a panel that is kept (ribbon.md › Hot-reload sync).</summary>
internal enum ButtonSyncKind
{
    /// <summary>A removed key: hide every live item it owns and drop their tracking.</summary>
    Hide,

    /// <summary>An added key whose items all exist (hidden earlier this session): show and re-icon them.</summary>
    Restore,

    /// <summary>An added key whose items only partly exist: it cannot be rebuilt in-session.</summary>
    PartialMatch,

    /// <summary>An added key with no live item: build it (it appends at the panel end).</summary>
    Build,

    /// <summary>A surviving key's item that its new content no longer has: hide it.</summary>
    HideStaleItem,

    /// <summary>A surviving key's new item that exists already: show and re-icon it.</summary>
    RestoreItem,

    /// <summary>A surviving key's new items that do not exist: new stack children cannot be added in-session.</summary>
    UnbuildableItems,

    /// <summary>A surviving pulldown or split button: reconcile its dropdown inside the live face.</summary>
    SyncDropdown,

    /// <summary>A marker change only a panel's build makes (TASK-305, TASK-361): an added slideout, a removed slideout or
    /// separator. Reported for the next start; nothing is built or hidden.</summary>
    AfterRestart,
}

/// <param name="Panel">The kept panel the button is in.</param>
/// <param name="Button">The button's config: the new one, or for Hide the one it was built from.</param>
/// <param name="ItemNames">The live item names the action touches.</param>
/// <param name="Tier">The planned outcome's tier, unless carrying it out fails.</param>
/// <param name="Reason">The planned outcome's report text, or null when the executor reports item by item.</param>
/// <param name="OldButton">For SyncDropdown: the config the face was built from.</param>
internal sealed record ButtonSyncAction(
    ButtonSyncKind Kind,
    PanelKey Panel,
    ButtonConfig Button,
    IReadOnlyList<string> ItemNames,
    RibbonSyncTier Tier,
    string? Reason,
    ButtonConfig? OldButton = null);

/// <summary>
/// The ribbon changes one module's sync makes, decided by <see cref="RibbonSyncPlanner"/> before any is carried
/// out. Panel actions follow the built panels, then the declared ones; button actions hide, then add, then diff
/// the survivors. Revit-free (headless-tested in <c>RibbonSyncPlannerTests</c>).
/// </summary>
internal sealed record RibbonSyncPlan(IReadOnlyList<PanelSyncAction> Panels, IReadOnlyList<ButtonSyncAction> Buttons);

/// <summary>
/// How building one panel after startup went (<c>RibbonBuilder.BuildModuleRibbon</c>): built when
/// <paramref name="SkipReason"/> is null; otherwise why not, and whether that is another module's claim on it
/// (decision-016), which a restart does not change.
/// </summary>
/// <param name="FailedButtons">The buttons of a built panel that could not be built (TASK-307): left out of its baseline,
/// so the next sync tries them again.</param>
internal sealed record PanelBuildOutcome(PanelKey Key, string? SkipReason, bool Conflict, IReadOnlyList<string>? FailedButtons = null);
