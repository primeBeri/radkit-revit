using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using RadKit.Revit.Core.Updates;
using Serilog;

namespace RadKit.Revit.Core.Loader;

/// <summary>
/// Creates and manages shadow copies of module directories.
/// Shadow copying prevents file-locking: modules load from the copy,
/// so original DLLs can be replaced while Revit is running (hot-reload support).
/// Since MV-03 (TASK-081) the root is year-scoped, and since TASK-172 each Revit process copies into its own folder
/// under it — %TEMP%\RadKit\ShadowCopy\{year}\{pid}\ — so neither side-by-side years nor two Revits of the same
/// year delete each other's copies.
/// </summary>
internal static class ShadowCopyHelper
{
    private static readonly string ShadowCopyBaseRoot = RadKitPaths.ShadowCopyBase;

    /// <summary>
    /// The shadow root for the given Revit year — a per-year subtree so concurrent Revit
    /// versions are isolated (TASK-081). A null year (unknown — headless tests, or a failed
    /// VersionNumber parse) uses its own <c>unknown-year</c> subtree, which <see cref="CleanStale(int?)"/> never sweeps.
    /// </summary>
    internal static string RootFor(int? revitYear) => new RadKitPaths(revitYear).ShadowCopy;

    /// <summary>This process's folder under <see cref="RootFor"/>, holding every copy it makes (TASK-172).</summary>
    internal static string ProcessRootFor(int? revitYear, int processId)
        => Path.Combine(RootFor(revitYear), processId.ToString(CultureInfo.InvariantCulture));

    /// <summary>A folder in the pre-TASK-172 layout (copies straight under the year) is deleted only once it is
    /// this old: until then an older Core of the same year may still be running from it.</summary>
    internal static readonly TimeSpan OldLayoutAgeGate = TimeSpan.FromDays(1);

    /// <summary>
    /// Copies the entire module directory to a timestamped temp subdirectory under the
    /// year-scoped shadow root. Returns the destination path.
    /// </summary>
    /// <param name="moduleDirectory">Original module directory (source).</param>
    /// <param name="moduleId">Module's id field (from module.huml) used in destination directory name.</param>
    /// <param name="revitYear">Running Revit year scoping the shadow root; null = unknown (un-scoped root).</param>
    /// <returns>Full path to the timestamped shadow copy directory.</returns>
    public static string Copy(string moduleDirectory, string moduleId, int? revitYear = null)
    {
        ClaimProcessRoot(revitYear);
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        // Defence in depth (TASK-067, QC-05): ModuleManifest.Validate() rejects path-unsafe ids
        // before any load, so this guard should never fire — but the shadow destination is the
        // one place a hostile/mistyped id could write outside the shadow root, so the containment
        // invariant is enforced here too rather than trusted at a distance.
        var dest = PathContainment.ResolveContained(
            ProcessRootFor(revitYear, Environment.ProcessId), $"{moduleId}-{timestamp}", "shadow-copy destination");

        Directory.CreateDirectory(dest);

        foreach (var sourceFile in Directory.EnumerateFiles(moduleDirectory, "*", SearchOption.AllDirectories))
        {
            var relativePath = Path.GetRelativePath(moduleDirectory, sourceFile);
            var destFile = Path.Combine(dest, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(destFile)!);
            File.Copy(sourceFile, destFile, overwrite: true);
        }

        return dest;
    }

    /// <summary>
    /// Makes this process's folder read as its own (TASK-172). A folder of the same name left by an ended process
    /// with this id (its clean-up hit a locked file) keeps its old creation time, so a same-year Revit's
    /// <see cref="CleanStale(int?)"/> would delete this live process's copies: its creation time becomes now, or,
    /// failing that, it is deleted. Never throws. (Another instance deciding to delete it at that very moment can still
    /// win: accepted, as the window is a few milliseconds once per process.)
    /// </summary>
    private static void ClaimProcessRoot(int? revitYear)
    {
        var root = ProcessRootFor(revitYear, Environment.ProcessId);
        lock (ClaimedRoots)
        {
            // Once per root: a second claim could delete this process's own copies.
            if (!ClaimedRoots.Add(root))
                return;
        }
        try
        {
            if (!Directory.Exists(root) || Directory.GetCreationTimeUtc(root) >= ThisProcessStartedUtc.Value)
                return;
            try
            {
                Directory.SetCreationTimeUtc(root, DateTime.UtcNow);
            }
            catch (Exception)
            {
                Directory.Delete(root, recursive: true);
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Could not claim the shadow-copy folder {Path} left by an earlier process with this id", root);
        }
    }

    private static readonly System.Collections.Generic.HashSet<string> ClaimedRoots = new(StringComparer.OrdinalIgnoreCase);

    private static readonly Lazy<DateTime> ThisProcessStartedUtc = new(() =>
    {
        using var self = Process.GetCurrentProcess();
        return self.StartTime.ToUniversalTime();
    });

    /// <summary>
    /// Deletes the year's shadow copies no running Revit uses. Called at Core startup. Each process copies into its
    /// own folder (<see cref="ProcessRootFor"/>), so a folder is deleted only when its process has ended — another
    /// Revit of the same year keeps its copies (TASK-172). A folder in the pre-TASK-172 layout is deleted once it is
    /// <see cref="OldLayoutAgeGate"/> old. Copies of other years live in sibling subtrees and are never touched
    /// (TASK-081). A null year cleans NOTHING. Per-directory errors are swallowed (a locked file stays for the
    /// next start), so stale debris never fails startup.
    /// </summary>
    public static void CleanStale(int? revitYear)
    {
        if (revitYear is null)
            return;
        CleanStale(RootFor(revitYear), ProcessIsRunning, DateTime.UtcNow);
    }

    /// <summary><see cref="CleanStale(int?)"/> on <paramref name="yearRoot"/>, with the liveness check and the clock
    /// as seams for tests.</summary>
    internal static void CleanStale(string yearRoot, Func<int, DateTime, bool> ownerIsRunning, DateTime nowUtc)
    {
        if (!Directory.Exists(yearRoot))
            return;

        foreach (var dir in Directory.EnumerateDirectories(yearRoot))
        {
            try
            {
                if (int.TryParse(Path.GetFileName(dir), NumberStyles.None, CultureInfo.InvariantCulture, out var pid))
                {
                    if (ownerIsRunning(pid, Directory.GetCreationTimeUtc(dir)))
                        continue;
                }
                else if (Directory.GetLastWriteTimeUtc(dir) > nowUtc - OldLayoutAgeGate)
                {
                    continue;
                }
                Directory.Delete(dir, recursive: true);
            }
            catch (Exception)
            {
                // Swallow — stale cleanup is best-effort; do not fail startup
            }
        }
    }

    /// <summary>
    /// True when process <paramref name="processId"/> is running and started before the folder it owns was created;
    /// a process that started later only reused the id of the folder's ended owner. When it cannot tell (another
    /// user's process), it says running, so the copies are kept.
    /// </summary>
    internal static bool ProcessIsRunning(int processId, DateTime folderCreatedUtc)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            if (process.HasExited)
                return false;
            // Two seconds' slack for the file system's timestamp resolution.
            return process.StartTime.ToUniversalTime() <= folderCreatedUtc.AddSeconds(2);
        }
        catch (ArgumentException)
        {
            return false; // no process has this id
        }
        catch (Exception)
        {
            return true;
        }
    }

    /// <summary>
    /// Best-effort delete of a single no-longer-in-use shadow copy (TASK-041) — called after a
    /// successful reload (the module now runs from a fresh copy) and after a clean disable
    /// (the ALC is collected). Refuses paths outside the shadow base root so a corrupted
    /// record can never delete an arbitrary directory; failures are logged and swallowed
    /// (startup <see cref="CleanStale"/> remains the backstop). Never throws.
    /// </summary>
    public static void TryDeleteCopy(string? shadowCopyPath)
    {
        if (string.IsNullOrWhiteSpace(shadowCopyPath))
            return;

        try
        {
            var full = Path.GetFullPath(shadowCopyPath);
            if (!full.StartsWith(ShadowCopyBaseRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                Log.Warning("TryDeleteCopy: refusing to delete {Path} — outside the shadow root", shadowCopyPath);
                return;
            }

            if (Directory.Exists(full))
                Directory.Delete(full, recursive: true);
        }
        catch (Exception ex)
        {
            // Best-effort: a locked file just leaves the copy for the next startup CleanStale.
            Log.Debug(ex, "TryDeleteCopy: could not remove stale shadow copy {Path}", shadowCopyPath);
        }
    }
}
