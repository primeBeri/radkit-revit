using System;
using System.Collections.Generic;
using System.IO;
using Autodesk.Revit.UI;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Output;
using RadKit.Revit.Core.Updates;
using RadKit.Revit.SDK;
using Serilog;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// Install from file (V1-17, TASK-168), behind Module Management's Add › "Add from zip file…" (TASK-366): installs a module zip
/// from a local, UNC or downloaded location. The zip is staged with <see cref="UpdateStaging.StageFromZipForInstall"/>,
/// which validates it and applies the identity rule shared with the scan. A new module is installed when Revit next
/// starts; a zip of an installed module (same GUID and id) is applied now, as Update Modules applies an update. One
/// Output block per install. Single-flight through <see cref="App.IsOperationInProgress"/>.
/// </summary>
internal static class InstallFromFileFlow
{
    internal const string Title = "Add from zip file";

    /// <summary>
    /// Installs the module zip at <paramref name="zipPath"/> and returns its result, which the Output block also shows.
    /// Never throws for a bad file: every failure is a <see cref="UpdateItemOutcome.Failed"/> result naming the reason.
    /// </summary>
    /// <param name="origin">What the Output block says it installs from; the zip's path when null.</param>
    /// <param name="refuse">Asked on the zip's validated manifest before anything is staged (TASK-174).</param>
    public static UpdateItemResult Install(App app, UIApplication uiapp, string zipPath, string? origin = null,
        Func<SDK.ModuleManifest, string?>? refuse = null)
    {
        var fileName = Path.GetFileName(zipPath);
        // decision-032: Module Management asks first, before its file picker; refused here too, for any other caller.
        if (!UpdatePolicyText.InstallFromFileAllowed(app.Config))
            return new UpdateItemResult(fileName, UpdateItemOutcome.NotApplied, UpdatePolicyText.InstallFromFileTurnedOff);
        if (app.IsOperationInProgress)
            return new UpdateItemResult(fileName, UpdateItemOutcome.NotApplied,
                "another module operation is in progress. Try again when it finishes.");

        var syncReports = new List<Ribbon.RibbonSyncReport>();
        UpdateItemResult? result = null;
        app.IsOperationInProgress = true;
        try
        {
            // Inside the try: the flag is released whatever throws, so no later operation is refused for good.
            app.LastUiApplication = uiapp;
            var channel = new CoreOutputChannel("Core", Title);
            channel.BeginCommand(Title);
            try
            {
                channel.WriteLine($"Installing from {origin ?? zipPath}…");
                result = StageAndApply(app, uiapp, zipPath, syncReports, refuse);
                channel.WriteLine(result.Line);
            }
            finally
            {
                channel.EndCommand(result is null ? $"{Title} stopped." : UpdateResults.Summary(new[] { result }),
                    result is null ? Output.CommandEnd.Failed : UpdateResults.EndOf(new[] { result }));
            }
        }
        finally
        {
            app.IsOperationInProgress = false;
        }

        try
        {
            Ribbon.RibbonSyncNotice.Publish(syncReports);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Install from file: the ribbon advisory could not be shown");
        }
        return result!; // assigned: StageAndApply returns a result or throws, and a throw leaves before here
    }

    /// <summary>Asked before a zip replaces a module whose module.huml does not parse (TASK-105 AC#7). No by default:
    /// it replaces files.</summary>
    private static bool ConfirmRepair(string question)
    {
        var dialog = new TaskDialog(Title)
        {
            MainInstruction = "Replace a module that cannot load?",
            MainContent = question,
            CommonButtons = TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No,
            DefaultButton = TaskDialogResult.No,
        };
        return dialog.Show() == TaskDialogResult.Yes;
    }

    /// <summary>Asked before a zip reinstalls or downgrades an installed module (TASK-278). No by default.</summary>
    private static bool ConfirmReplace(string instruction, string question)
    {
        var dialog = new TaskDialog(Title)
        {
            MainInstruction = instruction,
            MainContent = question,
            CommonButtons = TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No,
            DefaultButton = TaskDialogResult.No,
        };
        return dialog.Show() == TaskDialogResult.Yes;
    }

    private static UpdateItemResult StageAndApply(App app, UIApplication uiapp, string zipPath,
        List<Ribbon.RibbonSyncReport> syncReports, Func<SDK.ModuleManifest, string?>? refuse)
    {
        var year = app.RunningRevitYear;
        var staging = new UpdateStaging(UpdateStaging.DefaultRootFor(year), year, Versioning.CoreVersionInfo.Current);
        var staged = InstallFromFileStage.Stage(
            staging, zipPath, app.ModuleLoader.SnapshotModules(), app.Config.ModulesDirectory, year, ConfirmRepair, refuse,
            ConfirmReplace);
        if (staged.Finished is { } finished)
            return finished;

        var name = staged.Name;
        try
        {
            return InstallFromFileStage.Relabel(
                UpdateModulesFlow.ApplyStagedModule(app, uiapp, staging, staged.Update!, name, syncReports), staged.Kind);
        }
        catch (StagingBusyException ex)
        {
            // Another same-year Revit took the staging root before the apply: nothing was touched, the update stays staged.
            Log.Information("Install from file: {ModuleId} stays staged: {Message}", name, ex.Message);
            return new UpdateItemResult(name, UpdateItemOutcome.StagedForRestart,
                $"{ex.Message.TrimEnd()} It stays staged and applies at the next start.");
        }
        catch (Exception ex)
        {
            // The update's own apply reports its outcomes; an exception past it leaves the journal for the next start.
            Log.Error(ex, "Install from file: applying {ModuleId} failed", name);
            return UpdateResults.Failed(name, ex.Message);
        }
    }
}
