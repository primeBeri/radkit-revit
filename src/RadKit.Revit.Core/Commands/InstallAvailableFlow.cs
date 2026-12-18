using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using Autodesk.Revit.UI;
using RadKit.Revit.Core.UI;
using RadKit.Revit.Core.Updates;
using Serilog;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// Available modules (TASK-174), behind Module Management's Add › "Add from sources…" (TASK-366): checks the configured sources,
/// lists the modules they offer that are not installed (<see cref="AvailableModules"/>), and installs the one chosen.
/// The download goes to a temporary zip named by the asset rule and is installed through
/// <see cref="InstallFromFileFlow"/>, with its identity checks and one more: the zip must be the module the source listed,
/// and its GUID must not clash with another source's or an installed module's (<see cref="AvailableModules.Downloaded"/>).
/// It reads the update sources, so <c>updates: "off"</c> turns it off, and it installs a new module, so
/// <c>install-from-file</c> must allow that too (decision-032; TASK-174's review).
/// </summary>
internal static class InstallAvailableFlow
{
    internal const string Title = "Add from sources";

    public static void Run(App app, UIApplication uiapp, Window owner)
    {
        if (app.Config.UpdatePolicy == Config.UpdatePolicy.Off)
        {
            TaskDialog.Show(Title, UpdatePolicyText.TurnedOff);
            return;
        }
        if (!UpdatePolicyText.InstallFromFileAllowed(app.Config))
        {
            TaskDialog.Show(Title, UpdatePolicyText.InstallFromFileTurnedOff);
            return;
        }
        if (app.Config.Sources.Count == 0)
        {
            TaskDialog.Show(Title,
                "No update sources are configured.\n\nAdd a sources:: list to config.huml — see docs/conventions/core-config.md.");
            return;
        }
        if (app.IsOperationInProgress)
        {
            TaskDialog.Show(Title, "Another module operation is in progress. Try again when it finishes.");
            return;
        }

        var year = app.RunningRevitYear;
        IReadOnlyList<InstalledModuleVersion> installed;
        SourceCheck check;
        AvailableModule? chosen;
        // Held through the check and the window: the dev watcher defers, and Update Modules refuses. Released before the
        // install, which takes it itself.
        app.IsOperationInProgress = true;
        try
        {
            app.LastUiApplication = uiapp;
            installed = InstalledModuleVersion.From(app.ModuleLoader.SnapshotModules());
            var sources = UpdateCatalogue.CreateSources(app.Config.Sources, UpdateCatalogue.DefaultCacheDirFor(year),
                Versioning.CoreVersionInfo.Current);
            try
            {
                check = UI.ModalProgress.Run("Checking update sources…", uiapp, cancellationToken =>
                    UpdateCatalogue.CheckAsync(sources, year, Versioning.CoreVersionInfo.Current,
                        cancellationToken: cancellationToken, installed: installed));
            }
            catch (OperationCanceledException)
            {
                Log.Information("Available modules: the source check was cancelled");
                return;
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Available modules: source check failed");
                TaskDialog.Show(Title, $"Could not check the update sources: {ex.Message}");
                return;
            }

            var available = AvailableModules.List(check, installed, AvailableModules.StagedIds(UpdateStaging.DefaultRootFor(year)));
            var window = new UI.AvailableModulesWindow(available, Header(available, check, installed, year)) { Owner = owner };
            DialogChrome.ShowModal(window);
            chosen = window.Chosen;
        }
        finally
        {
            app.IsOperationInProgress = false;
        }

        // Released before the install, which takes the flag itself. Safe: everything between runs inside Module
        // Management's modal dialog, in the external command, so Revit raises no ExternalEvent (the dev reload) and
        // ModalProgress blocks the dialog; another same-year Revit is stopped by the staging lock.
        if (chosen is not null)
            Install(app, uiapp, chosen, check, installed, year);
    }

    private static string Header(IReadOnlyList<AvailableModule> available, SourceCheck check,
        IReadOnlyList<InstalledModuleVersion> installed, int? year)
    {
        var where = year is int y ? $"Revit {y}" : "this Revit";
        var text = check.Answered.Count == 0
            ? "None of your update sources could be checked, so no module is listed."
            : available.Count == 0
                ? $"Your update sources offer no module for {where} that is not installed."
                : $"Modules your update sources offer for {where} that are not installed. One you install is loaded " +
                  $"when {where} next starts.";
        // Ids neither installed nor listed above: a higher version of a listed id waiting for a Core is not news here.
        var shown = installed.Select(m => m.Id).Concat(available.Select(m => m.Id)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var needCore = check.ModulesAwaitingCore.Where(e => !shown.Contains(e.Id)).Select(e => $"'{e.Id}'")
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        // Says when, not how: the Core may already be staged (a restart), or the policy may leave updating to an admin.
        if (needCore.Count > 0)
            text += $"\n\n{string.Join(", ", needCore)} {(needCore.Count == 1 ? "needs" : "need")} a newer RAD·kit Core " +
                    "and will be listed here once that Core is installed.";
        return UpdateCheckText.SourceProblems(check) is { } problems ? $"{text}\n\n{problems}" : text;
    }

    private static void Install(App app, UIApplication uiapp, AvailableModule chosen, SourceCheck check,
        IReadOnlyList<InstalledModuleVersion> installed, int? year)
    {
        IReadOnlyList<DownloadResult> downloads;
        try
        {
            downloads = UI.ModalProgress.Run($"Downloading {chosen.Id}…", uiapp, (progress, cancellationToken) =>
                UpdateDownloads.DownloadAllAsync(new[] { UpdateDownloads.Item(chosen.Entry) },
                    new UpdateModulesFlow.Relay<DownloadProgress>(p => progress.Report(new UI.ProgressStatus(p.Text, p.Fraction))),
                    cancellationToken));
        }
        catch (OperationCanceledException)
        {
            Log.Information("Available modules: the download of {ModuleId} was cancelled", chosen.Id);
            return;
        }

        var download = downloads[0];
        var content = download.Content;
        if (download.Error is not null || content is null)
        {
            Log.Warning(download.Error, "Available modules: {ModuleId} could not be downloaded from {Source}", chosen.Id,
                chosen.SourceName);
            TaskDialog.Show(Title, $"'{chosen.Id}' could not be downloaded from {chosen.SourceName}: " +
                                   $"{download.Error?.Message ?? "no content"} Nothing was installed.");
            return;
        }

        // Named by the asset rule, so the Output block and the log read like an Install from file of the same zip.
        var folder = Directory.CreateTempSubdirectory("radkit-available-");
        try
        {
            var zipPath = Path.Combine(folder.FullName, Path.GetFileName($"{chosen.Id}-{chosen.Version}-revit{year}.zip"));
            // A module zip is small; the buffer goes as soon as it is on disk, not after staging and the apply.
            using (content)
            using (var file = File.Create(zipPath))
                content.CopyTo(file);
            var result = InstallFromFileFlow.Install(app, uiapp, zipPath,
                origin: $"{chosen.SourceName} ({chosen.Id} {chosen.Version})",
                refuse: manifest => AvailableModules.Downloaded(chosen.Entry, manifest, check, installed));
            TaskDialog.Show(Title, result.Line);
        }
        finally
        {
            try { folder.Delete(recursive: true); }
            catch (Exception ex) { Log.Debug(ex, "Available modules: the temporary folder {Folder} was left", folder.FullName); }
        }
    }
}
