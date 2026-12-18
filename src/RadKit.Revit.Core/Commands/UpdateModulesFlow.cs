using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.UI;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Output;
using RadKit.Revit.Core.UI;
using RadKit.Revit.Core.Updates;
using Serilog;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// Update Modules (UP-05, TASK-094), behind the ribbon button and TASK-168's Module Management row: checks the configured sources
/// (ignoring the 6-hour startup throttle — this is an explicit user action) and lists the same plan as
/// the startup notice (<see cref="UpdatePlanner"/>, TASK-156) in the Updates window (TASK-160), where the user chooses, then updates each Active module
/// in-session: download → stage (validated, GUID-verified) → unload → swap (previous version backed up)
/// → reload. The Core and Disabled or Error modules are staged for the next Revit start. Per-module
/// failure isolation; progress and outcomes in one Output-window block; ribbon advisories via the
/// shared TASK-106 notice. Single-flight with the dev watcher / Module Management via
/// <see cref="App.IsOperationInProgress"/>.
/// The source check runs off the UI thread behind a cancellable progress window and returns within its
/// bound (TASK-157, <see cref="UpdateCatalogue.DefaultBound"/>). The downloads run off it too, behind a progress window
/// with a cancel and a stall bound (TASK-116, <see cref="UpdateDownloads.DefaultStallBound"/>); staging, the swap and
/// the apply run on it.
/// </summary>
internal static class UpdateModulesFlow
{
    private static readonly TimeSpan RecordLockWait = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Checks the sources and shows the Updates window. <paramref name="onlyModule"/>: opened for one module (TASK-168's
    /// Module Management row), only its row starts checked. Single-flight through <see cref="App.IsOperationInProgress"/>.
    /// </summary>
    public static Autodesk.Revit.UI.Result Run(App app, UIApplication uiapp, Guid? onlyModule = null)
    {
        if (app.IsOperationInProgress)
        {
            TaskDialog.Show("Update Modules", "Another module operation is in progress. Try again when it finishes.");
            return Autodesk.Revit.UI.Result.Cancelled;
        }

        // The machine's policy (TASK-175): off checks nothing; notify lists the updates in CheckAndShow, installs none.
        if (app.Config.UpdatePolicy == Config.UpdatePolicy.Off)
        {
            TaskDialog.Show("Update Modules", UpdatePolicyText.TurnedOff);
            return Autodesk.Revit.UI.Result.Cancelled;
        }

        if (app.Config.Sources.Count == 0)
        {
            TaskDialog.Show("Update Modules",
                "No update sources are configured.\n\nAdd a sources:: list to config.huml — see docs/conventions/core-config.md.");
            return Autodesk.Revit.UI.Result.Cancelled;
        }

        // Held through the window, its apply and its results: the dev watcher defers and Module Management refuses.
        app.IsOperationInProgress = true;
        try
        {
            app.LastUiApplication = uiapp;
            return CheckAndShow(app, uiapp, onlyModule);
        }
        finally
        {
            app.IsOperationInProgress = false;
        }
    }

    private static Autodesk.Revit.UI.Result CheckAndShow(App app, UIApplication uiapp, Guid? onlyModule)
    {
        var year = app.RunningRevitYear;
        var cacheDir = UpdateCatalogue.DefaultCacheDirFor(year);
        var sources = UpdateCatalogue.CreateSources(app.Config.Sources, cacheDir, Versioning.CoreVersionInfo.Current);

        var stagingRoot = UpdateStaging.DefaultRootFor(year);
        // The same planner as the startup notice (TASK-156), over modules in every state.
        // A staged update at or above the offered version is noted, not offered again (TASK-243).
        var installed = InstalledModuleVersion.WithStaged(InstalledModuleVersion.From(app.ModuleLoader.SnapshotModules()), stagingRoot);
        var crashMarkers = app.ModuleLoader.ReadCrashMarkers();

        var stagedCore = CoreUpdateStager.ReadStagedVersion(stagingRoot);
        var failedCores = CoreUpdateHistory.ReadFailed(stagingRoot, Versioning.CoreVersionInfo.Current);
        var refused = RefusedModuleEntries.Read(stagingRoot);
        SourceCheck check;
        UpdatePlan plan;
        try
        {
            // Off the UI thread, behind a cancellable progress window, within the check's bound (TASK-157). The
            // installed snapshot above was taken here, on the UI thread: the check never touches the loader.
            (check, plan) = UI.ModalProgress.Run("Checking update sources…", uiapp, cancellationToken =>
                UpdatePlanner.CheckAndPlanAsync(
                    sources, installed, year, Versioning.CoreVersionInfo.Current, stagedCore, cancellationToken, failedCores,
                    crashMarkers, refused));
        }
        catch (OperationCanceledException)
        {
            Log.Information("Update Modules: the source check was cancelled");
            return Autodesk.Revit.UI.Result.Cancelled;
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Update Modules: source check failed");
            TaskDialog.Show("Update Modules", $"Could not check the update sources: {ex.Message}");
            return Autodesk.Revit.UI.Result.Failed;
        }

        app.RememberOffers(plan);
        foreach (var note in plan.Notes)
            Log.Information("Update Modules: {Note}", note);
        var summary = UpdateCheckText.Summary(plan, check, installed.Count);

        // Updates that wait for a staged Core are offered again at the next start, whatever the throttle (TASK-159).
        var throttle = UpdateCheckThrottle.InCacheDirectory(cacheDir);
        if (UpdatePlanner.NeedsCheckAtNextStart(plan, Versioning.CoreVersionInfo.Current, stagedCore))
            throttle.RequestCheckAtNextStart();

        // A staged Core is named, never offered again: the planner offers only a Core above it (TASK-159 AC#4).
        var stagedText = StagedCoreText.Line(stagingRoot, Versioning.CoreVersionInfo.Current);
        var stagedLine = stagedText is null ? string.Empty : $"\n\n{stagedText}";
        var notesBlock = UpdateCheckText.NotesBlock(plan, alreadyShown: stagedText);
        var awaiting = plan.AwaitingCore.Count == 0
            ? string.Empty
            : $"\n\nAfter the Core restart:\n{string.Join("\n", plan.AwaitingCore.Select(row => "  • " + row.Describe()))}";
        if (plan.InstallableNow.Count == 0)
        {
            // Succeeded even when no source answered: the dialog says so, and Failed would add Revit's own
            // "command failed" dialog. Rows waiting for the Core are listed, never offered as "Install all".
            TaskDialog.Show("Update Modules", summary + stagedLine + awaiting + notesBlock);
            return Autodesk.Revit.UI.Result.Succeeded;
        }

        var failed = UpdateCheckText.SourceProblems(check) is { } failure ? $"\n\n{failure}" : string.Empty;
        if (app.Config.UpdatePolicy == Config.UpdatePolicy.Notify)
        {
            // Listed, never installed: no Updates window, so nothing is downloaded and no Core is staged.
            var rows = string.Join("\n", plan.Rows.Select(row => "  • " + row.Describe()));
            TaskDialog.Show("Update Modules",
                $"{UpdatePolicyText.NotifyHeader(plan.Rows.Count)}\n\n{rows}{stagedLine}{notesBlock}{failed}");
            return Autodesk.Revit.UI.Result.Succeeded;
        }
        var header = $"{plan.InstallableNow.Count} update(s) available. Choose what to install; a module waiting for " +
            $"the Core restart is listed but cannot be chosen.{stagedLine}{notesBlock}{failed}";
        var window = new UI.UpdatesWindow(new UpdateSelection(plan, onlyModule), header,
            selected => ApplyUpdates(app, uiapp, selected, stagingRoot, year));
        UI.RevitWindowOwner.Apply(window, uiapp);
        DialogChrome.ShowModal(window);
        if (window.Results is null)
            return Autodesk.Revit.UI.Result.Cancelled;

        // A Core staged by this run makes the waiting rows installable at the next start.
        if (UpdatePlanner.NeedsCheckAtNextStart(
                plan, Versioning.CoreVersionInfo.Current, CoreUpdateStager.ReadStagedVersion(stagingRoot)))
            throttle.RequestCheckAtNextStart();
        return Autodesk.Revit.UI.Result.Succeeded;
    }

    /// <summary>
    /// Applies <paramref name="selection"/> in one Output block and returns one result per item (TASK-160 AC#4): the
    /// block's outcome lines are the results' lines, which the Updates window shows as its result rows.
    /// </summary>
    private static IReadOnlyList<UpdateItemResult> ApplyUpdates(
        App app, UIApplication uiapp, IReadOnlyList<UpdateRow> selection, string stagingRoot, int? year)
    {
        // Records a download refused as another module, so later checks stop offering it (TASK-289). Never fails the
        // run, whatever it throws: unrecorded, the entry is offered again and refused again, as before.
        static bool RememberRefused(UpdateStaging staging, string stagingRoot, RefusedModuleEntry refused)
        {
            try
            {
                using var held = staging.TryLock(RecordLockWait); // best effort, on Revit's UI thread: wait briefly
                if (held is null)
                {
                    Log.Information("Update Modules: another Revit holds the staging folder, so the refused '{ModuleId}' {Version} " +
                                    "is not recorded and will be offered again", refused.Id, refused.Version);
                    return false;
                }
                RefusedModuleEntries.Record(stagingRoot, refused);
                return true;
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Update Modules: could not record the refused '{ModuleId}' {Version}; it will be offered again",
                    refused.Id, refused.Version);
                return false;
            }
        }

        selection = selection.Where(r => !r.AfterCoreRestart).ToList(); // never downloaded in this session
        var coreRow = selection.FirstOrDefault(r => r.IsCore);
        var updates = selection.Where(r => r.Module is not null).Select(r => r.Module!).ToList();
        var staging = new UpdateStaging(stagingRoot, year, Versioning.CoreVersionInfo.Current);
        var channel = new CoreOutputChannel("Core", "Update Modules");
        var syncReports = new List<Ribbon.RibbonSyncReport>();
        var results = new List<UpdateItemResult>();
        void Report(UpdateItemResult result)
        {
            results.Add(result);
            channel.WriteLine(result.Line);
        }
        void ReportAll(IEnumerable<UpdateItemResult> many)
        {
            foreach (var result in many)
                Report(result);
        }

        channel.BeginCommand("Module update");
        IReadOnlyList<DownloadResult> downloads = [];

        // Whatever escapes an item's own handling (the lock probe, the channel), the block is closed, the advisory
        // published and every item still gets a result: the window promises one row per item (TASK-160 AC#4).
        try
        {
            // TASK-172: another same-year Revit may hold the staging root (its start-up window, or until it closes
            // after a start-up update it could not confirm). Find out once, before any download, rather than wait at
            // each item.
            using (var probe = staging.TryLock(staging.LockWait))
            {
                if (probe is null)
                {
                    Log.Information("Update Modules: nothing installed, another Revit {Year} holds the staging lock", year);
                    ReportAll(UpdateResults.NotReached(selection.Select(r => r.Name), staging.LockBusyMessage("installed")));
                    return results;
                }
            }
            var busy = false;

            // Only what is still installed is downloaded.
            var toInstall = new List<AvailableUpdate>();
            foreach (var update in updates)
            {
                if (FindRecord(app, update.Guid) is null)
                    Report(new UpdateItemResult(update.Id, UpdateItemOutcome.NotApplied, "the module is no longer installed."));
                else
                    toInstall.Add(update);
            }
            var coreUpdate = year is int ? coreRow?.Core : null;
            if (coreRow is not null && coreUpdate is null)
            {
                // A bundle carries one Core per year; with no running year there is no Core to pick.
                Report(new UpdateItemResult(coreRow.Name, UpdateItemOutcome.NotApplied, "the running Revit year is unknown."));
            }

            // Everything downloads first, off the UI thread behind a cancellable progress window, so Revit keeps
            // painting (TASK-116); staging, the swap and the apply stay on the UI thread, below. A cancel stages nothing.
            var items = new List<UpdateDownloadItem>();
            if (coreUpdate is not null)
                items.Add(UpdateDownloads.Item(coreUpdate));
            items.AddRange(toInstall.Select(u => UpdateDownloads.Item(u.Entry)));
            if (items.Count == 0)
                return results;
            channel.WriteLine(items.Count == 1 ? $"Downloading {items[0].Name}…" : $"Downloading {items.Count} updates…");
            try
            {
                downloads = UI.ModalProgress.Run("Downloading updates…", uiapp, (progress, cancellationToken) =>
                    UpdateDownloads.DownloadAllAsync(items,
                        new Relay<DownloadProgress>(p => progress.Report(new UI.ProgressStatus(p.Text, p.Fraction))),
                        cancellationToken));
            }
            catch (OperationCanceledException)
            {
                Log.Information("Update Modules: the download was cancelled");
                var cancelled = toInstall.Select(u => u.Id);
                ReportAll(UpdateResults.NotReached(coreUpdate is null ? cancelled : cancelled.Prepend(coreRow!.Name),
                    "the download was cancelled, so nothing was installed."));
                return results;
            }
            // downloads follow items: the Core bundle first (when there is one), then toInstall in order.
            var coreDownload = coreUpdate is null ? null : downloads[0];
            var moduleDownloads = downloads.Skip(coreDownload is null ? 0 : 1).ToList();

            // Core first — stage-only, no unload involved (UP-06).
            if (coreDownload is not null && coreUpdate is not null && year is int revitYear)
            {
                if (coreDownload.Error is { } error)
                {
                    Log.Warning(error, "Update Modules: downloading the Core update failed");
                    Report(UpdateResults.Failed(coreRow!.Name, error.Message));
                }
                else
                {
                    try
                    {
                        CoreUpdateStager.StageFromBundleZip(coreDownload.Content!, stagingRoot, revitYear, coreUpdate.Version,
                            Versioning.CoreVersionInfo.Current, CoreUpdateStager.RunningBootstrapVersion());
                        Report(UpdateResults.CoreStaged(coreUpdate.Version));
                    }
                    catch (StagingBusyException ex)
                    {
                        busy = true;
                        Log.Information("Update Modules: stopped at Core: {Message}", ex.Message);
                        ReportAll(UpdateResults.NotReached(toInstall.Select(u => u.Id).Prepend(coreRow!.Name), ex.Message));
                    }
                    catch (Exception ex)
                    {
                        Log.Warning(ex, "Update Modules: staging the Core update failed");
                        Report(UpdateResults.Failed(coreRow!.Name, ex.Message));
                    }
                }
            }
            for (var i = 0; i < toInstall.Count && !busy; i++)
            {
                var update = toInstall[i];
                var download = moduleDownloads[i];
                if (download.Error is { } error)
                {
                    Log.Warning(error, "Update Modules: downloading {ModuleId} failed", update.Id);
                    Report(UpdateResults.Failed(update.Id, error.Message));
                    continue;
                }
                try
                {
                    // An earlier item's apply may have changed the loader's records: look it up again.
                    var record = FindRecord(app, update.Guid);
                    if (record is null)
                    {
                        Report(new UpdateItemResult(update.Id, UpdateItemOutcome.NotApplied, "the module is no longer installed."));
                        continue;
                    }

                    // StageFromZip re-validates the manifest and verifies the GUID matches the
                    // installed module (the design note's post-download identity check), and that the payload is
                    // the version offered and newer than the one installed now (TASK-166), before any unload.
                    staging.StageFromZip(update.Guid, download.Content!, update.Entry.Version, record.Manifest?.Version);

                    Report(ApplyStagedModule(app, uiapp, staging, record, update.Id, syncReports));
                }
                catch (StagingBusyException ex)
                {
                    // Every later item would wait as long and be refused too.
                    busy = true;
                    Log.Information("Update Modules: stopped at {ModuleId}: {Message}", update.Id, ex.Message);
                    ReportAll(UpdateResults.NotReached(toInstall.Skip(i).Select(u => u.Id), ex.Message));
                }
                catch (ModuleIdentityMismatchException ex)
                {
                    Log.Warning("Update Modules: {Source} offers a different module under the id {ModuleId} (GUID {Declared})",
                        update.Entry.SourceName, update.Id, ex.Declared);
                    var recorded = RememberRefused(staging, stagingRoot, new RefusedModuleEntry(
                        ex.Expected, ex.Declared, update.Id, update.Entry.Version, update.Entry.AssetRef));
                    Report(UpdateResults.IdentityConflict(update.Id, update.Entry.SourceName, ex.Declared, recorded));
                }
                catch (Exception ex)
                {
                    Log.Warning(ex, "Update Modules: updating {ModuleId} failed", update.Id);
                    Report(UpdateResults.Failed(update.Id, ex.Message));
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Update Modules: the run stopped");
            var reached = results.Select(r => r.Name).ToHashSet();
            ReportAll(UpdateResults.NotReached(selection.Select(r => r.Name).Where(n => !reached.Contains(n)),
                $"the update stopped: {ex.Message}"));
        }
        finally
        {
            foreach (var download in downloads)
                download.Content?.Dispose();
            channel.EndCommand(UpdateResults.Summary(results), UpdateResults.EndOf(results));
            try
            {
                // ONE coalesced ribbon advisory for the whole batch (TASK-106).
                Ribbon.RibbonSyncNotice.Publish(syncReports);
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Update Modules: the ribbon advisory could not be shown");
            }
        }
        return results;
    }

    /// <summary>
    /// Applies the update staged for <paramref name="record"/>'s module in this session: an Active module is reloaded
    /// on the new version (<see cref="ModuleLoader.UpdateModule"/>); a Disabled or Error one is swapped in place without
    /// loading it, or left staged for the next start while its code is still loaded (TASK-159 AC#2). Shared by Update
    /// Modules and Install from file (TASK-168). Throws <see cref="StagingBusyException"/> when another same-year Revit
    /// holds the staging root.
    /// </summary>
    internal static UpdateItemResult ApplyStagedModule(App app, UIApplication uiapp, UpdateStaging staging,
        ModuleRecordState record, string id, List<Ribbon.RibbonSyncReport> syncReports)
    {
        var guid = record.Manifest!.Guid;
        UpdateItemResult result;
        if (record.State != ModuleState.Active)
        {
            app.ModuleLoader.UpdateInactiveModule(guid, staging, out var inactiveOutcome, out var inactiveMessage);
            result = UpdateResults.Module(id, inactiveOutcome, inactiveMessage);
        }
        else
        {
            var syncReport = app.ModuleLoader.UpdateModule(guid, staging, uiapp, out var outcome, out var message);
            result = UpdateResults.Module(id, outcome, message);
            if (syncReport is not null)
                syncReports.Add(syncReport);
        }
        NotifyStateChanged(app, guid);
        return result;
    }

    /// <summary>A swap that succeeded is not reported as failed because a listener threw.</summary>
    private static void NotifyStateChanged(App app, Guid guid)
    {
        try
        {
            app.OnModuleStateChanged?.Invoke(guid);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Refreshing the module's state failed");
        }
    }

    private static ModuleRecordState? FindRecord(App app, Guid guid)
        => app.ModuleLoader.SnapshotModules().FirstOrDefault(m => m.Manifest?.Guid == guid);

    /// <summary>Reports on the calling thread; the window's own progress posts to the UI thread.</summary>
    internal sealed class Relay<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value) => report(value);
    }
}
