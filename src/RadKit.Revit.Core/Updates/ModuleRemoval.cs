using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using RadKit.Revit.Core.Loader;
using Serilog;

namespace RadKit.Revit.Core.Updates;

/// <summary>What <see cref="ModuleRemoval.Remove"/> did with a module's folder.</summary>
internal enum RemovalOutcome
{
    /// <summary>The folder left the modules directory.</summary>
    Removed,

    /// <summary>A file in the folder is in use: the next start finishes the removal.</summary>
    Pending,

    /// <summary>Nothing was touched; <see cref="RemovalResult.Message"/> says why.</summary>
    Refused,
}

/// <summary>The outcome of a removal and a sentence for the user.</summary>
internal sealed record RemovalResult(RemovalOutcome Outcome, string Message);

/// <summary>
/// Removes a module's folder from this year's modules directory (TASK-171), in one step: the folder is moved, a
/// same-volume rename, into <c>Staging\removed\</c>, which the next start deletes. Never half-deleted: when a file in
/// it is open the move fails whole. A module folder on another volume than the staging root is renamed to a
/// <c>.radkit-consumed-*</c> sibling first (the same rule as the updater's), then deleted; the start-up sweep finishes
/// what a delete leaves.
/// <para>With the module's GUID (a module that owns it alone), a held file makes the removal <em>pending</em>: a marker
/// <c>removed\{guid}.pending</c> lets the next start finish it, and the caller keeps the module disabled meanwhile.
/// The module's staged update, which would otherwise reinstall it, is discarded. Without one (a folder whose manifest
/// never parsed, or a duplicate of another module's GUID, TASK-179) only the folder is touched: nothing keyed by a GUID
/// that is not its own, and a held file refuses. The caller holds the staging lock. Revit-free.</para>
/// </summary>
internal static class ModuleRemoval
{
    /// <summary>The folder under the staging root holding removed modules and pending-removal markers.</summary>
    public const string RemovedDirName = "removed";

    /// <summary>A pending removal's marker: <c>{guid}.pending</c>, holding the folder's name in the modules directory.</summary>
    public const string PendingExtension = ".pending";

    private const string JournalExtension = ".journal"; // UpdateStaging's per-module apply journal

    /// <summary><see cref="Prepare"/>, then <see cref="TakeAway"/>: removal of a folder whose module is not running.</summary>
    public static RemovalResult Remove(string stagingRoot, string modulesDirectory, string moduleFolder, Guid? guid)
        => Prepare(stagingRoot, modulesDirectory, moduleFolder, guid) is { } refused
            ? new RemovalResult(RemovalOutcome.Refused, refused)
            : TakeAway(stagingRoot, modulesDirectory, moduleFolder, guid);

    /// <summary>
    /// What may be done before the module is stopped, so a refusal leaves it running: refused while an update of
    /// <paramref name="guid"/> is still journalled (the next start settles it) or when the folder is not directly
    /// inside the modules directory; then discards <paramref name="guid"/>'s staged update. Null when the removal may go
    /// on; otherwise why not.
    /// </summary>
    public static string? Prepare(string stagingRoot, string modulesDirectory, string moduleFolder, Guid? guid)
    {
        if (guid is { } g && File.Exists(Path.Combine(stagingRoot, g.ToString("D") + JournalExtension)))
            return "an update of it is still being settled: restart Revit, then remove it.";
        if (ContainedName(modulesDirectory, moduleFolder) is null)
            return NotInModules(moduleFolder, modulesDirectory);
        if (guid is not { } owned)
            return null;
        var staged = Path.Combine(stagingRoot, owned.ToString("D"));
        if (!Directory.Exists(staged))
            return null;
        try
        {
            Directory.Delete(staged, recursive: true);
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return $"its staged update could not be discarded now ({ex.Message}). Try again shortly.";
        }
    }

    /// <summary>Takes the folder out of the modules directory once its module is stopped (see the class remarks).
    /// Refused only when the folder is held and there is no GUID to keep it pending by, or the marker cannot be
    /// written.</summary>
    public static RemovalResult TakeAway(string stagingRoot, string modulesDirectory, string moduleFolder, Guid? guid)
    {
        if (ContainedName(modulesDirectory, moduleFolder) is not { } name)
            return new RemovalResult(RemovalOutcome.Refused,
                NotInModules(moduleFolder, modulesDirectory));

        if (TryTakeAway(stagingRoot, modulesDirectory, name, guid, out var problem))
        {
            if (guid is { } removed)
                CancelPending(stagingRoot, removed); // a marker left by an earlier pending removal must not outlive it
            return new RemovalResult(RemovalOutcome.Removed, "removed.");
        }
        if (guid is not { } g)
            return new RemovalResult(RemovalOutcome.Refused,
                $"a file in its folder is in use ({problem}). Close it, then remove the module again.");
        try
        {
            Directory.CreateDirectory(RemovedRoot(stagingRoot));
            File.WriteAllText(MarkerPath(stagingRoot, g), name);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new RemovalResult(RemovalOutcome.Refused,
                $"a file in its folder is in use, and the removal could not be kept for the next start ({ex.Message}). " +
                "Close the file, then remove the module again.");
        }
        Log.Information("Removing {Folder} waits for the next start: {Problem}", moduleFolder, problem);
        return new RemovalResult(RemovalOutcome.Pending,
            "a file in its folder is in use, so the removal finishes at the next start. It stays unloaded until then.");
    }

    private static string NotInModules(string folder, string modulesDirectory)
        => $"its folder {folder} is not in the modules directory {modulesDirectory}, so it was left alone.";

    /// <summary>Drops <paramref name="guid"/>'s pending removal, if any: it was removed after all, or the user enabled it
    /// again (TASK-171 review I3). Never throws.</summary>
    public static void CancelPending(string stagingRoot, Guid guid)
    {
        try
        {
            var marker = MarkerPath(stagingRoot, guid);
            if (File.Exists(marker))
                File.Delete(marker);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warning(ex, "The pending removal of {Guid} could not be cancelled", guid);
        }
    }

    /// <summary>
    /// At start-up, before the module scan: deletes the folders removed in earlier sessions, then retries each pending
    /// removal. Returns the modules no longer waiting (moved, already gone, or a marker naming nothing it may remove); a
    /// removal that still cannot finish keeps its marker. A marker acts only on a folder that still declares its GUID, or
    /// whose manifest no longer reads: a folder now holding another module was put there since, and is left alone.
    /// The caller holds the staging lock. Never throws.
    /// </summary>
    public static IReadOnlyList<Guid> FinishPending(string stagingRoot, string modulesDirectory)
    {
        var finished = new List<Guid>();
        var removed = RemovedRoot(stagingRoot);
        if (!Directory.Exists(removed))
            return finished;

        foreach (var earlier in SafeEnumerate(() => Directory.EnumerateDirectories(removed)))
        {
            UpdateStaging.TryDeleteLeftover(earlier); // clears read-only files, which a plain delete leaves for ever
            if (Directory.Exists(earlier))
                Log.Information("A removed module's folder {Folder} could not be deleted yet; the next start retries", earlier);
        }

        foreach (var marker in SafeEnumerate(() => Directory.EnumerateFiles(removed, "*" + PendingExtension)))
        {
            if (!Guid.TryParse(Path.GetFileNameWithoutExtension(marker), out var guid))
                continue;
            try
            {
                var name = File.ReadAllText(marker).Trim();
                var folder = Path.Combine(modulesDirectory, name);
                if (ContainedName(modulesDirectory, folder) is null)
                    Log.Warning("Pending removal {Marker} names {Name}, which is not a folder in {Modules}: dropped",
                        marker, name, modulesDirectory);
                else if (Directory.Exists(folder) && UpdateStaging.TryReadManifest(folder) is { } occupant
                         && occupant.Guid != Guid.Empty && occupant.Guid != guid)
                    Log.Warning("Pending removal of {Guid} dropped: {Folder} now holds another module, {Occupant}",
                        guid, folder, occupant.Id);
                else if (!TryTakeAway(stagingRoot, modulesDirectory, name, guid, out var problem))
                {
                    Log.Information("Removing {Folder} still waits: {Problem}", folder, problem);
                    continue;
                }
                File.Delete(marker);
                finished.Add(guid);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Log.Warning(ex, "Pending removal {Marker} could not be finished now", marker);
            }
        }
        return finished;
    }

    /// <summary>Deletes <c>{dataRoot}\{moduleId}</c>, the module's data directory, shared by every Revit year. Null when it
    /// is gone (or never existed); otherwise why it is not. Never touches anything outside the data root.</summary>
    public static string? DeleteDataDirectory(string dataRoot, string moduleId)
    {
        string dir;
        try
        {
            dir = PathContainment.ResolveContained(dataRoot, moduleId, "module data directory");
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            return $"its data directory was not deleted: {ex.Message}";
        }
        // Only a folder directly in the data root, named exactly by the id: "a\..\b" would reach another module's.
        if (ContainedName(dataRoot, dir) != moduleId)
            return $"its data directory was not deleted: its id '{moduleId}' is not a plain folder name.";
        if (!Directory.Exists(dir))
            return null;
        try
        {
            Directory.Delete(dir, recursive: true);
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return $"its data directory {dir} could not be deleted fully ({ex.Message}); delete what is left by hand.";
        }
    }

    private static string RemovedRoot(string stagingRoot) => Path.Combine(stagingRoot, RemovedDirName);

    private static string MarkerPath(string stagingRoot, Guid guid)
        => Path.Combine(RemovedRoot(stagingRoot), guid.ToString("D") + PendingExtension);

    /// <summary>The folder's name when it is directly inside <paramref name="modulesDirectory"/>; null otherwise.</summary>
    internal static string? ContainedName(string modulesDirectory, string folder)
    {
        try
        {
            // TrimEndingDirectorySeparator keeps a drive root's separator ("D:\"), as GetDirectoryName returns it.
            var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(modulesDirectory));
            var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
            return string.Equals(Path.GetDirectoryName(full), root, StringComparison.OrdinalIgnoreCase)
                ? Path.GetFileName(full)
                : null;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    /// <summary>Moves the folder into <c>removed\</c>; across volumes (a mounted folder too) renames it to a
    /// <c>.radkit-consumed-*</c> sibling and deletes that, so a held file fails the rename whole. True when it is gone.</summary>
    private static bool TryTakeAway(string stagingRoot, string modulesDirectory, string name, Guid? guid, out string? problem)
    {
        problem = null;
        var folder = Path.Combine(modulesDirectory, name);
        if (!Directory.Exists(folder))
            return true;
        try
        {
            var removed = RemovedRoot(stagingRoot);
            var target = Path.Combine(removed, (guid ?? Guid.NewGuid()).ToString("N") + "-" +
                DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture));
            try
            {
                Directory.CreateDirectory(removed);
                Directory.Move(folder, target);
            }
            catch (IOException ex) when (UpdateStaging.AcrossVolumes(ex, folder, target))
            {
                UpdateStaging.ConsumeModuleFolder(folder);
            }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            problem = ex.Message;
            return !Directory.Exists(folder);
        }
    }

    private static IEnumerable<string> SafeEnumerate(Func<IEnumerable<string>> list)
    {
        try
        {
            return new List<string>(list());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Array.Empty<string>();
        }
    }
}
