using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Autodesk.Revit.UI;
using Nice3point.Revit.Toolkit.External;
using RadKit.Revit.Core.Commands;
using RadKit.Revit.Core.Config;
using RadKit.Revit.Core.Icons;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Logging;
using RadKit.Revit.Core.Output;
using RadKit.Revit.Core.Ribbon;
using RadKit.Revit.Core.Startup;
using Serilog;

namespace RadKit.Revit.Core;

/// <summary>
/// RAD\u00B7kit Core \u2014 IExternalApplication entry point.
/// Inherits Nice3point ExternalApplication to reduce boilerplate.
/// Responsibilities: load config, clean stale shadow copies, scan and load modules,
/// build Core ribbon panel with Reload Modules and About buttons.
/// </summary>
public class App : ExternalApplication, ICoreStartupHost
{
    /// <summary>
    /// Singleton accessor. Commands use this to reach the ModuleLoader.
    /// Set during OnStartup(); null only before Revit finishes loading.
    /// </summary>
    public static App? Current { get; private set; }

    private ModuleLoader? _moduleLoader;
    private CoreConfig? _config;
    private DevReloadHandler? _devReloadHandler;
    private IconRefreshHandler? _iconRefreshHandler;
    private DeveloperModeWatcher? _developerModeWatcher;

    /// <summary>Set when the LoadModules startup step finished; until then the installed snapshot is partial.</summary>
    private bool _moduleScanFinished;

    /// <summary>Module loader \u2014 accessible to commands via App.Current.ModuleLoader.</summary>
    internal ModuleLoader ModuleLoader => _moduleLoader
        ?? throw new InvalidOperationException("ModuleLoader not initialized. App.OnStartup() not yet called.");

    /// <summary>Loaded config \u2014 accessible to commands for modules directory path.</summary>
    internal CoreConfig Config => _config
        ?? throw new InvalidOperationException(
            "config.huml is not loaded: App.OnStartup() has not run, or its LoadConfig step failed (see the log).");

    /// <summary>
    /// Most recently captured UIApplication from a command execution context.
    /// Updated by commands that call lifecycle operations (ReloadModulesCommand, future management commands).
    /// Null only before the first command is executed after startup.
    /// </summary>
    internal UIApplication? LastUiApplication { get; set; }

    /// <summary>
    /// The running Revit's version year, resolved in OnStartup before any startup step (null = unparseable
    /// VersionNumber). Commands use it to reach the year-scoped staging/update-cache paths.
    /// </summary>
    internal int? RunningRevitYear { get; private set; }

    private volatile bool _isOperationInProgress;

    /// <summary>
    /// True while ModuleManagementDialog is executing a lifecycle operation.
    /// DevReloadHandler reads this to skip phantom reload prompts during concurrent
    /// dialog operations (INT-01).
    /// </summary>
    public bool IsOperationInProgress
    {
        get => _isOperationInProgress;
        set => _isOperationInProgress = value;
    }

    /// <summary>
    /// Delegate invoked by ReloadModule() after a reload completes.
    /// ModuleManagementDialog subscribes to this to auto-refresh the affected row when a
    /// FSW-triggered reload occurs outside the dialog's own RunOperation flow (INT-04).
    /// Set to null in the dialog's Closed handler to prevent stale references.
    /// </summary>
    public Action<Guid>? OnModuleStateChanged { get; set; }

    /// <summary>
    /// The module versions the latest update check in this session offered, by GUID (TASK-168 AC#9): the startup
    /// check's or Update Modules'. Module Management shows them as "Update available". Empty until a check compared the
    /// modules; replaced whole, so a reader on the UI thread never sees a half-built map.
    /// </summary>
    internal IReadOnlyDictionary<Guid, string> OfferedModuleVersions { get; set; } = new Dictionary<Guid, string>();

    /// <summary>Keeps <paramref name="plan"/>'s offered module versions, when it compared the modules.</summary>
    internal void RememberOffers(Updates.UpdatePlan plan)
    {
        if (plan.ModulesCompared)
            OfferedModuleVersions = Updates.UpdatePlanner.OfferedModuleVersions(plan);
    }

    /// <summary>
    /// Reloads a single module by GUID. Callable from management commands via App.Current.
    /// Publishes the ribbon-sync advisory (TASK-106) unless the caller batches several reloads —
    /// a batch caller passes <paramref name="publishNotice"/> false, aggregates the returned
    /// reports and publishes ONE coalesced notice itself (AC: one notice per batch, never per module).
    /// </summary>
    internal Ribbon.RibbonSyncReport? ReloadModule(Guid moduleGuid, UIApplication uiApp, bool publishNotice = true)
    {
        LastUiApplication = uiApp;
        var report = ModuleLoader.ReloadModule(moduleGuid, uiApp, out var warning);
        OnModuleStateChanged?.Invoke(moduleGuid);
        // TASK-105: a module refused because it did not unload, or reloaded beside a copy that did not (AC#8).
        if (warning is not null)
            WriteReloadWarning(warning, reloaded: report is not null);
        if (publishNotice && report is not null)
            RibbonSyncNotice.Publish(new[] { report });
        return report;
    }

    private static void WriteReloadWarning(string warning, bool reloaded)
    {
        var channel = new CoreOutputChannel("Core", "Module Reload");
        channel.BeginCommand("Module reload");
        channel.WriteLine(warning);
        channel.EndCommand(reloaded ? "reloaded; restart Revit when convenient" : "not reloaded: restart Revit");
    }

    /// <summary>Disables a module by GUID (persists across restarts). Callable from management commands.</summary>
    internal void DisableModule(Guid moduleGuid)
    {
        _developerModeWatcher?.CancelPendingTimer(moduleGuid);
        ModuleLoader.DisableModule(moduleGuid);
    }

    /// <summary>
    /// Removes a module (TASK-171) under the staging lock, as another same-year Revit may be settling updates: refused
    /// when that Revit holds it longer than the usual wait. See <see cref="Loader.ModuleLoader.RemoveModule"/>.
    /// </summary>
    internal Updates.RemovalResult RemoveModule(string moduleDirectory)
    {
        // A duplicate's GUID names another module's dev-reload timer: leave that one running.
        if (ModuleLoader.FindRecordByDirectory(moduleDirectory) is { Manifest: { } manifest } record && ModuleLoader.OwnsGuid(record))
            _developerModeWatcher?.CancelPendingTimer(manifest.Guid);
        var stagingRoot = Updates.UpdateStaging.DefaultRootFor(RunningRevitYear);
        using var held = Updates.StagingLock.TryAcquire(stagingRoot, Updates.UpdateStaging.DefaultLockWait);
        if (held is null)
            return new Updates.RemovalResult(Updates.RemovalOutcome.Refused,
                $"another Revit {RunningRevitYear} is applying or settling updates. Try again shortly.");
        return ModuleLoader.RemoveModule(moduleDirectory, stagingRoot, Config.ModulesDirectory);
    }

    /// <summary>Deletes a removed module's data directory, shared by every Revit year (TASK-171 AC#3): null when it is gone,
    /// otherwise why not.</summary>
    internal string? DeleteModuleData(string moduleId)
        => Updates.ModuleRemoval.DeleteDataDirectory(ModuleDataRoot, moduleId);

    /// <summary>Where modules' data directories live: shared by every Revit year (TASK-171 AC#3).</summary>
    internal string ModuleDataRoot => ModuleLoader.ModuleDataRoot ?? Services.RadKitServiceProvider.DefaultDataRoot;

    /// <summary>How many recent Warning or Error log entries Copy Diagnostics reports.</summary>
    private const int DiagnosticsLogEntries = 20;

    /// <summary>How many of bootstrap.log's last lines Copy Diagnostics reports.</summary>
    private const int DiagnosticsBootstrapLines = 3;

    /// <summary>
    /// Copy Diagnostics' snapshot (TASK-039). Each section is collected apart, so one that fails is reported as
    /// unavailable and never throws. Call on Revit's UI thread: the log entries are the Log pane's collection.
    /// </summary>
    /// <param name="revitVersion">Revit's version and build, as text.</param>
    internal Diagnostics.DiagnosticsSnapshot CollectDiagnostics(string revitVersion)
    {
        string StagingRoot() => Updates.UpdateStaging.DefaultRootFor(RunningRevitYear);
        var config = _config; // null when config.huml did not load: its values are reported unknown, the rest still are
        return new Diagnostics.DiagnosticsSnapshot(
            DateTimeOffset.Now,
            Diagnostics.DiagnosticsCollector.Section(() => new Diagnostics.EnvironmentInfo(
                Versioning.CoreVersionInfo.Current.ToString(), BootstrapVersion(), revitVersion, Environment.Version.ToString(),
                RunningRevitYear, ConfigLoader.DefaultConfigPath,
                ConfigLoader.DefaultMachineConfigPath, File.Exists(ConfigLoader.DefaultMachineConfigPath),
                config?.UpdatePolicy.ToString(), config?.ModulesDirectory, StagingRoot(), config?.LogDirectory,
                AppLog.CurrentLogFile, ModuleDataRoot,
                config?.Sources.Select(source => new Diagnostics.SourceLine(source.Name, source.Type)).ToList())),
            Diagnostics.DiagnosticsCollector.Section<IReadOnlyList<Diagnostics.ModuleLine>>(() =>
                ModuleLoader.SnapshotModules().Select(Diagnostics.ModuleLine.From).ToList()),
            Diagnostics.DiagnosticsCollector.Section(ProxyTypePool.Utilisation),
            Diagnostics.DiagnosticsCollector.Section(Diagnostics.UnloadHistory.Session.MostRecentFirst),
            Diagnostics.DiagnosticsCollector.Section(() =>
                Diagnostics.LogLine.RecentProblems(OutputState.Instance.LogEntries.ToList(), DiagnosticsLogEntries,
                    Diagnostics.SourceRedaction.For(config?.Sources))),
            Diagnostics.DiagnosticsCollector.Section(() => Diagnostics.BootstrapLogTail.Read(
                Path.Combine(StagingRoot(), Updates.CoreStagingLayout.BootstrapLogFileName), DiagnosticsBootstrapLines)));
    }

    /// <summary>
    /// Where Copy Diagnostics saves its report: the folder the log is written to, else config.huml's, else the default
    /// one (config.huml did not load, and AppLog then logs nowhere on disk).
    /// </summary>
    internal string DiagnosticsDirectory => AppLog.CurrentLogDirectory
        ?? _config?.LogDirectory
        ?? Environment.ExpandEnvironmentVariables(CoreConfig.DefaultLogDirectoryRaw);

    /// <summary>
    /// The Bootstrap's version, read from its loaded assembly by name: Core never binds a Bootstrap type (TASK-165).
    /// Null when it is not loaded (a dev deploy that loads Core directly).
    /// </summary>
    private static string? BootstrapVersion() => AppDomain.CurrentDomain.GetAssemblies()
        .FirstOrDefault(assembly => assembly.GetName().Name == "RadKit.Revit.Bootstrap") is { } bootstrap
        ? bootstrap.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
          ?? bootstrap.GetName().Version?.ToString()
        : null;

    /// <summary>Enables a previously disabled module by GUID. Callable from management commands.</summary>
    internal void EnableModule(Guid moduleGuid, UIApplication uiApp)
    {
        LastUiApplication = uiApp;
        // Enabling a module whose removal was left pending (its folder was held) means the user keeps it (TASK-171).
        Updates.ModuleRemoval.CancelPending(Updates.UpdateStaging.DefaultRootFor(RunningRevitYear), moduleGuid);
        var report = ModuleLoader.EnableModule(moduleGuid, uiApp, out var warning);
        if (warning is not null)
        {
            // Refused (TASK-303): it needs a restart first, as Retry would say.
            var channel = new CoreOutputChannel("Core", "Module Enable");
            channel.BeginCommand("Module enable");
            channel.WriteLine(warning);
            channel.EndCommand("not enabled: restart Revit");
        }
        if (report is not null)
            RibbonSyncNotice.Publish(new[] { report });
    }

    /// <summary>The name of Core's own ribbon tab.</summary>
    internal const string CoreTabName = "RAD·kit";

    // True once Core's own tab exists; false when Revit refused it and Core's panel is on Add-Ins (TASK-216).
    private bool _coreTabCreated;

    private IReadOnlyList<string> _configProblems = Array.Empty<string>();

    /// <summary>Updates applied at start-up that are neither committed nor rolled back yet (TASK-162).</summary>
    private readonly List<Updates.UpdateStaging.ApplyTransaction> _pendingStartupUpdates = new();

    /// <summary>Every settled start-up update, for the start-up Output block (TASK-162).</summary>
    private readonly List<Updates.StagedUpdateResult> _startupUpdateResults = new();

    /// <summary>
    /// The staging lock held from ReconcileStagedUpdates until the start-up updates are settled (TASK-172), so a
    /// second same-year Revit cannot roll back an update this one is still confirming. Taken and released on
    /// Revit's main thread; kept until shutdown while an update stays unsettled.
    /// </summary>
    private Updates.StagingLock? _startupStagingLock;

    /// <summary>How long start-up waits for another same-year Revit's update window before leaving staged updates
    /// for the next start.</summary>
    private static readonly TimeSpan StartupStagingLockWait = TimeSpan.FromSeconds(15);

    public override void OnStartup()
    {
        Current = this;

        // Resolve the running Revit year FIRST (MV-03, TASK-081): it scopes the config path tokens,
        // the shadow root and the disabled-modules store, and feeds the compatibility gate (TASK-079).
        // Null = unparseable VersionNumber: year-scoped state falls back to the legacy un-scoped paths
        // and the year gates are disabled (warned in InitializeLogging).
        RunningRevitYear = int.TryParse(
            Application.ControlledApplication.VersionNumber, out var revitYear) ? revitYear : null;

        // The year is resolved here rather than in the loader because App is Revit-bound anyway and
        // the loader must stay headless-loadable (.claude/rules/loader.md). The loader exists before
        // any step runs, so Core's own commands never meet a null ModuleLoader, even after a failure.
        _moduleLoader = new ModuleLoader(runningRevitYear: RunningRevitYear);

        // Every step is isolated (TASK-145, V1-06): a step that throws is reported, the steps that need
        // it are skipped, and the rest still run. Order and dependencies: StartupStep, CoreStartup.
        LogStartupReport(CoreStartup.Run(this));
    }

    /// <summary>Runs one startup step (TASK-145). Each case is one isolated step of the former OnStartup.</summary>
    void ICoreStartupHost.Run(StartupStep step)
    {
        switch (step)
        {
            case StartupStep.LoadConfig:
                // Load (or auto-generate) config.huml. Never fatal by design: a malformed or invalid file
                // falls back whole-file or per field (TASK-040). The year resolves the {year} token.
                // The machine config (TASK-175) lays its sources beneath the user's and sets the update policy.
                _config = ConfigLoader.Load(
                    ConfigLoader.DefaultConfigPath, out var configProblems, RunningRevitYear, ConfigLoader.DefaultMachineConfigPath);
                _configProblems = configProblems;
                // Reload Modules uses the loader's config, even when the LoadModules step never ran.
                ModuleLoader.UseConfig(_config);
                // Size the Output history ring before any output is produced (History is created lazily).
                OutputState.Instance.ConfigureHistorySize(_config.OutputHistorySize);
                break;

            case StartupStep.InitializeLogging:
                // Defaults when LoadConfig failed, so that failure is logged rather than lost.
                AppLog.Initialize(_config ?? new CoreConfig(), new LogSessionInfo(
                    Application.ControlledApplication.SubVersionNumber, Application.ControlledApplication.VersionBuild,
                    RunningRevitYear, Versioning.CoreVersionInfo.Current.ToString(), Environment.ProcessId));
                // Surface config problems only AFTER AppLog.Initialize: earlier Log calls are dropped.
                foreach (var problem in _configProblems)
                    Log.Warning("config.huml: {Problem}", problem);
                if (RunningRevitYear is null)
                    Log.Warning("Could not parse Revit VersionNumber '{VersionNumber}' — Revit-year " +
                        "compatibility gates are disabled and year-scoped state (shadow copies, disabled " +
                        "modules, {{year}} config tokens) falls back to un-scoped paths for this session",
                        Application.ControlledApplication.VersionNumber);
                break;

            case StartupStep.ReportBootstrapOutcomes:
                ReportCoreUpdateAtStart(Updates.CoreStagingLayout.StagingRootFor(RunningRevitYear));
                break;

            case StartupStep.CleanShadowCopies:
                // Only THIS Revit year's subtree: side-by-side versions can't wipe each other's in-use
                // copies (MV-03, TASK-081).
                ShadowCopyHelper.CleanStale(RunningRevitYear);
                break;

            case StartupStep.EnsureModulesDirectory:
                Directory.CreateDirectory(Config.ModulesDirectory); // zero-friction first install
                break;

            case StartupStep.ReconcileStagedUpdates:
                // Apply module updates staged in an earlier session (UP-03, TASK-092) BEFORE the module
                // scan. Crash-safe (journal).
                var staging = new Updates.UpdateStaging(
                    Updates.UpdateStaging.DefaultRootFor(RunningRevitYear), RunningRevitYear, Versioning.CoreVersionInfo.Current);
                // TASK-172: one same-year Revit at a time applies, recovers and confirms staged updates.
                _startupStagingLock = staging.TryLock(StartupStagingLockWait);
                if (_startupStagingLock is null)
                {
                    Log.Warning("Another Revit {Year} is applying or confirming updates: staged updates are left for the next " +
                        "start (waited {Seconds} s)", RunningRevitYear, StartupStagingLockWait.TotalSeconds);
                    break;
                }
                if (_startupStagingLock.WasAbandoned)
                    Log.Information("A Revit {Year} ended while it held the update lock: its unfinished updates are recovered now",
                        RunningRevitYear);
                // TASK-171: removals left pending (a file was open) finish first, so the scan never sees them.
                ModuleLoader.FinishPendingRemovals(Updates.UpdateStaging.DefaultRootFor(RunningRevitYear), Config.ModulesDirectory);
                foreach (var result in staging.Reconcile(Config.ModulesDirectory))
                {
                    if (result.Pending is { } pending)
                    {
                        // Kept or rolled back by ResolveStartupUpdates / CommitStartupUpdates (TASK-162).
                        _pendingStartupUpdates.Add(pending);
                        Log.Information("Staged update {Guid}: {Message}", result.Guid, result.Message);
                        continue;
                    }
                    RecordStartupUpdate(result);
                }
                // Nothing to confirm: let another same-year Revit in now, not after this one's whole start-up.
                if (_pendingStartupUpdates.Count == 0)
                    ReleaseStartupStagingLock();
                break;

            case StartupStep.ResolveStartupUpdates:
                foreach (var result in ModuleLoader.ResolveStartupUpdates(
                    _pendingStartupUpdates, Application, Loader.StartupUpdatePhase.AfterLoad))
                    RecordStartupUpdate(result);
                break;

            case StartupStep.CreateCoreRibbon:
                // Before the modules load: their OnRevitStartup may use the ribbon.
                CreateCoreRibbonPanel();
                break;

            case StartupStep.LoadModules:
                // OnRevitStartup is deferred to DispatchModuleStartup: the ribbon must be built first.
                Log.Information("Loading modules from {ModulesDirectory}", Config.ModulesDirectory);
                ModuleLoader.LoadAllWithoutStartup(Config.ModulesDirectory, Application, Config);
                _moduleScanFinished = true;
                Log.Information("Module load complete: {Loaded} active, {Failed} failed",
                    ModuleLoader.LoadedCount, ModuleLoader.FailedCount);
                break;

            case StartupStep.WireDeveloperMode:
                // Only when enabled in config.huml. ExternalEvent.Create must run during OnStartup (the
                // UIControlledApplication phase). The watcher's constructor leaves EnableRaisingEvents
                // false; StartDeveloperWatcher arms it after module startup, so no FSW events fire
                // during the initial load.
                if (!Config.DeveloperMode)
                    break;
                _devReloadHandler = new DevReloadHandler();
                var externalEvent = Autodesk.Revit.UI.ExternalEvent.Create(_devReloadHandler);
                _iconRefreshHandler = new IconRefreshHandler();
                var iconRefreshExternalEvent = Autodesk.Revit.UI.ExternalEvent.Create(_iconRefreshHandler);
                _developerModeWatcher = new DeveloperModeWatcher(
                    ModuleLoader, _devReloadHandler, externalEvent,
                    _iconRefreshHandler, iconRefreshExternalEvent, Config.ModulesDirectory);
                break;

            case StartupStep.BuildModuleRibbon:
                // Before DispatchModuleStartup, so modules can assume their ribbon exists. Each tab and
                // panel is isolated inside BuildAll.
                RibbonBuilder.BuildAll(ModuleLoader.Modules, Application, _coreTabCreated ? [CoreTabName] : []);
                break;

            case StartupStep.SubscribeTheme:
                // After BuildModuleRibbon (ThemeManager needs buttons to update) and before module
                // startup (modules may assume the subscription is active).
                ThemeManager.Initialize(Application);
                break;

            case StartupStep.MergeThemeResources:
                // RadKitTheme brushes for module WPF windows ({DynamicResource Rad*Brush}), then the
                // WPF-UI ThemesDictionary at app scope (ControlsDictionary is merged per window).
                var isDarkTheme = Autodesk.Revit.UI.UIThemeManager.CurrentTheme == Autodesk.Revit.UI.UITheme.Dark;
                ThemeManager.MergeInitialTheme(isDarkTheme);
                ThemeManager.MergeInitialWpfUiTheme(isDarkTheme);
                break;

            case StartupStep.RegisterUiServices:
                // Core-provided UI services modules reach through IRadKitServiceProvider.GetService<T>()
                // (SelectFromList, Alert/Confirm, Ask*, progress). Runs before LoadModules, so they resolve
                // in a module's OnLoad (TASK-185).
                Services.CoreServices.Register<RadKit.Revit.SDK.Ui.IRadKitUiService>(new UI.RadKitUiService());
                break;

            case StartupStep.InitializeElementSelection:
                // The modeless Output window's element links run outside Revit's API context, so
                // selection is marshalled through an ExternalEvent, creatable only during OnStartup.
                UI.RevitElementSelection.Initialize();
                break;

            case StartupStep.DispatchModuleStartup:
                ModuleLoader.DispatchRevitStartup(Application);
                break;

            case StartupStep.CommitStartupUpdates:
                foreach (var result in ModuleLoader.ResolveStartupUpdates(
                    _pendingStartupUpdates, Application, Loader.StartupUpdatePhase.AfterStartup))
                    RecordStartupUpdate(result);
                if (_pendingStartupUpdates.Count == 0)
                    ReleaseStartupStagingLock();
                break;

            case StartupStep.ReportKeptOutModules:
                // After the start-up rollbacks: a restored version may be Active, or kept out itself (TASK-178).
                try
                {
                    // A re-staged version that crashed is kept out by the scan and again by its rollback: one line.
                    WriteCrashMarkerBlock(ModuleLoader.KeptOutAfterCrash
                        .DistinctBy(m => m.Guid)
                        .Where(m => ModuleLoader.Modules.FirstOrDefault(r => r.Manifest?.Guid == m.Guid)?.State
                            != ModuleState.Active)
                        .ToList());
                }
                finally
                {
                    ModuleLoader.EndStartup();
                }
                break;

            case StartupStep.ReportStartupUpdates:
                // Its own step, needing none: the block appears even when settling the updates failed.
                try
                {
                    foreach (var result in Updates.StartupUpdateReport.Unconfirmed(_pendingStartupUpdates))
                        RecordStartupUpdate(result);
                    WriteStartupUpdateBlock(_startupUpdateResults);
                }
                finally
                {
                    // An unsettled update keeps its journal open for the whole session: keep the lock until shutdown,
                    // so another same-year Revit cannot roll it back under this one (TASK-172).
                    if (_pendingStartupUpdates.Count == 0)
                        ReleaseStartupStagingLock();
                }
                break;

            case StartupStep.StartDeveloperWatcher:
                // Armed only now that all module startup is complete: earlier events would fire phantom
                // reload prompts for DLLs written during the shadow-copy pass.
                if (_developerModeWatcher is null)
                    break;
                _developerModeWatcher.StartWatching();
                Log.Information("Developer mode: file watcher active on {Dir}", Config.ModulesDirectory);
                break;

            case StartupStep.StartUpdateCheck:
                // Notify-only (UP-04, TASK-7), on a background thread after all startup work.
                StartUpdateCheck(RunningRevitYear);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(step), step, "No startup step handler");
        }
    }

    /// <summary>Releases the start-up staging lock, if held. Main thread only, where it was taken. Never throws.</summary>
    private void ReleaseStartupStagingLock()
    {
        try { _startupStagingLock?.Dispose(); }
        catch (Exception ex) { Log.Warning(ex, "Releasing the update lock threw"); }
        _startupStagingLock = null;
    }

    /// <summary>Logs one settled start-up update (applied, quarantined, rolled back or skipped).</summary>
    private void RecordStartupUpdate(Updates.StagedUpdateResult result)
    {
        _startupUpdateResults.Add(result);
        if (result.Outcome == Updates.StagedUpdateOutcome.Applied)
            Log.Information("Staged update {Guid}: {Message}", result.Guid, result.Message);
        else
            Log.Warning("Staged update {Guid} ({Outcome}): {Message}", result.Guid, result.Outcome, result.Message);
    }

    /// <summary>Settles Core's record of what it staged (TASK-255: a version that failed twice is no longer offered), then
    /// shows the Bootstrap's outcomes once (TASK-164). Both run after the Bootstrap's work at this start.</summary>
    private static void ReportCoreUpdateAtStart(string stagingRoot)
    {
        // Settled first: it never throws, and this start's update check depends on it, whatever the Output does.
        var failedCore = Updates.CoreUpdateHistory.Settle(stagingRoot, Versioning.CoreVersionInfo.Current);
        WriteBootstrapOutcomes(Updates.BootstrapStatus.Claim(stagingRoot));
        if (failedCore is not null)
            Log.Warning("RAD·kit Core {Version} did not install or start; after {Failures} such failures it is no longer offered",
                failedCore, Updates.CoreUpdateHistory.FailuresBeforeNotOffered);
    }

    /// <summary>The Bootstrap's outcomes for this start (TASK-164 AC#4): one Output block, and each one in the log.</summary>
    private static void WriteBootstrapOutcomes(IReadOnlyList<Updates.BootstrapOutcome> outcomes)
    {
        if (outcomes.Count == 0)
            return;
        var channel = new Output.CoreOutputChannel("Core", "Core Update");
        channel.BeginCommand("RAD·kit Core update");
        var warnings = 0;
        foreach (var outcome in outcomes)
        {
            if (outcome.IsWarning)
            {
                warnings++;
                Log.Warning("Core update at start-up: {Outcome}", outcome.Text);
                channel.WriteLine("Warning: " + outcome.Text);
            }
            else
            {
                Log.Information("Core update at start-up: {Outcome}", outcome.Text);
                channel.WriteLine(outcome.Text);
            }
        }
        channel.EndCommand(warnings == 0 ? "Core update: done" : $"Core update: {warnings} warning(s); see bootstrap.log");
    }

    /// <summary>
    /// Writes the updates settled at start-up as one Output block (TASK-162 AC#6), one line each. Runs on
    /// the UI thread during OnStartup, before any command or the background update check can open a block.
    /// </summary>
    private static void WriteStartupUpdateBlock(IReadOnlyList<Updates.StagedUpdateResult> results)
    {
        if (results.Count == 0)
            return;
        var channel = new Output.CoreOutputChannel("Core", "Module Updates");
        channel.BeginCommand(Updates.StartupUpdateReport.Title);
        foreach (var line in Updates.StartupUpdateReport.ComposeLines(results))
            channel.WriteLine(line);
        channel.EndCommand(Updates.StartupUpdateReport.Summary(results));
    }

    /// <summary>
    /// TASK-178: the modules this start kept out because Revit stopped inside their OnLoad or OnRevitStartup, in one
    /// Output block. On the UI thread during OnStartup, like <see cref="WriteStartupUpdateBlock"/>; each is already
    /// logged at Error by the loader.
    /// </summary>
    private static void WriteCrashMarkerBlock(IReadOnlyList<Loader.ModuleLoadMarker> keptOut)
    {
        if (keptOut.Count == 0)
            return;
        foreach (var marker in keptOut)
            Log.Information("{ModuleId} {Version} was kept out: Revit stopped while it was loading ({Phase}; crash marker {Marker})",
                marker.ModuleId, marker.Version, marker.Phase?.ToString() ?? "unknown phase", marker.Path);
        var channel = new Output.CoreOutputChannel("Core", "Module Loading");
        channel.BeginCommand(Loader.CrashMarkerReport.Title);
        foreach (var line in Loader.CrashMarkerReport.Lines(keptOut))
            channel.WriteLine(line);
        channel.EndCommand($"{keptOut.Count} module(s) not loaded.");
    }

    /// <summary>Logs every failed or skipped startup step, then one summary line.</summary>
    private static void LogStartupReport(StartupReport report)
    {
        var failed = 0;
        var skipped = 0;
        foreach (var result in report.Steps)
        {
            switch (result.Outcome)
            {
                case StartupOutcome.Failed:
                    failed++;
                    if (CoreStartup.DependentsOf(result.Step).Count > 0)
                        Log.Error(result.Error, "Startup step {Step} failed; the steps that need it were skipped and startup continued",
                            result.Step);
                    else
                        Log.Error(result.Error, "Startup step {Step} failed; startup continued", result.Step);
                    // Backstop when logging itself failed to start (InitializeLogging): Log.Error above went nowhere.
                    System.Diagnostics.Trace.TraceError("RAD·kit startup step {0} failed: {1}", result.Step, result.Error);
                    break;
                case StartupOutcome.Skipped:
                    skipped++;
                    Log.Warning("Startup step {Step} skipped: it needs {Required}, which did not succeed",
                        result.Step, result.SkippedBecause);
                    break;
            }
        }

        if (report.AllSucceeded)
            Log.Information("Core startup complete: {Count} steps succeeded", report.Steps.Count);
        else
            Log.Warning("Core startup complete with problems: {Failed} step(s) failed, {Skipped} skipped",
                failed, skipped);
    }

    /// <summary>
    /// Kicks off the async notify-only update check. The installed-module snapshot is taken here
    /// (UI thread — the loader's collections are UI-owned); everything after runs on the thread
    /// pool. When updates exist, the notification is written as one atomic Output-window command
    /// block via a single dispatcher hop (interleaving with a real command's block would corrupt
    /// the history's one-open-block invariant).
    /// </summary>
    private void StartUpdateCheck(int? runningRevitYear)
    {
        var config = _config;
        var loader = _moduleLoader;
        if (config is null || loader is null || !Updates.UpdatePolicyText.StartupCheckRuns(config))
            return;

        // Snapshot on the UI thread. A scan that did not finish gives a partial snapshot: compare the Core only,
        // and leave the throttle unstamped so the next start runs the full check (TASK-156).
        var installed = _moduleScanFinished ? Updates.InstalledModuleVersion.From(loader.SnapshotModules()) : null;
        var sourceConfigs = config.Sources.ToList();

        _ = System.Threading.Tasks.Task.Run(async () =>
        {
            try
            {
                var cacheDir = Updates.UpdateCatalogue.DefaultCacheDirFor(runningRevitYear);
                var throttle = Updates.UpdateCheckThrottle.InCacheDirectory(cacheDir);
                var sources = Updates.UpdateCatalogue.CreateSources(sourceConfigs, cacheDir, Versioning.CoreVersionInfo.Current);
                var stagingRoot = Updates.UpdateStaging.DefaultRootFor(runningRevitYear);
                var stagedCore = Updates.CoreUpdateStager.ReadStagedVersion(stagingRoot);
                var withStaged = installed is null ? null : Updates.InstalledModuleVersion.WithStaged(installed, stagingRoot);
                var failedCores = Updates.CoreUpdateHistory.ReadFailed(stagingRoot, Versioning.CoreVersionInfo.Current);

                var result = await Updates.StartupUpdateCheck.RunAsync(
                    throttle, sources, withStaged, runningRevitYear, Versioning.CoreVersionInfo.Current, stagedCore,
                    DateTimeOffset.UtcNow, failedCores: failedCores).ConfigureAwait(false);
                if (result.Throttled)
                {
                    Log.Debug("Update check skipped — last check is within the throttle interval");
                    return;
                }

                var check = result.Check!;
                var plan = result.Plan!;
                RememberOffers(plan);
                foreach (var note in plan.Notes)
                    Log.Information("Update check: {Note}", note);
                var summary = Updates.UpdateCheckText.Summary(plan, check, installed?.Count ?? 0);
                // Each failed source has had its one warning from the check (TASK-157 AC#4); the summary warns
                // again only for what nothing else reported: modules that were not compared.
                if (!plan.ModulesCompared)
                    Log.Warning("Update check: {Summary}", summary);
                else
                    Log.Information("Update check: {Summary}", summary);

                // A notice opens the Output window, so it is written only when there is something to install
                // (naming any failed source). A failure alone stays in the log: an unreachable share writes no
                // stamp, and the window would otherwise open at every start.
                if (plan.Rows.Count == 0)
                    return;
                var dispatcher = System.Windows.Application.Current?.Dispatcher;
                if (dispatcher is null || dispatcher.CheckAccess())
                    WriteUpdateNotification(plan, check, summary, config.UpdatePolicy);
                else
                    _ = dispatcher.InvokeAsync(() => WriteUpdateNotification(plan, check, summary, config.UpdatePolicy));
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Startup update check failed — will retry next session");
            }
        });
    }

    /// <summary>Writes the update-check notice as one Output-window command block.</summary>
    private static void WriteUpdateNotification(
        Updates.UpdatePlan plan, Updates.SourceCheck check, string summary, UpdatePolicy policy)
    {
        var channel = new Output.CoreOutputChannel("Core", "Update Check");
        channel.BeginCommand("Update check");
        channel.WriteHeader("Updates available");
        foreach (var row in plan.Rows)
        {
            channel.WriteLine(row.Describe());
            var firstNoteLine = (row.Module?.Entry.Notes ?? row.Core?.Notes)?.Split('\n')[0].Trim();
            if (!string.IsNullOrWhiteSpace(firstNoteLine))
                channel.WriteLine($"    Notes: {firstNoteLine}");
        }
        foreach (var note in plan.Notes)
            channel.WriteLine(note);
        if (Updates.UpdateCheckText.SourceProblems(check) is { } failed)
            channel.WriteLine(failed);
        foreach (var line in Updates.UpdatePolicyText.NoticeClosingLines(policy, awaitingCore: plan.AwaitingCore.Count > 0))
            channel.WriteLine(line);
        channel.EndCommand(summary);
    }

    public override void OnShutdown()
    {
        ReleaseStartupStagingLock();

        // Dispose the file watcher FIRST — stops FSW events before modules start unloading.
        // This prevents a race where a late FSW event fires while modules are being torn down (DEV-05).
        try { _developerModeWatcher?.Dispose(); }
        catch (Exception ex) { Log.Warning(ex, "DeveloperModeWatcher disposal threw"); }
        _developerModeWatcher = null;

        if (_moduleLoader is not null)
        {
            foreach (var record in _moduleLoader.Modules)
            {
                if (record.State == ModuleState.Active)
                {
                    try { record.Module?.OnRevitShutdown(Application); }
                    catch (Exception ex)
                    {
                        Log.Warning(ex, "Module {ModuleId} threw during OnRevitShutdown",
                            record.Manifest?.Id);
                    }
                }
            }
        }

        ThemeManager.Uninitialize(); // unsubscribe from UIControlledApplication.ThemeChanged
        Current = null;
        AppLog.Flush();
    }

    private void CreateCoreRibbonPanel()
    {
        // The dedicated RAD·kit tab, or, when other add-ins have taken Revit's 20 custom tabs, a panel on Add-Ins (TASK-216).
        _coreTabCreated = Ribbon.CorePanelPlacement.TryCreateCoreTab(Application.CreateRibbonTab, CoreTabName);
        RibbonPanel panel;
        if (_coreTabCreated)
        {
            // decision-016: Core's own panel is Core's; a module declaring it is skipped, never merged in.
            Ribbon.PanelOwnership.Session.Claim(CoreTabName, "Core", "radkit.core", "RAD·kit Core");
            panel = Application.CreateRibbonPanel(CoreTabName, "Core");
        }
        else
        {
            panel = Application.CreateRibbonPanel(Tab.AddIns, Ribbon.CorePanelPlacement.FallbackPanelName);
        }

        var assemblyPath = Assembly.GetExecutingAssembly().Location;

        // Reload Modules button
        var reloadButton = new PushButtonData(
            "ReloadModules",
            "Reload\nModules",
            assemblyPath,
            typeof(Commands.ReloadModulesCommand).FullName!)
        {
            ToolTip = "Unload all modules, re-scan the modules directory, and reload. Save your model first.",
            LargeImage = LoadEmbeddedIcon("RadKit.Revit.Core.Resources.reload_32.png")
        };

        // About button
        var aboutButton = new PushButtonData(
            "About",
            "About",
            assemblyPath,
            typeof(Commands.AboutCommand).FullName!)
        {
            ToolTip = "Show the RAD\u00B7kit, Revit and .NET versions and module counts, and copy a diagnostics report for support.",
            LargeImage = LoadEmbeddedIcon("RadKit.Revit.Core.Resources.about_32.png")
        };

        // Output & Log viewer button \u2014 theme-aware via ThemeManager.TrackCore
        var isDark = UIThemeManager.CurrentTheme == UITheme.Dark;
        var outputButtonData = new PushButtonData(
            "OutputLog",
            "Output\nLog",
            assemblyPath,
            typeof(Commands.ShowOutputWindowCommand).FullName!)
        {
            ToolTip = "Open the RAD\u00B7kit output and log viewer.",
            LargeImage = Icons.IconResolver.ResolveCore("console", 32, isDark)
        };

        panel.AddItem(reloadButton);
        panel.AddItem(aboutButton);
        if (panel.AddItem(outputButtonData) is PushButton outputButton)
            Icons.ThemeManager.TrackCore(outputButton, "console");

        // --- Stacked small (16px) buttons: Modules push-button + Open Folders pulldown ---
        // Both use Image (not LargeImage) so they render at 16px height in a stacked pair (D-04).

        var modulesButtonData = new PushButtonData(
            "ModuleManagement",
            "Modules",
            assemblyPath,
            typeof(Commands.ModuleManagementCommand).FullName!)
        {
            ToolTip = "Open the Module Management dialog.",
            Image = LoadEmbeddedIcon("RadKit.Revit.Core.Resources.modules_16.png")
        };

        var openFoldersPulldownData = new PulldownButtonData(
            "OpenFolders",
            "Open\nFolders")
        {
            ToolTip = "Open a RAD·kit directory in Explorer.",
            Image = LoadEmbeddedIcon("RadKit.Revit.Core.Resources.folder_16.png")
        };

        // Update Modules (UP-05, TASK-094) — checks the configured sources and updates in-session.
        // Icon reuses modules_16 for now (cosmetic debt: dedicated icon tracked in the backlog).
        var updateModulesData = new PushButtonData(
            "UpdateModules",
            "Update\nModules",
            assemblyPath,
            typeof(Commands.UpdateModulesCommand).FullName!)
        {
            ToolTip = "Check the configured update sources and install available module updates.",
            Image = LoadEmbeddedIcon("RadKit.Revit.Core.Resources.modules_16.png")
        };

        // AddStackedItems returns IList<RibbonItem> — [0] = Modules push-button, [1] = Update
        // Modules push-button, [2] = Open Folders pulldown.
        // G-03: the PulldownButton reference must be obtained AFTER AddStackedItems returns; the cast
        // on the PulldownButtonData object before this call would return null.
        var stackedItems = panel.AddStackedItems(modulesButtonData, updateModulesData, openFoldersPulldownData);

        var openFoldersPulldown = stackedItems[2] as PulldownButton;

        var openModulesData = new PushButtonData(
            "OpenModulesFolder",
            "Open Modules Folder",
            assemblyPath,
            typeof(Commands.OpenModulesFolderCommand).FullName!)
        {
            ToolTip = "Open the Modules root directory in Explorer."
        };

        var openLogsData = new PushButtonData(
            "OpenLogsFolder",
            "Open Logs Folder",
            assemblyPath,
            typeof(Commands.OpenLogsFolderCommand).FullName!)
        {
            ToolTip = "Open the Logs directory in Explorer."
        };

        // Null-conditional guards against an unexpected cast failure (belt-and-suspenders — T-10-09).
        openFoldersPulldown?.AddPushButton(openModulesData);
        openFoldersPulldown?.AddPushButton(openLogsData);
    }

    private static System.Windows.Media.Imaging.BitmapImage? LoadEmbeddedIcon(string resourceName)
    {
        try
        {
            // BitmapCacheOption.OnLoad fully decodes at EndInit, so the stream can be
            // disposed as soon as this method returns (QC-04 sweep — TASK-066).
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
            if (stream is null) return null;

            var image = new System.Windows.Media.Imaging.BitmapImage();
            image.BeginInit();
            image.StreamSource = stream;
            image.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch
        {
            return null; // Missing icon is not fatal \u2014 button shows without icon
        }
    }
}
