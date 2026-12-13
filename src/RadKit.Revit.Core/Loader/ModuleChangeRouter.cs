using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RadKit.Revit.Core.Loader;

/// <summary>
/// Routes a changed file to the Active module it belongs to, for the developer-mode watcher (TASK-191, CQ-39).
/// Revit-free, so headless-tested (<c>ModuleChangeRouterTests</c>).
/// </summary>
internal static class ModuleChangeRouter
{
    /// <summary>
    /// The Active module whose folder holds <paramref name="changedPath"/>, or null. The folder must match up to
    /// a directory separator, so a file under <c>X.DrawingSet\</c> never routes to <c>X.Draw</c>; of several
    /// matches (a module folder nested in another's) the longest wins. Case-insensitive, like Windows paths.
    /// </summary>
    public static ModuleRecordState? Route(string changedPath, IEnumerable<ModuleRecordState> modules) =>
        Route(changedPath, modules, (record, _) => record.State == ModuleState.Active);

    /// <summary>
    /// <see cref="Route"/> for a rebuilt DLL: also a module in Error that a reload would retry (TASK-105), so rebuilding
    /// it raises the usual prompt. An icon refresh keeps to <see cref="Route"/>: it needs a live ribbon.
    /// </summary>
    public static ModuleRecordState? RouteRebuild(string changedPath, IEnumerable<ModuleRecordState> modules) =>
        Route(changedPath, modules, IsReloadable);

    /// <summary>Whether a rebuild of <paramref name="record"/> prompts: Active, or in Error and retryable (TASK-105).</summary>
    public static bool IsReloadable(ModuleRecordState record, IEnumerable<ModuleRecordState> modules) =>
        record.State == ModuleState.Active || ErrorRecovery.CanRetry(record, modules);

    private static ModuleRecordState? Route(
        string changedPath, IEnumerable<ModuleRecordState> modules,
        Func<ModuleRecordState, IReadOnlyList<ModuleRecordState>, bool> eligible)
    {
        var snapshot = modules as IReadOnlyList<ModuleRecordState> ?? modules.ToList();
        ModuleRecordState? best = null;
        var bestLength = -1;
        foreach (var record in snapshot)
        {
            if (!eligible(record, snapshot))
                continue;
            var folder = Path.TrimEndingDirectorySeparator(record.DirectoryPath);
            if (folder.Length > bestLength && IsUnder(changedPath, folder))
            {
                best = record;
                bestLength = folder.Length;
            }
        }
        return best;
    }

    private static bool IsUnder(string path, string folder) =>
        path.Length > folder.Length + 1 &&
        path.StartsWith(folder, StringComparison.OrdinalIgnoreCase) &&
        (path[folder.Length] == Path.DirectorySeparatorChar || path[folder.Length] == Path.AltDirectorySeparatorChar);

    /// <summary>A module's icons folder. The one spelling the watcher queues and the re-check compares.</summary>
    public static string IconDirectoryOf(string moduleDirectory) => Path.Combine(moduleDirectory, "icons");

    /// <summary>
    /// True when <paramref name="iconDirectory"/> is an Active module's icons folder, built as the watcher queues
    /// it (<see cref="IconDirectoryOf"/>). Compared like for like, never by deriving the module
    /// folder back: <c>Path.GetDirectoryName</c> normalises '/' and doubled separators, while
    /// <c>DirectoryPath</c> keeps <c>modules-directory</c> as written.
    /// </summary>
    public static bool IsActiveModuleIconDirectory(string iconDirectory, IEnumerable<ModuleRecordState> modules) =>
        modules.Any(m => m.State == ModuleState.Active &&
            string.Equals(IconDirectoryOf(m.DirectoryPath), iconDirectory, StringComparison.OrdinalIgnoreCase));
}
