using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using Huml.Net.Serialization;
using Huml.Net.Versioning;
using RadKit.Revit.Core.Config;
using RadKit.Revit.Core.Services;
using RadKit.Revit.SDK;
using Serilog;
using HumlApi = Huml.Net.HumlSerializer;

namespace RadKit.Revit.Core.Loader;

/// <summary>
/// Orchestrates the full RAD·kit module lifecycle: discovery, shadow copy,
/// ALC load, OnLoad/OnRevitStartup dispatch, hot-reload (unload + reload),
/// and per-module reload/disable/enable operations.
/// </summary>
internal sealed class ModuleLoader
{
    private readonly List<ModuleRecordState> _modules = new();
    private readonly object _modulesLock = new();
    private readonly IModuleActivator _moduleActivator;
    private readonly IDisabledModulesStore _disabledStore;
    private readonly IModuleRibbonSync _ribbonSync;
    private readonly int? _runningRevitYear;
    private readonly IModuleLoadMarkers _loadMarkers;
    private bool _crashMarkersRead;
    private ILookup<Guid, ModuleLoadMarker>? _startCrashed;
    private List<ModuleLoadMarker> _keptOutAfterCrash = [];
    private CoreConfig _config = new();
    // Single source: ManifestHuml.Options (TASK-092) — the update-staging reconciler parses the
    // same module.huml format and must never drift onto different converters.
    private static readonly HumlOptions KebabCaseOptions = ManifestHuml.Options;

    /// <summary>
    /// Creates a module loader. <paramref name="moduleActivator"/> defaults to the production
    /// reflection-based activator; tests inject a fake to supply an in-memory module without a
    /// compiled DLL. <paramref name="disabledStore"/> defaults to the per-user file store; tests
    /// inject a fake so the disabled-on-scan branch is deterministic without touching the real
    /// %APPDATA% file (TASK-043 — see <c>.claude/rules/loader.md</c>).
    /// <paramref name="runningRevitYear"/> is the host Revit's year (e.g. 2026) used by the
    /// compatibility gate (TASK-079); null means "unknown" and skips the Revit-year checks. The
    /// year is a constructor parameter — NOT derived here from the revitApplication object —
    /// because casting to UIControlledApplication/UIApplication in a method the headless tests
    /// execute would JIT-load RevitAPIUI (the win-error-126 wall, see .claude/rules/loader.md);
    /// App.OnStartup resolves it from ControlledApplication.VersionNumber in Revit-bound code.
    /// <paramref name="ribbonSync"/> defaults to the RibbonBuilder-backed implementation; tests
    /// inject a fake so reload, update, disable and enable run headless (TASK-161).
    /// <paramref name="loadMarkers"/> defaults to the year's crash-on-load markers (TASK-178); none with no year.
    /// </summary>
    internal ModuleLoader(
        IModuleActivator? moduleActivator = null,
        IDisabledModulesStore? disabledStore = null,
        int? runningRevitYear = null,
        IModuleRibbonSync? ribbonSync = null,
        IModuleLoadMarkers? loadMarkers = null)
    {
        _loadMarkers = loadMarkers ?? (new Updates.RadKitPaths(runningRevitYear).LoadMarkers is { } markers
            ? new ModuleLoadMarkers(markers)
            : NoModuleLoadMarkers.Instance);
        _moduleActivator = moduleActivator ?? new ReflectionModuleActivator();
        // Year-scoped store (MV-03, TASK-081): the default store follows the running year so
        // side-by-side Revit versions keep independent disable sets. No year (a test's bare loader) = no file (TASK-111).
        _disabledStore = disabledStore ?? (runningRevitYear is int year
            ? new FileDisabledModulesStore(year)
            : new SessionDisabledModulesStore());
        _runningRevitYear = runningRevitYear;
        _ribbonSync = ribbonSync ?? new RibbonBuilderModuleSync();
        StagingRoot = runningRevitYear is int stagingYear ? Updates.UpdateStaging.DefaultRootFor(stagingYear) : null;
    }

    /// <summary>
    /// The folder holding every module's data directory; <see langword="null"/> means
    /// <c>%APPDATA%\RadKit\Revit\Data</c>. A test seam, so a test's modules never write the real profile (TASK-086).
    /// </summary>
    internal string? ModuleDataRoot { get; init; }

    /// <summary>
    /// Sets the config the loader passes to modules. <c>App</c> calls it as soon as config.huml loads,
    /// so Reload Modules uses the user's config even when the startup scan never ran (TASK-145).
    /// </summary>
    internal void UseConfig(CoreConfig config) => _config = config;

    internal const string PendingApplyMessage =
        "Its update did not finish: it stopped part-way, or another Revit is applying it now, so its folder may not hold " +
        "a version that can run. If another Revit of this year is starting or updating modules, press Retry once it has " +
        "finished. Otherwise restart Revit (with any other Revit of this year closed): the update is then finished or " +
        "undone, and the module loads.";

    internal const string UnsettledRollbackMessage =
        "Its update is being rolled back, but a file in its folder was in use, so the rollback could not finish. " +
        "Close what uses the module's files and restart Revit: the rollback then finishes and the previous version loads.";

    /// <summary>The year's staging root, read for a rollback still open before a module loads (TASK-287); null = no
    /// check. Defaults from the running year; a test sets its own.</summary>
    internal string? StagingRoot { get; init; }

    /// <summary>
    /// The GUIDs of this start's pending updates (TASK-313): the start-up reconcile began their applies, so the start-up
    /// scan owns their journals and loads a swap-done folder to confirm it. Any other journal still pending is refused at
    /// start-up too (<see cref="PendingApplyMessage"/>): another same-year Revit's in-session apply, or one a skipped
    /// reconcile left. Set by App before the scan; empty when the reconcile was skipped.
    /// </summary>
    internal IReadOnlySet<Guid> StartupApplies { get; set; } = new HashSet<Guid>();

    /// <summary>Number of modules currently in Active state.</summary>
    public int LoadedCount => _modules.Count(m => m.State == ModuleState.Active);

    /// <summary>Number of modules currently in Error state.</summary>
    public int FailedCount => _modules.Count(m => m.State == ModuleState.Error);

    /// <summary>Read-only view of all tracked module records.</summary>
    public IReadOnlyList<ModuleRecordState> Modules => _modules;

    /// <summary>
    /// Returns a point-in-time snapshot copy of the module records. Safe to call
    /// from any thread (e.g. FileSystemWatcher callbacks in developer mode).
    /// Callers on the Revit UI thread may continue to use <see cref="Modules"/>.
    /// </summary>
    public IReadOnlyList<ModuleRecordState> SnapshotModules()
    {
        lock (_modulesLock)
            return _modules.ToArray();
    }

    /// <summary>
    /// Initial load at Revit startup. Called from App.OnStartup().
    /// Scans the modules directory from config, shadow-copies, and loads each module.
    /// Modules listed in DisabledModulesStore are discovered but not loaded (State = Disabled).
    /// Does NOT dispatch OnRevitStartup — call DispatchRevitStartup() after RibbonBuilder.BuildAll().
    /// </summary>
    public void LoadAllWithoutStartup(string modulesDirectory, object revitApplication, CoreConfig config)
    {
        _config = config;
        lock (_modulesLock)
            _modules.Clear();

        // TASK-178: the first scan (Revit's start) reads the markers left by a Revit that stopped while a module's
        // OnLoad or OnRevitStartup ran; they hold for this start's loads and rollbacks, until EndStartup. A later scan (Reload
        // Modules) is the user's retry, so it never reads them, even when the first found no modules folder.
        _keptOutAfterCrash = [];
        var startupScan = !_crashMarkersRead;
        // The first scan confirms this start's applies, so their journals, and only theirs, are its own (TASK-303, TASK-313).
        IReadOnlySet<Guid> ownedApplies = startupScan ? StartupApplies : new HashSet<Guid>();
        _startCrashed = _crashMarkersRead ? null : _loadMarkers.ReadCrashed().ToLookup(m => m.Guid);
        _crashMarkersRead = true;

        if (!Directory.Exists(modulesDirectory))
        {
            Log.Warning("Modules directory not found: {ModulesDirectory}. No modules loaded.", modulesDirectory);
            return;
        }

        var disabledGuids = _disabledStore.Load();

        foreach (var dir in Directory.EnumerateDirectories(modulesDirectory))
        {
            if (Updates.UpdateStaging.IsTransientModulesFolder(dir))
            {
                Log.Debug("Skipping {Directory}: an update's leftover, not a module", dir);
                continue;
            }

            var humlPath = Path.Combine(dir, "module.huml");
            if (!File.Exists(humlPath))
                continue; // Not a module directory — silently skip

            var record = new ModuleRecordState { DirectoryPath = dir };
            lock (_modulesLock)
                _modules.Add(record);
            LoadModuleIsolated(record, revitApplication, ownsPendingApply: false, disabledGuids, _startCrashed, ownedApplies);
        }
    }

    /// <summary>
    /// The modules this start kept out because a marker showed Revit stopped while their OnLoad or OnRevitStartup ran
    /// (TASK-178), rollbacks included; empty after a later scan. App reports those still not Active in the Output window.
    /// </summary>
    public IReadOnlyList<ModuleLoadMarker> KeptOutAfterCrash => _keptOutAfterCrash;

    /// <summary>
    /// The year's crash markers now, re-read from disk (TASK-291): every module version a Revit that has ended stopped
    /// in. The update plan leaves such a version unselected. Read it on the UI thread, with the installed snapshot.
    /// </summary>
    public IReadOnlyList<ModuleLoadMarker> ReadCrashMarkers() => _loadMarkers.ReadCrashed();

    /// <summary>
    /// Start-up is over: this start's crash markers no longer apply (TASK-178). A version an in-session rollback
    /// restores was running in this session, so it passed the start-up check or the user has retried it.
    /// </summary>
    public void EndStartup() => _startCrashed = null;

    /// <summary>
    /// <see cref="LoadModule"/> guards the steps it expects to fail; anything else (e.g. <c>Validate()</c>
    /// on a literal <c>panels: null</c>) must still fail only this module, never the scan or the start-up
    /// rollback that called it (TASK-145, V1-06).
    /// </summary>
    private void LoadModuleIsolated(ModuleRecordState record, object revitApplication, bool ownsPendingApply,
        HashSet<Guid>? disabledGuids = null, ILookup<Guid, ModuleLoadMarker>? crashed = null,
        IReadOnlySet<Guid>? ownedApplies = null)
    {
        try
        {
            LoadModule(record, revitApplication, ownsPendingApply, disabledGuids, crashed, ownedApplies);
        }
        catch (Exception ex)
        {
            SetError(record, $"Unexpected failure loading module: {ex.Message}", ex);
        }
        ReleaseIfLoadFailed(record);
    }

    /// <summary>
    /// TASK-207: a load that failed after its instance was created releases it now, rather than leaving it to be
    /// overwritten by the record's next load: no OnUnload after a failed OnLoad (which nulled the module), OnUnload after
    /// a later throw (registering its commands, say). Called once <see cref="LoadModule"/> has returned, never inside
    /// it: its frame holds the activator's ALC, which would pin it through the wait.
    /// </summary>
    private static void ReleaseIfLoadFailed(ModuleRecordState record)
    {
        if (record.State != ModuleState.Error || !HoldsLoadContext(record))
            return;
        if (record.Manifest is not null)
            Ribbon.CommandRegistry.UnregisterModule(record.Manifest.Guid);
        ReleaseFailedLoadAndCopy(record);
    }

    /// <summary>
    /// Whether the record still holds its ALC. Read only through here in a method that releases it: a
    /// <c>record.LoadContext</c> read in the frame that waits for the unload pins the ALC (loader.md, TASK-122).
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool HoldsLoadContext(ModuleRecordState record) => record.LoadContext is not null;

    /// <summary>
    /// Dispatches OnRevitStartup to all Active modules.
    /// Called from App.OnStartup() after RibbonBuilder.BuildAll() has finished,
    /// ensuring the ribbon is fully built before modules receive the startup event.
    /// Also called from ReloadAll() after ribbon panels are rebuilt.
    /// </summary>
    public void DispatchRevitStartup(object revitApplication)
    {
        foreach (var record in _modules.Where(m => m.State == ModuleState.Active).ToList())
            StartOrRelease(record, revitApplication);
    }

    /// <summary>
    /// Runs the module's OnRevitStartup; when it throws, releases the module at once (TASK-293): its panels are hidden,
    /// its commands dropped and its instance given OnUnload, so no button of a module in Error runs its command. The
    /// release waits for the unload, so it runs here, after <see cref="RunOnRevitStartup"/> has returned with the module
    /// reference (loader.md).
    /// </summary>
    private void StartOrRelease(ModuleRecordState record, object revitApplication)
    {
        if (!RunOnRevitStartup(record, revitApplication))
            ReleaseAfterFailure(record, "its OnRevitStartup threw");
    }

    /// <summary>
    /// <see cref="ReleaseErrorInstance"/> for a module whose OnLoad returned and whose next step then threw (TASK-293,
    /// TASK-329), so no button of a module in Error runs its command. One module's release must not stop the next module's
    /// start-up or sync (V1-06): its steps guard themselves, and this catch is the backstop.
    /// </summary>
    private void ReleaseAfterFailure(ModuleRecordState record, string cause)
    {
        try { ReleaseErrorInstance(record); }
        catch (Exception ex) { Log.Warning(ex, "Releasing {ModuleId} after {Cause} failed", record.Manifest?.Id, cause); }
    }

    /// <summary>
    /// The backstop release of an instance in Error still held (Disable, Reload Modules, an update, Remove, Retry): a release
    /// that failed part-way before (TASK-271). One that throws again never escapes the command (TASK-336); its ALC is still
    /// loaded, so only a restart may load the module again. Returns whether it released without throwing.
    /// </summary>
    private bool TryReleaseErrorInstance(ModuleRecordState record, string caller)
    {
        try
        {
            ReleaseErrorInstance(record);
            return true;
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "{Caller}: {ModuleId}'s earlier load could not be released; it stays loaded until Revit restarts",
                caller, record.Manifest?.Id);
            if (HoldsLoadContext(record))
                record.RestartRequiredReason = UnreleasedLoadReason;
            return false;
        }
    }

    internal const string UnreleasedLoadReason =
        "Its earlier load could not be released, so it stays loaded until Revit restarts. Restart Revit to load it again.";

    /// <summary>
    /// The module's OnRevitStartup, inside its load marker (TASK-178): a throw puts it in Error; a Revit that stops
    /// inside it leaves the marker for the next start. Returns whether it returned. Out of line, so the module reference
    /// it reads never outlives this frame (loader.md).
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private bool RunOnRevitStartup(ModuleRecordState record, object revitApplication)
    {
        var manifest = record.Manifest!;
        var returned = false;
        _loadMarkers.Enter(manifest.Guid, ModuleLoadPhase.OnRevitStartup, manifest.Id, manifest.Version);
        try
        {
            record.Module!.OnRevitStartup(revitApplication);
            returned = true;
        }
        catch (Exception ex)
        {
            SetError(record, $"Module threw during OnRevitStartup(): {ex.Message}", ex);
        }
        finally
        {
            _loadMarkers.Leave(manifest.Guid, manifest.Version, returned);
        }
        return returned;
    }

    /// <summary>
    /// Returns the ModuleRecordState for the given module GUID, or null if not found or not Active.
    /// Used by RadKitCommandProxy to locate the module's ALC for command dispatch.
    /// </summary>
    public ModuleRecordState? FindRecord(Guid moduleGuid)
        => _modules.FirstOrDefault(m => m.Manifest?.Guid == moduleGuid && m.State == ModuleState.Active);

    /// <summary>
    /// Hot-reload: hides module ribbon panels, clears command registry, unloads all active modules,
    /// re-scans the modules directory, reloads, rebuilds ribbon, and dispatches OnRevitStartup.
    /// Disabled modules are re-discovered and remain disabled (state preserved via persistent store).
    /// Called from ReloadModulesCommand on the Revit event thread.
    /// </summary>
    public List<Ribbon.RibbonSyncReport> ReloadAll(string modulesDirectory, object revitApplication)
    {
        // Ribbon-presentation state (owned panels, tracked buttons, and what they were built from) lives in
        // ModuleRibbonRegistry keyed by GUID (TASK-309), so it survives the _modules.Clear() below with no snapshot
        // here: the sync diffs each module against what was built (TASK-192), whatever its records parsed since.

        // Hide panels and clear registry before unloading each active module
        foreach (var record in _modules.Where(m => m.State == ModuleState.Active).ToList())
        {
            TryHidePanels(record, "ReloadAll");
            if (record.Manifest is not null)
                Ribbon.CommandRegistry.UnregisterModule(record.Manifest.Guid);
            UnloadModule(record);
        }
        // An instance in Error still held is owed OnUnload before it is replaced (TASK-271). Nothing leaves one held since
        // TASK-329, which releases a failed sync at once; this is the backstop for a release that failed part-way.
        foreach (var record in _modules.Where(m => m.State == ModuleState.Error && HoldsLoadContext(m)).ToList())
            TryReleaseErrorInstance(record, "ReloadAll");

        // A panel Revit refused at start-up stays missing for the session, and so does its note (TASK-214).
        var notesByDir = _modules
            .Where(m => m.Notes.Count > 0)
            .ToDictionary(m => m.DirectoryPath, m => m.Notes.ToList(), StringComparer.OrdinalIgnoreCase);

        // Re-scan and load modules (without OnRevitStartup) — this calls _modules.Clear()
        LoadAllWithoutStartup(modulesDirectory, revitApplication, _config);

        foreach (var record in _modules)
            if (notesByDir.TryGetValue(record.DirectoryPath, out var notes))
                foreach (var note in notes)
                    record.AddNote(note);

        // Diff-based ribbon sync for each module now Active, as the single-module ReloadModule path does (RBN-01/02).
        // A module that is not Active is not synced, so its panels keep what they were built from for its next sync. A
        // sync that throws ends only its module in Error and releases it (TASK-329), and the dispatch below skips it (TASK-308).
        var reports = new List<Ribbon.RibbonSyncReport>();
        foreach (var record in _modules.Where(m => m.State == ModuleState.Active).ToList())
            if (TrySyncRibbon(record, revitApplication) is { } report)
                reports.Add(report);

        // Dispatch OnRevitStartup after ribbon is synced
        DispatchRevitStartup(revitApplication);
        return reports;
    }

    /// <summary>
    /// Reloads a single module without affecting any other loaded modules.
    /// Unloads the current ALC, re-parses module.huml (picks up manifest changes),
    /// loads a fresh ALC, and rebuilds the ribbon for that module only. A module in Error is reloaded by the cause of its
    /// Error (TASK-105, see the overload); a no-op for any other module.
    /// </summary>
    public Ribbon.RibbonSyncReport? ReloadModule(Guid moduleGuid, object revitApplication)
        => ReloadModule(moduleGuid, revitApplication, out _);

    /// <summary>
    /// <see cref="ReloadModule(Guid, object)"/>, which also reloads a module in Error that owns its GUID and is not
    /// disabled, by the cause of its Error (TASK-105, <see cref="ErrorRecovery"/>). <paramref name="warning"/> is for
    /// the Output window: the reload was refused because the module did not unload, or it left a leaked copy behind
    /// (AC#8); null otherwise.
    /// </summary>
    public Ribbon.RibbonSyncReport? ReloadModule(Guid moduleGuid, object revitApplication, out string? warning)
    {
        warning = null;
        var record = FindReloadable(moduleGuid);
        if (record is null)
        {
            Log.Warning("ReloadModule: no Active module, nor one in Error that can be retried, with GUID {Guid}", moduleGuid);
            return null;
        }
        return Reload(record, revitApplication, out warning);
    }

    /// <summary>
    /// <see cref="ReloadModule(Guid, object, out string?)"/> for the module in <paramref name="directory"/> (TASK-304): the
    /// developer loop and a row's Retry find their module by its folder, so one whose module.huml never parsed (no GUID)
    /// is reloaded too, once fixed. A record with a GUID must own it, as by GUID.
    /// </summary>
    public Ribbon.RibbonSyncReport? ReloadModuleAt(string directory, object revitApplication, out string? warning)
    {
        warning = null;
        var record = FindRecordByDirectory(directory);
        if (record is null || !IsReloadable(record))
        {
            Log.Warning("ReloadModule: no Active module, nor one in Error that can be retried, in {Directory}", directory);
            return null;
        }
        return Reload(record, revitApplication, out warning);
    }

    /// <summary>The body of both reloads: an Active module is unloaded and loaded again; one in Error is retried.</summary>
    private Ribbon.RibbonSyncReport? Reload(ModuleRecordState record, object revitApplication, out string? warning)
    {
        warning = null;
        if (record.State == ModuleState.Error)
            return RetryFromError(record, revitApplication, out warning);

        var moduleId = record.Manifest!.Id;
        Log.Information("ReloadModule: unloading {ModuleId}", moduleId);

        // Capture the old shadow-copy path BEFORE LoadModule overwrites it (TASK-041 cleanup below).
        var oldShadowCopyPath = record.ShadowCopyPath;

        TryHidePanels(record, "ReloadModule");
        Ribbon.CommandRegistry.UnregisterModule(record.Manifest.Guid);
        UnloadModule(record);
        // AC#8: the reload goes on, as it always has, so a module that leaks still reloads in the dev loop; but the leak
        // is said, and the old copy's files stay: its ALC may still run from them.
        var leaked = record.UnloadTimedOut;
        var holdCause = ErrorRecovery.HoldCause(record); // before the load below clears what held it
        if (leaked)
            Log.Warning("ReloadModule: {ModuleId}'s previous copy did not unload; the reload goes on beside it", moduleId);

        // OwnedPanels and TrackedButtons survive UnloadModule — no snapshot needed.
        // LoadModule re-parses module.huml and creates a fresh ALC with updated manifest; isolated, so a throw it does not
        // guard ends this record in Error, never in Loading (TASK-308).
        LoadModuleIsolated(record, revitApplication, ownsPendingApply: false);
        // A load that failed is not synced: the panels keep what they were built from, which a retry (TASK-105) diffs
        // against. A sync that throws leaves the module in Error too (TASK-308).
        var report = record.State == ModuleState.Active
            ? FinishReload(record, leaked ? null : oldShadowCopyPath, revitApplication)
            : null;
        if (leaked)
            warning = $"The previous copy of '{moduleId}' did not unload: {holdCause}, so it stays " +
                      "in memory" + (record.State == ModuleState.Active
                          ? " beside the new one. Restart Revit to free it."
                          : ", and the reload failed (see its row in Module Management). Restart Revit to free it.");

        if (record.State != ModuleState.Active)
        {
            Log.Warning("ReloadModule: {ModuleId} failed to reload (state: {State})", moduleId, record.State);
            return null;
        }

        Log.Information("ReloadModule: {ModuleId} reloaded successfully", record.Manifest!.Id);
        return report;
    }

    /// <summary>The record <see cref="ReloadModule(Guid, object, out string?)"/> acts on: the Active one with the GUID,
    /// else the one in Error that owns it (a duplicate copy never does, TASK-179) and is not disabled. Not
    /// <see cref="ErrorRecovery.CanRetry(ModuleRecordState)"/>: a record that needs a restart is found here, so the retry
    /// can refuse it with its reason.</summary>
    private ModuleRecordState? FindReloadable(Guid moduleGuid)
    {
        var active = _modules.FirstOrDefault(m => m.Manifest?.Guid == moduleGuid && m.State == ModuleState.Active);
        return active ?? _modules.FirstOrDefault(m =>
            m.Manifest?.Guid == moduleGuid && m.State == ModuleState.Error && !m.IsDisabled && OwnsGuid(m));
    }

    /// <summary><see cref="FindReloadable"/>'s rule for a record found by its folder: Active, or in Error, not disabled,
    /// and owning its GUID or having none (TASK-304). A record waiting for a restart passes, so the retry refuses it with
    /// its reason.</summary>
    private bool IsReloadable(ModuleRecordState record) =>
        record.State == ModuleState.Active ||
        record.State == ModuleState.Error && !record.IsDisabled && (!ErrorRecovery.HasGuid(record) || OwnsGuid(record));

    /// <summary>
    /// Reloads a module in Error by the cause of its Error (TASK-105 AC#1): refused when it did not unload; an instance
    /// still held released first (TASK-271, a backstop since TASK-329); otherwise loaded fresh. Its ribbon then comes back
    /// as Enable's does: synced against what its panels were built from, or built now if it has none.
    /// </summary>
    private Ribbon.RibbonSyncReport? RetryFromError(ModuleRecordState record, object revitApplication, out string? warning)
    {
        warning = null;
        var moduleId = record.IdOrFolder; // no manifest yet when its module.huml never parsed (TASK-304)
        var kind = ErrorRecovery.Classify(record);
        if (kind == ErrorRecoveryKind.RestartRequired)
        {
            warning = ErrorRecovery.RefusalMessage(record);
            Log.Warning("ReloadModule: {Message}", warning);
            return null;
        }

        Log.Information("ReloadModule: retrying {ModuleId} from Error ({Kind})", moduleId, kind);
        if (kind == ErrorRecoveryKind.ReleaseThenLoad && !TryReleaseErrorInstance(record, "ReloadModule"))
        {
            // Never a second load beside an ALC still loaded (TASK-336).
            warning = $"'{moduleId}' was not reloaded: {UnreleasedLoadReason}";
            Log.Warning("ReloadModule: {Message}", warning);
            return null;
        }

        var report = LoadAndRestore(record, revitApplication, "ReloadModule");
        if (record.State == ModuleState.Active)
            Log.Information("ReloadModule: {ModuleId} reloaded from Error", record.Manifest!.Id);
        return report;
    }

    /// <summary>
    /// The tail Enable and a retry from Error share: loads the record, then, Active, syncs its ribbon (TASK-192: against
    /// what was built, or built now) and runs its <c>OnRevitStartup</c>; not Active, leaves the ribbon alone, so the next
    /// attempt still diffs against what was built.
    /// </summary>
    private Ribbon.RibbonSyncReport? LoadAndRestore(ModuleRecordState record, object revitApplication, string caller)
    {
        // The copy the record names before the load: a failed reload that stopped before its own copy left the last
        // Active run's here. Deleted once replaced, unless an older ALC is still alive: it may run from these files.
        var previousCopy = record.ShadowCopyPath;
        LoadModuleIsolated(record, revitApplication, ownsPendingApply: false);
        if (!record.AnyLeakedLoadContextAlive)
            DeleteStaleCopy(previousCopy, record);
        if (record.State != ModuleState.Active)
        {
            if (record.State != ModuleState.Disabled) // a retry of a module on the disabled list ends there (TASK-304)
                Log.Warning("{Caller}: {ModuleId} failed to load (state: {State}): {Reason}",
                    caller, record.Manifest?.Id, record.State, record.ErrorMessage);
            return null;
        }

        var report = SyncAndStart(record, revitApplication); // a sync that throws is logged by SetError
        if (report is not null)
            Log.Information("{Caller}: {ModuleId} ribbon synced ({Count} change(s))", caller, record.Manifest!.Id, report.Items.Count);
        return report;
    }

    /// <summary>
    /// Hides the module's panels before its unload. A throw is logged and the unload goes on (TASK-315): hiding is cosmetic,
    /// and the module's commands are unregistered anyway. Not the rollback's hide, whose throw ends as "not finished".
    /// </summary>
    private void TryHidePanels(ModuleRecordState record, string caller)
    {
        try
        {
            _ribbonSync.HidePanels(record);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "{Caller}: {ModuleId}'s panels could not be hidden; it is unloaded anyway", caller, record.Manifest?.Id);
        }
    }

    /// <summary>
    /// The module's diff-based ribbon sync (TASK-192). A throw ends only this module in Error and never reaches the caller,
    /// which may have other modules to sync (TASK-308). The module is then released at once (TASK-329): a sync that threw
    /// part-way may have registered some of its commands, which must not run while it is in Error.
    /// </summary>
    private Ribbon.RibbonSyncReport? TrySyncRibbon(ModuleRecordState record, object revitApplication)
    {
        // The release waits for the unload, so it runs here, outside the frame that caught the exception (loader.md).
        var report = SyncRibbonOrSetError(record, revitApplication);
        if (report is null)
            ReleaseAfterFailure(record, "its ribbon sync threw");
        return report;
    }

    /// <summary>The sync <see cref="TrySyncRibbon"/> guards: null, the module in Error, when it threw.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private Ribbon.RibbonSyncReport? SyncRibbonOrSetError(ModuleRecordState record, object revitApplication)
    {
        try
        {
            return _ribbonSync.SyncRibbon(record, revitApplication);
        }
        catch (Exception ex)
        {
            SetError(record, $"Its ribbon could not be synced: {ex.Message}", ex);
            return null;
        }
    }

    /// <summary>Syncs the module's ribbon, then runs its <c>OnRevitStartup</c> only on a ribbon that synced: the null
    /// report of a failed sync.</summary>
    private Ribbon.RibbonSyncReport? SyncAndStart(ModuleRecordState record, object revitApplication)
    {
        var report = TrySyncRibbon(record, revitApplication);
        if (report is not null)
            StartOrRelease(record, revitApplication);
        return report;
    }

    /// <summary>
    /// The shared post-load tail of a reload/update: opportunistic old-shadow-copy cleanup
    /// (TASK-041), diff-based ribbon sync, and OnRevitStartup dispatch. Extracted for
    /// <see cref="UpdateModule"/> (TASK-094) — keep <see cref="ReloadModule"/> and the update
    /// path on this one tail so they cannot drift.
    /// </summary>
    private Ribbon.RibbonSyncReport? FinishReload(
        ModuleRecordState record,
        string? oldShadowCopyPath,
        object revitApplication)
    {
        // TASK-041: the module now runs from a fresh shadow copy — opportunistically remove the
        // previous one (best-effort; startup CleanStale is the backstop).
        DeleteStaleCopy(oldShadowCopyPath, record);

        // Diff-based sync (RBN-01, RBN-02, TASK-192) against what was built: hides what went, shows what stays,
        // builds what is new and re-registers all proxies. Null, the module in Error and released, when the sync threw
        // (TASK-308, TASK-329).
        return SyncAndStart(record, revitApplication);
    }

    /// <summary>How <see cref="UpdateModule"/> ended — drives the caller's per-module messaging.</summary>
    public enum ModuleUpdateOutcome
    {
        /// <summary>New version applied and loaded; previous version's backup dropped.</summary>
        Updated,
        /// <summary>
        /// The update stays staged and applies at the next start (UP-03): the unload timed out, the module's folder
        /// could not be moved aside, or an inactive module still holds its code (TASK-159).
        /// </summary>
        StagedForRestart,
        /// <summary>The updated version failed (to load or to start) — the previous version was restored and reloaded.</summary>
        RolledBack,
        /// <summary>Nothing usable was staged / module not active — the installed version is untouched.</summary>
        NotApplied,
        /// <summary>
        /// The updated version failed and its rollback could not finish (TASK-163): the module stays in Error and the
        /// next start finishes the rollback from the journal.
        /// </summary>
        Failed,
    }

    /// <summary>
    /// In-session module update (UP-05, TASK-094). Precondition: the new version is already
    /// staged (validated + GUID-verified by <c>UpdateStaging.StageFromZip</c>). Flow: hide →
    /// unregister → unload; a clean unload swaps the staged content into the module directory
    /// (previous version kept as backup) and reloads; the backup is dropped only once the module
    /// is Active and its <c>OnRevitStartup</c> has returned, and any failure before that rolls back to — and
    /// reloads — the previous version (TASK-163). A swap that fails part-way is undone through its journal.
    /// An unload timeout leaves the update staged for the startup reconciler and reports
    /// "restart to complete" instead of the old dead-end Error.
    /// </summary>
    /// <exception cref="Updates.StagingBusyException">Another same-year Revit holds the staging lock (TASK-172): nothing
    /// was touched and the update stays staged.</exception>
    public Ribbon.RibbonSyncReport? UpdateModule(
        Guid moduleGuid,
        Updates.UpdateStaging staging,
        object revitApplication,
        out ModuleUpdateOutcome outcome,
        out string message)
    {
        var record = _modules.FirstOrDefault(m => m.Manifest?.Guid == moduleGuid && m.State == ModuleState.Active);
        if (record is null)
        {
            outcome = ModuleUpdateOutcome.NotApplied;
            message = "the module is not active — the update stays staged and applies at next startup.";
            return null;
        }

        var moduleId = record.Manifest!.Id;
        // Before anything can leave it staged for the next start, whose reconcile may not read the folder's GUID (TASK-265).
        staging.RememberInstalledFolder(moduleGuid, record.DirectoryPath);

        // TASK-172: another same-year Revit may be applying or settling updates in this staging root. Wait for it
        // before checking the staged files (so no one re-stages them after the check) and before touching the running
        // module, and hold the lock until the swap is committed or rolled back.
        using var held = staging.TryLock(staging.LockWait);
        if (held is null)
        {
            // Thrown, not returned: the caller's batch stops here, as every later item would wait and be refused too.
            var busy = $"update for '{moduleId}' was not applied: {staging.LockBusyMessage("applied")} It stays staged, and " +
                "applies when Revit restarts. The installed version is untouched.";
            Log.Warning("UpdateModule: {Message}", busy);
            throw new Updates.StagingBusyException(busy);
        }

        // TASK-124: reject every PREDICTABLE failure (invalid manifest, wrong GUID, compatibility gate,
        // missing entry type) on the staged files BEFORE touching the running module — the
        // unload → swap → rollback path is reserved for failures that cannot be known in advance.
        if (!staging.CheckStaged(moduleGuid, out var rejection))
        {
            outcome = ModuleUpdateOutcome.NotApplied;
            message = $"update for '{moduleId}' was not applied: {rejection} The installed version is untouched.";
            Log.Warning("UpdateModule: {Message}", message);
            return null;
        }

        var oldShadowCopyPath = record.ShadowCopyPath;

        Log.Information("UpdateModule: unloading {ModuleId} for update", moduleId);
        TryHidePanels(record, "UpdateModule");
        Ribbon.CommandRegistry.UnregisterModule(record.Manifest.Guid);
        UnloadModule(record);

        if (record.State != ModuleState.Unloaded)
        {
            // Unload timeout (files may still be locked) — never swap under a live ALC. The
            // update is already staged; the startup reconciler applies it next session (UP-03).
            record.ErrorMessage = "Update staged — restart Revit to complete the update.";
            outcome = ModuleUpdateOutcome.StagedForRestart;
            message = $"'{moduleId}' could not be unloaded — the update is staged and will be applied when Revit restarts." +
                (ErrorRecovery.KnownHoldCause(record) is { } cause ? $" It stays loaded until then: {cause}." : "");
            Log.Warning("UpdateModule: {Message}", message);
            return null;
        }

        // When nothing ends up swapped in, the outcome and message are known where each case is found.
        string Staged(string why) => $"'{moduleId}': {why}. The update is staged and applies when Revit restarts.";
        (ModuleUpdateOutcome Outcome, string Message) notSwapped = (ModuleUpdateOutcome.NotApplied, string.Empty);
        Updates.UpdateStaging.ApplyTransaction? apply;
        try
        {
            apply = staging.BeginApplyStagedNow(moduleGuid, record.DirectoryPath, out var failure);
            if (apply is null)
                notSwapped = (ModuleUpdateOutcome.NotApplied, $"update for '{moduleId}' was not applied: {failure}");
        }
        catch (Updates.ModuleFolderInUseException ex)
        {
            apply = null;
            notSwapped = (ModuleUpdateOutcome.StagedForRestart, Staged(ex.Message));
        }
        catch (Exception ex)
        {
            // TASK-163: the swap failed part-way. Undo it now through its journal, as the next start would, so the
            // installed version runs again in this session; the outcome says what the recovery found. Any exception,
            // not only I/O: one that escaped here left the module unloaded until the next start (TASK-268).
            LogIfUnexpected(ex, "UpdateModule", moduleId);
            apply = null;
            var swapError = ex.Message.TrimEnd('.');
            var recovery = staging.RecoverInterruptedApply(moduleGuid, out var recoveryMessage);
            if (recovery is Updates.InterruptedApplyRecovery.NotFinished or Updates.InterruptedApplyRecovery.NotRolledBack)
            {
                // The disk may hold the unconfirmed version: never run it.
                var finished = recovery == Updates.InterruptedApplyRecovery.NotRolledBack;
                record.TransitionTo(ModuleState.Error, "UpdateModule: the swap failed");
                record.ErrorMessage = $"Its update could not be swapped in ({swapError}).";
                record.RestartRequiredReason = finished
                    ? $"Its update could not be rolled back ({recoveryMessage.TrimEnd('.')}). Restart Revit before " +
                      "loading it again."
                    : "Its update could not be undone yet. Restart Revit to finish restoring it.";
                outcome = ModuleUpdateOutcome.Failed;
                message = $"the update for '{moduleId}' could not be swapped in ({swapError}), " + (finished
                    ? $"and it could not be rolled back: {recoveryMessage}"
                    : $"and the installed version could not be restored yet ({recoveryMessage.TrimEnd('.')}). " +
                      "Restart Revit to finish restoring it.");
                Log.Warning("UpdateModule: {Message}", message);
                return null;
            }
            notSwapped = recovery switch
            {
                Updates.InterruptedApplyRecovery.RolledBack => (ModuleUpdateOutcome.RolledBack,
                    $"the update for '{moduleId}' could not be swapped in ({swapError}): the previous version was " +
                    "restored, and the new content was quarantined."),
                Updates.InterruptedApplyRecovery.Restored => (ModuleUpdateOutcome.StagedForRestart,
                    Staged($"the update could not be swapped in ({swapError}); the installed version was restored")),
                _ => (ModuleUpdateOutcome.StagedForRestart,
                    Staged($"the update could not be swapped in ({swapError}); the installed version is untouched")),
            };
        }
        if (apply is null)
        {
            // Nothing swapped (or the swap was undone above): reload the installed version. No journal of this apply's is
            // left here, so one found is another's (BeginApplyStagedNow's backstop) and is refused (TASK-303 review M2).
            LoadModuleIsolated(record, revitApplication, ownsPendingApply: false);
            var reloaded = record.State == ModuleState.Active;
            var recovered = reloaded ? FinishReload(record, oldShadowCopyPath, revitApplication) : null;
            (outcome, message) = notSwapped;
            if (!reloaded)
                message += $" The installed version could not be loaded again ({record.ErrorMessage}); " +
                           "press Retry in Module Management once its files are free, or restart Revit.";
            else if (record.State != ModuleState.Active) // its ribbon sync (TASK-308) or OnRevitStartup threw
                message += $" The installed version was loaded again, but it then failed ({record.ErrorMessage}); " +
                           "press Retry in Module Management, or restart Revit.";
            Log.Warning("UpdateModule: {Message}", message);
            return recovered;
        }

        // TASK-163: the update is confirmed only once the new version is Active AND its OnRevitStartup has returned
        // (the one rule for Commit, rules/updater.md). Until then the journal and the previous version's backup stay,
        // so every failure up to there rolls back.
        LoadModuleIsolated(record, revitApplication, ownsPendingApply: true);
        var onLoadReturned = record.State == ModuleState.Active;
        Ribbon.RibbonSyncReport? report = null;
        if (onLoadReturned)
        {
            // FinishReload catches a sync throw itself (TASK-308); this catch is defensive, so nothing can skip the rollback.
            try { report = FinishReload(record, oldShadowCopyPath, revitApplication); }
            catch (Exception ex) { SetError(record, $"Its ribbon could not be synced: {ex.Message}", ex); }
        }

        if (record.State == ModuleState.Active)
        {
            var committed = apply.Commit();
            var applied = committed.Outcome == Updates.StagedUpdateOutcome.Applied;
            outcome = ModuleUpdateOutcome.Updated;
            message = applied
                ? $"'{moduleId}' updated to {record.Manifest!.Version}."
                : committed.Message; // running, but the next start restores the previous version
            if (applied)
                Log.Information("UpdateModule: {Message}", message);
            else
                Log.Warning("UpdateModule: {Message}", message);
            return report;
        }

        Log.Warning("UpdateModule: updated '{ModuleId}' failed ({Error}) — restoring the previous version",
            moduleId, record.ErrorMessage);
        var rolledBack = RollBackUpdate(apply, record, revitApplication, onLoadReturned,
            restartRibbon: true, out var restored);
        DeleteStaleCopy(oldShadowCopyPath, record);
        outcome = rolledBack.Outcome == Updates.StagedUpdateOutcome.RolledBack
            ? ModuleUpdateOutcome.RolledBack
            : ModuleUpdateOutcome.Failed;
        message = rolledBack.Message;
        Log.Warning("UpdateModule: {Message}", message);
        return restored;
    }

    /// <summary>
    /// Logs an exception from an in-session apply that is not the expected I/O kind, with its stack trace, so the fault
    /// can be found; the outcome message alone carries only its text (TASK-268).
    /// </summary>
    private static void LogIfUnexpected(Exception ex, string operation, string moduleId)
    {
        if (ex is not (IOException or UnauthorizedAccessException))
            Log.Error(ex, "{Operation}: applying the update of {ModuleId} threw unexpectedly; its journal is recovered as after an I/O failure",
                operation, moduleId);
    }

    /// <summary>The outcome when the module's code is still loaded: the staged update waits for the next start.</summary>
    private static (ModuleUpdateOutcome Outcome, string Message) StagedForRestart(string moduleId, ModuleState state)
    {
        var message = $"'{moduleId}' ({state}) still has code loaded from its last start, so the update is staged and " +
            "applies when Revit restarts.";
        Log.Information("UpdateInactiveModule: {Message}", message);
        return (ModuleUpdateOutcome.StagedForRestart, message);
    }

    /// <summary>
    /// In-session update of a Disabled or Error module (TASK-159, V1-08). It runs no code, so nothing is loaded: the
    /// staged version is checked, swapped into the module's folder and committed. The module keeps its state; Enable
    /// (Disabled) or Reload Modules (Error) loads the new version. An instance in Error still held (a backstop since
    /// TASK-329) is released first, OnUnload included, once the staged version has passed its checks (TASK-271). A module whose
    /// code is still loaded after that (<see cref="ModuleRecordState.HoldsLoadedCode"/>) is left staged for the next
    /// start, as an Active module that cannot unload is. Like the start-up reconciler's apply of a
    /// Disabled module, the commit drops the backup: the update passed every check that can run without loading it.
    /// </summary>
    /// <exception cref="Updates.StagingBusyException">Another same-year Revit holds the staging lock (TASK-172): nothing
    /// was touched and the update stays staged.</exception>
    public void UpdateInactiveModule(
        Guid moduleGuid, Updates.UpdateStaging staging, out ModuleUpdateOutcome outcome, out string message)
    {
        var record = _modules.FirstOrDefault(m =>
            m.Manifest?.Guid == moduleGuid && m.State is ModuleState.Disabled or ModuleState.Error);
        if (record is null)
        {
            outcome = ModuleUpdateOutcome.NotApplied;
            message = "the module is not Disabled or in Error — the update stays staged.";
            return;
        }

        var moduleId = record.Manifest!.Id;
        var state = record.State;
        staging.RememberInstalledFolder(moduleGuid, record.DirectoryPath); // as UpdateModule does (TASK-265)
        // An instance in Error still held (a backstop since TASK-329) is owed OnUnload, and its files are free once it is
        // released (TASK-271); that waits until the staged files have been checked, below.
        var releasable = state == ModuleState.Error && HoldsLoadContext(record);
        if (!releasable && record.HoldsLoadedCode)
        {
            (outcome, message) = StagedForRestart(moduleId, state);
            return;
        }

        using var held = staging.TryLock(staging.LockWait);
        if (held is null)
        {
            var busy = $"update for '{moduleId}' was not applied: {staging.LockBusyMessage("applied")} It stays staged, and " +
                "applies when Revit restarts. The installed version is untouched.";
            Log.Warning("UpdateInactiveModule: {Message}", busy);
            throw new Updates.StagingBusyException(busy);
        }

        if (!staging.CheckStaged(moduleGuid, out var rejection))
        {
            outcome = ModuleUpdateOutcome.NotApplied;
            message = $"update for '{moduleId}' was not applied: {rejection} The installed version is untouched.";
            Log.Warning("UpdateInactiveModule: {Message}", message);
            return;
        }

        if (releasable)
        {
            TryReleaseErrorInstance(record, "UpdateInactiveModule");
            if (record.HoldsLoadedCode) // it outlived the short wait
            {
                (outcome, message) = StagedForRestart(moduleId, state);
                return;
            }
        }

        Updates.UpdateStaging.ApplyTransaction? apply;
        string failure;
        try
        {
            apply = staging.BeginApplyStagedNow(moduleGuid, record.DirectoryPath, out failure);
        }
        catch (Updates.ModuleFolderInUseException ex)
        {
            outcome = ModuleUpdateOutcome.StagedForRestart;
            message = $"'{moduleId}' ({state}): {ex.Message}. The update is staged and applies when Revit restarts.";
            Log.Warning("UpdateInactiveModule: {Message}", message);
            return;
        }
        catch (Exception ex)
        {
            // TASK-244, as TASK-163 for an Active module: the swap failed part-way. Undo it now through its journal, as the
            // next start would, and say what the recovery found; never "untouched" once a file has moved. Any exception,
            // not only I/O (TASK-268).
            LogIfUnexpected(ex, "UpdateInactiveModule", moduleId);
            (outcome, message) = RecoverInactiveSwap(record, moduleId, state, staging, moduleGuid, ex.Message.TrimEnd('.'));
            Log.Warning("UpdateInactiveModule: {Message}", message);
            return;
        }
        if (apply is null)
        {
            outcome = ModuleUpdateOutcome.NotApplied;
            message = $"update for '{moduleId}' was not applied: {failure}";
            Log.Warning("UpdateInactiveModule: {Message}", message);
            return;
        }

        var committed = apply.Commit();
        if (committed.Outcome != Updates.StagedUpdateOutcome.Applied)
        {
            outcome = ModuleUpdateOutcome.NotApplied;
            message = committed.Message;
            Log.Warning("UpdateInactiveModule: {Message}", message);
            return;
        }

        // The record describes the folder: show the new version without loading it.
        var reread = false;
        try
        {
            var humlText = File.ReadAllText(Path.Combine(record.DirectoryPath, "module.huml"));
            var updated = HumlApi.Deserialize<ModuleManifest>(humlText, KebabCaseOptions);
            if (updated is not null)
            {
                // Its panels, if any, keep what they were built from: Enable and Reload Modules diff against that.
                record.Manifest = updated;
                reread = true;
            }
            record.ManifestParseFailed = false;
        }
        catch (Exception ex)
        {
            // CheckStaged parsed these very files; keep the old manifest rather than fail a committed update.
            Log.Warning(ex, "UpdateInactiveModule: {ModuleId} was updated, but its new module.huml could not be re-read", moduleId);
        }

        var version = reread ? record.Manifest!.Version : "its new version (its module.huml could not be re-read)";
        outcome = ModuleUpdateOutcome.Updated;
        if (state == ModuleState.Disabled)
        {
            message = $"'{moduleId}' updated to {version}; it stays disabled until you enable it.";
        }
        else
        {
            record.ErrorMessage = $"Updated to {version}: press Retry, or restart Revit, to load it.";
            message = $"'{moduleId}' updated to {version}; press Retry in Module Management, or restart Revit, to load it.";
        }
        Log.Information("UpdateInactiveModule: {Message}", message);
    }

    /// <summary>
    /// The outcome of an inactive module's swap that failed part-way (TASK-244), after
    /// <see cref="Updates.UpdateStaging.RecoverInterruptedApply"/> ran. The module is not loaded here either way. When the
    /// recovery did not finish or could not roll back, the folder may hold the unconfirmed version: Enable and Retry refuse
    /// it until a restart (<see cref="ErrorRecovery.NeedsRestart"/>); an unfinished recovery's journal is finished by the
    /// next start.
    /// </summary>
    private static (ModuleUpdateOutcome Outcome, string Message) RecoverInactiveSwap(
        ModuleRecordState record, string moduleId, ModuleState state, Updates.UpdateStaging staging, Guid moduleGuid,
        string swapError)
    {
        var recovery = staging.RecoverInterruptedApply(moduleGuid, out var recoveryMessage);
        var failed = $"'{moduleId}' ({state}): the update could not be swapped in ({swapError})";
        switch (recovery)
        {
            case Updates.InterruptedApplyRecovery.RolledBack:
                return (ModuleUpdateOutcome.RolledBack,
                    $"{failed}: the previous version was restored, and the new content was quarantined.");
            case Updates.InterruptedApplyRecovery.Restored:
                return (ModuleUpdateOutcome.StagedForRestart,
                    $"{failed}; the installed version was restored. The update is staged and applies when Revit restarts.");
            case Updates.InterruptedApplyRecovery.NotFinished:
                record.RestartRequiredReason = "Its update could not be undone yet. Restart Revit to finish restoring it.";
                return (ModuleUpdateOutcome.Failed,
                    $"{failed}, and the installed version could not be restored yet ({recoveryMessage.TrimEnd('.')}). " +
                    "Restart Revit: the next start finishes restoring it.");
            case Updates.InterruptedApplyRecovery.NotRolledBack:
                // No journal is left: the folder keeps what is there, perhaps the new version, until a person looks.
                record.RestartRequiredReason =
                    $"Its update could not be rolled back ({recoveryMessage.TrimEnd('.')}). Restart Revit before loading it again.";
                return (ModuleUpdateOutcome.Failed, $"{failed}, and it could not be rolled back: {recoveryMessage}");
            default:
                return (ModuleUpdateOutcome.StagedForRestart,
                    $"{failed}; the installed version is untouched. The update is staged and applies when Revit restarts.");
        }
    }

    /// <summary>
    /// Confirms or undoes the updates the startup reconciler applied (TASK-162, V1-11), removing each one
    /// it settles from <paramref name="pending"/>. A module that is not Active (its new version threw in
    /// <c>OnLoad</c>, or, <see cref="StartupUpdatePhase.AfterStartup"/>, in <c>OnRevitStartup</c>) or was
    /// not found is rolled back: its failed ALC is released, the new content quarantined, and the previous
    /// version loaded in the same start-up. <see cref="StartupUpdatePhase.AfterLoad"/> runs before the
    /// ribbon is built, so a restored version gets its ribbon the normal way; after start-up the restored
    /// version takes the shared <see cref="FinishReload"/> tail. An Active module is committed only
    /// <see cref="StartupUpdatePhase.AfterStartup"/>; a Disabled one at once (it does not run, so there is
    /// nothing to confirm). Whatever stays pending is rolled back at the next start.
    /// </summary>
    public IReadOnlyList<Updates.StagedUpdateResult> ResolveStartupUpdates(
        IList<Updates.UpdateStaging.ApplyTransaction> pending, object revitApplication, StartupUpdatePhase phase)
    {
        var results = new List<Updates.StagedUpdateResult>();
        foreach (var transaction in pending.ToList())
        {
            var record = FindRecordByDirectory(transaction.TargetDirectory);
            if (record?.State == ModuleState.Active && phase == StartupUpdatePhase.AfterLoad)
                continue; // OnRevitStartup has not run yet

            pending.Remove(transaction);
            try
            {
                results.Add(record?.State is ModuleState.Active or ModuleState.Disabled
                    ? transaction.Commit()
                    : RollBackStartupUpdate(transaction, record, revitApplication, phase));
            }
            catch (Exception ex)
            {
                // One update must not strand the others (V1-06); its journal stays for the next start.
                Log.Warning(ex, "Settling the start-up update of {ModuleId} failed", transaction.ModuleId);
                results.Add(new Updates.StagedUpdateResult(transaction.Guid, Updates.StagedUpdateOutcome.Skipped,
                    $"{transaction.Description} could not be settled in this start ({ex.Message}); "
                    + "the next start finishes it or rolls it back."));
            }
        }
        return results;
    }

    private Updates.StagedUpdateResult RollBackStartupUpdate(
        Updates.UpdateStaging.ApplyTransaction transaction, ModuleRecordState? record,
        object revitApplication, StartupUpdatePhase phase)
    {
        if (record is null)
            return transaction.Rollback("the module was not loaded after the update");

        // AfterLoad: its OnLoad threw, and start-up builds the ribbon and runs OnRevitStartup later for the restored
        // version. AfterStartup: its panels were built from the failed version's ribbon.
        var afterStartup = phase == StartupUpdatePhase.AfterStartup;
        var result = RollBackUpdate(transaction, record, revitApplication, onLoadReturned: afterStartup,
            restartRibbon: afterStartup,
            out var report);
        return report is null || record.State != ModuleState.Active
            ? result
            : result with { Message = result.Message + RestartNote(report) };
    }

    /// <summary>
    /// The one rollback of an update whose new version failed, at start-up (TASK-162) and in session (TASK-163):
    /// releases the failed version's ALC, restores the previous version through the journal, and loads it.
    /// <paramref name="onLoadReturned"/>: the failed version's OnLoad returned, so it is owed OnUnload and its panels
    /// are shown. <paramref name="restartRibbon"/>: the module's panels were built (after start-up), so the restored
    /// version's ribbon is synced against what was built and its OnRevitStartup runs (<paramref name="report"/>);
    /// before start-up its ribbon is built later, with everyone's. The result names the
    /// failed version's error and, when the restored version fails too, its error.
    /// </summary>
    private Updates.StagedUpdateResult RollBackUpdate(
        Updates.UpdateStaging.ApplyTransaction transaction, ModuleRecordState record, object revitApplication,
        bool onLoadReturned, bool restartRibbon, out Ribbon.RibbonSyncReport? report)
    {
        report = null;
        var reason = record.ErrorMessage ?? $"the module ended in state {record.State}";
        var failedShadowCopy = record.ShadowCopyPath;

        // Shown for the failed version. One whose OnRevitStartup (TASK-293) or ribbon sync (TASK-329) threw was hidden and
        // released then: hiding is idempotent, and the release below finds nothing held.
        if (onLoadReturned)
            _ribbonSync.HidePanels(record);
        if (record.Manifest is not null)
            Ribbon.CommandRegistry.UnregisterModule(record.Manifest.Guid);
        if (!onLoadReturned)
            record.Module = null; // OnUnload is only for a module whose OnLoad returned
        // A failed version whose ALC is still alive keeps its shadow copy: it loads lazily from there, and CleanStale
        // removes it at the next start.
        var disposableCopy = ReleaseFailedLoad(record) ? failedShadowCopy : null;

        var result = transaction.Rollback(reason);
        if (result.Outcome != Updates.StagedUpdateOutcome.RolledBack)
        {
            // Not finished: the module stays in Error and the next start completes it. Its panels keep what they were
            // built from, which Enable and Reload Modules diff against. Its folder may hold the failed version: no
            // retry runs it before then (TASK-105).
            record.RestartRequiredReason =
                "Its update's rollback could not finish. Restart Revit to finish restoring the previous version.";
            return result;
        }

        if (!Directory.Exists(record.DirectoryPath))
        {
            // A fresh install: no previous version, so no module.
            lock (_modulesLock)
                _modules.Remove(record);
            ShadowCopyHelper.TryDeleteCopy(disposableCopy);
            return result;
        }

        // The restored version may be the one this start's crash markers name (TASK-178).
        LoadModuleIsolated(record, revitApplication, ownsPendingApply: true, crashed: _startCrashed);
        if (restartRibbon && record.State == ModuleState.Active)
        {
            // The rollback has finished: a throw from here is the restored version's own failure, so it ends that
            // module in Error, not the update "not finished" (that would also leave it Active with its panels hidden
            // and no OnRevitStartup). FinishReload catches a sync throw itself (TASK-308); this catch is defensive.
            try { report = FinishReload(record, disposableCopy, revitApplication); }
            catch (Exception ex) { SetError(record, $"Restoring its ribbon and start-up failed: {ex.Message}", ex); }
        }
        else
            DeleteStaleCopy(disposableCopy, record);

        if (record.State == ModuleState.Active)
            return result;
        return result with
        {
            Message = result.Message + $" The restored version did not start either: {record.ErrorMessage?.TrimEnd('.')}.",
        };
    }

    /// <summary>
    /// Names what of the restored version's ribbon waits for a restart: what the sync reported RestartRequired: a button
    /// whose name Revit already holds or a panel left out at the tab limit. A start-up rollback builds the restored
    /// version's new panels, since it runs during <c>OnStartup</c> (TASK-310).
    /// </summary>
    private static string RestartNote(Ribbon.RibbonSyncReport report)
    {
        var waiting = report.Items
            .Where(i => i.Tier == Ribbon.RibbonSyncTier.RestartRequired)
            .Select(i => string.IsNullOrEmpty(i.ButtonName) ? i.PanelName : i.ButtonName)
            .Distinct()
            .ToList();
        return waiting.Count == 0
            ? string.Empty
            : $" Part of its ribbon appears only after a Revit restart: {string.Join(", ", waiting)}.";
    }

    /// <summary>
    /// Releases the ALC a failed load left behind (an Error record keeps it, TASK-207), so the restored
    /// version does not run beside it. Best-effort, with a short wait: the exception the module threw
    /// usually keeps its ALC alive whatever Core does (Revit's own first-chance exception logger receives
    /// it), and a leftover is safe because modules run from a shadow copy in their own ALC.
    /// </summary>
    /// <returns>True when no ALC of the failed version is left alive.</returns>
    /// <remarks>OnUnload runs only when <see cref="ModuleRecordState.Module"/> is set, which is only while its OnLoad
    /// has returned (TASK-207, TASK-271). One that outlives the wait stays tracked in
    /// <see cref="ModuleRecordState.LeakedLoadContexts"/>, beside any older one still alive (TASK-311), so
    /// <see cref="ModuleRecordState.HoldsLoadedCode"/> stays true and its shadow copy is kept.</remarks>
    private static bool ReleaseFailedLoad(ModuleRecordState record)
    {
        if (!HoldsLoadContext(record))
            return !record.AnyLeakedLoadContextAlive;
        record.Error = null; // Core's own reference to that exception; the caller has taken ErrorMessage
        var weakRef = ShutDownAndInitiateUnload(record);
        var collected = WaitForUnload(weakRef, maxIterations: 3);
        Diagnostics.UnloadHistory.Session.Record(record.IdOrFolder, collected, DateTimeOffset.Now, failedLoad: true);
        if (collected)
        {
            Log.Information("Released the failed load of {ModuleId}", record.Manifest?.Id);
            return true;
        }
        record.TrackLeakedLoadContext(weakRef); // beside any older leak still alive (TASK-311)
        Log.Information("{ModuleId}'s failed load stays loaded, unused, until Revit restarts " +
            "(still referenced, usually by the exception it threw)", record.Manifest?.Id);
        return false;
    }

    /// <summary><see cref="ReleaseFailedLoad"/>, then deletes the failed load's shadow copy once nothing uses it.</summary>
    private static void ReleaseFailedLoadAndCopy(ModuleRecordState record)
    {
        if (!ReleaseFailedLoad(record))
            return;
        ShadowCopyHelper.TryDeleteCopy(record.ShadowCopyPath);
        record.ShadowCopyPath = string.Empty;
    }

    /// <summary>
    /// An instance in Error whose OnLoad returned: its OnRevitStartup (TASK-293) or its ribbon sync (TASK-329) threw, and it
    /// is released there at once; Disable, Reload Modules, an update, Remove and Retry release one still held, for a release
    /// that failed part-way (TASK-271). Hides its panels, drops its
    /// commands and releases it, OnUnload included, before it is disabled, reloaded (Reload Modules) or updated. A
    /// record holding no instance has its panels hidden and its commands dropped, and its shadow copy deleted once no
    /// ALC of it is alive.
    /// Call it only through <see cref="ReleaseAfterFailure"/> or <see cref="TryReleaseErrorInstance"/>: it may throw, and
    /// a throw must never escape a command (TASK-336).
    /// </summary>
    private void ReleaseErrorInstance(ModuleRecordState record)
    {
        TryHidePanels(record, "ReleaseErrorInstance");
        if (record.Manifest is not null)
            Ribbon.CommandRegistry.UnregisterModule(record.Manifest.Guid);
        ReleaseFailedLoadAndCopy(record);
    }

    internal ModuleRecordState? FindRecordByDirectory(string directory)
    {
        var wanted = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        lock (_modulesLock)
            return _modules.FirstOrDefault(m => string.Equals(
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(m.DirectoryPath)), wanted,
                StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Disables a module: unloads it (if Active), hides its ribbon panels, and persists
    /// the disabled state so it remains disabled across ReloadAll and Revit restarts.
    /// No-op if the module is already disabled.
    /// </summary>
    public void DisableModule(Guid moduleGuid)
    {
        var record = _modules.FirstOrDefault(m => m.Manifest?.Guid == moduleGuid);
        if (record is null || record.IsDisabled)
        {
            Log.Warning("DisableModule: module {Guid} not found or already disabled", moduleGuid);
            return;
        }

        if (record.State == ModuleState.Active)
        {
            StopActive(record);
        }
        else if (record.State == ModuleState.Error)
        {
            // Its panels and commands go; an instance still held is owed OnUnload and is released (TASK-271). A failed
            // OnLoad, OnRevitStartup (TASK-293) or ribbon sync (TASK-329) was released where it failed.
            TryReleaseErrorInstance(record, "DisableModule");
        }

        // Panels stay hidden (Visible = false from HideModulePanels) but remain in Revit's model.
        // Nothing removes a panel: a panel's item names stay registered
        // for the session, so adding the same proxy name to that panel again throws "The name already exists"
        // (the registry is per panel: a panel moved to another tab is built there under the same names, TASK-192).
        // Re-enable syncs the ribbon (SyncModuleButtons), which shows panels and items again rather than re-adding them, so reuse is safe.
        record.IsDisabled = true;
        record.TransitionTo(ModuleState.Disabled, "DisableModule");

        _disabledStore.Change(set => set.Add(moduleGuid));

        Log.Information("Module disabled: {ModuleId}", record.Manifest?.Id);
    }

    /// <summary>
    /// Removes the module in <paramref name="moduleDirectory"/> (TASK-171), whatever its state: the row's own record,
    /// never another with the same GUID (a duplicate folder, TASK-179). Stops it as <see cref="DisableModule"/> does
    /// (panels hidden, commands dropped, unloaded; an Error instance is given OnUnload), then takes its folder out of
    /// <paramref name="modulesDirectory"/> (<see cref="Updates.ModuleRemoval"/>) and forgets the record. Its panels stay
    /// hidden for the session, as Revit cannot remove buttons. Only a module that owns its GUID alone
    /// (<see cref="OwnsGuid"/>) has its staged update discarded and its disabled-list entry kept in step; a held file then
    /// makes the removal <em>pending</em>, with the module kept disabled until <see cref="FinishPendingRemovals"/> finishes
    /// it at the next start. Refused, touching nothing, for a folder not tracked or one
    /// <see cref="Updates.ModuleRemoval.Prepare"/> refuses. The caller holds the staging lock.
    /// </summary>
    public Updates.RemovalResult RemoveModule(string moduleDirectory, string stagingRoot, string modulesDirectory)
    {
        if (FindRecordByDirectory(moduleDirectory) is not { } record)
            return new Updates.RemovalResult(Updates.RemovalOutcome.Refused, "it is no longer installed.");
        Guid? guid = OwnsGuid(record) ? record.Manifest!.Guid : null;
        if (Updates.ModuleRemoval.Prepare(stagingRoot, modulesDirectory, record.DirectoryPath, guid) is { } refused)
            return new Updates.RemovalResult(Updates.RemovalOutcome.Refused, refused);
        var stateBefore = record.State;

        if (record.State == ModuleState.Active)
        {
            StopActive(record); // Active, so the commands under its GUID are its own, even when a duplicate shares it
        }
        else if (record.State == ModuleState.Error)
        {
            if (guid is not null)
                TryReleaseErrorInstance(record, "RemoveModule");
            else if (record.HoldsLoadedCode)
                ReleaseFailedLoadAndCopy(record); // not ReleaseErrorInstance: its GUID's commands are another module's
        }
        // An unload that timed out leaves its code (and any handler it leaked) running until Revit restarts.
        var codeNote = record.HoldsLoadedCode ? " Its code stays loaded until Revit restarts." : string.Empty;

        var result = Updates.ModuleRemoval.TakeAway(stagingRoot, modulesDirectory, record.DirectoryPath, guid);
        if (result.Outcome == Updates.RemovalOutcome.Refused)
            return result with { Message = result.Message + KeepStopped(record, stateBefore, guid) + codeNote };
        if (guid is { } owned)
            SetDisabled(owned, result.Outcome == Updates.RemovalOutcome.Pending); // pending: off until FinishPendingRemovals
        lock (_modulesLock)
            _modules.Remove(record);
        Log.Information("Module {ModuleId} in {Folder} removed: {Outcome}", record.Manifest?.Id, record.DirectoryPath, result.Outcome);
        return result with { Message = result.Message + codeNote };
    }

    /// <summary>Stops an Active module for good (Disable, Remove): panels hidden, commands dropped, unloaded, and its
    /// shadow copy deleted once a clean unload frees it (TASK-041; a timed-out unload keeps it, files may be locked, for
    /// the next start's CleanStale). Panels stay in Revit's model, hidden: see <see cref="DisableModule"/>.</summary>
    private void StopActive(ModuleRecordState record)
    {
        TryHidePanels(record, "StopActive");
        Ribbon.CommandRegistry.UnregisterModule(record.Manifest!.Guid);
        UnloadModule(record);
        if (record.State != ModuleState.Unloaded)
            return;
        ShadowCopyHelper.TryDeleteCopy(record.ShadowCopyPath);
        record.ShadowCopyPath = string.Empty;
    }

    /// <summary>A stopped module whose folder stayed (Remove refused): Disabled for the session, persisted only when its
    /// GUID is its own; an Error record that never ran stays Error, its reason still on its row. Returns the note.</summary>
    private string KeepStopped(ModuleRecordState record, ModuleState stateBefore, Guid? guid)
    {
        if (stateBefore == ModuleState.Error && guid is null)
            return string.Empty;
        record.IsDisabled = true;
        record.TransitionTo(ModuleState.Disabled, "Remove: kept stopped");
        if (guid is not { } owned)
            return " It stays stopped until Revit restarts.";
        SetDisabled(owned, true);
        return " It is disabled meanwhile.";
    }

    private void SetDisabled(Guid guid, bool disabled) =>
        _disabledStore.Change(set => { if (disabled) set.Add(guid); else set.Remove(guid); });

    /// <summary>Whether <paramref name="record"/> is the only tracked module with its GUID: what is keyed by that GUID
    /// (its staged update, its disabled-list entry, its commands) is then its own to change.</summary>
    public bool OwnsGuid(ModuleRecordState record)
    {
        lock (_modulesLock)
            return OwnsGuid(record, _modules);
    }

    /// <summary><see cref="OwnsGuid(ModuleRecordState)"/> against <paramref name="modules"/>, for callers holding a
    /// snapshot.</summary>
    internal static bool OwnsGuid(ModuleRecordState record, IEnumerable<ModuleRecordState> modules) =>
        record.Manifest is { } manifest && manifest.Guid != Guid.Empty &&
        !modules.Any(m => !ReferenceEquals(m, record) && m.Manifest?.Guid == manifest.Guid);

    /// <summary>Whether <paramref name="record"/> owns its GUID and its id alone: only then is the data directory named
    /// by its id its own to delete (TASK-171 AC#3).</summary>
    public bool OwnsIdentity(ModuleRecordState record)
    {
        if (!OwnsGuid(record) || string.IsNullOrEmpty(record.Manifest!.Id))
            return false;
        var id = record.Manifest.Id;
        lock (_modulesLock)
            return !_modules.Any(m => !ReferenceEquals(m, record)
                && string.Equals(m.Manifest?.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>At start-up, before the scan (TASK-171): finishes the removals left pending, and takes each finished
    /// module off the disabled list it was kept on. The caller holds the staging lock. Never throws.</summary>
    public void FinishPendingRemovals(string stagingRoot, string modulesDirectory)
    {
        var finished = Updates.ModuleRemoval.FinishPending(stagingRoot, modulesDirectory);
        if (finished.Count == 0)
            return;
        _disabledStore.Change(set => set.ExceptWith(finished));
        Log.Information("Finished {Count} module removal(s) left from an earlier session", finished.Count);
    }

    /// <summary>
    /// Enables a previously disabled module: removes from the persistent disabled list,
    /// loads it into a fresh ALC, and builds or restores its ribbon panels.
    /// No-op if the module is not currently in Disabled state. Returns the ribbon sync report when the module was
    /// updated in place while disabled (TASK-159), for the caller to publish; null otherwise.
    /// </summary>
    public Ribbon.RibbonSyncReport? EnableModule(Guid moduleGuid, object revitApplication) =>
        EnableModule(moduleGuid, revitApplication, out _);

    /// <summary><see cref="EnableModule(Guid, object)"/>; <paramref name="warning"/> says why it was refused, when it
    /// was: a module that needs a restart before it loads again stays Disabled, as Retry refuses it (TASK-303).</summary>
    public Ribbon.RibbonSyncReport? EnableModule(Guid moduleGuid, object revitApplication, out string? warning)
    {
        warning = null;
        var record = _modules.FirstOrDefault(m => m.Manifest?.Guid == moduleGuid && m.IsDisabled);
        if (record is null)
        {
            Log.Warning("EnableModule: no Disabled module with GUID {Guid}", moduleGuid);
            return null;
        }

        // Before the disabled list changes, so a refused module stays Disabled across a restart's scan too.
        if (ErrorRecovery.NeedsRestart(record))
        {
            warning = ErrorRecovery.RefusalMessage(record, enabling: true);
            Log.Warning("EnableModule: {Message}", warning);
            return null;
        }

        // Remove from persistent store before loading so a mid-load failure leaves the
        // module in Error state rather than stuck as Disabled with no way out.
        _disabledStore.Change(set => set.Remove(moduleGuid));

        record.IsDisabled = false;

        var report = LoadAndRestore(record, revitApplication, "EnableModule");
        if (record.State == ModuleState.Active)
            Log.Information("Module enabled: {ModuleId}", record.Manifest!.Id);
        return report;
    }

    /// <summary>Every tracked record but <paramref name="record"/>, in scan order.</summary>
    private List<ModuleRecordState> OtherRecords(ModuleRecordState record)
    {
        lock (_modulesLock)
            return _modules.Where(m => !ReferenceEquals(m, record)).ToList();
    }

    /// <summary>The records scanned before <paramref name="record"/>, in scan order (all of them if it is not tracked).</summary>
    private List<ModuleRecordState> RecordsBefore(ModuleRecordState record)
    {
        lock (_modulesLock)
            return _modules.TakeWhile(m => !ReferenceEquals(m, record)).ToList();
    }

    /// <param name="ownsPendingApply">The caller is the apply that wrote the module's journal (an update, its restore);
    /// anyone else refuses a module whose apply is not finished (TASK-303). Required, so every call site decides.</param>
    /// <param name="ownedApplies">The start-up scan's own applies (<see cref="StartupApplies"/>, TASK-313): owned like
    /// <paramref name="ownsPendingApply"/>, for those GUIDs only.</param>
    private void LoadModule(ModuleRecordState record, object revitApplication, bool ownsPendingApply,
        HashSet<Guid>? disabledGuids = null, ILookup<Guid, ModuleLoadMarker>? crashed = null,
        IReadOnlySet<Guid>? ownedApplies = null)
    {
        // TASK-304: a record with no GUID before this load (a scan, an install, or the retry of one whose module.huml never
        // parsed) claims its identity now, so every other record counts: at a scan or an install those are the earlier
        // ones anyway, and a retry must not take a GUID or id a later folder took while this one could not be read.
        var claimsIdentity = !ErrorRecovery.HasGuid(record);
        var (previousGuid, previousId) = (record.Manifest?.Guid, record.Manifest?.Id);
        record.TransitionTo(ModuleState.Loading, "LoadModule");
        record.Error = null;        // a reused record (a restore) must not keep its failed version's error
        record.ErrorMessage = null;
        record.UnloadTimedOut = false;
        record.WpfClassesHoldingIt = [];
        record.BoundTypesHoldingIt = [];
        record.RestartRequiredReason = null;

        try
        {
            // Step 1: Deserialise module.huml
            var humlPath = Path.Combine(record.DirectoryPath, "module.huml");
            var humlText = File.ReadAllText(humlPath);
            // HUML parses a document of just `null` to null (TASK-242): a parse failure like any other, thrown before
            // the assignment so the last good Manifest stays.
            record.Manifest = HumlApi.Deserialize<ModuleManifest>(humlText, KebabCaseOptions)
                ?? throw new InvalidDataException("the document is null, not a module manifest");
            record.ManifestParseFailed = false;
        }
        catch (Exception ex)
        {
            record.ManifestParseFailed = true; // the last good Manifest stays for the GUID lookups (TASK-159)
            // ex.Message carries the actionable detail for a HumlDeserializeException — field name,
            // bad value, and line/column (e.g. "[line 52, col 23] Key 'status': Value \"prod\" is not
            // a valid member of enum 'ModuleStatus'."). Folding it into ErrorMessage (not just Error)
            // is what makes it reach the Module Management dialog, which renders ErrorMessage only
            // (TASK-061 — see .claude/rules/huml.md's "decide the failure mode" rule).
            SetError(record, $"Failed to parse module.huml: {ex.Message}", ex);
            return;
        }

        // TASK-376: a reload whose module.huml now declares another GUID or id claims that identity as anew, so a later
        // folder that owns it counts too.
        claimsIdentity |= record.Manifest!.Guid != previousGuid ||
                          !string.Equals(record.Manifest.Id, previousId, StringComparison.OrdinalIgnoreCase);
        // A reload or retry claiming an identity (the scan passes its disabled list; they pass none) checks it before the
        // disabled list, so a refused copy never turns Disabled under its owner's GUID ahead of it (TASK-304 review).
        var retryClaimingIdentity = claimsIdentity && disabledGuids is null;

        // Check disabled store (only on initial directory scan — not during explicit ReloadModule/EnableModule)
        if (!retryClaimingIdentity && disabledGuids is not null && disabledGuids.Contains(record.Manifest!.Guid))
        {
            record.IsDisabled = true;
            record.TransitionTo(ModuleState.Disabled, "LoadModule: disabled");
            Log.Debug("Module {ModuleId} is disabled — skipping load", record.Manifest.Id);
            return;
        }

        // Validate the manifest before touching the filesystem or loading the assembly.
        // A bad manifest becomes a clear Error state instead of a late, cryptic failure.
        var validationErrors = record.Manifest!.Validate();
        if (validationErrors.Count > 0)
        {
            SetError(record, "Invalid module.huml: " + string.Join(" ", validationErrors),
                new InvalidOperationException("Manifest validation failed."));
            return;
        }

        // Identity (TASK-179): a second folder with a GUID or id an earlier folder owns is refused here, before the
        // gate, shadow copy and ALC, so it never registers commands under a GUID the owner dispatches by. Only the
        // records before this one count, so the owner keeps its identity through a reload.
        var identityConflict = ModuleIdentity.FindConflict(record.Manifest!,
            claimsIdentity ? OtherRecords(record) : RecordsBefore(record));
        if (identityConflict is not null)
        {
            // A refused retry keeps no identity: a folder that sorts after it may own its GUID (taken while this one could
            // not be read), and lookups by scan order would then reach this record first (the owner's reload, Disable,
            // update). It stays retryable by its folder once its GUID and id are its own (TASK-304).
            if (retryClaimingIdentity)
                record.Manifest = null;
            SetError(record, identityConflict, new InvalidOperationException("Duplicate module identity."));
            return;
        }

        // The retry's disabled check, after its identity is settled: a module disabled before its module.huml broke ends
        // Disabled, as the scan would leave it (TASK-304).
        if (retryClaimingIdentity && _disabledStore.Load().Contains(record.Manifest!.Guid))
        {
            record.IsDisabled = true;
            record.TransitionTo(ModuleState.Disabled, "LoadModule: disabled");
            Log.Debug("Module {ModuleId} is disabled — skipping load", record.Manifest.Id);
            return;
        }

        // TASK-287: a rollback that could not finish (a file in the folder was held) may have left the unconfirmed new
        // version in place; loading it would run what the rollback was removing. Before the shadow copy and ALC.
        if (StagingRoot is { } stagingRoot && Updates.UpdateStaging.UnsettledRollback(stagingRoot, record.Manifest!.Guid))
        {
            SetError(record, UnsettledRollbackMessage, new InvalidOperationException("Rollback not finished."));
            return;
        }

        // TASK-303: a journal still pending that is not this caller's (nor, at start-up, one this start's reconcile began:
        // TASK-313) is an apply that stopped part-way or that another same-year Revit is running: the folder may be
        // missing, half swapped, or the version the next start rolls back.
        if (!ownsPendingApply && ownedApplies?.Contains(record.Manifest!.Guid) != true
            && StagingRoot is { } root && Updates.UpdateStaging.PendingApply(root, record.Manifest!.Guid))
        {
            SetError(record, PendingApplyMessage, new InvalidOperationException("Update not finished."));
            return;
        }

        // Compatibility gate (TASK-079/062): min/max-revit-version against the running year and
        // min-core-version against the installed Core — BEFORE shadow copy / assembly load, so an
        // incompatible module is a clear Error instead of a MissingMethodException deep inside a
        // command after the ALC whitelist rebinds RevitAPI across versions.
        var compatibilityErrors = ModuleCompatibilityGate.Check(
            record.Manifest!, _runningRevitYear, Versioning.CoreVersionInfo.Current);
        if (compatibilityErrors.Count > 0)
        {
            SetError(record, "Incompatible module: " + string.Join(" ", compatibilityErrors),
                new InvalidOperationException("Module compatibility gate failed."));
            return;
        }

        // TASK-127: the manifest's year bounds are a claim; the RevitAPI the DLL was compiled
        // against is the fact. TASK-125: so is the RadKit.Revit.SDK it was built on, which the Default ALC
        // refuses when newer than Core's. Metadata-only reads of the source assembly, still before shadow copy.
        // A path that fails containment is left to activation, which reports it.
        string? referenceError = null;
        try
        {
            var assemblyPath = PathContainment.ResolveContained(
                record.DirectoryPath, record.Manifest!.Assembly, "assembly");
            referenceError = ModuleCompatibilityGate.CheckAssemblyReferences(
                assemblyPath, _runningRevitYear, ModuleCompatibilityGate.LoadedSdkVersion);
        }
        catch (InvalidOperationException)
        {
            // containment violation — ReflectionModuleActivator.CreateModule raises the real error
        }
        if (referenceError is not null)
        {
            SetError(record, "Incompatible module: " + referenceError,
                new InvalidOperationException("Module compatibility gate failed."));
            return;
        }

        // Ribbon structural issues are non-fatal — log as warnings and let the ribbon builder
        // skip individual bad buttons (one bad button must not abort the whole module, T-03-08).
        var ribbonWarnings = record.Manifest!.ValidateRibbon();
        foreach (var warning in ribbonWarnings)
            Log.Warning("Module {ModuleId} ribbon: {Warning}", record.Manifest!.Id, warning);

        // TASK-189: a version the update check cannot compare is soft: the module loads, the author is told.
        if (ModuleVersionCheck.Warning(record.Manifest!.Version) is { } versionWarning)
            Log.Warning("Module {ModuleId}: {Warning:l}", record.Manifest!.Id, versionWarning);

        // TASK-178: Revit stopped while this version's OnLoad or OnRevitStartup ran, so it is kept out (before its
        // assembly loads) until the user tries it again. A version installed since (a staged update, perhaps the fix)
        // gets its chance; its marker goes once a call returns. An unreadable marker names no version: kept out.
        if (crashed?[record.Manifest!.Guid].FirstOrDefault(m => m.Version is null || m.Version == record.Manifest.Version)
            is { } marker)
        {
            var keptOut = marker with { ModuleId = record.Manifest.Id, Version = record.Manifest.Version };
            _keptOutAfterCrash.Add(keptOut);
            SetError(record, CrashMarkerReport.ErrorMessage(keptOut),
                new InvalidOperationException("Crash-on-load marker found."));
            return;
        }

        try
        {
            // Step 2: Shadow copy (root year-scoped since MV-03/TASK-081)
            record.ShadowCopyPath = ShadowCopyHelper.Copy(
                record.DirectoryPath,
                record.Manifest!.Id,
                _runningRevitYear);
        }
        catch (Exception ex)
        {
            SetError(record, $"Failed to shadow copy module directory: {ex.Message}", ex);
            return;
        }

        try
        {
            // Steps 3+4: Create the collectible ALC, load the module assembly, resolve the entry
            // type, and instantiate it. The whole step lives behind IModuleActivator so tests can
            // supply an in-memory IRadKitModule with no compiled DLL — see .claude/rules/loader.md.
            var (loadContext, module) = _moduleActivator.CreateModule(record);
            record.LoadContext = loadContext;
            record.Module = module;
        }
        catch (Exception ex)
        {
            // TASK-125 AC#4: an SDK that would not bind is named, with both versions, rather than left as the binder's text.
            SetError(record,
                ModuleCompatibilityGate.DescribeSdkBindFailure(ex, ModuleCompatibilityGate.LoadedSdkVersion)
                    ?? $"Failed to load module assembly or instantiate entry type: {ex.Message}",
                ex);
            // Logged, and ErrorMessage keeps the reason: Core keeps no exception whose stack trace may name the module's
            // code (a constructor that threw), which would pin the context the activator has unloaded (TASK-267).
            record.Error = null;
            return;
        }

        var returned = false;
        try
        {
            // Step 5: OnLoad — inject services and retain the provider for proxy dispatch
            record.Services = new RadKitServiceProvider(record.Manifest!, _config, ModuleDataRoot);
            _loadMarkers.Enter(record.Manifest!.Guid, ModuleLoadPhase.OnLoad, record.Manifest.Id, record.Manifest.Version);
            record.Module!.OnLoad(record.Services);
            returned = true;
        }
        catch (Exception ex)
        {
            SetError(record, $"Module threw during OnLoad(): {ex.Message}", ex);
            // Its OnLoad did not return, so it is owed no OnUnload; ReleaseIfLoadFailed releases its ALC (TASK-207).
            record.Module = null;
            return;
        }
        finally
        {
            _loadMarkers.Leave(record.Manifest!.Guid, record.Manifest.Version, returned);
        }

        record.TransitionTo(ModuleState.Active, "LoadModule: OnLoad returned");

        // Register the module's ALC and service provider in the cross-ALC store so
        // RadKitCommandProxy.Execute() can find them even when Core.dll is loaded into
        // a fresh ALC for command dispatch.
        Ribbon.CommandRegistry.RegisterModuleAlc(
            record.Manifest!.Guid,
            record.LoadContext!,
            record.ShadowCopyPath,
            record.Manifest.Assembly);
        Ribbon.CommandRegistry.RegisterModuleServices(record.Manifest.Guid, record.Services!);

        Log.Information("Module loaded: {ModuleId} v{Version}", record.Manifest!.Id, record.Manifest.Version);
    }

    internal void UnloadModule(ModuleRecordState record)
    {
        if (record.State != ModuleState.Active)
        {
            Log.Warning("UnloadModule: {ModuleId} is not Active (state: {State}) — skipping double-unload", record.Manifest?.Id, record.State);
            return;
        }

        record.TransitionTo(ModuleState.Unloading, "UnloadModule");

        // TASK-122: every touch of the module (OnUnload, the ALC) happens in a NoInlining callee that
        // RETURNS before the GC wait. Calling OnUnload here, inside a try/catch in this frame, kept the
        // module reference live across WaitForUnload, so every unload timed out (module → Error).
        var weakRef = ShutDownAndInitiateUnload(record);
        var unloaded = WaitForUnload(weakRef);
        Diagnostics.UnloadHistory.Session.Record(record.IdOrFolder, unloaded, DateTimeOffset.Now);
        // Tracked only while the ALC is still alive: HoldsLoadedCode reads it, so its folder is not swapped in session. Any
        // older ALC still alive (a reload that went on past a leak, TASK-105 AC#8) stays tracked beside it (TASK-311): a
        // clean unload of the newer copy says nothing about it.
        if (!unloaded)
            record.TrackLeakedLoadContext(weakRef);

        if (!unloaded)
        {
            Log.Warning("ALC for module {ModuleId} did not unload within timeout. " +
                "Possible leak (WPF, event subscription, static field). " +
                "Module marked Error. Restart Revit to fully release.", record.Manifest?.Id);
            record.TransitionTo(ModuleState.Error, "UnloadModule: the ALC did not unload");
            record.ErrorMessage = "ALC did not unload within the bounded GC wait.";
            record.UnloadTimedOut = true;
            // TASK-312, TASK-335: WPF holds a class from the module's assemblies for good (typically a window class it
            // defined and showed), or .NET's TypeDescriptor a type a window was bound to; name it when that is why.
            (record.WpfClassesHoldingIt, record.BoundTypesHoldingIt) = FindTypesHolding(weakRef);
            if (record.WpfClassesHoldingIt.Count > 0)
                Log.Warning("Module {ModuleId}: WPF holds classes {Classes} from its assemblies, so it stays loaded until Revit restarts",
                    record.Manifest?.Id, string.Join(", ", record.WpfClassesHoldingIt));
            if (record.BoundTypesHoldingIt.Count > 0)
                Log.Warning("Module {ModuleId}: .NET's TypeDescriptor holds types {Types} from its assemblies (a window bound to " +
                    "them other than through INotifyPropertyChanged), so it stays loaded until Revit restarts",
                    record.Manifest?.Id, string.Join(", ", record.BoundTypesHoldingIt));
            // Whatever stopped it (reload, disable, update, Reload Modules): TASK-105 AC#8.
            record.AddNote(ErrorRecovery.HoldNote(record));
        }
        else
        {
            record.TransitionTo(ModuleState.Unloaded, "UnloadModule: unloaded");
        }
    }

    /// <summary>
    /// Runs the module's <c>OnUnload</c> and initiates the ALC unload. MUST stay
    /// [MethodImpl(MethodImplOptions.NoInlining)] and MUST return before the caller's GC wait: the
    /// JIT may keep the module reference used in the try block live for the rest of the frame
    /// (TASK-122 — measured: same frame → timeout every time; this split → collected in ~100 ms).
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference ShutDownAndInitiateUnload(ModuleRecordState record)
    {
        // The record lets go first, so a release that throws below never leaves the instance to be given OnUnload again
        // (TASK-336). The local dies with this frame.
        var module = record.Module;
        record.Module = null;
        try
        {
            module?.OnUnload();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Module {ModuleId} threw during OnUnload()", record.Manifest?.Id);
        }

        return InitiateUnload(record);
    }

    /// <summary>
    /// Initiates ALC unload. MUST be [MethodImpl(MethodImplOptions.NoInlining)] to prevent
    /// JIT-introduced locals from keeping the ALC alive after Unload() is called.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference InitiateUnload(ModuleRecordState record)
    {
        var weakRef = new WeakReference(record.LoadContext, trackResurrection: true);
        // TASK-122: WPF's process-wide assembly caches hold module assemblies strongly once any XAML
        // has been parsed while the module was loaded — release them or the ALC can never collect.
        var released = WpfAssemblyCacheScrubber.Release(record.LoadContext!.Assemblies.ToList());
        Log.Debug("Released {Count} WPF assembly-cache entries for {ModuleId}", released, record.Manifest?.Id);
        record.LoadContext!.Unload();
        record.LoadContext = null!; // Release strong ref from record
        record.Module = null;       // Release strong ref to module types in the ALC
        record.Services = null;     // Release service provider (no module types, but cleans state)
        return weakRef;
    }

    /// <summary>
    /// Reads which of the module's own WPF classes WPF holds (<see cref="WpfTypeCachePins"/>); a test sets a fake. Called
    /// only once the wait has timed out, as is <see cref="FindBoundTypesHolding"/>.
    /// </summary>
    internal Func<IReadOnlyCollection<Assembly>, IReadOnlyList<string>> FindWpfTypesHolding { get; set; } =
        WpfTypeCachePins.FindModuleTypes;

    /// <summary>Reads which of the module's types .NET's TypeDescriptor holds (<see cref="TypeDescriptorPins"/>); a test sets
    /// a fake.</summary>
    internal Func<IReadOnlyCollection<Assembly>, IReadOnlyList<string>> FindBoundTypesHolding { get; set; } =
        TypeDescriptorPins.FindModuleTypes;

    /// <summary>
    /// The ALC is touched only in this NoInlining callee, after the wait timed out, so the wait's frame never held it.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private (IReadOnlyList<string> WpfClasses, IReadOnlyList<string> BoundTypes) FindTypesHolding(WeakReference weakRef)
    {
        if (weakRef.Target is not AssemblyLoadContext context)
            return ([], []);
        var assemblies = context.Assemblies.ToList();
        return (Diagnose(FindWpfTypesHolding, "WPF classes"), Diagnose(FindBoundTypesHolding, "TypeDescriptor types"));

        IReadOnlyList<string> Diagnose(Func<IReadOnlyCollection<Assembly>, IReadOnlyList<string>> find, string what)
        {
            try
            {
                return find(assemblies);
            }
            catch (Exception ex) // a diagnosis only: the unload's Error, note and staging go on without it
            {
                Log.Warning(ex, "UnloadModule: could not read which {What} hold the module", what);
                return [];
            }
        }
    }

    private static bool WaitForUnload(WeakReference weakRef, int maxIterations = 15)
    {
        for (int i = 0; weakRef.IsAlive && i < maxIterations; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();

            // Collectible-ALC unloading partly progresses on background threads: ten
            // back-to-back collections used to complete in <0.5 s and could starve it (the
            // RV1-F S3 smoke saw a healthy module fail its unload this way while dev-reload
            // unloads of the same module succeeded). A short yield between later passes gives
            // the unloading machinery real time; the loop still exits immediately on success.
            if (weakRef.IsAlive && i >= 2)
                System.Threading.Thread.Sleep(100);
        }
        return !weakRef.IsAlive;
    }

    /// <summary>Deletes <paramref name="copy"/> (best-effort; null: none) unless it is the copy the module runs from.</summary>
    private static void DeleteStaleCopy(string? copy, ModuleRecordState record)
    {
        if (!string.Equals(copy, record.ShadowCopyPath, StringComparison.OrdinalIgnoreCase))
            ShadowCopyHelper.TryDeleteCopy(copy);
    }

    private static void SetError(ModuleRecordState record, string message, Exception ex)
    {
        record.TransitionTo(ModuleState.Error, "SetError");
        record.ErrorMessage = message;
        record.Error = ex;
        Log.Error(ex, "Failed to load module at {ModuleDir}: {Reason}", record.DirectoryPath, message);
    }
}

/// <summary>When <see cref="ModuleLoader.ResolveStartupUpdates"/> runs in start-up (TASK-162).</summary>
internal enum StartupUpdatePhase
{
    /// <summary>After the module scan, before the ribbon is built: settles the updates whose module did not load.</summary>
    AfterLoad,
    /// <summary>After every module's <c>OnRevitStartup</c>: commits what started, rolls back what threw.</summary>
    AfterStartup,
}
