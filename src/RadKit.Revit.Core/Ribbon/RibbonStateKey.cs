using System;
using RadKit.Revit.Core.Loader;

namespace RadKit.Revit.Core.Ribbon;

/// <summary>
/// The key of a module's ribbon state in <see cref="ModuleRibbonRegistry"/> (TASK-309): its GUID, which its live items
/// are named after (proxy slots), so a folder renamed or reinstalled under another name finds the panels it built and
/// shows and diffs them, instead of building into them again ("The name already exists"). A record with no manifest or
/// no GUID, which never builds a ribbon, is keyed by its folder. Revit-free, so the headless tier tests it.
/// </summary>
internal static class RibbonStateKey
{
    public static string Of(ModuleRecordState record) =>
        record.Manifest is { } manifest && manifest.Guid != Guid.Empty
            ? manifest.Guid.ToString("D")
            : "folder:" + record.DirectoryPath;
}
