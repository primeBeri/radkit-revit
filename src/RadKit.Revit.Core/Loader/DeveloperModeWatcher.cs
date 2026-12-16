using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Autodesk.Revit.UI;
using RadKit.Revit.Core.Commands;
using RadKit.Revit.Core.Icons;
using Serilog;

namespace RadKit.Revit.Core.Loader;

/// <summary>
/// Monitors module directories for DLL and icon-PNG changes. A DLL change raises an
/// ExternalEvent to prompt the developer to reload the affected module (full hot-reload,
/// confirmed via TaskDialog). An icon PNG change raises a separate ExternalEvent that
/// silently refreshes that module's ribbon-button icons — no confirmation, since it is a
/// cosmetic-only change rather than a code/ALC reload (TASK-037 follow-up). Only instantiated
/// when <c>developer-mode: true</c> in config.huml — zero overhead in production.
/// </summary>
internal sealed class DeveloperModeWatcher : IDisposable
{
    private readonly ModuleLoader _moduleLoader;
    private readonly DevReloadHandler _handler;
    private readonly ExternalEvent _externalEvent;
    private readonly IconRefreshHandler _iconRefreshHandler;
    private readonly ExternalEvent _iconRefreshExternalEvent;
    private readonly string _modulesRootDirectory;

    private readonly FileSystemWatcher _fsw;
    private readonly Dictionary<string, Timer> _dllDebounceTimers;
    private readonly Dictionary<string, Timer> _iconDebounceTimers;
    private readonly object _lock;

    /// <summary>
    /// Creates the watcher but does not start raising events. Call
    /// <see cref="StartWatching"/> after modules have finished loading.
    /// </summary>
    /// <param name="moduleLoader">The loader whose Modules list is queried on each FSW event.</param>
    /// <param name="handler">The ExternalEvent handler that shows the reload TaskDialog.</param>
    /// <param name="externalEvent">The ExternalEvent used to bridge thread-pool → Revit API thread for DLL reloads.</param>
    /// <param name="iconRefreshHandler">The ExternalEvent handler that silently refreshes icons.</param>
    /// <param name="iconRefreshExternalEvent">The ExternalEvent used to bridge thread-pool → Revit API thread for icon refreshes.</param>
    /// <param name="modulesRootDirectory">Root directory passed to FileSystemWatcher.</param>
    public DeveloperModeWatcher(
        ModuleLoader moduleLoader,
        DevReloadHandler handler,
        ExternalEvent externalEvent,
        IconRefreshHandler iconRefreshHandler,
        ExternalEvent iconRefreshExternalEvent,
        string modulesRootDirectory)
    {
        _moduleLoader = moduleLoader;
        _handler = handler;
        _externalEvent = externalEvent;
        _iconRefreshHandler = iconRefreshHandler;
        _iconRefreshExternalEvent = iconRefreshExternalEvent;
        _modulesRootDirectory = modulesRootDirectory;

        _dllDebounceTimers = new Dictionary<string, Timer>(StringComparer.OrdinalIgnoreCase);
        _iconDebounceTimers = new Dictionary<string, Timer>(StringComparer.OrdinalIgnoreCase);
        _lock = new object();

        _fsw = new FileSystemWatcher(modulesRootDirectory)
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName,
            IncludeSubdirectories = true,
            EnableRaisingEvents = false  // CRITICAL: not enabled until StartWatching() is called
        };
        _fsw.Filters.Add("*.dll");
        _fsw.Filters.Add("*.png");

        _fsw.Changed += OnFswEvent;
        _fsw.Created += OnFswEvent;

        Log.Information("DeveloperModeWatcher: created, watching {Dir}", modulesRootDirectory);
    }

    /// <summary>
    /// Arms the file system watcher. Call this after all modules have been loaded and
    /// the ribbon has been built so that initial DLL writes during startup are ignored.
    /// </summary>
    public void StartWatching()
    {
        _fsw.EnableRaisingEvents = true;
        Log.Information("DeveloperModeWatcher: watching started");
    }

    /// <summary>
    /// Cancels any pending DLL-reload and icon-refresh debounce timers for the given module
    /// GUID. Called by <see cref="RadKit.Revit.Core.App.DisableModule"/> before handing off to
    /// ModuleLoader so a late-firing timer cannot trigger a phantom reload/refresh on an
    /// already-disabled module (INT-02).
    /// </summary>
    public void CancelPendingTimer(Guid moduleGuid)
    {
        string? dirPath;

        lock (_lock)
        {
            // Resolve DirectoryPath from the loader's module list by GUID
            dirPath = null;
            foreach (var record in _moduleLoader.SnapshotModules())
            {
                if (record.Manifest?.Guid == moduleGuid)
                {
                    dirPath = record.DirectoryPath;
                    break;
                }
            }

            if (dirPath is null)
            {
                Log.Debug("CancelPendingTimer: no module record found for {Guid} — nothing to cancel", moduleGuid);
                return;
            }

            if (_dllDebounceTimers.TryGetValue(dirPath, out var dllTimer))
            {
                dllTimer.Dispose();
                _dllDebounceTimers.Remove(dirPath);
                Log.Information("CancelPendingTimer: cancelled pending DLL FSW timer for {Guid} ({DirPath})", moduleGuid, dirPath);
            }

            if (_iconDebounceTimers.TryGetValue(dirPath, out var iconTimer))
            {
                iconTimer.Dispose();
                _iconDebounceTimers.Remove(dirPath);
                Log.Information("CancelPendingTimer: cancelled pending icon FSW timer for {Guid} ({DirPath})", moduleGuid, dirPath);
            }
            // If no timer entry exists — no-op (common case when no FSW event was pending)
        }

        // Also purge entries already queued in the handlers (timer fired, event raised, Execute
        // not yet run) — TASK-065. Belt and braces: both Execute paths re-verify Active anyway.
        _handler.RemovePending(dirPath);
        _iconRefreshHandler.RemovePending(ModuleChangeRouter.IconDirectoryOf(dirPath));
    }

    /// <summary>
    /// Handles FSW Changed and Created events. Fires on a thread-pool thread.
    /// Branches on extension: a *.dll write debounces toward the full reload-confirm
    /// pipeline; a *.png write debounces toward the silent icon-refresh pipeline.
    /// </summary>
    private void OnFswEvent(object sender, FileSystemEventArgs e)
    {
        try
        {
            if (string.Equals(Path.GetExtension(e.FullPath), ".png", StringComparison.OrdinalIgnoreCase))
            {
                OnIconFileChanged(e.FullPath);
                return;
            }

            OnDllFileChanged(e.FullPath);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "DeveloperModeWatcher: error in OnFswEvent for {Path}", e.FullPath);
        }
    }

    /// <summary>
    /// Matches a changed *.dll path to a module a reload applies to (Active, or retryable from Error) and starts (or resets)
    /// an 800 ms debounce timer for that module directory.
    /// </summary>
    private void OnDllFileChanged(string fullPath)
    {
        // The Active module whose folder holds the changed file, or one in Error a reload would retry (TASK-105):
        // matched up to a separator, longest first, so rebuilding X.DrawingSet never prompts for X.Draw (CQ-39,
        // ModuleChangeRouterTests).
        var matched = ModuleChangeRouter.RouteRebuild(fullPath, _moduleLoader.SnapshotModules());

        if (matched is null)
        {
            Log.Debug("DeveloperModeWatcher: no reloadable module matched path {Path}", fullPath);
            return;
        }

        var dirPath = matched.DirectoryPath;

        Log.Debug("DeveloperModeWatcher: DLL FSW event for {DirPath}, debouncing 800ms", dirPath);

        lock (_lock)
        {
            if (_dllDebounceTimers.TryGetValue(dirPath, out var existing))
            {
                // Reset the existing timer — collapses rapid successive events into one
                existing.Change(800, Timeout.Infinite);
            }
            else
            {
                var timer = new Timer(OnDebounceExpired, dirPath, 800, Timeout.Infinite);
                _dllDebounceTimers[dirPath] = timer;
            }
        }
    }

    /// <summary>
    /// Called 800 ms after the last DLL FSW event for a module directory. Verifies a reload
    /// still applies to the module, then raises the ExternalEvent so the API thread can
    /// show the reload TaskDialog.
    /// </summary>
    private void OnDebounceExpired(object? state)
    {
        var dirPath = (string)state!;

        try
        {
            lock (_lock)
            {
                if (_dllDebounceTimers.TryGetValue(dirPath, out var timer))
                {
                    _dllDebounceTimers.Remove(dirPath);
                    timer.Dispose();
                }
            }

            // Re-verify the module can still be reloaded (Active, or retryable from Error: TASK-105) before raising
            var modules = _moduleLoader.SnapshotModules();
            var record = modules.FirstOrDefault(
                m => m.DirectoryPath.Equals(dirPath, StringComparison.OrdinalIgnoreCase));

            if (record is null || !ModuleChangeRouter.IsReloadable(record, modules))
                return;

            Log.Debug("DeveloperModeWatcher: DLL debounce expired for {DirPath}, raising ExternalEvent", dirPath);

            _handler.SetPending(dirPath); // by folder: a module whose module.huml never parsed has no GUID (TASK-304)
            _externalEvent.Raise(); // no-op if already queued — Revit drops duplicate raises
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "DeveloperModeWatcher: error in OnDebounceExpired for {DirPath}", dirPath);
        }
    }

    /// <summary>
    /// Matches a changed *.png path to an Active module record and starts (or resets)
    /// an 800 ms debounce timer for that module directory. Kept independent of the DLL
    /// debounce timers (TASK-037 follow-up) so an icon edit never collapses into — or
    /// is collapsed by — a pending DLL reload for the same module.
    /// </summary>
    private void OnIconFileChanged(string fullPath)
    {
        var matched = ModuleChangeRouter.Route(fullPath, _moduleLoader.SnapshotModules());

        if (matched is null)
        {
            Log.Debug("DeveloperModeWatcher: no active module matched icon path {Path}", fullPath);
            return;
        }

        var dirPath = matched.DirectoryPath;

        Log.Debug("DeveloperModeWatcher: icon FSW event for {DirPath}, debouncing 800ms", dirPath);

        lock (_lock)
        {
            if (_iconDebounceTimers.TryGetValue(dirPath, out var existing))
            {
                existing.Change(800, Timeout.Infinite);
            }
            else
            {
                var timer = new Timer(OnIconDebounceExpired, dirPath, 800, Timeout.Infinite);
                _iconDebounceTimers[dirPath] = timer;
            }
        }
    }

    /// <summary>
    /// Called 800 ms after the last icon FSW event for a module directory. Verifies the
    /// module is still Active then raises the icon-refresh ExternalEvent — no confirmation
    /// dialog, unlike <see cref="OnDebounceExpired"/>, since refreshing an icon is cosmetic
    /// only and carries none of a DLL reload's risk.
    /// </summary>
    private void OnIconDebounceExpired(object? state)
    {
        var dirPath = (string)state!;

        try
        {
            lock (_lock)
            {
                if (_iconDebounceTimers.TryGetValue(dirPath, out var timer))
                {
                    _iconDebounceTimers.Remove(dirPath);
                    timer.Dispose();
                }
            }

            var record = _moduleLoader.SnapshotModules().FirstOrDefault(
                m => m.DirectoryPath.Equals(dirPath, StringComparison.OrdinalIgnoreCase));

            if (record is null || record.State != ModuleState.Active)
                return;

            var moduleIconDir = ModuleChangeRouter.IconDirectoryOf(dirPath);

            Log.Debug("DeveloperModeWatcher: icon debounce expired for {DirPath}, raising icon-refresh ExternalEvent", dirPath);

            _iconRefreshHandler.SetPending(moduleIconDir);
            _iconRefreshExternalEvent.Raise(); // no-op if already queued — Revit drops duplicate raises
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "DeveloperModeWatcher: error in OnIconDebounceExpired for {DirPath}", dirPath);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _fsw.EnableRaisingEvents = false;
        _fsw.Changed -= OnFswEvent;
        _fsw.Created -= OnFswEvent;

        lock (_lock)
        {
            foreach (var timer in _dllDebounceTimers.Values)
                timer.Dispose();
            _dllDebounceTimers.Clear();

            foreach (var timer in _iconDebounceTimers.Values)
                timer.Dispose();
            _iconDebounceTimers.Clear();
        }

        _fsw.Dispose();
        Log.Information("DeveloperModeWatcher: disposed");
    }
}
