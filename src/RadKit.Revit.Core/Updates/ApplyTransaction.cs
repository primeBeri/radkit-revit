using System;
using System.IO;
using RadKit.Revit.SDK;
using Serilog;

namespace RadKit.Revit.Core.Updates;

internal sealed partial class UpdateStaging
{
    // Journal step lines, in the order an apply writes them. A transaction ends either
    // "committed" (cleanup only) or "rolling-back" → "new-quarantined" (restore the previous version).
    private const string StepBegin = "begin";
    private const string StepBackupDone = "backup-done";
    private const string StepSwapDone = "swap-done";
    private const string StepCommitted = "committed";
    private const string StepRollingBack = "rolling-back";
    private const string StepNewQuarantined = "new-quarantined";

    /// <summary>
    /// One apply of a staged module update (TASK-162): journal → backup → swap, then exactly one of
    /// <see cref="Commit"/> (the new version is Active and its OnRevitStartup returned: drop the backup) or <see cref="Rollback"/>
    /// (it did not: quarantine the new content, restore the previous version). The in-session updater
    /// and the startup reconciler both apply through it. Every step is journalled before it is acted on,
    /// so a crash at any point is finished by <c>RecoverJournal</c> at the next start.
    /// </summary>
    public sealed class ApplyTransaction
    {
        private readonly JournalRecord _journal;
        private readonly string _root;

        private ApplyTransaction(JournalRecord journal, string root)
        {
            _journal = journal;
            _root = root;
        }

        public Guid Guid => _journal.Guid;
        public string ModuleId => _journal.ModuleId;
        /// <summary>The module directory the update was swapped into.</summary>
        public string TargetDirectory => _journal.Target;
        /// <summary>The version this update replaced; null for a fresh install (or an unreadable installed manifest).</summary>
        public string? FromVersion => _journal.FromVersion;
        public string ToVersion => _journal.ToVersion ?? string.Empty; // always set by Begin
        /// <summary>"The update of 'x' from 1.0.0 to 1.1.0", for result messages.</summary>
        internal string Description => Describe(_journal);

        /// <summary>
        /// Swaps <paramref name="stagedDir"/> into <paramref name="targetDir"/>, keeping any installed
        /// version as a backup in the staging root. Throws on an I/O failure, leaving the journal for the
        /// next start's recovery; except when the installed version cannot be moved aside (a file in it is held
        /// open): nothing has changed then, so the journal is removed and <see cref="ModuleFolderInUseException"/>
        /// is thrown, the update staying staged (TASK-159).
        /// </summary>
        internal static ApplyTransaction Begin(
            string root, Guid guid, ModuleManifest manifest, string targetDir, string stagedDir)
        {
            var hadPrevious = Directory.Exists(targetDir);
            var journal = new JournalRecord(
                Path: JournalPathFor(root, guid),
                Guid: guid,
                ModuleId: manifest.Id,
                Target: targetDir,
                Backup: Path.Combine(root, $"{guid:N}.backup-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}"),
                Staged: stagedDir,
                HadPrevious: hadPrevious,
                FromVersion: hadPrevious ? TryReadManifest(targetDir)?.Version : null,
                ToVersion: manifest.Version);

            WriteJournal(journal);
            if (hadPrevious)
            {
                try
                {
                    // Same volume: one atomic rename. Across volumes: a full copy, and the source is deleted
                    // only after backup-done. Copy-then-delete before the step line would let a crash leave a
                    // half-deleted target beside a complete backup, journalled "begin", which recovery reads
                    // as "target intact" and so discards the backup.
                    try { Directory.Move(targetDir, journal.Backup); }
                    catch (IOException ex) when (AcrossVolumes(ex, targetDir, journal.Backup)) { CopyRecursive(targetDir, journal.Backup); }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // The rename is atomic and a copy leaves its source alone: the installed version is intact.
                    TryDeleteDirectory(journal.Backup); // a partial cross-volume copy
                    TryDeleteFile(journal.Path);
                    throw new ModuleFolderInUseException(
                        $"its folder could not be moved aside, perhaps because a file in it is open ({ex.Message.TrimEnd('.')})", ex);
                }
            }
            AppendStep(journal.Path, StepBackupDone);
            if (Directory.Exists(targetDir))
            {
                // The cross-volume source: renamed to .radkit-consumed-* before it is deleted, so a crash here never
                // leaves a half-deleted module under its name (backup-done recovery restores the backup).
                try
                {
                    ConsumeModuleFolder(targetDir);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // The rename failed, so nothing was deleted: undo the copy as the same-volume rename's failure
                    // would. The journal goes first: a crash after it leaves an orphaned backup, never a journal
                    // whose recovery would quarantine the intact installed version.
                    TryDeleteFile(journal.Path);
                    if (!File.Exists(journal.Path))
                        TryDeleteDirectory(journal.Backup); // a surviving journal needs the whole backup to restore
                    throw new ModuleFolderInUseException(
                        $"its folder could not be moved aside, perhaps because a file in it is open ({ex.Message.TrimEnd('.')})", ex);
                }
            }
            MoveIntoModulesDirectory(stagedDir, targetDir, guid);
            AppendStep(journal.Path, StepSwapDone);

            return new ApplyTransaction(journal, root);
        }

        /// <summary>The new version is confirmed: drop the previous version's backup and the journal, and the update's
        /// remembered folder once nothing of it is staged (TASK-370; the start-up sweep is the backstop).</summary>
        public StagedUpdateResult Commit()
        {
            try
            {
                // Written first: once it is, recovery only finishes the cleanup, so a half-deleted backup
                // is never mistaken for a restorable previous version.
                AppendStep(_journal.Path, StepCommitted);
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Update of {ModuleId} could not be committed; the next start restores the previous version",
                    ModuleId);
                return new StagedUpdateResult(Guid, StagedUpdateOutcome.Skipped,
                    $"{Describe(_journal)} is in place, but it could not be committed ({ex.Message}); "
                    + "the next start restores the previous version.");
            }

            FinishCommit(_journal);
            if (!Directory.Exists(Path.Combine(_root, Guid.ToString("D"))))
                TryDeleteFile(RememberedFolderPathIn(_root, Guid));
            return new StagedUpdateResult(Guid, StagedUpdateOutcome.Applied, $"{Describe(_journal)} was applied.");
        }

        /// <summary>
        /// The new version failed (<paramref name="reason"/>): move it to quarantine (never delete the
        /// evidence) and restore the previous version, or leave no module for a fresh install.
        /// </summary>
        public StagedUpdateResult Rollback(string reason)
        {
            Log.Warning("Rolling back {Update}: {Reason}", Describe(_journal), reason);
            return RollBackApply(_journal, _root, newAlreadyQuarantined: false, reason);
        }
    }

    /// <summary>The header of an apply journal. <see cref="HadPrevious"/> is null in a journal written before TASK-162.</summary>
    private sealed record JournalRecord(
        string Path, Guid Guid, string ModuleId, string Target, string Backup, string Staged,
        bool? HadPrevious, string? FromVersion, string? ToVersion);

    private static string Describe(JournalRecord journal) =>
        (journal.FromVersion, journal.ToVersion) switch
        {
            ({ } from, { } to) => $"The update of '{journal.ModuleId}' from {from} to {to}",
            (null, { } to) when journal.HadPrevious == false => $"The install of '{journal.ModuleId}' {to}",
            (_, { } to) => $"The update of '{journal.ModuleId}' to {to}",
            _ => $"The update of '{journal.ModuleId}'",
        };

    private static void FinishCommit(JournalRecord journal)
    {
        TryDeleteDirectory(journal.Backup);
        TryDeleteFile(journal.Path);
    }

    /// <summary>
    /// The rollback procedure, shared by <see cref="ApplyTransaction.Rollback"/> and the recovery of an
    /// interrupted rollback. Journals <c>rolling-back</c>, moves the new content to quarantine, journals
    /// <c>new-quarantined</c>, then restores the backup. After <c>new-quarantined</c> a target that exists is
    /// the restored previous version (the restore ends in an atomic rename), so it is kept. Any failure
    /// leaves the journal, and the next start finishes the job.
    /// </summary>
    private static StagedUpdateResult RollBackApply(
        JournalRecord journal, string root, bool newAlreadyQuarantined, string reason)
    {
        try
        {
            if (!newAlreadyQuarantined)
            {
                AppendStep(journal.Path, StepRollingBack);
                if (journal.HadPrevious == true && !Directory.Exists(journal.Backup))
                {
                    // Nothing to restore, so never quarantine the only copy there is.
                    TryDeleteFile(journal.Path);
                    return new StagedUpdateResult(journal.Guid, StagedUpdateOutcome.Skipped,
                        $"{Describe(journal)} could not be rolled back ({reason}): the previous version's backup "
                        + "is missing, so the installed content was kept.");
                }
                if (Directory.Exists(journal.Target))
                {
                    var quarantined = NewQuarantineDir(root, journal.Guid);
                    Directory.CreateDirectory(Path.GetDirectoryName(quarantined)!);
                    MoveDirectory(journal.Target, quarantined);
                    Log.Warning("Failed update of {ModuleId} quarantined to {QuarantineDir}", journal.ModuleId, quarantined);
                }
                AppendStep(journal.Path, StepNewQuarantined);
            }

            string restored;
            if (Directory.Exists(journal.Target))
            {
                TryDeleteDirectory(journal.Backup); // already restored; a leftover is a half-deleted source
                restored = RestoredText(journal);
            }
            else if (Directory.Exists(journal.Backup))
            {
                MoveIntoModulesDirectory(journal.Backup, journal.Target, journal.Guid);
                restored = RestoredText(journal);
            }
            else
            {
                restored = journal.HadPrevious == false
                    ? "the new module was removed"
                    : "no previous version was left to restore";
            }

            TryDeleteFile(journal.Path);
            return new StagedUpdateResult(journal.Guid, StagedUpdateOutcome.RolledBack,
                $"{Describe(journal)} was rolled back ({reason}): {restored}, and the new content was quarantined.");
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Rollback of {ModuleId} could not finish; the journal is kept for the next start", journal.ModuleId);
            return new StagedUpdateResult(journal.Guid, StagedUpdateOutcome.Skipped,
                $"{Describe(journal)} could not be rolled back yet ({ex.Message}); the next start finishes it.");
        }
    }

    private static string RestoredText(JournalRecord journal) =>
        journal.FromVersion is { } from ? $"version {from} was restored" : "the previous version was restored";

    private static void WriteJournal(JournalRecord journal)
    {
        WriteThrough(journal.Path, FileMode.Create, string.Join(Environment.NewLine, new[]
        {
            "guid=" + journal.Guid.ToString("D"),
            "id=" + journal.ModuleId,
            "target=" + journal.Target,
            "backup=" + journal.Backup,
            "staged=" + journal.Staged,
            "had-previous=" + (journal.HadPrevious == true ? "true" : "false"),
            "from-version=" + journal.FromVersion,
            "to-version=" + journal.ToVersion,
            "step=" + StepBegin,
        }) + Environment.NewLine);
    }

    private static void AppendStep(string journalPath, string step)
        => WriteThrough(journalPath, FileMode.Append, "step=" + step + Environment.NewLine);

    /// <summary>
    /// Reads a journal that <see cref="WriteJournal"/> and <see cref="AppendStep"/> wrote: its header, and its
    /// last whole step in <paramref name="lastStep"/>. Returns null, and deletes the journal, when it is
    /// unreadable or lacks a field recovery needs.
    /// </summary>
    private static JournalRecord? ReadJournal(string journalPath, out string lastStep)
    {
        string target = string.Empty, backup = string.Empty, staged = string.Empty, moduleId = string.Empty;
        string? fromVersion = null, toVersion = null;
        bool? hadPrevious = null;
        Guid guid = Guid.Empty;
        lastStep = StepBegin;

        try
        {
            foreach (var line in File.ReadAllLines(journalPath))
            {
                var idx = line.IndexOf('=');
                if (idx <= 0) continue;
                var key = line[..idx];
                var value = line[(idx + 1)..];
                switch (key)
                {
                    case "guid": Guid.TryParse(value, out guid); break;
                    case "id": moduleId = value; break;
                    case "target": target = value; break;
                    case "backup": backup = value; break;
                    case "staged": staged = value; break;
                    case "had-previous": hadPrevious = value == "true"; break;
                    case "from-version": fromVersion = value.Length > 0 ? value : null; break;
                    case "to-version": toVersion = value.Length > 0 ? value : null; break;
                    case "step" when KnownSteps.Contains(value): lastStep = value; break; // a torn line is not a step
                }
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Unreadable update journal {Journal} — deleting", journalPath);
            TryDeleteFile(journalPath);
            return null;
        }

        if (guid == Guid.Empty || target.Length == 0 || backup.Length == 0 || staged.Length == 0)
        {
            Log.Warning("Malformed update journal {Journal} — deleting", journalPath);
            TryDeleteFile(journalPath);
            return null;
        }

        return new JournalRecord(journalPath, guid, moduleId, target, backup, staged,
            hadPrevious, fromVersion, toVersion);
    }

    /// <summary>
    /// Whether <paramref name="guid"/>'s apply journal under <paramref name="stagingRoot"/> ends in a rollback that has
    /// not finished (<c>rolling-back</c> or <c>new-quarantined</c>): the module's folder may hold the unconfirmed new
    /// version, so it must not load (TASK-287). <c>swap-done</c> is not one: an apply loads the new version to confirm
    /// it. Reads only, unlike <see cref="ReadJournal"/>, which deletes a malformed journal: a module scan must not
    /// change staging. Never throws.
    /// </summary>
    internal static bool UnsettledRollback(string stagingRoot, Guid guid) =>
        LastJournalStep(stagingRoot, guid) is StepRollingBack or StepNewQuarantined;

    /// <summary>
    /// Whether <paramref name="guid"/> has an apply journal that is not finished: any step but <c>committed</c>, after
    /// which only the clean-up remained (TASK-303). Only the apply that wrote it, and the start-up scan that confirms
    /// this start's applies, may load the module then. Reads only; never throws.
    /// </summary>
    internal static bool PendingApply(string stagingRoot, Guid guid) =>
        LastJournalStep(stagingRoot, guid) is { } step && step != StepCommitted;

    /// <summary>The journal's last known step, <c>begin</c> before any; null when there is no journal, or it cannot be
    /// read now (logged: the module then loads as usual).</summary>
    private static string? LastJournalStep(string stagingRoot, Guid guid)
    {
        var journalPath = JournalPathFor(stagingRoot, guid);
        try
        {
            if (!File.Exists(journalPath))
                return null;
            var lastStep = StepBegin;
            foreach (var line in File.ReadAllLines(journalPath))
                if (line.StartsWith("step=", StringComparison.Ordinal) && KnownSteps.Contains(line[5..]))
                    lastStep = line[5..]; // a torn line is not a step, as in ReadJournal
            return lastStep;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warning(ex, "The update journal {Journal} could not be read; its module loads as usual", journalPath);
            return null;
        }
    }

    /// <summary>Steps <see cref="ReadJournal"/> accepts; any other step line (a torn write) is ignored.</summary>
    private static readonly HashSet<string> KnownSteps = new(StringComparer.Ordinal)
    {
        StepBegin, StepBackupDone, StepSwapDone, StepCommitted, StepRollingBack, StepNewQuarantined,
    };

    /// <summary>
    /// Writes and flushes to the disk before returning: each step must be durable before the file
    /// operation it records or announces, or a power cut can keep the renames and lose the steps.
    /// </summary>
    private static void WriteThrough(string path, FileMode mode, string text)
    {
        using var stream = new FileStream(path, mode, FileAccess.Write, FileShare.Read);
        var bytes = System.Text.Encoding.UTF8.GetBytes(text);
        stream.Write(bytes, 0, bytes.Length);
        stream.Flush(flushToDisk: true);
    }
}
