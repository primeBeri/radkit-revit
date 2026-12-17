using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Versioning;
using RadKit.Revit.SDK;
using Serilog;
using HumlApi = Huml.Net.HumlSerializer;

namespace RadKit.Revit.Core.Updates;

/// <summary>Outcome of one staged update during startup reconciliation.</summary>
internal enum StagedUpdateOutcome
{
    /// <summary>The staged content was applied into the modules directory.</summary>
    Applied,
    /// <summary>The staged content failed validation and was moved to the quarantine directory.</summary>
    Quarantined,
    /// <summary>An interrupted apply was rolled back to the previously installed version.</summary>
    RolledBack,
    /// <summary>The staged update could not be processed this session (details in the message).</summary>
    Skipped,
}

/// <summary>One reconciliation result, surfaced to the startup log.</summary>
internal sealed record StagedUpdateResult(Guid Guid, StagedUpdateOutcome Outcome, string Message)
{
    /// <summary>
    /// On an <see cref="StagedUpdateOutcome.Applied"/> result from <see cref="UpdateStaging.Reconcile"/>: the
    /// uncommitted apply. Core commits it once the module is Active and its <c>OnRevitStartup</c> has
    /// returned, or rolls it back (TASK-162). Null on every other result.
    /// </summary>
    public UpdateStaging.ApplyTransaction? Pending { get; init; }
}

/// <summary>
/// The shared update-staging mechanism (UP-03, TASK-092) that both the module updater and the
/// core self-update ride on. Layout under the year-scoped staging root
/// (<c>%APPDATA%\RadKit\Revit\{year}\Staging</c>):
/// <list type="bullet">
/// <item><c>{guid}\</c> — one pending module update (extracted, validated content).</item>
/// <item><c>{guid}.journal</c> — apply journal; presence means an apply was in flight.</item>
/// <item><c>{guid}.target</c> — the folder an in-session update was for, kept while it is staged, so a restart applies
/// it there even when that folder's module.huml no longer reads (TASK-265).</item>
/// <item><c>.tmp-*</c> — in-progress extractions, and <c>.tmp-consumed-*</c> cross-volume sources on their way out
/// (TASK-211); leftovers are swept at reconcile.</item>
/// <item><c>{guid:N}.backup-{ms}\</c> — the previous version during an apply; one no journal names is swept at
/// reconcile once a day old (TASK-212).</item>
/// <item><c>quarantine\</c> — content that failed validation or was rolled back, and the Bootstrap's <c>core-*</c>;
/// the 3 newest entries per key are kept (TASK-212).</item>
/// <item><c>module.refused-entries</c> — downloads refused as another module, which the check stops offering
/// (<see cref="RefusedModuleEntries"/>, TASK-289); like Core's <c>core.*</c> records, no sweep may remove it.</item>
/// </list>
/// <para>
/// Crash safety: <see cref="StageFromZip"/> extracts to a <c>.tmp-*</c> directory and only a
/// final atomic rename makes the staged dir visible. <see cref="Reconcile"/> and the in-session
/// updater apply through one journalled <see cref="ApplyTransaction"/> (backup → swap, then commit or
/// roll back), so an interrupted apply is always finished or rolled back at the next start — never a
/// half-written module directory. Cross-volume moves fall back to copy+delete; the staged→target
/// hop then goes through <c>.radkit-incoming-*</c> inside the modules directory (swept at the
/// next reconcile), keeping the final rename same-volume-atomic.
/// </para>
/// <para>
/// Revit-free by design (headless-tested in <c>UpdateStagingTests</c>) — keep every
/// <c>Autodesk.Revit.*</c> / <c>System.Windows.*</c> type out of this file
/// (<c>.claude/rules/testing.md</c>).
/// </para>
/// </summary>
internal sealed partial class UpdateStaging
{
    private const string JournalExtension = ".journal";
    private const string TmpPrefix = ".tmp-";
    private const string IncomingPrefix = ".radkit-incoming-";

    /// <summary>A copied source on its way out (TASK-211). Starts with <see cref="TmpPrefix"/>, so the sweep removes it.</summary>
    private const string ConsumedPrefix = TmpPrefix + "consumed-";
    private const string ModulesConsumedPrefix = ".radkit-consumed-";
    private const string TransientModulesFolderPrefix = ".radkit-"; // the incoming and consumed prefixes share it

    /// <summary>
    /// True for an update's transient folder in the modules directory (<c>.radkit-incoming-*</c>,
    /// <c>.radkit-consumed-*</c>). The reconcile sweeps them, but one can outlive it (a held file, or a reconcile
    /// skipped while another Revit holds the staging lock): the scan and the GUID lookup must never take one for the
    /// module, and it sorts before every module folder (TASK-284).
    /// </summary>
    internal static bool IsTransientModulesFolder(string directory)
        => Path.GetFileName(Path.TrimEndingDirectorySeparator(directory))
            .StartsWith(TransientModulesFolderPrefix, StringComparison.OrdinalIgnoreCase);
    private const string QuarantineDirName = CoreStagingLayout.QuarantineDirName;

    private readonly string _root;
    private readonly int? _runningRevitYear;
    private readonly Versioning.SemVersion _coreVersion;

    /// <param name="stagingRoot">The year-scoped staging root (<see cref="DefaultRootFor"/>).</param>
    /// <param name="runningRevitYear">The running Revit year for the compatibility gate; null = unknown (year checks skipped).</param>
    /// <param name="coreVersion">The installed Core version for the <c>min-core-version</c> gate (<c>CoreVersionInfo.Current</c>).</param>
    public UpdateStaging(string stagingRoot, int? runningRevitYear, Versioning.SemVersion coreVersion)
    {
        _root = Path.GetFullPath(stagingRoot);
        _runningRevitYear = runningRevitYear;
        _coreVersion = coreVersion;
    }

    /// <summary>What one zip may extract to (TASK-264); tests lower it.</summary>
    internal ZipExtractionLimits ExtractionLimits { get; init; } = ZipExtractionLimits.Default;

    private const string UnfinishedApply =
        "an earlier update of this module is not finished; restart Revit to finish it first.";

    /// <summary>
    /// Non-mutating pre-check of the update staged for <paramref name="guid"/> — the same validation
    /// the apply paths run (open journal, manifest, GUID, compatibility gate, entry type). Call it BEFORE
    /// unloading the installed module (TASK-124): a predictable rejection must never cost an unload/rollback.
    /// Leaves the staged content in place (the startup reconciler owns quarantine).
    /// </summary>
    public bool CheckStaged(Guid guid, out string problem)
    {
        var stagedDir = StagedPathFor(guid);
        if (!Directory.Exists(stagedDir))
        {
            problem = "no staged update found.";
            return false;
        }
        if (File.Exists(JournalPathFor(guid)))
        {
            problem = UnfinishedApply;
            return false;
        }

        var manifest = ReadValidManifest(stagedDir, out problem);
        if (manifest is null)
            return false;
        if (manifest.Guid != guid)
        {
            problem = $"staged module.huml declares GUID {manifest.Guid:D}, expected {guid:D}.";
            return false;
        }

        problem = CheckInstallable(stagedDir, manifest) ?? string.Empty;
        return problem.Length == 0;
    }

    /// <summary>Year-scoped default staging root; null year = the legacy un-scoped path.</summary>
    public static string DefaultRootFor(int? revitYear) => CoreStagingLayout.StagingRootFor(revitYear);

    /// <summary>The staging directory a pending update for <paramref name="guid"/> occupies.</summary>
    public string StagedPathFor(Guid guid) => Path.Combine(_root, guid.ToString("D"));

    /// <summary>True when an update for <paramref name="guid"/> is staged and pending.</summary>
    public bool HasStaged(Guid guid) => Directory.Exists(StagedPathFor(guid));

    /// <summary>
    /// Extracts a downloaded module zip into the staging area for <paramref name="expectedGuid"/>,
    /// validating on the way in: every entry must resolve inside the extraction dir (zip-slip
    /// guard via <see cref="PathContainment"/>), the content must contain a parseable, valid
    /// <c>module.huml</c> whose guid matches, and the declared assembly file must exist.
    /// Replaces any previously staged content for the same guid. Throws
    /// <see cref="InvalidOperationException"/> on any validation failure (nothing is staged):
    /// <see cref="ModuleIdentityMismatchException"/> when the zip is another module.
    /// </summary>
    /// <param name="offeredVersion">The version the update was offered as (TASK-166): the payload must be it.</param>
    /// <param name="installedVersion">The installed module's version: the payload must be newer, when this parses.</param>
    public ModuleManifest StageFromZip(
        Guid expectedGuid, Stream zipContent, SemVersion? offeredVersion = null, string? installedVersion = null)
    {
        using var held = LockOrThrow("staged");
        Directory.CreateDirectory(_root);
        var tmp = Path.Combine(
            _root, $"{TmpPrefix}{expectedGuid:N}-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}");

        try
        {
            ExtractZipContained(zipContent, tmp, ExtractionLimits);
            return PromoteTmpToStaged(expectedGuid, tmp, offeredVersion: offeredVersion, installedVersion: installedVersion);
        }
        catch
        {
            TryDeleteDirectory(tmp);
            throw;
        }
    }

    /// <summary>
    /// Install from file (TASK-168): stages a module zip whose GUID is not known in advance. Under the staging lock it
    /// extracts the zip (flat, or with one leading folder), validates the manifest, then classifies it against
    /// <paramref name="installed"/> with <see cref="Loader.ModuleIdentity.ClassifyInstall"/>: an identity clash, or a new
    /// module whose folder in <paramref name="modulesDirectory"/> exists, throws <see cref="InvalidOperationException"/>
    /// with the reason, and nothing is staged. Otherwise it is staged under its own GUID through the same checks as an
    /// update (<see cref="CheckInstallable"/>). A new module is installed by the next start's <see cref="Reconcile"/>;
    /// an update can be applied in session like any other.
    /// </summary>
    /// <param name="refuse">Asked on the validated manifest before the identity checks (TASK-174: a module downloaded
    /// from a source must be the one it was listed as): a reason is thrown as the refusal, and nothing is staged.</param>
    public (ModuleManifest Manifest, Loader.InstallVerdict Verdict) StageFromZipForInstall(
        Stream zipContent, IReadOnlyList<Loader.ModuleRecordState> installed, string modulesDirectory,
        Func<ModuleManifest, string?>? refuse = null)
    {
        using var held = LockOrThrow("staged");
        Directory.CreateDirectory(_root);
        var tmp = Path.Combine(_root, $"{TmpPrefix}install-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}");

        try
        {
            ExtractZipContained(zipContent, tmp, ExtractionLimits);
            var manifest = ReadValidManifest(ResolveContentRoot(tmp), out var problem)
                ?? throw new InvalidOperationException($"The file is not a module RAD·kit can install: {problem}");
            if (refuse?.Invoke(manifest) is { } refusal)
                throw new InvalidOperationException(refusal);
            var verdict = Loader.ModuleIdentity.ClassifyInstall(manifest, installed, modulesDirectory);
            if (verdict.Kind == Loader.InstallKind.Refused)
                throw new InvalidOperationException(verdict.Refusal);
            var fresh = verdict.Kind is Loader.InstallKind.New or Loader.InstallKind.Repair; // a repair installs afresh
            if (fresh && StagedUnderAnotherGuid(manifest) is { } rival)
                throw new InvalidOperationException(
                    $"'{manifest.Id}' cannot be installed: '{rival.Id}' is already staged with GUID {rival.Guid:D}, and two " +
                    "modules cannot share an id. Restart Revit to install the staged one first.");
            return (PromoteTmpToStaged(manifest.Guid, tmp, fresh ? "Install" : "Update"), verdict);
        }
        catch
        {
            TryDeleteDirectory(tmp);
            throw;
        }
    }

    /// <summary>Why a fresh install of <paramref name="guid"/> may not take <paramref name="target"/>, or null when it may:
    /// the folder is absent, or its module.huml exists but does not parse (a repair).</summary>
    private static string? FreshInstallBlocker(string target, Guid guid)
    {
        if (!Directory.Exists(target))
            return null;
        if (!File.Exists(Path.Combine(target, "module.huml")))
            return $"its folder '{target}' exists and holds no module.huml.";
        if (TryReadManifest(target) is { } occupant && occupant.Guid != guid)
            return $"its folder '{target}' holds another module, '{occupant.Id}' (GUID {occupant.Guid:D}).";
        return null;
    }

    /// <summary>A module staged under another GUID with <paramref name="candidate"/>'s id: two new installs of one id
    /// would race at the next start. The caller holds the staging lock.</summary>
    private ModuleManifest? StagedUnderAnotherGuid(ModuleManifest candidate)
    {
        foreach (var dir in Directory.EnumerateDirectories(_root))
        {
            if (!Guid.TryParse(Path.GetFileName(dir), out var guid) || guid == candidate.Guid)
                continue;
            if (TryReadManifest(dir) is { } staged && string.Equals(staged.Id, candidate.Id, StringComparison.OrdinalIgnoreCase))
                return staged;
        }
        return null;
    }

    /// <summary>
    /// Directory-source counterpart of <see cref="StageFromZip"/> — copies
    /// <paramref name="sourceDirectory"/> into the staging area with the same validation.
    /// </summary>
    public ModuleManifest StageFromDirectory(Guid expectedGuid, string sourceDirectory)
    {
        using var held = LockOrThrow("staged");
        Directory.CreateDirectory(_root);
        var tmp = Path.Combine(
            _root, $"{TmpPrefix}{expectedGuid:N}-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}");

        try
        {
            CopyRecursive(sourceDirectory, tmp);
            return PromoteTmpToStaged(expectedGuid, tmp);
        }
        catch
        {
            TryDeleteDirectory(tmp);
            throw;
        }
    }

    /// <summary>
    /// How long staging and an in-session apply wait for another same-year Revit to finish with this staging root
    /// (TASK-172). Tests shorten it.
    /// </summary>
    internal TimeSpan LockWait { get; init; } = DefaultLockWait;

    /// <summary>The production <see cref="LockWait"/>: Revit's main thread waits this long at most.</summary>
    internal static readonly TimeSpan DefaultLockWait = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Takes the cross-process lock on this staging root (TASK-172, <see cref="StagingLock"/>), waiting at most
    /// <paramref name="wait"/>; null when another same-year Revit holds it that long. Release it on this thread.
    /// </summary>
    public StagingLock? TryLock(TimeSpan wait) => StagingLock.TryAcquire(_root, wait);

    /// <summary>The message when another same-year Revit holds the staging lock.</summary>
    internal string LockBusyMessage(string what)
        => $"another Revit {(_runningRevitYear?.ToString() ?? "session")} is applying or settling updates, so the update was " +
            $"not {what}. Try again shortly; if it keeps happening, close the other Revit {(_runningRevitYear?.ToString() ?? "session")}, which may be keeping an " +
            "update it could not confirm.";

    private StagingLock LockOrThrow(string what)
        => TryLock(LockWait) ?? throw new StagingBusyException(LockBusyMessage(what));

    /// <summary>Removes a pending staged update (e.g. after an in-session apply succeeded).</summary>
    public void DiscardStaged(Guid guid)
    {
        TryDeleteDirectory(StagedPathFor(guid));
        TryDeleteFile(RememberedFolderPathFor(guid));
    }

    private const string RememberedFolderExtension = ".target";
    private const int MaxRememberedFolderBytes = 4096; // a path, never more

    private string RememberedFolderPathFor(Guid guid) => RememberedFolderPathIn(_root, guid);

    private static string RememberedFolderPathIn(string root, Guid guid) =>
        Path.Combine(root, guid.ToString("D") + RememberedFolderExtension);

    /// <summary>
    /// Records the folder an in-session update of <paramref name="guid"/> is for, before anything can leave it staged for
    /// the next start (TASK-265). The start-up reconcile finds the folder by the GUID in its module.huml; one that no longer
    /// reads (broken since start-up, in a folder not named after the id) has none, and the update would land beside it.
    /// Best-effort: without the record, the reconcile installs as it did before.
    /// </summary>
    public void RememberInstalledFolder(Guid guid, string folder)
    {
        try
        {
            // Written in place: a torn write reads as a folder that is not the broken module, so it is not used.
            Directory.CreateDirectory(_root);
            File.WriteAllText(RememberedFolderPathFor(guid), Path.GetFullPath(folder));
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Could not record the folder of {Guid}'s update; a restart applies it by its GUID alone", guid);
        }
    }

    /// <summary>
    /// The remembered folder of <paramref name="guid"/>'s update (<see cref="RememberInstalledFolder"/>), when it is still
    /// the module it was: a folder directly in <paramref name="modulesDirectory"/> whose module.huml exists and does not
    /// read. Anything else (another module, no module, outside the modules directory, gone) is not used.
    /// </summary>
    private string? RememberedBrokenFolder(Guid guid, string modulesDirectory)
    {
        try
        {
            var path = RememberedFolderPathFor(guid);
            if (!File.Exists(path) || new FileInfo(path).Length > MaxRememberedFolderBytes)
                return null;
            var folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(File.ReadAllText(path).Trim()));
            var parent = Path.GetDirectoryName(folder);
            var modules = Path.TrimEndingDirectorySeparator(Path.GetFullPath(modulesDirectory));
            if (!string.Equals(parent, modules, StringComparison.OrdinalIgnoreCase) || IsTransientModulesFolder(folder))
                return null;
            var humlPath = Path.Combine(folder, "module.huml");
            if (!File.Exists(humlPath))
                return null;
            // Read first, so a module.huml that is only locked (and throws here, caught below) never counts as broken.
            _ = File.ReadAllText(humlPath);
            return TryReadManifest(folder) is null ? folder : null;
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Could not read the folder recorded for {Guid}'s update; applying it by its GUID alone", guid);
            return null;
        }
    }

    /// <summary>
    /// Applies the staged update for <paramref name="guid"/> into
    /// <paramref name="targetDirectory"/> NOW (in-session, after a clean module unload), keeping
    /// the previous version as a backup until <see cref="ApplyTransaction.Commit"/> or
    /// <see cref="ApplyTransaction.Rollback"/>. Returns null
    /// with a <paramref name="failureMessage"/> when nothing usable is staged (invalid content is
    /// quarantined) — the caller then reloads the existing version. An exception mid-apply leaves
    /// the journal for the next startup's recovery (same crash-safety as the startup path).
    /// </summary>
    public ApplyTransaction? BeginApplyStagedNow(Guid guid, string targetDirectory, out string failureMessage)
    {
        var stagedDir = StagedPathFor(guid);
        if (!Directory.Exists(stagedDir))
        {
            failureMessage = "no staged update found.";
            return null;
        }
        if (File.Exists(JournalPathFor(guid)))
        {
            // Backstop for CheckStaged: Begin would overwrite the journal that records where the earlier
            // apply's backup is.
            failureMessage = UnfinishedApply;
            return null;
        }

        var manifest = ReadValidManifest(stagedDir, out var problem);
        var reason = manifest is null
            ? problem
            : manifest.Guid != guid
                ? $"staged module.huml declares GUID {manifest.Guid:D}, expected {guid:D}."
                : CheckInstallable(stagedDir, manifest);
        if (manifest is null || reason is not null)
        {
            QuarantineDirect(guid, stagedDir, reason!);
            failureMessage = $"staged content failed validation and was quarantined: {reason}";
            return null;
        }

        BeforeApply(guid);
        var transaction = ApplyTransaction.Begin(_root, guid, manifest, targetDirectory, stagedDir);
        failureMessage = string.Empty;
        return transaction;
    }

    /// <summary>Runs just before an in-session apply begins: a seam for tests that make the apply throw (TASK-268).</summary>
    internal Action<Guid> BeforeApply { get; set; } = static _ => { };

    /// <summary>
    /// Undoes, now, an in-session apply whose swap threw (TASK-163), through the journal's own recovery, as the next
    /// start would. <paramref name="message"/> is the recovery's result when it rolled back or could not finish. Call
    /// it under the staging lock.
    /// </summary>
    public InterruptedApplyRecovery RecoverInterruptedApply(Guid guid, out string message)
    {
        message = string.Empty;
        var journalPath = JournalPathFor(guid);
        if (!File.Exists(journalPath))
            return InterruptedApplyRecovery.NothingMoved; // Begin journals before it moves anything
        var results = new List<StagedUpdateResult>();
        RecoverJournal(journalPath, results);
        var last = results.LastOrDefault();
        message = last?.Message ?? string.Empty;
        if (File.Exists(journalPath))
        {
            if (last is null)
                message = "its apply journal could not be recovered";
            return InterruptedApplyRecovery.NotFinished;
        }
        // Restored needs proof: an undo that finished reports nothing (it is only logged).
        return last switch
        {
            null => InterruptedApplyRecovery.Restored,
            { Outcome: StagedUpdateOutcome.RolledBack } => InterruptedApplyRecovery.RolledBack, // the staged copy is quarantined
            _ => InterruptedApplyRecovery.NotRolledBack,
        };
    }

    /// <summary>
    /// The startup pass (call BEFORE the module scan): sweeps crash leftovers, recovers any
    /// interrupted applies from their journals, then applies every pending staged update into
    /// <paramref name="modulesDirectory"/>. Never throws for a single bad update — each failure
    /// becomes a <see cref="StagedUpdateResult"/> and the rest proceed. Last, it sweeps orphaned backups and prunes the
    /// quarantine (TASK-212).
    /// </summary>
    public IReadOnlyList<StagedUpdateResult> Reconcile(string modulesDirectory)
    {
        var results = new List<StagedUpdateResult>();

        SweepLeftovers(modulesDirectory);

        if (!Directory.Exists(_root))
            return results;
        var quarantinedBefore = QuarantineEntries();

        foreach (var journalPath in Directory.EnumerateFiles(_root, "*" + JournalExtension))
            RecoverJournal(journalPath, results);

        foreach (var dir in Directory.EnumerateDirectories(_root))
        {
            if (!Guid.TryParse(Path.GetFileName(dir), out var guid))
                continue; // quarantine/, .tmp-* — not staged modules
            if (File.Exists(JournalPathFor(guid)))
            {
                // Recovery could not finish this module's last apply: a new apply would overwrite the
                // journal that says where the previous version's backup is. Try again next start.
                Log.Warning("Staged update {Guid} waits: its previous apply is not recovered yet", guid);
                continue;
            }
            ApplyStaged(guid, dir, modulesDirectory, results);
        }

        SweepRememberedFolders();

        // Last, so a pending start-up apply's journal still names its backup, and a new quarantine entry counts.
        SweepOrphanedBackups();
        PruneQuarantine(quarantinedBefore);
        return results;
    }

    /// <summary>
    /// Deletes each remembered folder (TASK-265) whose update is no longer staged: applied, quarantined or discarded. A
    /// commit deletes its own (TASK-370), so this is the backstop for one that outlived its update. One whose staged copy is
    /// still here (skipped for a folder in use, or waiting on an unrecovered apply) is kept for the next start's retry.
    /// Best-effort tidying: never fails Reconcile.
    /// </summary>
    private void SweepRememberedFolders()
    {
        try
        {
            foreach (var remembered in Directory.EnumerateFiles(_root, "*" + RememberedFolderExtension))
            {
                if (!Guid.TryParse(Path.GetFileNameWithoutExtension(remembered), out var guid)
                    || !Directory.Exists(StagedPathFor(guid)))
                    TryDeleteFile(remembered);
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Could not tidy the recorded update folders in {StagingRoot}", _root);
        }
    }

    /// <summary>Quarantine entries kept per key (a module's GUID, or <c>core</c>): the evidence of the latest
    /// failures, without a full module copy for every one there ever was (TASK-212).</summary>
    internal const int QuarantineEntriesKept = 3;

    /// <summary>An orphaned backup younger than this is kept: a journal recovery could not read is deleted, and its
    /// backup is then the only copy of the previous version for a day of hand recovery.</summary>
    internal static readonly TimeSpan OrphanedBackupMinimumAge = TimeSpan.FromDays(1);

    // [0-9], never \d: \d matches every Unicode digit, which long.Parse refuses, and Reconcile must not throw.
    private static readonly Regex BackupName =
        new(@"^(?<guid>[0-9a-f]{32})\.backup-(?<ms>[0-9]{1,18})$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex QuarantineEntryName =
        new(@"^(?<key>[0-9a-f]{32}|core)-(?<ms>[0-9]{1,18})$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// Deletes a module backup (<c>{guid:N}.backup-{ms}</c>) whose GUID has no journal: nothing can restore from it.
    /// A failed backup delete at commit or rollback, or a crash in Begin's undo, leaves one (TASK-212). Core's own
    /// backup lives in <c>core.apply\backup</c> and never matches.
    /// </summary>
    private void SweepOrphanedBackups()
    {
        try
        {
            var cutoff = DateTimeOffset.UtcNow - OrphanedBackupMinimumAge;
            foreach (var dir in Directory.EnumerateDirectories(_root, "*.backup-*").ToList())
            {
                var match = BackupName.Match(Path.GetFileName(dir));
                if (!match.Success
                    || File.Exists(JournalPathFor(Guid.ParseExact(match.Groups["guid"].Value, "N")))
                    || UnixMs(match) > cutoff.ToUnixTimeMilliseconds()) // a clock set back errs towards keeping it
                    continue;
                TryDeleteLeftover(dir);
                if (!Directory.Exists(dir))
                    Log.Information("Removed {Backup}: no apply journal named it", dir);
            }
        }
        catch (Exception ex) // best-effort tidying: never fail Reconcile
        {
            Log.Warning(ex, "Could not sweep orphaned backups in {Root}", _root);
        }
    }

    private static long UnixMs(Match match) => long.Parse(match.Groups["ms"].Value, CultureInfo.InvariantCulture);

    private HashSet<string> QuarantineEntries()
    {
        var quarantine = Path.Combine(_root, QuarantineDirName);
        try
        {
            return Directory.Exists(quarantine)
                ? new HashSet<string>(Directory.EnumerateDirectories(quarantine), StringComparer.OrdinalIgnoreCase)
                : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception ex) // best-effort tidying: never fail Reconcile
        {
            Log.Warning(ex, "Could not list {Quarantine}", quarantine);
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// Keeps the <see cref="QuarantineEntriesKept"/> newest <c>quarantine\{key}-{unix ms}</c> entries per key and
    /// deletes the rest; a name that does not parse is left alone (TASK-212). An entry this reconcile made is always
    /// kept and counts towards the limit, whatever its number says: a clock set back (a restored VM snapshot) would
    /// otherwise prune the failure the start-up report has just named.
    /// </summary>
    private void PruneQuarantine(HashSet<string> before)
    {
        var quarantine = Path.Combine(_root, QuarantineDirName);
        try
        {
            if (!Directory.Exists(quarantine))
                return;
            var stale = Directory.EnumerateDirectories(quarantine)
                .Select(dir => (Dir: dir, Match: QuarantineEntryName.Match(Path.GetFileName(dir))))
                .Where(e => e.Match.Success)
                .GroupBy(e => e.Match.Groups["key"].Value, StringComparer.OrdinalIgnoreCase)
                .SelectMany(g =>
                {
                    var made = g.Count(e => !before.Contains(e.Dir));
                    return g.Where(e => before.Contains(e.Dir))
                        .OrderByDescending(e => UnixMs(e.Match))
                        .Skip(Math.Max(0, QuarantineEntriesKept - made));
                })
                .ToList();
            foreach (var (dir, _) in stale)
                TryDeleteLeftover(dir);
        }
        catch (Exception ex) // best-effort tidying: never fail Reconcile
        {
            Log.Warning(ex, "Could not prune {Quarantine}", quarantine);
        }
    }

    // ---------------------------------------------------------------- staging internals

    /// <summary>Extracts a zip into <paramref name="destination"/> within <paramref name="limits"/> (TASK-264); the caller
    /// removes a partial extraction when it throws.</summary>
    private static void ExtractZipContained(Stream zipContent, string destination, ZipExtractionLimits limits)
    {
        Directory.CreateDirectory(destination);
        using var archive = new ZipArchive(zipContent, ZipArchiveMode.Read, leaveOpen: true);
        BoundedZipExtraction.CheckEntryCount(archive, limits);
        long extracted = 0;
        foreach (var entry in archive.Entries)
        {
            if (string.IsNullOrEmpty(entry.Name))
                continue; // directory entry

            // Zip-slip guard: an entry like "..\evil.dll" must never escape the extraction dir.
            var target = PathContainment.ResolveContained(destination, entry.FullName, "staged update entry");
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            extracted = BoundedZipExtraction.ExtractEntry(entry, target, extracted, limits);
        }
    }

    private ModuleManifest PromoteTmpToStaged(Guid expectedGuid, string tmp, string action = "Update",
        SemVersion? offeredVersion = null, string? installedVersion = null)
    {
        var content = ResolveContentRoot(tmp);
        var manifest = ReadValidManifest(content, out var problem);
        if (manifest is null)
            throw new InvalidOperationException($"Staged update content is not a valid module: {problem}");
        if (manifest.Guid != expectedGuid)
            throw new ModuleIdentityMismatchException(expectedGuid, manifest.Guid);
        if (PayloadVersionProblem(manifest, offeredVersion, installedVersion) is { } versionProblem)
            throw new InvalidOperationException($"{action} of '{manifest.Id}' rejected — {versionProblem}");
        if (CheckInstallable(content, manifest) is { } reason)
            throw new InvalidOperationException($"{action} of '{manifest.Id}' {manifest.Version} rejected — {reason}");

        var staged = StagedPathFor(expectedGuid);
        TryDeleteDirectory(staged);
        Directory.Move(content, staged);
        if (content != tmp)
            TryDeleteDirectory(tmp); // now-empty wrapper left by a single-root-folder package
        return manifest;
    }

    /// <summary>
    /// Why a downloaded payload is not the update it was offered as (TASK-166), or null when it is: its module.huml must
    /// declare <paramref name="offered"/>, the version the source listed, and be newer than <paramref name="installed"/>
    /// (a version that does not parse was never offered, so it is not compared). A mislabelled asset would otherwise
    /// install a different, or older, version than the one shown.
    /// </summary>
    private static string? PayloadVersionProblem(ModuleManifest payload, SemVersion? offered, string? installed)
    {
        if (offered is null && installed is null)
            return null;
        if (!SemVersion.TryParse(payload.Version, out var version))
            return $"the downloaded module.huml declares version \"{payload.Version}\", which is not a semantic version.";
        if (offered is not null && version!.CompareTo(offered) != 0)
            return $"it was offered as {offered}, but the downloaded module.huml declares {version}.";
        if (SemVersion.TryParse(installed, out var current) && version!.CompareTo(current) <= 0)
            return $"the downloaded version {version} is not newer than the installed {current}.";
        return null;
    }

    /// <summary>
    /// The directory holding the module content: <paramref name="extracted"/> itself, or — when it
    /// has no <c>module.huml</c>, no files and exactly ONE subdirectory — that subdirectory. Zipping
    /// a module FOLDER (Explorer "Compressed folder", Compress-Archive) produces that one leading
    /// root folder; the core stager tolerates the same shape (RV1-F retest R1, 2026-11-08). Anything
    /// more ambiguous is not guessed at and fails validation as "module.huml is missing".
    /// </summary>
    private static string ResolveContentRoot(string extracted)
    {
        if (File.Exists(Path.Combine(extracted, "module.huml"))
            || Directory.EnumerateFiles(extracted).Any())
            return extracted;

        var subdirectories = Directory.GetDirectories(extracted);
        return subdirectories.Length == 1 ? subdirectories[0] : extracted;
    }

    private static ModuleManifest? ReadValidManifest(string directory, out string problem)
    {
        var humlPath = Path.Combine(directory, "module.huml");
        if (!File.Exists(humlPath))
        {
            problem = "module.huml is missing.";
            return null;
        }

        ModuleManifest manifest;
        try
        {
            manifest = HumlApi.Deserialize<ModuleManifest>(File.ReadAllText(humlPath), ManifestHuml.Options)
                ?? throw new InvalidOperationException("module.huml deserialised to null.");
        }
        catch (Exception ex)
        {
            problem = $"module.huml could not be parsed: {ex.Message}";
            return null;
        }

        IReadOnlyList<string> errors;
        try
        {
            errors = manifest.Validate();
        }
        catch (Exception ex)
        {
            // TASK-215: a manifest shape Validate does not expect must become this update's reason (quarantined at
            // start-up, refused in session), never an exception out of Reconcile that leaves the other updates
            // unconfirmed and this one staged to fail again.
            problem = $"module.huml could not be validated: {ex.Message}";
            return null;
        }
        if (errors.Count > 0)
        {
            problem = "module.huml is invalid: " + string.Join(" ", errors);
            return null;
        }

        if (!File.Exists(Path.Combine(directory, manifest.Assembly)))
        {
            problem = $"declared assembly '{manifest.Assembly}' is not present in the staged content.";
            return null;
        }

        problem = string.Empty;
        return manifest;
    }

    /// <summary>
    /// The PREDICTABLE load failures, checked on the staged files before anything is unloaded or
    /// swapped (TASK-124): the load-time compatibility gate (same rules as
    /// <c>ModuleLoader.LoadModule</c>: <c>min-core-version</c>, <c>min/max-revit-version</c>; an unknown
    /// running year skips the year checks), the RevitAPI and RadKit.Revit.SDK the assembly was built against, and the declared entry type,
    /// all found in the assembly's metadata without loading it. Returns the reason, or null when the update can be installed.
    /// </summary>
    private string? CheckInstallable(string directory, ModuleManifest manifest)
    {
        var gate = Loader.ModuleCompatibilityGate.Check(manifest, _runningRevitYear, _coreVersion);
        if (gate.Count > 0)
            return "not compatible with this installation: " + string.Join(" ", gate);

        // The RevitAPI the assembly was built against (TASK-127), checked here too (TASK-168 AC#2): a wrong-year
        // build is refused before staging or any unload, not only when the module loads. A manifest-supplied path
        // resolves through the shared guard (.claude/rules/loader-gate.md).
        string assembly;
        try
        {
            assembly = PathContainment.ResolveContained(directory, manifest.Assembly, "assembly");
        }
        catch (InvalidOperationException ex)
        {
            return ex.Message;
        }
        // ...and the RadKit.Revit.SDK it was built on (TASK-125): one newer than Core's would not bind at load.
        if (Loader.ModuleCompatibilityGate.CheckAssemblyReferences(
                assembly, _runningRevitYear, Loader.ModuleCompatibilityGate.LoadedSdkVersion) is { } reference)
            return reference;

        return EntryTypeProblem(assembly, manifest.EntryType);
    }

    /// <summary>
    /// Confirms <paramref name="entryType"/> is defined in the assembly by reading its type table with
    /// <see cref="System.Reflection.Metadata"/> — no assembly load, so nothing is locked or pinned.
    /// Nested types use the CLR '+' form, matching <c>Assembly.GetType</c>.
    /// </summary>
    private static string? EntryTypeProblem(string assemblyPath, string entryType)
    {
        var fileName = Path.GetFileName(assemblyPath);
        try
        {
            using var stream = File.OpenRead(assemblyPath);
            using var pe = new System.Reflection.PortableExecutable.PEReader(stream);
            if (!pe.HasMetadata)
                return $"'{fileName}' is not a .NET assembly.";

            var metadata = System.Reflection.Metadata.PEReaderExtensions.GetMetadataReader(pe);
            foreach (var handle in metadata.TypeDefinitions)
            {
                if (FullTypeName(metadata, handle) == entryType)
                    return null;
            }
            return $"entry-type '{entryType}' is not defined in '{fileName}'.";
        }
        catch (Exception ex) when (ex is BadImageFormatException or InvalidOperationException or IOException)
        {
            return $"'{fileName}' is not a readable .NET assembly ({ex.Message}).";
        }
    }

    private static string FullTypeName(System.Reflection.Metadata.MetadataReader metadata,
        System.Reflection.Metadata.TypeDefinitionHandle handle)
    {
        var type = metadata.GetTypeDefinition(handle);
        var name = metadata.GetString(type.Name);
        var declaring = type.GetDeclaringType();
        if (!declaring.IsNil)
            return FullTypeName(metadata, declaring) + "+" + name;
        var ns = metadata.GetString(type.Namespace);
        return ns.Length == 0 ? name : ns + "." + name;
    }

    // ---------------------------------------------------------------- reconcile internals

    private void SweepLeftovers(string modulesDirectory)
    {
        if (Directory.Exists(_root))
        {
            foreach (var tmp in Directory.EnumerateDirectories(_root, TmpPrefix + "*"))
                TryDeleteLeftover(tmp);
        }

        if (Directory.Exists(modulesDirectory))
        {
            // Cross-volume incoming hop leftovers: these can contain a module.huml and must never
            // survive into the module scan (they would load as a duplicate module).
            foreach (var incoming in Directory.EnumerateDirectories(modulesDirectory, IncomingPrefix + "*"))
                TryDeleteLeftover(incoming);
            foreach (var consumed in Directory.EnumerateDirectories(modulesDirectory, ModulesConsumedPrefix + "*"))
                TryDeleteLeftover(consumed);
        }
    }

    private void ApplyStaged(Guid guid, string stagedDir, string modulesDirectory, List<StagedUpdateResult> results)
    {
        var manifest = ReadValidManifest(stagedDir, out var problem);
        if (manifest is null)
        {
            Quarantine(guid, stagedDir, manifest: null, problem, results);
            return;
        }
        if (manifest.Guid != guid)
        {
            Quarantine(guid, stagedDir, manifest,
                $"staged directory is named {guid:D} but module.huml declares {manifest.Guid:D}.", results);
            return;
        }
        // TASK-124: never let the startup reconciler replace a working module with one that cannot
        // load here (it was staged by an older Core, or Core/Revit changed since). The start-up
        // rollback (TASK-162) is for failures nobody can predict, not for these.
        if (CheckInstallable(stagedDir, manifest) is { } incompatibility)
        {
            Quarantine(guid, stagedDir, manifest, incompatibility, results);
            return;
        }

        string target;
        string? installedDir;
        try
        {
            // A module whose module.huml broke since its update was staged shows no GUID: the folder the update was for
            // (TASK-265), when it is still that broken module.
            installedDir = FindInstalledDirectoryByGuid(modulesDirectory, guid) ?? RememberedBrokenFolder(guid, modulesDirectory);
            target = installedDir
                // Fresh install: the id is path-safe (Validate() enforces it), and containment is
                // enforced anyway — manifest-supplied segments always resolve through the shared
                // guard (.claude/rules/loader-gate.md).
                ?? PathContainment.ResolveContained(modulesDirectory, manifest.Id, "module install directory");
        }
        catch (Exception ex)
        {
            Quarantine(guid, stagedDir, manifest, $"could not resolve the install directory: {ex.Message}", results);
            return;
        }

        // A fresh install never replaces another module, or a folder that is not a module (TASK-168): its folder may
        // have been taken since it was staged, and a replaced folder becomes the backup the commit deletes. A folder
        // whose module.huml exists but does not parse is replaced (kept as the backup), so a broken module is repaired.
        if (installedDir is null && FreshInstallBlocker(target, guid) is { } blocker)
        {
            Quarantine(guid, stagedDir, manifest, blocker, results);
            return;
        }

        ApplyTransaction transaction;
        try
        {
            transaction = ApplyTransaction.Begin(_root, guid, manifest, target, stagedDir);
        }
        catch (Exception ex)
        {
            // Past the first step the journal stays: the next startup's recovery finishes or rolls back. A folder that
            // could not be moved aside (ModuleFolderInUseException) left none; the staged copy is retried next start.
            Log.Warning(ex, "Staged update for {Guid} could not be applied this session", guid);
            results.Add(new StagedUpdateResult(guid, StagedUpdateOutcome.Skipped,
                $"The update of '{manifest.Id}' to {manifest.Version} could not be applied ({ex.Message}); "
                + "the next start retries it or rolls it back."));
            return;
        }

        // Not committed here (TASK-162): Core commits once the module is Active and OnRevitStartup has
        // returned, or rolls back. Left uncommitted, the next start rolls it back.
        var message = $"{transaction.Description} was applied; it is kept once the module has started.";
        results.Add(new StagedUpdateResult(guid, StagedUpdateOutcome.Applied, message) { Pending = transaction });
    }

    private void Quarantine(
        Guid guid, string stagedDir, ModuleManifest? manifest, string reason, List<StagedUpdateResult> results)
    {
        var quarantineDir = QuarantineDirect(guid, stagedDir, reason);
        var which = manifest is null ? $" {guid:D}" : $" of '{manifest.Id}' {manifest.Version}";
        results.Add(new StagedUpdateResult(guid, StagedUpdateOutcome.Quarantined,
            $"The staged update{which} failed validation and was quarantined to \"{quarantineDir}\": {reason}"));
    }

    /// <summary>Moves rejected staged content to the quarantine dir and drops any journal for it.</summary>
    private string QuarantineDirect(Guid guid, string stagedDir, string reason)
    {
        var quarantineDir = NewQuarantineDir(_root, guid);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(quarantineDir)!);
            MoveDirectory(stagedDir, quarantineDir);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Could not quarantine staged update {Guid}", guid);
        }

        // A journal for this guid (from an earlier interrupted apply of now-invalid content)
        // must not keep resurrecting — drop it with the content.
        TryDeleteFile(JournalPathFor(guid));

        Log.Warning("Staged update {Guid} quarantined to {QuarantineDir}: {Reason}", guid, quarantineDir, reason);
        return quarantineDir;
    }

    /// <summary>An installed module's manifest, or null when it is missing or unparseable (no validation).</summary>
    internal static ModuleManifest? TryReadManifest(string directory)
    {
        var humlPath = Path.Combine(directory, "module.huml");
        if (!File.Exists(humlPath))
            return null;
        try
        {
            return HumlApi.Deserialize<ModuleManifest>(File.ReadAllText(humlPath), ManifestHuml.Options);
        }
        catch
        {
            return null; // unparseable installed manifest — not a match candidate
        }
    }

    private static string? FindInstalledDirectoryByGuid(string modulesDirectory, Guid guid)
    {
        if (!Directory.Exists(modulesDirectory))
            return null;
        return Directory.EnumerateDirectories(modulesDirectory)
            .FirstOrDefault(dir => !IsTransientModulesFolder(dir) && TryReadManifest(dir)?.Guid == guid);
    }

    // ---------------------------------------------------------------- journal protocol

    private string JournalPathFor(Guid guid) => JournalPathFor(_root, guid);

    // The staging-root layout: recovery finds a journal only at this path, so every apply must write it here.
    private static string JournalPathFor(string root, Guid guid) => Path.Combine(root, guid.ToString("D") + JournalExtension);

    /// <summary>A fresh <c>quarantine\{guid:N}-{ts}</c> directory for rejected or rolled-back content.</summary>
    private static string NewQuarantineDir(string root, Guid guid)
        => Path.Combine(root, QuarantineDirName, $"{guid:N}-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}");

    private void RecoverJournal(string journalPath, List<StagedUpdateResult> results)
    {
        if (ReadJournal(journalPath, out var lastStep) is not { } journal)
            return;

        switch (lastStep)
        {
            case StepCommitted:
                // Crashed while committing — only the cleanup remained.
                results.Add(FinishInterruptedCommit(journal));
                break;

            case StepRollingBack:
            case StepNewQuarantined:
                var newAlreadyQuarantined = lastStep == StepNewQuarantined;
                if (Directory.Exists(journal.Staged))
                {
                    // An interrupted undo of an unfinished swap (only an undo leaves staged content behind).
                    UndoInterruptedSwap(journal, newAlreadyQuarantined, results);
                    break;
                }
                results.Add(RollBackApply(journal, _root, newAlreadyQuarantined,
                    "Revit stopped while it was being rolled back"));
                break;

            case StepSwapDone:
                if (journal.HadPrevious is null)
                {
                    // Written before TASK-162, when swap-done meant the update was kept: finish the cleanup.
                    results.Add(FinishInterruptedCommit(journal));
                    break;
                }
                // Never confirmed: Revit stopped between the swap and the module's start, perhaps because of
                // the new version. Restore the previous one (owner decision, 2026-12-08).
                results.Add(RollBackApply(journal, _root,
                    newAlreadyQuarantined: false, "Revit stopped before the update was confirmed"));
                break;

            case StepBackupDone:
                RecoverAfterBackup(journal, results);
                break;

            default: // StepBegin — crashed before/inside the backup move, or its later steps never reached the disk.
                if ((!Directory.Exists(journal.Target) && Directory.Exists(journal.Backup)) || !Directory.Exists(journal.Staged))
                {
                    // The backup move completed (an atomic rename), or the swap even consumed the staged
                    // content, but the step lines were lost: recover from what the disk shows.
                    RecoverAfterBackup(journal, results);
                }
                else
                {
                    // Target intact: a partial backup copy is disposable; retry the apply from
                    // scratch (the staged dir is still present and re-enters the apply loop).
                    TryDeleteDirectory(journal.Backup);
                    TryDeleteFile(journalPath);
                }
                break;
        }
    }

    /// <summary>The cleanup of an apply that was already kept, finished after Revit stopped during it.</summary>
    private static StagedUpdateResult FinishInterruptedCommit(JournalRecord journal)
    {
        FinishCommit(journal);
        return new StagedUpdateResult(journal.Guid, StagedUpdateOutcome.Applied,
            $"{Describe(journal)} was completed (Revit stopped during its clean-up).");
    }

    /// <summary>
    /// Crashed inside the swap. Staged content still present: undo the swap and let the apply loop apply
    /// the update again, pending like any other. Staged content consumed: the swap finished but its step
    /// line was lost, so recover as swap-done.
    /// </summary>
    private void RecoverAfterBackup(JournalRecord journal, List<StagedUpdateResult> results)
    {
        if (Directory.Exists(journal.Staged))
        {
            UndoInterruptedSwap(journal, newAlreadyQuarantined: false, results);
            return;
        }

        if (Directory.Exists(journal.Target) && journal.HadPrevious is null)
        {
            // Legacy journal: the swap completed, only the cleanup remained.
            results.Add(FinishInterruptedCommit(journal));
            return;
        }

        results.Add(RollBackApply(journal, _root,
            newAlreadyQuarantined: false, "Revit stopped before the update was confirmed"));
    }

    /// <summary>
    /// Undoes a swap that never finished, through the journalled rollback procedure: a half-written
    /// target is quarantined (never merged), the previous version restored, and a target restored by an
    /// earlier, interrupted undo is recognised and kept. The still-staged update then re-enters the apply
    /// loop and gives this module's one result, so the undo itself is only logged unless it has to retry.
    /// </summary>
    private void UndoInterruptedSwap(JournalRecord journal, bool newAlreadyQuarantined, List<StagedUpdateResult> results)
    {
        var undone = RollBackApply(journal, _root, newAlreadyQuarantined,
            "an interrupted swap was undone before the staged update is applied again");
        if (File.Exists(journal.Path))
            results.Add(undone); // not finished: the staged update waits (see Reconcile)
        else
            Log.Information("Staged update {Guid}: {Message}", journal.Guid, undone.Message);
    }

    // ---------------------------------------------------------------- filesystem primitives

    /// <summary>
    /// True when <see cref="Directory.Move"/> failed because the two paths are on different volumes. Any
    /// other <see cref="IOException"/> (a file open in another program) is a real failure: copying and then
    /// deleting would remove the source's files up to the locked one before failing.
    /// </summary>
    internal static bool AcrossVolumes(IOException ex, string source, string destination)
        => ex.HResult == unchecked((int)0x80070011) // ERROR_NOT_SAME_DEVICE (a mounted folder)
           || !string.Equals(Path.GetPathRoot(Path.GetFullPath(source)), Path.GetPathRoot(Path.GetFullPath(destination)),
               StringComparison.OrdinalIgnoreCase);

    /// <summary>Move with cross-volume fallback (copy + consume the source). Its one cross-volume source is a module
    /// folder being quarantined; the staged-to-quarantine move stays inside the staging root.</summary>
    private static void MoveDirectory(string source, string destination)
    {
        try
        {
            Directory.Move(source, destination);
        }
        catch (IOException ex) when (AcrossVolumes(ex, source, destination))
        {
            CopyOutOfModulesDirectory(source, destination);
        }
    }

    /// <summary>The cross-volume branch of <see cref="MoveDirectory"/> for a module folder (a quarantine); internal so
    /// tests reach it on one volume. A failure leaves the source whole and removes the copy, so a retry at every start
    /// never piles up copies.</summary>
    internal static void CopyOutOfModulesDirectory(string source, string destination)
    {
        try
        {
            CopyRecursive(source, destination);
            ConsumeModuleFolder(source);
        }
        catch
        {
            TryDeleteDirectory(destination);
            throw;
        }
    }

    /// <summary>Deletes a module folder whose content was copied out across volumes, through
    /// <see cref="DeleteConsumed"/> with a <c>.radkit-consumed-*</c> name the reconcile sweeps (TASK-284).</summary>
    internal static void ConsumeModuleFolder(string directory) => DeleteConsumed(directory, ModulesConsumedPrefix);

    /// <summary>
    /// Moves staged content to its target inside the modules directory. Cross-volume, the copy
    /// goes through an <c>.radkit-incoming-*</c> sibling first so the final hop into the scanned
    /// name is a same-volume atomic rename (a crash leaves only the swept-at-startup incoming dir).
    /// </summary>
    private static void MoveIntoModulesDirectory(string stagedDir, string target, Guid guid)
    {
        try
        {
            Directory.Move(stagedDir, target);
        }
        catch (IOException ex) when (AcrossVolumes(ex, stagedDir, target))
        {
            CopyIntoModulesDirectory(stagedDir, target, guid);
        }
    }

    /// <summary>The cross-volume branch of <see cref="MoveIntoModulesDirectory"/>; internal so tests reach it on one volume.
    /// The copied source is then deleted through <see cref="DeleteConsumed"/>.</summary>
    internal static void CopyIntoModulesDirectory(string source, string target, Guid guid)
    {
        var incoming = Path.Combine(Path.GetDirectoryName(target)!, IncomingPrefix + guid.ToString("N"));
        try
        {
            CopyRecursive(source, incoming);
            Directory.Move(incoming, target);
        }
        catch
        {
            TryDeleteDirectory(incoming);
            throw;
        }
        DeleteConsumed(source, ConsumedPrefix);
    }

    /// <summary>
    /// Deletes a source whose content is now in place (TASK-211, TASK-284). It is first renamed to a sibling named
    /// <paramref name="consumedPrefix"/> plus a new GUID (<c>.tmp-consumed-*</c> in the staging root,
    /// <c>.radkit-consumed-*</c> in the modules directory), an atomic rename on its own volume, so a delete that stops
    /// part-way (Revit dying, a file that cannot be removed) never leaves a half-deleted folder under a staged or
    /// module name for the next start to apply or load; <see cref="SweepLeftovers"/> removes the leftover. A rename that fails (a file in it is open) throws before
    /// anything is deleted, so the source stays whole for the caller's undo.
    /// </summary>
    private static void DeleteConsumed(string source, string consumedPrefix)
    {
        source = Path.TrimEndingDirectorySeparator(source);
        var consumed = Path.Combine(Path.GetDirectoryName(source)!, consumedPrefix + Guid.NewGuid().ToString("N"));
        // A virus scanner or indexer can hold a file for a moment; the copy is done, so a short wait is cheap.
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                Directory.Move(source, consumed);
                break;
            }
            catch (IOException) when (attempt < ConsumeRenameAttempts)
            {
                Thread.Sleep(ConsumeRenameRetryDelay);
            }
        }
        TryDeleteDirectory(consumed);
    }

    private const int ConsumeRenameAttempts = 3;
    private static readonly TimeSpan ConsumeRenameRetryDelay = TimeSpan.FromMilliseconds(100);

    /// <summary>
    /// Deletes a swept leftover, clearing read-only attributes if the first attempt is refused: <see cref="File.Copy"/>
    /// keeps them, so a module copied from a read-only workspace would otherwise leave its leftover for ever.
    /// </summary>
    internal static void TryDeleteLeftover(string path)
    {
        TryDeleteDirectory(path);
        if (!Directory.Exists(path))
            return;
        try
        {
            foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
            {
                var attributes = File.GetAttributes(file);
                if ((attributes & FileAttributes.ReadOnly) != 0) // a file held open fails for another reason: leave it
                    File.SetAttributes(file, attributes & ~FileAttributes.ReadOnly);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warning(ex, "Could not clear read-only files in {Path}", path);
            return;
        }
        TryDeleteDirectory(path);
    }

    private static void CopyRecursive(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(source, file);
            var dest = Path.Combine(destination, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            File.Copy(file, dest, overwrite: true);
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Could not delete directory {Path}", path);
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Could not delete file {Path}", path);
        }
    }
}

/// <summary>How <see cref="UpdateStaging.RecoverInterruptedApply"/> left an in-session apply whose swap threw (TASK-163).</summary>
internal enum InterruptedApplyRecovery
{
    /// <summary>No journal: nothing was moved, the installed version is untouched and the update stays staged.</summary>
    NothingMoved,
    /// <summary>The previous version was restored and the update stays staged.</summary>
    Restored,
    /// <summary>The previous version was restored; the swap had consumed the staged content, which is quarantined.</summary>
    RolledBack,
    /// <summary>The recovery could not finish: its journal stays for the next start, and the disk may hold either version.</summary>
    NotFinished,
    /// <summary>The recovery ended without restoring the previous version (its backup was missing): the installed content,
    /// perhaps the new version, was kept and no journal is left.</summary>
    NotRolledBack,
}

/// <summary>
/// The downloaded module.huml declares another module's GUID than the installed one of the offered id (TASK-173): a
/// GitHub entry carries no GUID, so this is the first point the conflict can be seen. Nothing was staged.
/// </summary>
internal sealed class ModuleIdentityMismatchException(Guid expected, Guid declared)
    : InvalidOperationException($"Staged update guid mismatch: expected {expected:D}, module.huml declares {declared:D}.")
{
    /// <summary>The installed module's GUID: the one the download should have declared.</summary>
    public Guid Expected { get; } = expected;

    /// <summary>The GUID the downloaded module.huml declares.</summary>
    public Guid Declared { get; } = declared;
}

/// <summary>Another same-year Revit holds the staging lock, so nothing was staged (TASK-172). A batch stops at the first
/// one: every later item would wait as long and be refused too.</summary>
internal sealed class StagingBusyException(string message) : IOException(message);

/// <summary>
/// The installed module's folder could not be moved aside, so nothing was swapped and the update stays staged for the
/// next start (TASK-159): typically a file in it is held open. No journal is left.
/// </summary>
internal sealed class ModuleFolderInUseException(string message, Exception inner) : IOException(message, inner);
