using System;
using System.Collections.Generic;
using Autodesk.Revit.UI;
using RadKit.Revit.Core.Loader;
using Serilog;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// ExternalEvent handler for the developer-mode auto-reload prompt.
/// Raised by <see cref="DeveloperModeWatcher"/> when a module DLL changes on disk.
/// Runs on Revit's API thread — safe to call TaskDialog and ReloadModule from here.
/// </summary>
internal sealed class DevReloadHandler : IExternalEventHandler
{
    /// <summary>The rebuilt modules awaiting the prompt: a coalescing set, headless-tested (TASK-065, TASK-191).</summary>
    private readonly PendingReloadQueue _pending = new();

    /// <summary>
    /// Queues the folder of a module to reload (TASK-304: a module whose module.huml never parsed has no GUID). Called from
    /// the thread-pool FSW callback before ExternalEvent.Raise() so that Execute() sees the value.
    /// </summary>
    public void SetPending(string moduleDirectory) => _pending.Add(moduleDirectory);

    /// <summary>
    /// Removes a queued module, if present. Called by
    /// <see cref="DeveloperModeWatcher.CancelPendingTimer"/> when a module is disabled so an
    /// already-raised-but-not-yet-executed event cannot prompt for it (belt and braces — Execute
    /// also re-verifies each module can still be reloaded).
    /// </summary>
    public void RemovePending(string moduleDirectory) => _pending.Remove(moduleDirectory);

    /// <inheritdoc />
    public void Execute(UIApplication uiApp)
    {
        try
        {
            // INT-01: while an operation holds the flag, Drain defers without draining. A guard only: every holder
            // runs inside a command, and Revit runs this Execute only after the command ends, by when the flag is
            // clear, so a raise made during an operation prompts then (seen in Revit 2026, TASK-236).
            // It returns only the queued modules a reload still applies to: Active, or in Error and retryable
            // (TASK-105); ones disabled or unloaded since the FSW event fired are skipped.
            var inProgress = App.Current?.IsOperationInProgress == true;
            var records = _pending.Drain(inProgress, App.Current?.ModuleLoader.Modules ?? Array.Empty<ModuleRecordState>());
            if (records.Count == 0)
            {
                Log.Debug(inProgress
                    ? "DevReloadHandler: operation in progress — deferring reload prompt"
                    : "DevReloadHandler: nothing to prompt for (queue empty, or no queued module can still be reloaded)");
                return;
            }

            var prompt = DevReloadPrompt.Build(records);
            var dlg = new TaskDialog("RAD·kit — Developer Reload");
            dlg.MainContent = prompt.Content;
            dlg.AddCommandLink(TaskDialogCommandLinkId.CommandLink1, prompt.ReloadLabel);
            dlg.AddCommandLink(TaskDialogCommandLinkId.CommandLink2, "Dismiss");
            dlg.DefaultButton = TaskDialogResult.CommandLink2;

            var result = dlg.Show();

            if (result == TaskDialogResult.CommandLink1)
            {
                // ONE coalesced advisory per reload batch (TASK-106) — collect every module's
                // report and publish once; per-module notices are suppressed via publishNotice.
                var reports = new List<Ribbon.RibbonSyncReport>();
                foreach (var record in records)
                {
                    var report = App.Current?.ReloadModuleAt(record.DirectoryPath, uiApp, publishNotice: false);
                    if (report is not null)
                        reports.Add(report);
                }
                Ribbon.RibbonSyncNotice.Publish(reports);
            }
            // else: developer dismissed — no action
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "DevReloadHandler: unexpected error during Execute");
        }
    }

    /// <inheritdoc />
    public string GetName() => "DevReloadHandler";
}
