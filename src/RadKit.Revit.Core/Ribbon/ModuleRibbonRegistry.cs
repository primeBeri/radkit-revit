using System.Collections.Generic;
using RadKit.Revit.Core.Loader;

namespace RadKit.Revit.Core.Ribbon;

/// <summary>
/// Process-wide store of per-module <see cref="ModuleRibbonState"/> (owned panels + tracked
/// buttons), keyed by the module's GUID (<see cref="RibbonStateKey"/>, TASK-309). Owned by the ribbon layer so the
/// loader's <see cref="RadKit.Revit.Core.Loader.ModuleRecordState"/> can stay free of
/// Autodesk.Revit.UI types.
/// </summary>
/// <remarks>
/// Keyed by GUID (stable across reload cycles, and across a folder renamed or reinstalled under another name) so ribbon
/// state survives the loader re-creating its records on <c>ReloadAll</c> — no snapshot/restore in the loader is
/// required. A duplicate folder shares its GUID, but stays in Error and never builds or hides panels (TASK-179).
/// <para>
/// Unlike <see cref="CommandRegistry"/>, this is a <b>plain static</b> dictionary, not an
/// AppDomain-backed store: ribbon construction and theming run only in Core's Default ALC on the
/// Revit UI thread (the cross-ALC command-dispatch path uses <see cref="CommandRegistry"/>, not
/// this registry), so no AppDomain marshalling and no locking are needed.
/// </para>
/// </remarks>
internal static class ModuleRibbonRegistry
{
    private static readonly Dictionary<string, ModuleRibbonState> States = new();

    /// <summary>
    /// Returns the ribbon state of <paramref name="record"/>'s module, creating an empty one on first use.
    /// </summary>
    public static ModuleRibbonState GetOrCreate(ModuleRecordState record)
    {
        var key = RibbonStateKey.Of(record);
        if (States.TryGetValue(key, out var state))
            return state;
        state = new ModuleRibbonState();
        States[key] = state;
        return state;
    }
}
