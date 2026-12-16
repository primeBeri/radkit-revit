using System;
using System.Collections.Generic;
using System.IO;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Updates;
using RadKit.Revit.SDK;
using Serilog;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// The outcome of staging a zip for Install from file: <see cref="Finished"/> when nothing more happens now (a refusal,
/// or a new module staged for the next start), otherwise <see cref="Update"/>, the installed module the staged copy
/// updates in this session.
/// </summary>
internal sealed record StagedInstall(string Name, UpdateItemResult? Finished, ModuleRecordState? Update,
    ReplaceKind Kind = ReplaceKind.Update);

/// <summary>What a zip of an installed module does to it (TASK-278): a newer version updates it; the same version or an
/// older one is a reinstall or a downgrade, applied only once the user confirms.</summary>
internal enum ReplaceKind { Update, Reinstall, Downgrade }

/// <summary>
/// The Revit-free half of Install from file (TASK-168): opens the zip and stages it through
/// <see cref="UpdateStaging.StageFromZipForInstall"/>. <see cref="InstallFromFileFlow"/> holds the operation flag,
/// writes the Output block and applies an update. Keep this type free of Revit types: the headless suite runs it.
/// </summary>
internal static class InstallFromFileStage
{
    /// <param name="confirmRepair">Asked, with <see cref="RepairQuestion"/>, before a zip replaces a module whose
    /// module.huml does not parse (TASK-105 AC#7); no answer, or no one to ask, installs nothing.</param>
    /// <param name="refuse">Passed to <see cref="UpdateStaging.StageFromZipForInstall"/>: asked on the validated manifest.</param>
    /// <param name="confirmReplace">Asked, with an instruction and a question, before a zip of an installed module's own
    /// version or an older one replaces it (TASK-278); no answer, or no one to ask, installs nothing.</param>
    public static StagedInstall Stage(UpdateStaging staging, string zipPath, IReadOnlyList<ModuleRecordState> installed,
        string modulesDirectory, int? runningYear, Func<string, bool>? confirmRepair = null,
        Func<ModuleManifest, string?>? refuse = null, Func<string, string, bool>? confirmReplace = null)
    {
        var fileName = Path.GetFileName(zipPath);
        ModuleManifest manifest;
        InstallVerdict verdict;
        try
        {
            using var zip = File.OpenRead(zipPath);
            (manifest, verdict) = staging.StageFromZipForInstall(zip, installed, modulesDirectory, refuse);
        }
        catch (Exception ex)
        {
            // A refused or unreadable file, or another same-year Revit holding the staging root (StagingBusyException):
            // nothing was staged.
            Log.Warning(ex, "Install from file: {Path} was not installed", zipPath);
            return new StagedInstall(fileName,
                new UpdateItemResult(fileName, UpdateItemOutcome.Failed, $"{ex.Message.TrimEnd()} Nothing was installed."), null);
        }

        if (verdict is { Kind: InstallKind.Repair, Installed: { } broken } &&
            confirmRepair?.Invoke(RepairQuestion(broken.DirectoryPath, manifest)) != true)
        {
            Log.Information("Install from file: {ModuleId} would replace the unreadable module in {Folder}; not confirmed",
                manifest.Id, broken.DirectoryPath);
            return NotConfirmed(staging, manifest,
                $"the module in '{broken.DirectoryPath}' was left as it is (replacement not confirmed).");
        }

        if (verdict.Kind is InstallKind.New or InstallKind.Repair)
        {
            Log.Information("Install from file: {ModuleId} {Version} staged from {Path}", manifest.Id, manifest.Version, zipPath);
            var when = runningYear is null ? "when Revit next starts" : $"when Revit {runningYear} next starts";
            return new StagedInstall(manifest.Id,
                new UpdateItemResult(manifest.Id, UpdateItemOutcome.StagedForRestart, $"{manifest.Version} is installed {when}."), null);
        }

        var kind = KindOf(manifest.Version, verdict.Installed?.Manifest?.Version);
        if (kind != ReplaceKind.Update)
        {
            var installedVersion = verdict.Installed!.Manifest!.Version;
            var (instruction, question) = ReplaceQuestion(kind, manifest.Id, installedVersion, manifest.Version);
            if (confirmReplace?.Invoke(instruction, question) != true)
            {
                Log.Information("Install from file: {Kind} of {ModuleId} to {Version} not confirmed", kind, manifest.Id, manifest.Version);
                return NotConfirmed(staging, manifest,
                    $"{installedVersion} was left as it is ({(kind == ReplaceKind.Reinstall ? "reinstall" : "downgrade")} not confirmed).");
            }
        }

        Log.Information("Install from file: {ModuleId} is installed; applying {Version} as an update ({Kind})",
            manifest.Id, manifest.Version, kind);
        return new StagedInstall(manifest.Id, null, verdict.Installed, kind);
    }

    /// <summary>A zip's version against the installed one: an unreadable version on either side asks nothing, as before.</summary>
    private static ReplaceKind KindOf(string zipVersion, string? installedVersion)
    {
        if (!Versioning.SemVersion.TryParse(zipVersion, out var zip) || !Versioning.SemVersion.TryParse(installedVersion, out var installed))
            return ReplaceKind.Update;
        var order = zip!.CompareTo(installed!);
        return order > 0 ? ReplaceKind.Update : order == 0 ? ReplaceKind.Reinstall : ReplaceKind.Downgrade;
    }

    /// <summary>The question before a zip reinstalls or downgrades an installed module (TASK-278): No by default.</summary>
    public static (string Instruction, string Question) ReplaceQuestion(ReplaceKind kind, string id, string installed, string zip) =>
        kind == ReplaceKind.Reinstall
            ? ($"Reinstall {id} {installed}?",
                $"{id} {installed} is already installed. Reinstalling replaces its files with the zip's copy, which repairs " +
                "a damaged module. If you meant to install a newer version, pick No and choose that zip.")
            : ($"Install an older version of {id}?",
                $"The zip holds {id} {zip}, older than the installed {installed}. Installing it replaces {installed} with " +
                $"{zip}. Pick No if you meant a newer zip.");

    /// <summary>
    /// The applied result of a reinstall or a downgrade, labelled as what it did (TASK-278 AC#3). Only an applied update
    /// is relabelled: one that rolled back, waits for a restart or failed says so already.
    /// </summary>
    public static UpdateItemResult Relabel(UpdateItemResult applied, ReplaceKind kind) =>
        applied.Outcome != UpdateItemOutcome.Updated || kind == ReplaceKind.Update
            ? applied
            : kind == ReplaceKind.Reinstall
                ? applied with { Outcome = UpdateItemOutcome.Reinstalled, Detail = applied.Detail.Replace(" updated to ", " reinstalled, version ") }
                : applied with { Outcome = UpdateItemOutcome.Downgraded, Detail = applied.Detail.Replace(" updated to ", " downgraded to ") };

    /// <summary>The user said no: the staged copy goes, and nothing changes. A copy that cannot be removed would be
    /// installed at the next start, so that is said rather than "left as it is".</summary>
    private static StagedInstall NotConfirmed(UpdateStaging staging, ModuleManifest manifest, string leftAsItIs)
    {
        staging.DiscardStaged(manifest.Guid);
        if (staging.HasStaged(manifest.Guid))
        {
            var stagedDir = staging.StagedPathFor(manifest.Guid);
            Log.Warning("Install from file: the unconfirmed copy of {ModuleId} could not be removed from {Path}",
                manifest.Id, stagedDir);
            return new StagedInstall(manifest.Id, new UpdateItemResult(manifest.Id, UpdateItemOutcome.Failed,
                $"the replacement was not confirmed, but its staged copy could not be removed: delete '{stagedDir}' " +
                "before Revit next starts, or it will be installed then."), null);
        }
        return new StagedInstall(manifest.Id, new UpdateItemResult(manifest.Id, UpdateItemOutcome.NotApplied, leftAsItIs), null);
    }

    /// <summary>The question before a zip replaces a module whose module.huml does not parse (TASK-105 AC#7).</summary>
    public static string RepairQuestion(string folder, ModuleManifest replacement) =>
        $"The folder '{folder}' holds a module whose module.huml does not parse, so it cannot load.\n\n" +
        $"Replace it with '{replacement.Id}' {replacement.Version}? The broken copy is kept as a backup until the new one " +
        "has loaded, when Revit next starts.";
}
