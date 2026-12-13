using System;
using System.Collections.Generic;

namespace RadKit.Revit.Core.Ribbon;

/// <summary>
/// Which module owns each ribbon panel, by tab and panel name (decision-016: a panel belongs to one
/// module). Revit-free, so <see cref="PanelPlan"/> and its tests use it headless.
/// </summary>
/// <remarks>
/// A claim lasts the Revit session: Revit cannot remove a panel, so a disabled or unloaded module's
/// hidden panel stays its own, and its buttons come back on enable or reload. The start-up plan and
/// every later panel creation (<c>RibbonBuilder.BuildModuleRibbon</c>) claim through
/// <see cref="Session"/>. UI thread only, like the rest of the ribbon layer, so no locking.
/// </remarks>
internal sealed class PanelOwnership
{
    private readonly Dictionary<(string Tab, string Panel), (string Key, string Name)> _owners = new();
    private readonly HashSet<(string Tab, string Panel)> _made = new();

    /// <summary>The record the running Revit session uses.</summary>
    public static PanelOwnership Session { get; } = new();

    /// <summary>
    /// Claims <paramref name="panel"/> in <paramref name="tab"/> for a module. Returns null when the module
    /// may build it (now its own, or its own already), else the reason it may not, naming both modules.
    /// </summary>
    /// <param name="ownerKey">The module's identity (its GUID): what two declarations are compared by.</param>
    /// <param name="ownerName">The module's <c>id</c>, for the message.</param>
    public string? Claim(string tab, string panel, string ownerKey, string ownerName)
    {
        if (_owners.TryGetValue((tab, panel), out var owner)
            && !string.Equals(owner.Key, ownerKey, StringComparison.Ordinal))
            return OwnedByAnotherReason(tab, panel, owner.Name, ownerName);

        // New, or the owner again: an update may have renamed its id, so the messages follow it.
        _owners[(tab, panel)] = (ownerKey, ownerName);
        return null;
    }

    /// <summary>Records that RAD·kit created <paramref name="panel"/> in <paramref name="tab"/> (Core or a module).</summary>
    public void RecordMade(string tab, string panel) => _made.Add((tab, panel));

    /// <summary>
    /// For a panel Revit already has in <paramref name="tab"/> under <paramref name="panel"/>'s name (TASK-228): null
    /// when RAD·kit made it this session, so its claimant may build into it again; else the reason it may not. Revit
    /// lists every add-in's panels on a tab, so a panel RAD·kit never made is another add-in's, and a module that built
    /// into it would put its buttons there and hide that add-in's panel on disable.
    /// </summary>
    public string? ForeignPanelReason(string tab, string panel, string claimant)
        => _made.Contains((tab, panel))
            ? null
            : $"tab '{tab}' already has a panel '{panel}' that another add-in made, so module '{claimant}' cannot add to " +
              "it (give this one another name)";

    /// <summary>The skip reason when <paramref name="claimant"/> declares a panel <paramref name="owner"/> owns.</summary>
    public static string OwnedByAnotherReason(string tab, string panel, string owner, string claimant)
        => $"panel '{panel}' in tab '{tab}' belongs to module '{owner}' until Revit restarts, so module '{claimant}' " +
           "cannot add to it (a panel belongs to one module; give this one another name)";
}
