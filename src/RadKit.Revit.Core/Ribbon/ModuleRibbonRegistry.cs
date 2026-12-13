using System.Collections.Generic;

namespace RadKit.Revit.Core.Ribbon;

/// <summary>
/// Process-wide store of per-module <see cref="ModuleRibbonState"/> (owned panels + tracked
/// buttons), keyed by the module's original directory path. Owned by the ribbon layer so the
/// loader's <see cref="RadKit.Revit.Core.Loader.ModuleRecordState"/> can stay free of
/// Autodesk.Revit.UI types.
/// </summary>
/// <remarks>
/// Keyed by directory path (stable across reload cycles) so ribbon state survives the loader
/// re-creating its records on <c>ReloadAll</c> — no snapshot/restore in the loader is required.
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
    /// Returns the ribbon state for the given module directory, creating an empty one on first use.
    /// </summary>
    public static ModuleRibbonState GetOrCreate(string directoryPath)
    {
        if (States.TryGetValue(directoryPath, out var state))
            return state;
        state = new ModuleRibbonState();
        States[directoryPath] = state;
        return state;
    }
}
