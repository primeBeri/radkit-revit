using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.UI;
using RadKit.Revit.Core.Loader;
using Serilog;

namespace RadKit.Revit.Core.Icons;

/// <summary>
/// ExternalEvent handler that refreshes a module's ribbon-button icons from disk.
/// Raised by <see cref="RadKit.Revit.Core.Loader.DeveloperModeWatcher"/> when an icon PNG
/// changes on disk during a developer-mode session (TASK-037 follow-up). Runs on Revit's API
/// thread — safe to set PushButton.Image/LargeImage from here.
/// Unlike <see cref="RadKit.Revit.Core.Commands.DevReloadHandler"/>, no confirmation dialog is
/// shown: refreshing an icon is a cosmetic-only change, not a code/ALC reload, so it is safe to
/// apply silently.
/// </summary>
internal sealed class IconRefreshHandler : IExternalEventHandler
{
    /// <summary>
    /// Module icon directories to refresh, queued by DeveloperModeWatcher (thread-pool threads)
    /// before calling ExternalEvent.Raise(). A SET, not a single slot — same batch-rebuild
    /// rationale as <c>PendingReloadQueue</c> (TASK-065, QC-02): with one field, a
    /// multi-module icon batch kept only the last <see cref="SetPending"/> and silently skipped
    /// the rest.
    /// </summary>
    private readonly HashSet<string> _pendingModuleIconDirs = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _dirLock = new();

    /// <summary>
    /// Queues a module icon directory to refresh. Called from the thread-pool FSW callback
    /// before ExternalEvent.Raise() so that Execute() sees the value.
    /// </summary>
    public void SetPending(string moduleIconDir)
    {
        lock (_dirLock)
            _pendingModuleIconDirs.Add(moduleIconDir);
    }

    /// <summary>
    /// Removes a queued icon directory, if present. Called by
    /// <see cref="RadKit.Revit.Core.Loader.DeveloperModeWatcher.CancelPendingTimer"/> when a
    /// module is disabled so an already-raised-but-not-yet-executed event cannot refresh it.
    /// </summary>
    public void RemovePending(string moduleIconDir)
    {
        lock (_dirLock)
            _pendingModuleIconDirs.Remove(moduleIconDir);
    }

    /// <inheritdoc />
    public void Execute(UIApplication uiApp)
    {
        List<string> pending;
        lock (_dirLock)
        {
            pending = _pendingModuleIconDirs.ToList();
            _pendingModuleIconDirs.Clear();
        }

        // Re-check each module is still Active (icons.md): one disabled or unloaded since its timer fired
        // must not get a late refresh. The policy is ModuleChangeRouter's, headless-tested.
        var modules = App.Current?.ModuleLoader.Modules ?? Array.Empty<ModuleRecordState>();

        // Per-directory isolation — one module's bad icon must not skip the rest of the batch.
        foreach (var moduleIconDir in pending)
        {
            if (!ModuleChangeRouter.IsActiveModuleIconDirectory(moduleIconDir, modules))
            {
                Log.Debug("IconRefreshHandler: module of {ModuleIconDir} is no longer Active — skipping", moduleIconDir);
                continue;
            }

            try
            {
                ThemeManager.RefreshModuleIcons(moduleIconDir);
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "IconRefreshHandler: failed to refresh icons in {ModuleIconDir}", moduleIconDir);
            }
        }
    }

    /// <inheritdoc />
    public string GetName() => "IconRefreshHandler";
}
