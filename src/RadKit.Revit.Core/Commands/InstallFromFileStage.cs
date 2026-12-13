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
internal sealed record StagedInstall(string Name, UpdateItemResult? Finished, ModuleRecordState? Update);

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
    public static StagedInstall Stage(UpdateStaging staging, string zipPath, IReadOnlyList<ModuleRecordState> installed,
        string modulesDirectory, int? runningYear, Func<string, bool>? confirmRepair = null,
        Func<ModuleManifest, string?>? refuse = null)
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
            staging.DiscardStaged(manifest.Guid);
            if (staging.HasStaged(manifest.Guid))
            {
                // The next start would install what is left: say so rather than "left as it is".
                var stagedDir = staging.StagedPathFor(manifest.Guid);
                Log.Warning("Install from file: the unconfirmed copy of {ModuleId} could not be removed from {Path}",
                    manifest.Id, stagedDir);
                return new StagedInstall(manifest.Id, new UpdateItemResult(manifest.Id, UpdateItemOutcome.Failed,
                    $"the replacement was not confirmed, but its staged copy could not be removed: delete '{stagedDir}' " +
                    "before Revit next starts, or it will be installed then."), null);
            }

            Log.Information("Install from file: {ModuleId} would replace the unreadable module in {Folder}; not confirmed",
                manifest.Id, broken.DirectoryPath);
            return new StagedInstall(manifest.Id, new UpdateItemResult(manifest.Id, UpdateItemOutcome.NotApplied,
                $"the module in '{broken.DirectoryPath}' was left as it is (replacement not confirmed)."), null);
        }

        if (verdict.Kind is InstallKind.New or InstallKind.Repair)
        {
            Log.Information("Install from file: {ModuleId} {Version} staged from {Path}", manifest.Id, manifest.Version, zipPath);
            var when = runningYear is null ? "when Revit next starts" : $"when Revit {runningYear} next starts";
            return new StagedInstall(manifest.Id,
                new UpdateItemResult(manifest.Id, UpdateItemOutcome.StagedForRestart, $"{manifest.Version} is installed {when}."), null);
        }

        Log.Information("Install from file: {ModuleId} is installed; applying {Version} as an update", manifest.Id, manifest.Version);
        return new StagedInstall(manifest.Id, null, verdict.Installed);
    }

    /// <summary>The question before a zip replaces a module whose module.huml does not parse (TASK-105 AC#7).</summary>
    public static string RepairQuestion(string folder, ModuleManifest replacement) =>
        $"The folder '{folder}' holds a module whose module.huml does not parse, so it cannot load.\n\n" +
        $"Replace it with '{replacement.Id}' {replacement.Version}? The broken copy is kept as a backup until the new one " +
        "has loaded, when Revit next starts.";
}
