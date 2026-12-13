using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace RadKit.Revit.Bootstrap;

/// <summary>
/// Applies a staged Core update into the install directory BEFORE Core loads (UP-06, TASK-095).
/// Layout under the year-scoped staging root (<c>%APPDATA%\RadKit\Revit\{year}\Staging</c>,
/// shared with the module staging area):
/// <list type="bullet">
/// <item><c>core\</c> — the staged payload (one Revit year's bundle content), written by Core's
/// <c>CoreUpdateStager</c>.</item>
/// <item><c>core.apply\</c> — this applier's working area (<c>journal.txt</c> + <c>backup\</c>).
/// A SUBDIRECTORY on purpose: the module reconciler sweeps <c>*.journal</c> files in the staging
/// root and must never be able to eat the core journal.</item>
/// <item><c>quarantine\core-{ts}\</c> — rejected payloads; Core's reconcile keeps the 3 newest.</item>
/// <item><c>bootstrap.log</c> — plain-text log. No Serilog here: loading ANY updatable
/// dependency before the apply would lock its file and defeat the update.</item>
/// </list>
/// <para>
/// Protocol: validate (Core dll present, RevitAPI reference major matches the running year, this Bootstrap meets the
/// Core's declared minimum — <see cref="BootstrapFloor"/>) →
/// journal <c>begin</c> → COPY the files about to be overwritten into <c>backup\</c> (copy, not
/// move — the install dir is never in a hole during backup) → <c>backup-done</c> → overlay-copy
/// the payload over the install dir → <c>copy-done</c>, the staged payload removed, the backup KEPT until the new Core
/// has started (TASK-164): <see cref="ConfirmStart"/> journals <c>confirmed</c> and drops it when Core's <c>OnStartup</c>
/// succeeded, and journals <c>start-failed</c> when the load or the start did not. Recovery at next start: <c>copy-done</c> (never confirmed:
/// Revit ended during the start) or <c>start-failed</c> → restore the backup before Core loads; <c>backup-done</c> →
/// restore the backup (previous version restored — the AC#2 fallback). Either restore is skipped when RAD·kit was
/// reinstalled since (TASK-262, <c>ReinstalledSince</c>): the install is kept and the backup discarded. <c>begin</c> →
/// discard the partial backup and retry the still-staged payload; <c>confirmed</c> → finish the clean-up, new version
/// kept. A staged Core that is not
/// newer than the installed one is quarantined (TASK-164). Files the new version dropped are deleted only when the owned-file
/// manifest proves them RAD·kit's (TASK-117, <c>OwnedFilesToDelete</c>): journalled as <c>delete=</c> lines after
/// <c>begin</c> and backed up with the overwrite set, so every restore brings them back.
/// </para>
/// <para>
/// Another Revit of the same year (TASK-172): when one is running, holds the staging lock, or has the installed Core
/// open, nothing is recovered, applied or quarantined. The payload waits for a start with no other same-year Revit,
/// and the log says why.
/// </para>
/// <para>
/// <c>RadKit.Revit.Bootstrap.dll</c> itself is skipped (it is loaded and locked) — the bootstrap
/// cannot self-update by design; keep it tiny and stable. This class is 100% Revit-free and
/// headless-tested (<c>CoreStagedUpdateTests</c>).
/// </para>
/// </summary>
public static class CoreStagedUpdate
{
    private const string BootstrapFileName = "RadKit.Revit.Bootstrap.dll";
    private const string AddinManifestFileName = "RadKit.addin";

    /// <summary>This Bootstrap's identity in the journal (TASK-262): its module version id, which differs between any two
    /// builds of it. An update never replaces the Bootstrap, so a journal naming another one was written before a reinstall.</summary>
    internal static readonly string Identity = typeof(CoreStagedUpdate).Assembly.ManifestModule.ModuleVersionId.ToString("N");

    /// <summary>How long the Bootstrap waits for the staging lock before leaving a staged Core for a later start.</summary>
    internal static readonly TimeSpan LockWait = TimeSpan.FromSeconds(5);

    // The three public statics below are kept for Cores built before TASK-165, which call them; newer
    // Cores use their own linked copy of CoreStagingLayout and never bind this assembly.

    /// <summary>Year-scoped staging root (<see cref="CoreStagingLayout.StagingRootFor"/>).</summary>
    public static string DefaultStagingRootFor(int? revitYear) => CoreStagingLayout.StagingRootFor(revitYear);

    /// <summary>The staged core payload directory under <paramref name="stagingRoot"/>.</summary>
    public static string StagedCoreDirFor(string stagingRoot) => CoreStagingLayout.StagedCoreDirFor(stagingRoot);

    /// <summary>
    /// True when the assembly references <c>RevitAPI</c> with major version <c>revitYear - 2000</c>
    /// (<see cref="CoreStagingLayout.RevitApiReferenceMatchesYear"/>).
    /// </summary>
    public static bool RevitApiReferenceMatchesYear(string assemblyPath, int revitYear)
        => CoreStagingLayout.RevitApiReferenceMatchesYear(assemblyPath, revitYear);

    /// <summary>
    /// Recovers any interrupted apply, then applies the staged payload if one is present and
    /// valid. Never throws — every failure path logs and leaves Revit able to start on the
    /// existing Core. Call BEFORE loading <c>RadKit.Revit.Core.dll</c>.
    /// </summary>
    public static void Apply(string installDir, string stagingRoot, int? revitYear, Action<string> log)
        => Apply(installDir, stagingRoot, revitYear, log, bootstrapVersion: null, otherSameYearRevit: null);

    /// <summary><see cref="Apply(string, string, int?, Action{string})"/> as a Bootstrap at
    /// <paramref name="bootstrapVersion"/> (tests stand in an older Bootstrap), with
    /// <paramref name="otherSameYearRevit"/> standing in for the process scan. True when this start applied a Core, which
    /// now waits for <see cref="ConfirmStart"/>.</summary>
    internal static bool Apply(string installDir, string stagingRoot, int? revitYear, Action<string> log,
        Version? bootstrapVersion = null, Func<int?>? otherSameYearRevit = null, TimeSpan? lockWait = null)
    {
        bootstrapVersion ??= typeof(CoreStagedUpdate).Assembly.GetName().Version!;
        try
        {
            var stagedDir = CoreStagingLayout.StagedCoreDirFor(stagingRoot);
            if (!Directory.Exists(stagedDir) && !Directory.Exists(Path.Combine(stagingRoot, CoreStagingLayout.ApplyDirName)))
                return false; // nothing to recover or apply: no lock, no process scan

            // A few seconds: another Bootstrap mid-apply finishes in about one, and then this start loads a whole Core
            // rather than a half-copied one. A Core holding it for its start-up window outlasts the wait.
            using var held = StagingLock.TryAcquire(stagingRoot, lockWait ?? LockWait);
            var otherRevit = revitYear is int y ? $"Revit {y}" : "Revit of this year";
            if (DeferralReason(held, installDir, otherSameYearRevit ?? OtherRevitWithThisExecutable, otherRevit) is { } why)
            {
                log($"Staged core update left for a later start: {why}. Revit starts with the existing Core.");
                // Only a staged Core is an update waiting (TASK-241: said in the Output window, with what to close); a
                // pending recovery alone restores the Core already running, so it is the log's business.
                if (Directory.Exists(stagedDir))
                    BootstrapStatus.Append(stagingRoot, warning: false, $"A RAD·kit Core update is waiting: {why}. " +
                        $"Close every other {otherRevit}, then restart Revit to install it.");
                return false;
            }

            if (!RecoverInterruptedApply(installDir, stagingRoot, log))
                return false;

            if (!Directory.Exists(stagedDir))
                return false;

            if (revitYear is null)
            {
                // Log-only: no Revit reports no year in practice, and a Core started this way has no year to show it in.
                log("Staged core update present but the Revit year is unknown — skipping the apply this session.");
                return false;
            }

            if (RejectionReason(installDir, stagedDir, revitYear.Value, bootstrapVersion) is { } reason)
            {
                Quarantine(stagedDir, stagingRoot, reason, log);
                return false;
            }

            return ApplyValidated(installDir, stagingRoot, stagedDir, log);
        }
        catch (Exception ex)
        {
            log($"Core update apply failed unexpectedly: {ex}");
            return false;
        }
    }

    /// <summary>
    /// Settles a Core this start applied (the internal <c>Apply</c> returned true), once Core's <c>OnStartup</c> has
    /// returned or its load has thrown (TASK-164 AC#3). <paramref name="started"/>: the backup is dropped and the new
    /// Core kept. Otherwise <c>start-failed</c> is journalled and the next start restores the backup before Core loads:
    /// the files are loaded now, so they cannot be replaced this session. Nothing applied: nothing to do. Never throws.
    /// </summary>
    internal static void ConfirmStart(string stagingRoot, bool started, Action<string> log)
    {
        try
        {
            var applyDir = Path.Combine(stagingRoot, CoreStagingLayout.ApplyDirName);
            if (!Directory.Exists(applyDir))
                return;
            // The verdict is journalled first: a clean-up that fails (a scanner holding a file) must leave "confirmed",
            // never a copy-done journal the next start would read as an unconfirmed start and roll back.
            File.AppendAllLines(Path.Combine(applyDir, CoreStagingLayout.JournalFileName), new[]
            {
                CoreStagingLayout.JournalLinePrefix +
                (started ? CoreStagingLayout.JournalStepConfirmed : CoreStagingLayout.JournalStepStartFailed),
            });
            if (started)
            {
                TryDeleteDirectory(applyDir);
                log("The updated Core started; the previous version's backup was removed.");
                return;
            }
            log("The updated Core did not start; the previous Core is restored at the next start.");
        }
        catch (Exception ex)
        {
            // Nothing journalled: the next start reads copy-done as unconfirmed and restores the previous Core.
            log($"Could not record the updated Core's start ({ex.Message}); the next start restores the previous Core.");
        }
    }

    /// <summary>Why another same-year Revit, <paramref name="otherRevit"/> (<c>Revit 2026</c>), stops this start from touching
    /// the install directory (TASK-172); null when none does.</summary>
    private static string? DeferralReason(StagingLock? held, string installDir, Func<int?> otherSameYearRevit, string otherRevit)
    {
        if (held is null)
            return $"another {otherRevit} is applying or confirming updates";
        if (otherSameYearRevit() is int pid)
            return $"another {otherRevit} is running (pid {pid})";
        var installedCore = Path.Combine(installDir, CoreStagingLayout.CoreAssemblyFileName);
        try
        {
            using (new FileStream(installedCore, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
        }
        catch (IOException ex) when ((ex.HResult & 0xFFFF) is 32 or 33) // sharing or lock violation
        {
            return $"{CoreStagingLayout.CoreAssemblyFileName} is in use by another process";
        }
        catch (Exception)
        {
            // Missing or read-only: not another Revit. The apply reports and handles it as before.
        }
        return null;
    }

    /// <summary>The id of another running process with this process's executable (the same Revit year), or null.
    /// Another user's process cannot be read and is not counted: it loads its own Core.</summary>
    internal static int? OtherRevitWithThisExecutable()
    {
        using var self = Process.GetCurrentProcess();
        var executable = self.MainModule?.FileName;
        if (executable is null)
            return null;
        var processes = Process.GetProcessesByName(self.ProcessName);
        try
        {
            return OtherWithExecutable(self.Id, executable,
                processes.Select(p => (p.Id, (Func<string?>)(() => p.HasExited ? null : p.MainModule?.FileName))));
        }
        finally
        {
            foreach (var process in processes)
                process.Dispose();
        }
    }

    /// <summary>The first candidate other than <paramref name="selfId"/> whose executable is
    /// <paramref name="executable"/> (case ignored). A candidate whose executable cannot be read (another user's, or
    /// one that just ended) is skipped.</summary>
    internal static int? OtherWithExecutable(int selfId, string executable, IEnumerable<(int Id, Func<string?> Executable)> candidates)
    {
        foreach (var (id, candidateExecutable) in candidates)
        {
            if (id == selfId)
                continue;
            try
            {
                if (string.Equals(candidateExecutable(), executable, StringComparison.OrdinalIgnoreCase))
                    return id;
            }
            catch (Exception)
            {
                // Another user's process, or one that just ended.
            }
        }
        return null;
    }

    /// <summary>Why the staged payload must be quarantined, in the frozen validation order; null when it may be
    /// applied. Reads the staged Core as metadata only, never loading it.</summary>
    private static string? RejectionReason(string installDir, string stagedDir, int revitYear, Version bootstrapVersion)
    {
        var coreDll = Path.Combine(stagedDir, CoreStagingLayout.CoreAssemblyFileName);
        if (!File.Exists(coreDll))
            return "RadKit.Revit.Core.dll is missing from the staged payload";
        if (!CoreStagingLayout.RevitApiReferenceMatchesYear(coreDll, revitYear))
            return $"staged Core does not target Revit {revitYear} (RevitAPI reference mismatch)";

        string? declaredFloor;
        try
        {
            declaredFloor = BootstrapFloor.ReadDeclared(coreDll);
        }
        catch (Exception ex) when (ex is BadImageFormatException or InvalidOperationException or IOException)
        {
            // Quarantined, not left to Apply's catch-all, which would keep it staged to fail at every start.
            return $"the staged Core is not a readable assembly ({ex.Message})";
        }
        return BootstrapFloor.Problem(bootstrapVersion, declaredFloor) ?? NotNewerReason(installDir, coreDll);
    }

    /// <summary>Why the staged Core is not newer than the installed one (TASK-164 AC#2): never a downgrade, never a
    /// reinstall. Read from both assemblies' metadata. No installed Core, or one whose version cannot be read: no
    /// comparison (a repair must still be possible).</summary>
    private static string? NotNewerReason(string installDir, string stagedCoreDll)
    {
        SemVersion? staged;
        try
        {
            if (!SemVersion.TryParse(AssemblyMetadataText.ReadInformationalVersion(stagedCoreDll), out staged) || staged is null)
                return "the staged Core has no readable version";
        }
        catch (Exception ex) when (ex is BadImageFormatException or InvalidOperationException or IOException)
        {
            return $"the staged Core has no readable version ({ex.Message})"; // quarantined, not retried at every start
        }

        var installed = VersionOf(Path.Combine(installDir, CoreStagingLayout.CoreAssemblyFileName));
        return installed is not null && staged <= installed
            ? $"the staged Core {staged} is not newer than the installed Core {installed}"
            : null;
    }

    private static bool ApplyValidated(string installDir, string stagingRoot, string stagedDir, Action<string> log)
    {
        var applyDir = Path.Combine(stagingRoot, CoreStagingLayout.ApplyDirName);
        var backupDir = Path.Combine(applyDir, CoreStagingLayout.BackupDirName);
        var journalPath = Path.Combine(applyDir, CoreStagingLayout.JournalFileName);

        // The payload set, install-dir-relative. The loaded bootstrap itself cannot be replaced.
        var files = Directory.EnumerateFiles(stagedDir, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(stagedDir, f))
            .Where(rel => !string.Equals(Path.GetFileName(rel), BootstrapFileName, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (Directory.EnumerateFiles(stagedDir).Any(f =>
                string.Equals(Path.GetFileName(f), BootstrapFileName, StringComparison.OrdinalIgnoreCase)))
            log("Staged payload contains RadKit.Revit.Bootstrap.dll — skipped (the bootstrap cannot self-update).");

        var stagedOwned = ReadOwnedFiles(Path.Combine(stagedDir, CoreStagingLayout.OwnedFilesManifestName), log);
        var deletions = OwnedFilesToDelete(installDir, stagedOwned, files, log);
        var installedVersion = VersionOf(Path.Combine(installDir, CoreStagingLayout.CoreAssemblyFileName));
        var stagedVersion = VersionOf(Path.Combine(stagedDir, CoreStagingLayout.CoreAssemblyFileName));

        // A folder here outlived an apply that recovery has settled, whose clean-up failed (a scanner holding a file).
        // Its backup is the version before the installed one: reused, a rollback would restore files from two versions
        // back (TASK-263). Its journal is left as recovery found it, so the next start settles it again.
        TryDeleteDirectory(applyDir);
        if (Directory.Exists(applyDir))
        {
            log("Staged core update left for a later start: the previous update's core.apply folder could not be removed.");
            BootstrapStatus.Append(stagingRoot, warning: false, "A RAD·kit Core update is waiting: a file of the previous " +
                "update is still in use (often a virus scanner). Restart Revit to install it.");
            return false;
        }

        try
        {
            Directory.CreateDirectory(applyDir);
            // The deletions are journalled before anything is copied, and backed up with the overwrite set: every path
            // that restores the backup brings them back (TASK-117).
            // The version installed and this Bootstrap are journalled too: recovery keeps a reinstall made since (TASK-262).
            File.WriteAllLines(journalPath, new[] { CoreStagingLayout.JournalLinePrefix + CoreStagingLayout.JournalStepBegin }
                .Concat(stagedVersion is null ? [] : [CoreStagingLayout.JournalAppliedPrefix + stagedVersion])
                .Append(CoreStagingLayout.JournalBootstrapPrefix + Identity)
                .Concat(deletions.Select(name => CoreStagingLayout.JournalDeletePrefix + name)));

            foreach (var rel in files.Concat(deletions))
            {
                var existing = Path.Combine(installDir, rel);
                if (!File.Exists(existing))
                    continue;
                var backupFile = Path.Combine(backupDir, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(backupFile)!);
                File.Copy(existing, backupFile, overwrite: true);
            }
            File.AppendAllLines(journalPath, new[] { CoreStagingLayout.JournalLinePrefix + CoreStagingLayout.JournalStepBackupDone });

            foreach (var rel in files)
            {
                var target = Path.Combine(installDir, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(Path.Combine(stagedDir, rel), target, overwrite: true);
            }
            RecordOwnedFiles(installDir, stagedOwned, files, DeleteDroppedFiles(installDir, deletions, log), log);
            File.AppendAllLines(journalPath, new[] { CoreStagingLayout.JournalLinePrefix + CoreStagingLayout.JournalStepCopyDone });

            // The backup stays until the new Core has started (ConfirmStart).
            TryDeleteDirectory(stagedDir);
            log($"Core update applied ({files.Count} file(s)).");
            BootstrapStatus.Append(stagingRoot, warning: false, installedVersion is null
                ? $"RAD·kit Core {stagedVersion} was installed."
                : $"RAD·kit Core {stagedVersion} was installed, replacing {installedVersion}.");
            return true;
        }
        catch (Exception ex)
        {
            // In-process failure (not a crash): restore immediately so THIS session runs the
            // previous, consistent version.
            log($"Core update apply failed mid-way ({ex.Message}) — restoring the previous version.");
            RestoreBackup(installDir, backupDir, log);
            Quarantine(stagedDir, stagingRoot, $"apply failed: {ex.Message}", log);
            TryDeleteDirectory(applyDir);
            return false;
        }
    }

    /// <summary>
    /// The files the installed Core owned that the staged one drops (TASK-117), by their names on disk: names the installed
    /// owned-file manifest lists and <paramref name="stagedOwned"/> does not, which the payload does not carry and which
    /// are real entries of the install directory. Nothing without both manifests, so an install or a payload from before
    /// the manifest never loses a file. Never the Bootstrap, any <c>.addin</c> or the manifest. A listed name counts only
    /// when it is an entry's own name: Windows resolves <c>RadKit.addin.</c> and 8.3 short names to another file, and the
    /// install directory may be <c>Addins\{year}\</c>, shared with other add-ins.
    /// </summary>
    private static List<string> OwnedFilesToDelete(string installDir, List<string>? stagedOwned, IEnumerable<string> payload, Action<string> log)
    {
        var previous = ReadOwnedFiles(Path.Combine(installDir, CoreStagingLayout.OwnedFilesManifestName), log);
        if (previous is null || stagedOwned is null)
            return new List<string>();

        var onDisk = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            // TryAdd, not ToDictionary: a case-sensitive folder holding two names that differ only in case must not throw
            // and strand the staged Core. The second of them is simply not matched.
            foreach (var file in new DirectoryInfo(installDir).EnumerateFiles())
                onDisk.TryAdd(file.Name, file.Name);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log($"The Core folder cannot be listed now ({ex.Message}); no file is removed by this update.");
            return new List<string>();
        }

        var keep = new HashSet<string>(stagedOwned, StringComparer.OrdinalIgnoreCase)
        {
            BootstrapFileName, AddinManifestFileName, CoreStagingLayout.OwnedFilesManifestName,
        };
        keep.UnionWith(payload);
        return previous
            .Where(name => !keep.Contains(name) && !name.EndsWith(".addin", StringComparison.OrdinalIgnoreCase))
            .Select(name => onDisk.TryGetValue(name, out var real) ? real : null)
            .OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>The bare file names an owned-file manifest lists; null when there is none, or it cannot be read now (then
    /// nothing is deleted: a leftover is harmless, a wrong delete is not).</summary>
    private static List<string>? ReadOwnedFiles(string manifestPath, Action<string> log)
    {
        try
        {
            return File.Exists(manifestPath)
                ? File.ReadAllLines(manifestPath).Select(line => line.Trim()).Where(IsBareFileName).ToList()
                : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log($"The owned-file list {manifestPath} cannot be read now ({ex.Message}); no file is removed by this update.");
            return null;
        }
    }

    private static bool IsBareFileName(string name)
        => name.Length > 0 && !name.EndsWith('.') && !name.EndsWith(' ')
           && string.Equals(Path.GetFileName(name), name, StringComparison.Ordinal)
           && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;

    /// <summary>Deletes the files the new Core dropped, after the overlay and before <c>copy-done</c>, and returns those it
    /// could not delete now (a scanner holding one). Those do not fail the update: <see cref="RecordOwnedFiles"/> keeps them
    /// listed, so the next update deletes them, as the dev deploy does (TASK-112).</summary>
    private static List<string> DeleteDroppedFiles(string installDir, IReadOnlyCollection<string> deletions, Action<string> log)
    {
        var removed = new List<string>();
        var kept = new List<string>();
        foreach (var name in deletions)
        {
            try
            {
                File.Delete(Path.Combine(installDir, name));
                removed.Add(name);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                kept.Add(name);
                log($"Could not remove {name}, which the new Core no longer installs ({ex.Message}); the next update retries it.");
            }
        }
        if (removed.Count > 0)
            log($"Removed {removed.Count} file(s) the new Core no longer installs: {string.Join(", ", removed)}.");
        return kept;
    }

    /// <summary>Writes the installed manifest as the staged one's names that the payload placed, then <paramref name="kept"/>:
    /// it is the next update's previous list, so it may name only files this install placed, whatever the staged copy
    /// says. Nothing to write without a staged manifest (the installed one is then left as it was).</summary>
    private static void RecordOwnedFiles(string installDir, List<string>? stagedOwned, IEnumerable<string> payload,
        IEnumerable<string> kept, Action<string> log)
    {
        if (stagedOwned is null)
            return;
        var placed = new HashSet<string>(payload, StringComparer.OrdinalIgnoreCase);
        try
        {
            File.WriteAllLines(Path.Combine(installDir, CoreStagingLayout.OwnedFilesManifestName),
                stagedOwned.Where(placed.Contains).Concat(kept).Distinct(StringComparer.OrdinalIgnoreCase));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log($"Could not write the installed owned-file list ({ex.Message}); it is the new Core's own.");
        }
    }

    /// <summary>Settles a previous start's apply from its journal. False when the journal cannot be read now: the apply
    /// folder, and its backup, stay for the next start, and nothing is applied at this one.</summary>
    private static bool RecoverInterruptedApply(string installDir, string stagingRoot, Action<string> log)
    {
        var applyDir = Path.Combine(stagingRoot, CoreStagingLayout.ApplyDirName);
        var journalPath = Path.Combine(applyDir, CoreStagingLayout.JournalFileName);
        var backupDir = Path.Combine(applyDir, CoreStagingLayout.BackupDirName);
        if (!Directory.Exists(applyDir))
            return true;

        var lastStep = CoreStagingLayout.JournalStepBegin;
        SemVersion? applied = null;
        string? writer = null;
        try
        {
            var lines = File.Exists(journalPath) ? File.ReadAllLines(journalPath) : [];
            lastStep = ValuesOf(lines, CoreStagingLayout.JournalLinePrefix).LastOrDefault() ?? CoreStagingLayout.JournalStepBegin;
            SemVersion.TryParse(ValuesOf(lines, CoreStagingLayout.JournalAppliedPrefix).FirstOrDefault(), out applied);
            writer = ValuesOf(lines, CoreStagingLayout.JournalBootstrapPrefix).FirstOrDefault();
        }
        catch (Exception ex)
        {
            // Usually a passing lock (antivirus, the indexer). Read as "begin", it would discard the only backup.
            log($"The core-apply journal cannot be read now ({ex.Message}); it is settled at the next start.");
            return false;
        }

        var installedCore = Path.Combine(installDir, CoreStagingLayout.CoreAssemblyFileName);
        var backupCore = Path.Combine(backupDir, CoreStagingLayout.CoreAssemblyFileName);
        switch (lastStep)
        {
            case CoreStagingLayout.JournalStepConfirmed:
                // The updated Core started; only the clean-up failed. Keep it.
                TryDeleteDirectory(applyDir);
                log("Finished the clean-up of a confirmed core update.");
                break;

            case CoreStagingLayout.JournalStepCopyDone:      // the start never confirmed: Revit ended during it
            case CoreStagingLayout.JournalStepStartFailed:  // the updated Core failed to load or to start
                {
                    // After copy-done the installed Core is the one applied, unless RAD·kit was reinstalled since (TASK-262).
                    var installed = VersionOf(installedCore);
                    if (ReinstalledSince(writer, installed, applied))
                    {
                        KeepReinstall(installDir, stagingRoot, applyDir, applied, installed, log);
                        break;
                    }
                    log("The updated Core did not start — previous Core restored before loading.");
                    var previous = VersionOf(backupCore);
                    RestoreBackup(installDir, backupDir, log);
                    // A payload whose delete failed after the copy would otherwise be applied, and fail, at every start.
                    QuarantineLeftover(stagingRoot, "it did not start", log, show: false); // the warning below says so
                    TryDeleteDirectory(applyDir);
                    BootstrapStatus.Append(stagingRoot, warning: true, installed is not null && previous is not null
                        ? $"RAD·kit Core {installed} did not start, so {previous} was restored."
                        : "The updated RAD·kit Core did not start, so the previous Core was restored.");
                    break;
                }

            case CoreStagingLayout.JournalStepBackupDone:
                {
                    // Crash mid-overlay: the installed Core is still the previous one, or already the one being applied, unless
                    // RAD·kit was reinstalled since (TASK-262).
                    var installed = VersionOf(installedCore);
                    if (ReinstalledSince(writer, installed, applied, VersionOf(backupCore)))
                    {
                        KeepReinstall(installDir, stagingRoot, applyDir, applied, installed, log);
                        break;
                    }
                    // The install dir may hold a MIX of versions. Restore the previous version (AC#2) and quarantine the staged
                    // payload for inspection.
                    log("A core update was interrupted mid-apply — restoring the previous version.");
                    RestoreBackup(installDir, backupDir, log);
                    QuarantineLeftover(stagingRoot, "apply was interrupted by a crash", log, show: true);
                    TryDeleteDirectory(applyDir);
                    break;
                }

            default: // "begin" — backup incomplete, install dir untouched (backup is copy-only).
                TryDeleteDirectory(applyDir);
                // The staged payload is intact and re-enters the normal apply below.
                break;
        }
        return true;
    }

    /// <summary>
    /// Whether RAD·kit was reinstalled since the apply that wrote this journal (TASK-262): another Bootstrap reads it (an
    /// update never replaces the Bootstrap; a hand install does), or the installed Core reads as a version the apply could
    /// not have left, <paramref name="couldBe"/>. Without that proof (an older journal, a version that cannot be read) the
    /// apply's own recovery stands.
    /// </summary>
    private static bool ReinstalledSince(string? writer, SemVersion? installed, params SemVersion?[] couldBe)
    {
        var otherBootstrap = writer is not null && !string.Equals(writer, Identity, StringComparison.OrdinalIgnoreCase);
        // Any, not Contains: on C# 14 an array's Contains binds to the span overload, which needs a non-nullable T.
        var versionTheApplyCouldNotLeave = installed is not null && couldBe.All(version => version is not null)
            && !couldBe.Any(installed.Equals);
        return otherBootstrap || versionTheApplyCouldNotLeave;
    }

    /// <summary>Keeps a reinstall made since an apply (TASK-262): the apply's backup is discarded, a payload its delete left
    /// is quarantined rather than applied over the reinstall, and the user is told which Core runs.</summary>
    private static void KeepReinstall(string installDir, string stagingRoot, string applyDir, SemVersion? applied,
        SemVersion? installed, Action<string> log)
    {
        log($"RAD·kit was reinstalled since the update to Core {applied?.ToString() ?? "(unknown)"}: the installed Core "
            + $"{installed?.ToString() ?? "(unreadable)"} in {installDir} is kept, and that update's backup discarded.");
        QuarantineLeftover(stagingRoot, "RAD·kit was reinstalled since", log, show: false); // the line below says so
        TryDeleteDirectory(applyDir);
        BootstrapStatus.Append(stagingRoot, warning: false, applied is not null && installed is not null
            ? $"The update to RAD·kit Core {applied} did not finish, and RAD·kit was reinstalled since: Core {installed} was kept."
            : "A RAD·kit Core update did not finish, and RAD·kit was reinstalled since: the installed Core was kept.");
    }

    /// <summary>Quarantines a staged payload a recovery found left behind, so it is not applied at this start.</summary>
    private static void QuarantineLeftover(string stagingRoot, string reason, Action<string> log, bool show)
    {
        var staged = CoreStagingLayout.StagedCoreDirFor(stagingRoot);
        if (Directory.Exists(staged))
            Quarantine(staged, stagingRoot, reason, log, show);
    }

    /// <summary>The values of the journal lines that start with <paramref name="prefix"/>, in order.</summary>
    private static IEnumerable<string> ValuesOf(IEnumerable<string> lines, string prefix)
        => lines.Where(l => l.StartsWith(prefix, StringComparison.Ordinal)).Select(l => l[prefix.Length..]);

    private static void RestoreBackup(string installDir, string backupDir, Action<string> log)
    {
        if (!Directory.Exists(backupDir))
        {
            log("No backup to restore (nothing was overwritten yet).");
            return;
        }
        foreach (var file in Directory.EnumerateFiles(backupDir, "*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(backupDir, file);
            var target = Path.Combine(installDir, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target, overwrite: true);
        }
        log("Previous Core version restored from backup.");
    }

    /// <summary>Moves the staged payload aside. <paramref name="show"/>: false when the user is already told about the
    /// same Core by another outcome.</summary>
    private static void Quarantine(string stagedDir, string stagingRoot, string reason, Action<string> log, bool show = true)
    {
        var quarantineDir = Path.Combine(
            stagingRoot, CoreStagingLayout.QuarantineDirName, $"core-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(quarantineDir)!);
            Directory.Move(stagedDir, quarantineDir);
        }
        catch (Exception ex)
        {
            log($"Could not quarantine the staged core payload: {ex.Message}");
            TryDeleteDirectory(stagedDir);
        }
        log($"Staged core update REJECTED and quarantined to \"{quarantineDir}\": {reason}. " +
            "Revit starts with the existing Core.");
        if (show)
            BootstrapStatus.Append(stagingRoot, warning: true,
                $"A staged RAD·kit Core update was not installed: {reason}. Revit started with the existing Core.");
    }

    /// <summary>The Core assembly's informational version, read from metadata; null when it is missing or unreadable.</summary>
    private static SemVersion? VersionOf(string coreDll)
    {
        try
        {
            return File.Exists(coreDll) && SemVersion.TryParse(AssemblyMetadataText.ReadInformationalVersion(coreDll), out var version)
                ? version
                : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
        }
        catch
        {
            // best effort — leftovers are re-attempted next start
        }
    }

    /// <summary>Appends one timestamped line to <c>bootstrap.log</c> in the staging root. Never throws.</summary>
    public static Action<string> LogTo(string stagingRoot) => message =>
    {
        try
        {
            Directory.CreateDirectory(stagingRoot);
            File.AppendAllLines(Path.Combine(stagingRoot, CoreStagingLayout.BootstrapLogFileName),
                new[] { $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz} {message}" });
        }
        catch
        {
            // logging must never break startup
        }
    };
}
