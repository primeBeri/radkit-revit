using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RadKit.Revit.Core.Versioning;
using Serilog;

namespace RadKit.Revit.Core.Updates;

/// <summary>A Core version that did not install or start in this year, and how many times (TASK-255).</summary>
internal sealed record FailedCore(SemVersion Version, int Failures)
{
    /// <summary>Its bundle has no payload for this year (TASK-245): it cannot install here, so it is not offered at once.</summary>
    public bool NoPayload { get; init; }

    /// <summary>True once it has failed <see cref="CoreUpdateHistory.FailuresBeforeNotOffered"/> times.</summary>
    public bool FailedTooOften => Failures >= CoreUpdateHistory.FailuresBeforeNotOffered;

    /// <summary>True when its bundle had no payload for this year, or once it has failed too often: no longer offered
    /// (a NoPayload record only where a source cannot show the bundle's years, <see cref="UpdateCatalogue.CheckAsync"/>).</summary>
    public bool NotOffered => NoPayload || FailedTooOften;
}

/// <summary>
/// Which Core version this year's Core staged, and which staged versions did not install or start (TASK-255), so the
/// update check stops offering a Core that keeps failing: staging it again repeats the install, the failure and the
/// restore. One failure may not be the version's fault (a crash or a locked file mid-copy, Revit killed during start-up),
/// so a version that failed once is offered again with a note, and is left out after
/// <see cref="FailuresBeforeNotOffered"/> failures.
/// <para>
/// The Bootstrap is frozen for 1.x and records nothing Core can read for this, so the record is Core's own, in the
/// year's staging root: <see cref="StagedFileName"/> holds the version last staged, and Core settles it at its next
/// start against the Core that runs and what the Bootstrap left. <see cref="FailedFileName"/> holds one line per failure.
/// Neither is a <c>*.journal</c>, which the module reconciler sweeps, and no sweep may remove them. Deleting
/// <see cref="FailedFileName"/> makes every version offered again. Revit-free; headless-tested in
/// <c>CoreUpdateHistoryTests</c>.
/// </para>
/// </summary>
internal static class CoreUpdateHistory
{
    /// <summary>The version Core staged last, until a start settles it.</summary>
    public const string StagedFileName = "core.staged-version";

    /// <summary>One line per failure of a staged version: the version.</summary>
    public const string FailedFileName = "core.failed-versions";

    /// <summary>One line per version whose bundle had no payload for this year (TASK-245): the version.</summary>
    public const string UnsupportedFileName = "core.unsupported-versions";

    /// <summary>
    /// Records that <paramref name="version"/>'s bundle has no payload for this year, so the check stops offering it
    /// (TASK-245). Versions at or below <paramref name="runningCore"/> are dropped, and each version is listed once.
    /// The caller holds the staging lock (the stager does) and decides what a failed write costs. Deleting
    /// <see cref="UnsupportedFileName"/> makes those versions offered again.
    /// </summary>
    public static void RecordUnsupported(string stagingRoot, SemVersion version, SemVersion runningCore)
    {
        var versions = ReadLines(stagingRoot, UnsupportedFileName).Where(v => v > runningCore).ToList();
        if (version > runningCore && !versions.Contains(version))
            versions.Add(version);
        WriteLines(stagingRoot, UnsupportedFileName, versions);
    }

    /// <summary>A version that failed this many times is no longer offered.</summary>
    public const int FailuresBeforeNotOffered = 2;

    /// <summary>Records <paramref name="version"/> as staged. The caller holds the staging lock (the stager does).</summary>
    public static void RecordStaged(string stagingRoot, SemVersion version)
    {
        Directory.CreateDirectory(stagingRoot);
        File.WriteAllText(Path.Combine(stagingRoot, StagedFileName), version.ToString());
    }

    /// <summary>Removes the staged record: the stager calls it, under its lock, before it replaces the staged Core, so a
    /// replacement that fails half-way never leaves a record naming a version that is no longer staged.</summary>
    public static void ForgetStaged(string stagingRoot)
    {
        var record = Path.Combine(stagingRoot, StagedFileName);
        if (File.Exists(record))
            File.Delete(record);
    }

    /// <summary>
    /// Settles the staged record against <paramref name="runningCore"/> at a start, and returns the version that has
    /// just failed to install or start (null otherwise):
    /// <list type="bullet">
    /// <item>A newer Core runs, or the staged one runs and the Bootstrap has confirmed it (no <c>core.apply</c>
    /// folder): cleared.</item>
    /// <item>The staged Core runs unconfirmed (this may be the start that fails), or an older Core runs while the
    /// staged payload or <c>core.apply</c> is still there (the Bootstrap deferred it, or settles it later): kept.</item>
    /// <item>An older Core runs and the Bootstrap left neither: it restored, quarantined or refused the staged Core, or kept
    /// an older Core reinstalled by hand since (TASK-262).
    /// One more failure of that version, and cleared.</item>
    /// </list>
    /// Failures at or below the running Core are dropped. The failures are written before the record is removed, so a
    /// failed write loses nothing; a record that then cannot be removed may be counted again at the next start. When neither file exists it returns at once, without the staging lock (whose
    /// abandoned flag the module reconciler reports); when another Revit of the year holds the lock, nothing is settled
    /// and the next start does it. Never throws.
    /// </summary>
    public static SemVersion? Settle(string stagingRoot, SemVersion runningCore)
    {
        try
        {
            var record = Path.Combine(stagingRoot, StagedFileName);
            if (!File.Exists(record) && !File.Exists(Path.Combine(stagingRoot, FailedFileName)))
                return null;
            using var held = StagingLock.TryAcquire(stagingRoot, TimeSpan.Zero);
            if (held is null)
                return null;

            var failures = ReadLines(stagingRoot, FailedFileName).Where(v => v > runningCore).ToList();
            var (settled, newlyFailed) = Verdict(stagingRoot, runningCore);
            if (newlyFailed is not null)
                failures.Add(newlyFailed);
            WriteLines(stagingRoot, FailedFileName, failures);
            if (settled)
                File.Delete(record);
            return newlyFailed;
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Could not settle the record of the staged RAD·kit Core in {Root}; the next start tries again", stagingRoot);
            return null;
        }
    }

    /// <summary>The versions above <paramref name="runningCore"/> that failed here, with their counts. Never throws: an
    /// unreadable file remembers nothing.</summary>
    public static IReadOnlyList<FailedCore> ReadFailed(string stagingRoot, SemVersion runningCore)
    {
        try
        {
            // SemVersion hashes as it compares (TASK-256), so 2.0.0-rc.01 and 2.0.0-rc.1 group together.
            var failed = ReadLines(stagingRoot, FailedFileName).Where(v => v > runningCore)
                .GroupBy(v => v).ToDictionary(g => g.Key, g => g.Count());
            var noPayload = ReadLines(stagingRoot, UnsupportedFileName).Where(v => v > runningCore).ToHashSet();
            return failed.Keys.Union(noPayload)
                .Select(v => new FailedCore(v, failed.GetValueOrDefault(v)) { NoPayload = noPayload.Contains(v) }).ToList();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Could not read the failed RAD·kit Core versions in {Root}", stagingRoot);
            return Array.Empty<FailedCore>();
        }
    }

    /// <summary>Whether the staged record is settled (to be removed), and the version that failed, if it did.</summary>
    private static (bool Settled, SemVersion? Failed) Verdict(string stagingRoot, SemVersion runningCore)
    {
        var record = Path.Combine(stagingRoot, StagedFileName);
        if (!File.Exists(record))
            return (false, null);
        if (!SemVersion.TryParse(File.ReadAllText(record), out var staged) || staged is null)
            return (true, null);

        if (runningCore > staged)
            return (true, null);                                     // a newer Core runs
        if (Directory.Exists(Path.Combine(stagingRoot, CoreStagingLayout.ApplyDirName)))
            return (false, null);                                    // the Bootstrap settles its apply later
        if (runningCore.Equals(staged))
            return (true, null);                                     // the staged Core runs, confirmed
        if (CoreUpdateStager.HasStagedCore(stagingRoot))
            return (false, null);                                    // still waiting to be applied
        return (true, staged);                                       // restored, quarantined or refused
    }

    private static List<SemVersion> ReadLines(string stagingRoot, string fileName)
    {
        var path = Path.Combine(stagingRoot, fileName);
        var versions = new List<SemVersion>();
        if (!File.Exists(path))
            return versions;
        foreach (var line in File.ReadAllLines(path))
        {
            if (SemVersion.TryParse(line, out var version))
                versions.Add(version!);
        }
        return versions;
    }

    private static void WriteLines(string stagingRoot, string fileName, IReadOnlyCollection<SemVersion> versions)
    {
        var path = Path.Combine(stagingRoot, fileName);
        if (versions.Count == 0)
        {
            if (File.Exists(path))
                File.Delete(path);
            return;
        }
        Directory.CreateDirectory(stagingRoot);
        File.WriteAllLines(path, versions.Select(v => v.ToString()));
    }
}
