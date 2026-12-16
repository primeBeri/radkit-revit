using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RadKit.Revit.Core.Config;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Services;
using RadKit.Revit.Core.Updates;
using RadKit.Revit.Core.Versioning;
using Xunit;
using static RadKit.Revit.SDK.Tests.LoaderTestModules;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-161 (N-06): the module lifecycle — reload, update, disable, enable — runs headless because
/// <see cref="ModuleLoader"/> reaches the ribbon only through <see cref="IModuleRibbonSync"/>, faked
/// here by <see cref="FakeModuleRibbonSync"/>. These tests unload real (empty) collectible ALCs and
/// some wait out the loader's bounded GC wait, so they run in the non-parallel ALC group.
/// </summary>
[Collection(AlcCollectionTestGroup.Name)]
public sealed partial class ModuleLifecycleTests : IDisposable
{
    private const string ModuleId = "rad.test.lifecycle";
    private static readonly Guid ModuleGuid = Guid.Parse("16100000-0000-0000-0000-000000000001");

    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", "lifecycle-" + Guid.NewGuid().ToString("N"));
    private readonly FakeModuleRibbonSync _ribbon = new();
    private ModuleLoader? _loader;
    private FakeModuleActivator? _activator;

    public void Dispose()
    {
        // First: CleanUp unloads, and an ALC still alive raises Unloading at process exit, so a throwing handler left armed
        // would throw there, on a runtime thread, and stop the test host (TASK-336).
        foreach (var module in _unloadingThrowers)
            module.Armed = false;
        if (_loader is not null)
            CleanUp(_loader, _tempRoot);
        else
            try { Directory.Delete(_tempRoot, recursive: true); } catch { /* best-effort */ }

        // A failed load's shadow copy is replaced on the record by the next load, so CleanUp never
        // sees it; with a null year it sits in the un-scoped root that CleanStale(null) never sweeps.
        if (_activator is not null)
            foreach (var copy in _activator.ShadowCopies)
                ShadowCopyHelper.TryDeleteCopy(copy);
    }

    // ---------------------------------------------------------------- TASK-039: unload outcomes for Copy Diagnostics

    [Fact]
    public void AnUnload_IsRecordedInTheSessionsUnloadHistory()
    {
        var before = DateTimeOffset.Now;
        var loader = LoadOne(new FakeModuleActivator(_ => new NoOpModule()), new FakeDisabledModulesStore());

        loader.DisableModule(ModuleGuid);

        Assert.Contains(RadKit.Revit.Core.Diagnostics.UnloadHistory.Session.MostRecentFirst(),
            u => u.ModuleId == ModuleId && u.At >= before && u.Collected && !u.FailedLoad);
    }

    [Fact]
    public void AFailedLoadsRelease_IsRecordedAsAFailedLoad()
    {
        var before = DateTimeOffset.Now;

        LoadOne(new FakeModuleActivator(_ => new ThrowingModule()), new FakeDisabledModulesStore(), expected: ModuleState.Error);

        Assert.Contains(RadKit.Revit.Core.Diagnostics.UnloadHistory.Session.MostRecentFirst(),
            u => u.ModuleId == ModuleId && u.At >= before && u.FailedLoad);
    }

    // ---------------------------------------------------------------- Disable / Enable

    [Fact]
    public void DisableModule_ActiveModule_HidesPanelsUnloadsAndPersists()
    {
        var store = new FakeDisabledModulesStore();
        var loader = LoadOne(new FakeModuleActivator(_ => new NoOpModule()), store);

        loader.DisableModule(ModuleGuid);

        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Disabled, record.State);
        Assert.True(record.IsDisabled);
        Assert.Null(record.Module);
        Assert.Equal(new[] { $"Hide:{ModuleId}:Active" }, _ribbon.Calls); // hidden before the unload
        Assert.Contains(ModuleGuid, store.Load());
    }

    [Fact]
    public void DisableModule_ErrorModule_HidesPanelsAndPersists()
    {
        var store = new FakeDisabledModulesStore();
        var loader = LoadOne(new FakeModuleActivator(_ => new ThrowingModule()), store, expected: ModuleState.Error);

        loader.DisableModule(ModuleGuid);

        Assert.Equal(ModuleState.Disabled, Assert.Single(loader.Modules).State);
        Assert.Equal(new[] { $"Hide:{ModuleId}:Error" }, _ribbon.Calls);
        Assert.Contains(ModuleGuid, store.Load());
    }

    [Fact]
    public void EnableModule_DisabledModule_RestoresPanelsAndDispatchesStartup()
    {
        var store = new FakeDisabledModulesStore();
        var instances = new List<NoOpModule>();
        var loader = LoadOne(new FakeModuleActivator(_ => Track(instances, new NoOpModule())), store);
        loader.DisableModule(ModuleGuid);

        loader.EnableModule(ModuleGuid, new object());

        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Active, record.State);
        Assert.False(record.IsDisabled);
        Assert.Equal(new[] { $"Hide:{ModuleId}:Active", $"Sync:{ModuleId}:Active" }, _ribbon.Calls);
        Assert.DoesNotContain(ModuleGuid, store.Load());
        Assert.Equal(2, instances.Count);                 // a fresh instance after the disable
        Assert.Equal(1, instances[^1].StartupCount);      // and OnRevitStartup dispatched to it
    }

    [Fact]
    public void EnableModule_ReloadFails_StaysInErrorWithoutRestoringPanels()
    {
        var store = new FakeDisabledModulesStore();
        var loads = 0;
        var loader = LoadOne(new FakeModuleActivator(_ => loads++ == 0 ? new NoOpModule() : new ThrowingModule()), store);
        loader.DisableModule(ModuleGuid);

        loader.EnableModule(ModuleGuid, new object());

        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Error, record.State);
        Assert.Equal(new[] { $"Hide:{ModuleId}:Active" }, _ribbon.Calls);
        Assert.DoesNotContain(ModuleGuid, store.Load()); // un-disabled first, so the module is not stuck Disabled
        Assert.Equal(2, _activator!.Events.Count(e => e.StartsWith("Unload:"))); // the failed load is released too (TASK-207)
        Assert.False(record.HoldsLoadedCode);
    }

    // ---------------------------------------------------------------- Reload

    [Fact]
    public void ReloadModule_ActiveModule_HidesThenSyncsAndDispatchesStartup()
    {
        var instances = new List<NoOpModule>();
        var loader = LoadOne(new FakeModuleActivator(_ => Track(instances, new NoOpModule())));

        var report = loader.ReloadModule(ModuleGuid, new object());

        Assert.NotNull(report);
        Assert.Equal(ModuleState.Active, Assert.Single(loader.Modules).State);
        Assert.Equal(new[] { $"Hide:{ModuleId}:Active", $"Sync:{ModuleId}:Active" }, _ribbon.Calls);
        Assert.Equal(1, instances[^1].StartupCount);
    }

    [Fact]
    public void AModuleImplementingOnlyOnLoad_StartsReloadsShutsDownAndUnloads_OnTheDefaultHooks()
    {
        var instances = new List<OnLoadOnlyModule>();
        var loader = LoadOne(new FakeModuleActivator(_ => Track(instances, new OnLoadOnlyModule())));

        loader.DispatchRevitStartup(new object());
        Assert.NotNull(loader.ReloadModule(ModuleGuid, new object()));
        Assert.Equal(ModuleState.Active, Assert.Single(loader.Modules).State);

        // App.OnShutdown calls OnRevitShutdown through the interface; the default does nothing.
        IRadKitModule current = instances[^1];
        current.OnRevitShutdown(new object());

        loader.DisableModule(ModuleGuid);

        Assert.Equal(ModuleState.Disabled, Assert.Single(loader.Modules).State);
        Assert.Equal(2, instances.Count);
        Assert.All(instances, m => Assert.Equal(1, m.LoadCount));
    }

    /// <summary>A service type only this test registers, so the process-wide registry cannot collide.</summary>
    private interface IOnLoadProbeService;

    private sealed class OnLoadProbeService : IOnLoadProbeService;

    [Fact]
    public void ACoreServiceRegisteredBeforeTheScan_ResolvesInTheModulesOnLoad()
    {
        // TASK-185 (CQ-41): App registers Core's services before LoadModules (CoreStartupTests pins the
        // order); this pins the other half, that the provider OnLoad receives resolves them.
        var service = new OnLoadProbeService();
        CoreServices.Register<IOnLoadProbeService>(service);
        IOnLoadProbeService? seen = null;

        LoadOne(new FakeModuleActivator(_ => new ServiceProbeModule(s => seen = s.GetService<IOnLoadProbeService>())));

        Assert.Same(service, seen);
    }

    [Fact]
    public void ReloadModule_ModuleHumlStopsParsing_KeepsTheLastManifest_MarkedUnreadable()
    {
        // TASK-159 AC#1: the record keeps its last good Manifest (ReloadModule and EnableModule find it by GUID), so
        // the update check needs a flag to know the module.huml on disk is unreadable.
        var loader = LoadOne(new FakeModuleActivator(_ => new NoOpModule()));
        var huml = Path.Combine(ModulesDir, "lifecycle-module", "module.huml");
        var good = File.ReadAllText(huml);
        File.WriteAllText(huml, "guid: [not a guid\n");

        loader.ReloadModule(ModuleGuid, new object());

        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Error, record.State);
        Assert.True(record.ManifestParseFailed);
        Assert.Equal(ModuleId, record.Manifest?.Id);

        File.WriteAllText(huml, good);
        loader.ReloadAll(ModulesDir, new object()); // an Error module is loaded again only by a rescan

        var rescanned = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Active, rescanned.State);
        Assert.False(rescanned.ManifestParseFailed);
    }

    [Fact]
    public void ReloadModule_ModuleHumlBecomesJustNull_IsAParseFailure_KeepingTheLastManifest()
    {
        // TASK-242 (TASK-314): a null manifest used to overwrite the last good one before anything threw, so the record
        // lost its GUID and Retry could not find it. It is a parse failure now, like any unreadable module.huml.
        var loader = LoadOne(new FakeModuleActivator(_ => new NoOpModule()));
        var huml = Path.Combine(ModulesDir, "lifecycle-module", "module.huml");
        var good = File.ReadAllText(huml);
        File.WriteAllText(huml, "null\n");

        loader.ReloadModule(ModuleGuid, new object());

        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Error, record.State);
        Assert.True(record.ManifestParseFailed);
        Assert.StartsWith("Failed to parse module.huml:", record.ErrorMessage);
        Assert.Equal(ModuleGuid, record.Manifest?.Guid);

        File.WriteAllText(huml, good);
        loader.ReloadAll(ModulesDir, new object());

        Assert.Equal(ModuleState.Active, Assert.Single(loader.Modules).State);
    }

    [Fact]
    public void ReloadModule_ReloadFails_HidesAndReturnsNull()
    {
        var loads = 0;
        var loader = LoadOne(new FakeModuleActivator(_ => loads++ == 0 ? new NoOpModule() : new ThrowingModule()));

        var report = loader.ReloadModule(ModuleGuid, new object());

        Assert.Null(report);
        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Error, record.State);
        Assert.Equal(new[] { $"Hide:{ModuleId}:Active" }, _ribbon.Calls); // no sync for a failed load
        Assert.Equal(2, _activator!.Events.Count(e => e.StartsWith("Unload:"))); // the failed load is released too (TASK-207)
        Assert.False(record.HoldsLoadedCode);
    }

    [Fact]
    public void ReloadModule_OldAlcOutlivesItsUnload_ThenTheNewLoadFails_TheOldOneStaysTracked()
    {
        // Releasing the failed new load must not forget the old ALC that is still alive (TASK-159's guard):
        // its files must not be swapped in session while that code may run.
        var loads = 0;
        var loader = LoadOne(new FakeModuleActivator(_ => loads++ == 0 ? new NoOpModule() : new ThrowingModule()));
        var pinned = Assert.Single(loader.Modules).LoadContext; // something still referencing the old ALC

        loader.ReloadModule(ModuleGuid, new object());

        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Error, record.State);
        Assert.True(record.HoldsLoadedCode, "the old ALC is still alive, so the record must still say so");
        GC.KeepAlive(pinned);
    }

    [Fact]
    public void ReloadAll_ActiveModule_HidesThenSyncs()
    {
        var instances = new List<NoOpModule>();
        var loader = LoadOne(new FakeModuleActivator(_ => Track(instances, new NoOpModule())));

        var reports = loader.ReloadAll(ModulesDir, new object());

        Assert.Equal(ModuleState.Active, Assert.Single(loader.Modules).State);
        Assert.Equal(ModuleId, Assert.Single(reports).ModuleId);
        Assert.Equal(new[] { $"Hide:{ModuleId}:Active", $"Sync:{ModuleId}:Active" }, _ribbon.Calls);
        Assert.Equal(1, instances[^1].StartupCount);
    }

    [Fact]
    public void ReloadAll_KeepsAModulesRibbonNotes()
    {
        // TASK-214: a panel Revit refused at start-up stays missing for the session, so its note outlives the record
        // that Reload Modules replaces.
        var loader = LoadOne(new FakeModuleActivator(_ => new NoOpModule()));
        Assert.Single(loader.Modules).AddNote("Panel 'P' on tab 'T' was not added to the ribbon: limit");

        loader.ReloadAll(ModulesDir, new object());

        Assert.Equal(new[] { "Panel 'P' on tab 'T' was not added to the ribbon: limit" }, Assert.Single(loader.Modules).Notes);
    }

    [Fact]
    public void ReloadAll_ErrorModuleFixedOnDisk_ReturnsToActiveAndSyncsButtons()
    {
        // Reload from Error: the module needs a newer Core, so it starts in Error. Fixing the
        // manifest on disk and reloading everything brings it back to Active with its buttons synced.
        WriteValidModule(ModulesDir, "lifecycle-module", ModuleGuid.ToString(), ModuleId, minCoreVersion: "999.0.0");
        var loader = Load(new FakeModuleActivator(_ => new NoOpModule()), store: null, expected: ModuleState.Error);

        WriteValidModule(ModulesDir, "lifecycle-module", ModuleGuid.ToString(), ModuleId);
        var reports = loader.ReloadAll(ModulesDir, new object());

        Assert.Equal(ModuleState.Active, Assert.Single(loader.Modules).State);
        Assert.Equal(ModuleId, Assert.Single(reports).ModuleId);
        Assert.Equal(new[] { $"Sync:{ModuleId}:Active" }, _ribbon.Calls); // an Error module has nothing to hide
    }

    [Fact]
    public void ReloadModule_ErrorModule_IsANoOp()
    {
        // Characterises today's behaviour: ReloadModule reloads only an Active module. TASK-105
        // (a rebuild reloads an Error module to Active) is expected to change this test.
        var loader = LoadOne(new FakeModuleActivator(_ => new ThrowingModule()), expected: ModuleState.Error);

        var report = loader.ReloadModule(ModuleGuid, new object());

        Assert.Null(report);
        Assert.Equal(ModuleState.Error, Assert.Single(loader.Modules).State);
        Assert.Empty(_ribbon.Calls);
    }

    // ---------------------------------------------------------------- In-session update

    [Fact]
    public void UpdateModule_WhileAnotherSameYearRevitHoldsTheLock_LeavesTheModuleRunning_AndTheUpdateStaged()
    {
        // TASK-172 AC#1: the other instance may be settling a start-up update in this root; never unload or swap.
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule()));
        var staged = StageFixtureUpdate("2.0.0");
        var staging = new UpdateStaging(Path.Combine(_tempRoot, "staging"), runningRevitYear: null, CoreVersionInfo.Current)
        { LockWait = TimeSpan.FromMilliseconds(100) };

        // Thrown, not returned: Update Modules stops its batch at the first busy item (Pass 1 nit 1).
        StagingBusyException busy;
        using (new OtherInstanceLock(Path.Combine(_tempRoot, "staging")))
            busy = Assert.Throws<StagingBusyException>(() =>
                loader.UpdateModule(FixtureGuid, staging, new object(), out _, out _));

        Assert.Contains("is applying or settling updates", busy.Message);
        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Active, record.State);
        Assert.Equal("1.0.0", record.Manifest!.Version);
        Assert.True(staged.HasStaged(FixtureGuid));
        Assert.Empty(_ribbon.Calls); // never hidden: the running module was not touched
    }

    // ---------------------------------------------------------------- TASK-159 AC#2: Disabled and Error modules

    private static string InstalledVersionOnDisk(ModuleRecordState record)
        => File.ReadAllText(Path.Combine(record.DirectoryPath, "module.huml")).Contains("version: \"2.0.0\"") ? "2.0.0" : "1.0.0";

    [Fact]
    public void UpdateInactiveModule_DisabledModule_IsSwappedInPlace_WithoutLoading_AndStaysDisabled()
    {
        var loads = 0;
        CopyFixture(Path.Combine(ModulesDir, "HappyFixtureModule"), version: "1.0.0");
        var loader = Load(FakeModuleActivator.ForRecords(_ => { loads++; return new NoOpModule(); }),
            new FakeDisabledModulesStore(FixtureGuid), ModuleState.Disabled);
        var staging = StageFixtureUpdate("2.0.0");

        loader.UpdateInactiveModule(FixtureGuid, staging, out var outcome, out var message);

        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.Updated, outcome);
        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Disabled, record.State);
        Assert.Equal("2.0.0", record.Manifest!.Version);
        Assert.Equal("2.0.0", InstalledVersionOnDisk(record));
        Assert.Equal(0, loads); // never loaded
        Assert.False(staging.HasStaged(FixtureGuid));
        Assert.Empty(Directory.EnumerateFiles(Path.Combine(_tempRoot, "staging"), "*.journal"));
        Assert.Contains("2.0.0", message);
        Assert.Contains("disabled", message);
        Assert.Empty(_ribbon.Calls);
    }

    [Fact]
    public void UpdateInactiveModule_ErrorModuleWithNoLoadedCode_IsSwappedInPlace_WithoutLoading()
    {
        // It failed before its code loaded (here the entry type could not be created): nothing holds its files.
        var loads = 0;
        CopyFixture(Path.Combine(ModulesDir, "HappyFixtureModule"), version: "1.0.0");
        var loader = Load(FakeModuleActivator.ForRecords(_ => { loads++; throw new TypeLoadException("no entry type"); }),
            store: null, ModuleState.Error);
        loads = 0;
        var staging = StageFixtureUpdate("2.0.0");

        loader.UpdateInactiveModule(FixtureGuid, staging, out var outcome, out var message);

        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.Updated, outcome);
        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Error, record.State);
        Assert.Equal("2.0.0", record.Manifest!.Version);
        Assert.Equal("2.0.0", InstalledVersionOnDisk(record));
        Assert.Equal(0, loads);
        Assert.Contains("press Retry", record.ErrorMessage);
        Assert.Contains("2.0.0", message);
    }

    [Fact]
    public void UpdateInactiveModule_ErrorModuleStillHoldingItsCode_IsStagedForRestart_FilesUntouched()
    {
        // It threw in OnLoad and its released ALC outlived the short wait (in Revit, the exception logger pins it,
        // TASK-207): its files must not be swapped under it.
        CopyFixture(Path.Combine(ModulesDir, "HappyFixtureModule"), version: "1.0.0");
        var loader = Load(FakeModuleActivator.ForRecords(_ => new ThrowingModule(), pinContexts: true), store: null,
            ModuleState.Error);
        var record = Assert.Single(loader.Modules);
        Assert.True(record.HoldsLoadedCode);
        var staging = StageFixtureUpdate("2.0.0");

        loader.UpdateInactiveModule(FixtureGuid, staging, out var outcome, out var message);

        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.StagedForRestart, outcome);
        Assert.Equal("1.0.0", InstalledVersionOnDisk(record));
        Assert.True(staging.HasStaged(FixtureGuid));
        Assert.Contains("restart", message);
        Assert.True(Directory.Exists(_activator!.ShadowCopies[^1]), "a copy its live ALC may still use must be kept");
    }

    // TASK-265: a hand-copied module (its folder is not named after its id) whose module.huml broke after start-up. Its
    // update waits for the restart, whose reconcile cannot read the folder's GUID: it must still land in that folder,
    // not beside it in Modules\{id}, which would leave the broken copy to load as an Error row.
    [Fact]
    public void AnUpdateStagedForRestart_OfAModuleWhoseManifestBrokeInSession_LandsInItsOwnFolder()
    {
        var folder = Path.Combine(ModulesDir, "HappyFixtureModule");
        CopyFixture(folder, version: "1.0.0");
        var loader = Load(FakeModuleActivator.ForRecords(_ => new ThrowingModule(), pinContexts: true), store: null,
            ModuleState.Error);
        Assert.True(Assert.Single(loader.Modules).HoldsLoadedCode);
        var staging = StageFixtureUpdate("2.0.0");
        File.WriteAllText(Path.Combine(folder, "module.huml"), "not huml at all {{{");

        loader.UpdateInactiveModule(FixtureGuid, staging, out var outcome, out _);
        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.StagedForRestart, outcome);
        var result = Assert.Single(staging.Reconcile(ModulesDir));

        Assert.Equal(StagedUpdateOutcome.Applied, result.Outcome);
        Assert.Contains("version: \"2.0.0\"", File.ReadAllText(Path.Combine(folder, "module.huml")));
        Assert.Equal(new[] { folder }, Directory.EnumerateDirectories(ModulesDir));
    }

    // ---------------------------------------------------------------- TASK-207: a failed load leaves no live ALC

    [Fact]
    public void OnLoadThrows_ItsAlcIsUnloaded_WithoutOnUnload_AndItsShadowCopyGoes()
    {
        var failed = new ThrowingModule();
        CopyFixture(Path.Combine(ModulesDir, "HappyFixtureModule"), version: "1.0.0");
        var loader = Load(FakeModuleActivator.ForRecords(_ => failed), store: null, ModuleState.Error);

        var record = Assert.Single(loader.Modules);
        Assert.Equal(new[] { "Create:1.0.0", "Unload:1.0.0" }, _activator!.Events);
        Assert.Equal(0, failed.UnloadCount); // OnUnload is only for a module whose OnLoad returned
        Assert.Null(record.LoadContext);
        Assert.Null(record.Module);
        Assert.False(record.HoldsLoadedCode);
        Assert.False(Directory.Exists(Assert.Single(_activator.ShadowCopies)));
        Assert.Contains("OnLoad", record.ErrorMessage); // the reason stays for Module Management
    }

    [Fact]
    public void OnLoadThrows_ThenAnInactiveUpdate_IsSwappedInPlace()
    {
        // TASK-207: before, the failed ALC stayed loaded, so the update had to wait for a restart.
        CopyFixture(Path.Combine(ModulesDir, "HappyFixtureModule"), version: "1.0.0");
        var loader = Load(FakeModuleActivator.ForRecords(_ => new ThrowingModule()), store: null, ModuleState.Error);
        var staging = StageFixtureUpdate("2.0.0");

        loader.UpdateInactiveModule(FixtureGuid, staging, out var outcome, out var message);

        Assert.True(outcome == ModuleLoader.ModuleUpdateOutcome.Updated, message);
        Assert.Equal("2.0.0", InstalledVersionOnDisk(Assert.Single(loader.Modules)));
    }

    // ---------------------------------------------------------------- TASK-171: Remove

    private string StagingDir => Path.Combine(_tempRoot, "staging");
    private string LifecycleFolder => Path.Combine(ModulesDir, "lifecycle-module");

    // ---------------------------------------------------------------- TASK-287: a rollback still open

    private void WriteJournal(params string[] steps)
    {
        Directory.CreateDirectory(StagingDir);
        File.WriteAllLines(Path.Combine(StagingDir, ModuleGuid.ToString("D") + ".journal"), new[]
        {
            "guid=" + ModuleGuid.ToString("D"), "id=" + ModuleId, "target=" + LifecycleFolder,
            "backup=" + Path.Combine(StagingDir, ModuleGuid.ToString("N") + ".backup-1"),
            "staged=" + Path.Combine(StagingDir, ModuleGuid.ToString("D")), "had-previous=true",
        }.Concat(steps.Select(step => "step=" + step)));
    }

    /// <summary>Scans with the staging root set, counting the module instances the activator makes. The scan is this
    /// start's: it owns the journals of <paramref name="startupApplies"/>, this start's pending updates (TASK-313).</summary>
    private (ModuleRecordState Record, Func<int> Created) ScanWithStaging(
        IDisabledModulesStore? store = null, IReadOnlySet<Guid>? startupApplies = null)
    {
        WriteValidModule(ModulesDir, "lifecycle-module", ModuleGuid.ToString(), ModuleId);
        var created = 0;
        _activator = new FakeModuleActivator(_ => { created++; return new NoOpModule(); });
        _loader = new ModuleLoader(_activator, store ?? new FakeDisabledModulesStore(), ribbonSync: _ribbon)
        {
            StagingRoot = StagingDir,
            StartupApplies = startupApplies ?? new HashSet<Guid>(),
        };
        _loader.LoadAllWithoutStartup(ModulesDir, new object(), new CoreConfig { ModulesDirectory = ModulesDir });
        return (Assert.Single(_loader.Modules), () => created);
    }

    [Theory]
    [InlineData("rolling-back")]
    [InlineData("new-quarantined")]
    public void Scan_AModuleWhoseRollbackIsStillOpen_IsError_AndNeverLoaded(string lastStep)
    {
        WriteJournal("begin", "backup-done", "swap-done", "rolling-back", lastStep);

        var (record, created) = ScanWithStaging();

        Assert.Equal(ModuleState.Error, record.State);
        Assert.Contains("rolled back", record.ErrorMessage);
        Assert.Contains("restart Revit", record.ErrorMessage);
        Assert.Equal(0, created());
        Assert.False(HoldsLoadContextOf(record));
    }

    [Fact]
    public void Scan_AModuleWhoseUpdateIsBeingConfirmed_LoadsTheNewVersion()
    {
        // swap-done: the start-up and in-session applies load the new version to confirm it.
        WriteJournal("begin", "backup-done", "swap-done");

        var (record, created) = ScanWithStaging(startupApplies: new HashSet<Guid> { ModuleGuid });

        Assert.Equal(ModuleState.Active, record.State);
        Assert.Equal(1, created());
    }

    [Theory]
    [InlineData("begin")]
    [InlineData("backup-done")]
    [InlineData("swap-done")]
    public void Scan_AModuleWhoseApplyIsNotThisStarts_IsError_AndNeverLoaded(string lastStep)
    {
        // TASK-313: the start-up scan owned every pending journal. One this start did not reconcile is another same-year
        // Revit's in-session apply (it held the lock, so this start skipped reconcile) or one a skipped reconcile left:
        // the folder may be missing, half swapped, or the version a rollback restores.
        WriteJournal(new[] { "begin", "backup-done", "swap-done" }.TakeWhile(s => s != lastStep).Append(lastStep).ToArray());

        var (record, created) = ScanWithStaging(startupApplies: new HashSet<Guid> { Guid.NewGuid() });

        Assert.Equal(ModuleState.Error, record.State);
        Assert.Equal(ModuleLoader.PendingApplyMessage, record.ErrorMessage);
        Assert.Equal(0, created());
        Assert.False(HoldsLoadContextOf(record));
    }

    [Fact]
    public void Scan_ADisabledModuleWhoseRollbackIsStillOpen_StaysDisabled_AndEnableLeavesItInError()
    {
        WriteJournal("begin", "backup-done", "swap-done", "rolling-back");
        var store = new FakeDisabledModulesStore(ModuleGuid);

        var (record, created) = ScanWithStaging(store);
        Assert.Equal(ModuleState.Disabled, record.State);

        _loader!.EnableModule(ModuleGuid, new object());

        Assert.Equal(ModuleState.Error, record.State);
        Assert.Contains("rolled back", record.ErrorMessage);
        Assert.Equal(0, created());
    }

    private static bool HoldsLoadContextOf(ModuleRecordState record) => record.LoadContext is not null;

    // ---------------------------------------------------------------- TASK-303: an apply not finished, after start-up

    [Theory]
    [InlineData("begin")]
    [InlineData("backup-done")]
    [InlineData("swap-done")]
    public void ReloadModules_AModuleWhoseApplyIsNotFinished_IsError_AndNeverLoaded(string lastStep)
    {
        // An in-session swap that stopped part-way, or another same-year Revit mid-apply: the folder may be missing, half
        // swapped, or the version the next start rolls back. Only the start-up scan confirms a swap-done folder.
        var (_, created) = ScanWithStaging();
        WriteJournal(new[] { "begin", "backup-done", "swap-done" }.TakeWhile(s => s != lastStep).Append(lastStep).ToArray());

        _loader!.ReloadAll(ModulesDir, new object());

        var record = Assert.Single(_loader.Modules);
        Assert.Equal(ModuleState.Error, record.State);
        Assert.Equal(ModuleLoader.PendingApplyMessage, record.ErrorMessage);
        Assert.Contains("press Retry", record.ErrorMessage); // another Revit's apply ends without a restart here
        Assert.Equal(1, created());
        Assert.False(HoldsLoadContextOf(record));

        _loader.ReloadModule(ModuleGuid, new object(), out _); // Retry re-checks the disk: still pending
        Assert.Equal(ModuleState.Error, record.State);
        Assert.Equal(1, created());
    }

    [Fact]
    public void Reload_AnActiveModuleWhoseApplyIsNotFinished_IsError()
    {
        var (record, created) = ScanWithStaging();
        WriteJournal("begin", "backup-done", "swap-done");

        _loader!.ReloadModule(ModuleGuid, new object(), out _);

        Assert.Equal(ModuleState.Error, record.State);
        Assert.Equal(ModuleLoader.PendingApplyMessage, record.ErrorMessage);
        Assert.Equal(1, created());
    }

    [Fact]
    public void Enable_AModuleWhoseApplyIsNotFinished_LeavesItInError()
    {
        var store = new FakeDisabledModulesStore(ModuleGuid);
        var (record, created) = ScanWithStaging(store);
        WriteJournal("begin", "backup-done", "swap-done");

        _loader!.EnableModule(ModuleGuid, new object());

        Assert.Equal(ModuleState.Error, record.State);
        Assert.Equal(ModuleLoader.PendingApplyMessage, record.ErrorMessage);
        Assert.Equal(0, created());
    }

    [Fact]
    public void RemoveModule_ADuplicateOfAnotherModulesGuid_RemovesOnlyItsOwnFolder_AndLeavesTheOwnersStateAlone()
    {
        // TASK-171 review C1: "Foo - Copy" in Explorer is a second folder with Foo's GUID, in Error (TASK-179), whose
        // message says "Remove one of the two folders". Removing it must not touch Foo.
        var (owner, copy, store) = LoadOwnerAndCopy();
        Assert.Equal(ModuleState.Active, owner.State);
        Assert.Equal(ModuleState.Error, copy.State);
        Assert.False(_loader!.OwnsIdentity(copy)); // so the dialog offers no settings to delete
        Assert.False(_loader!.OwnsIdentity(owner));
        var staged = Path.Combine(StagingDir, ModuleGuid.ToString("D"));
        Directory.CreateDirectory(staged); // the owner's staged update

        var result = _loader!.RemoveModule(copy.DirectoryPath, StagingDir, ModulesDir);

        Assert.Equal(RemovalOutcome.Removed, result.Outcome);
        Assert.False(Directory.Exists(copy.DirectoryPath));
        Assert.True(Directory.Exists(owner.DirectoryPath));
        Assert.Equal(ModuleState.Active, owner.State);
        Assert.Same(owner, Assert.Single(_loader!.Modules));
        Assert.True(Directory.Exists(staged), "the owner's staged update is not the copy's to discard");
        Assert.Empty(_ribbon.Calls); // the owner's panels and commands untouched
        Assert.Empty(store.Load());
    }

    private (ModuleRecordState Owner, ModuleRecordState Copy, FakeDisabledModulesStore Store) LoadOwnerAndCopy()
    {
        WriteValidModule(ModulesDir, "a-owner", ModuleGuid.ToString(), ModuleId);
        WriteValidModule(ModulesDir, "b-copy", ModuleGuid.ToString(), ModuleId);
        var store = new FakeDisabledModulesStore();
        _loader = new ModuleLoader(new FakeModuleActivator(_ => new NoOpModule()), store, ribbonSync: _ribbon);
        _loader.LoadAllWithoutStartup(ModulesDir, new object(), new CoreConfig { ModulesDirectory = ModulesDir });
        return (_loader.Modules.Single(m => m.DirectoryPath.EndsWith("a-owner", StringComparison.Ordinal)),
            _loader.Modules.Single(m => m.DirectoryPath.EndsWith("b-copy", StringComparison.Ordinal)), store);
    }

    [Fact]
    public void RemoveModule_ADuplicateCopyRefusedAsHeld_StaysError_WithItsReason()
    {
        var (_, copy, store) = LoadOwnerAndCopy();
        var reason = copy.ErrorMessage;
        Assert.False(string.IsNullOrEmpty(reason));

        RemovalResult result;
        using (File.Open(Path.Combine(copy.DirectoryPath, "module.huml"), FileMode.Open, FileAccess.Read, FileShare.Read))
            result = _loader!.RemoveModule(copy.DirectoryPath, StagingDir, ModulesDir);

        Assert.Equal(RemovalOutcome.Refused, result.Outcome);
        Assert.Equal(ModuleState.Error, copy.State);
        Assert.Equal(reason, copy.ErrorMessage);
        Assert.Empty(store.Load());
    }

    [Fact]
    public void RemoveModule_AnOwnerWithADuplicateRefusedAsHeld_StaysStoppedForTheSession_NotPersisted()
    {
        var (owner, _, store) = LoadOwnerAndCopy();
        Assert.Equal(ModuleState.Active, owner.State);

        RemovalResult result;
        using (File.Open(Path.Combine(owner.DirectoryPath, "module.huml"), FileMode.Open, FileAccess.Read, FileShare.Read))
            result = _loader!.RemoveModule(owner.DirectoryPath, StagingDir, ModulesDir);

        Assert.Equal(RemovalOutcome.Refused, result.Outcome);
        Assert.Contains("stays stopped until Revit restarts", result.Message);
        Assert.Equal(ModuleState.Disabled, owner.State);
        Assert.Empty(store.Load());
    }

    [Fact]
    public void RemoveModule_AFolderWhoseManifestNeverParsed_IsRemovedByItsFolder()
    {
        var broken = Path.Combine(ModulesDir, "broken-module");
        Directory.CreateDirectory(broken);
        File.WriteAllText(Path.Combine(broken, "module.huml"), "this is :: not { huml");
        _loader = new ModuleLoader(new FakeModuleActivator(_ => new NoOpModule()), new FakeDisabledModulesStore(), ribbonSync: _ribbon);
        _loader.LoadAllWithoutStartup(ModulesDir, new object(), new CoreConfig { ModulesDirectory = ModulesDir });
        var record = Assert.Single(_loader.Modules);
        Assert.Null(record.Manifest);

        var result = _loader.RemoveModule(broken, StagingDir, ModulesDir);

        Assert.Equal(RemovalOutcome.Removed, result.Outcome);
        Assert.False(Directory.Exists(broken));
        Assert.Empty(_loader.Modules);
    }

    [Fact]
    public void RemoveModule_HeldAndThePendingMarkerCannotBeWritten_IsRefused_AndKeptDisabled()
    {
        // TASK-171 review M1: stopped, then neither moved nor kept pending: it must not stay half-removed.
        var store = new FakeDisabledModulesStore();
        var loader = LoadOne(new FakeModuleActivator(_ => new NoOpModule()), store);
        Directory.CreateDirectory(StagingDir);
        File.WriteAllText(Path.Combine(StagingDir, ModuleRemoval.RemovedDirName), "a file where the folder should be");

        RemovalResult result;
        using (File.Open(Path.Combine(LifecycleFolder, "module.huml"), FileMode.Open, FileAccess.Read, FileShare.Read))
            result = loader.RemoveModule(LifecycleFolder, StagingDir, ModulesDir);

        Assert.Equal(RemovalOutcome.Refused, result.Outcome);
        Assert.Contains("disabled meanwhile", result.Message);
        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Disabled, record.State);
        Assert.Contains(ModuleGuid, store.Load());
        Assert.True(Directory.Exists(LifecycleFolder));
    }

    [Fact]
    public void RemoveModule_ActiveModule_HidesPanelsUnloadsMovesTheFolderAndForgetsIt()
    {
        var store = new FakeDisabledModulesStore();
        var loader = LoadOne(new FakeModuleActivator(_ => new NoOpModule()), store);
        var folder = Assert.Single(loader.Modules).DirectoryPath;

        var result = loader.RemoveModule(LifecycleFolder, StagingDir, ModulesDir);

        Assert.Equal(RemovalOutcome.Removed, result.Outcome);
        Assert.Empty(loader.Modules);
        Assert.False(Directory.Exists(folder));
        Assert.Equal(new[] { $"Hide:{ModuleId}:Active" }, _ribbon.Calls); // hidden before the unload, as Disable does
        Assert.DoesNotContain(ModuleGuid, store.Load());
    }

    [Fact]
    public void RemoveModule_DisabledModule_MovesTheFolder_AndDropsItFromTheDisabledList()
    {
        var store = new FakeDisabledModulesStore();
        var loader = LoadOne(new FakeModuleActivator(_ => new NoOpModule()), store);
        loader.DisableModule(ModuleGuid);
        Assert.Contains(ModuleGuid, store.Load());

        var result = loader.RemoveModule(LifecycleFolder, StagingDir, ModulesDir);

        Assert.Equal(RemovalOutcome.Removed, result.Outcome);
        Assert.Empty(loader.Modules);
        Assert.DoesNotContain(ModuleGuid, store.Load());
    }

    [Fact]
    public void RemoveModule_OnRevitStartupThrew_GivesItOnUnloadFirst_ThenRemovesIt()
    {
        var (loader, instances) = LoadWithOnRevitStartupThrowing();

        var result = loader.RemoveModule(Assert.Single(loader.Modules).DirectoryPath, StagingDir, ModulesDir);

        Assert.Equal(RemovalOutcome.Removed, result.Outcome);
        Assert.Equal(1, Assert.Single(instances).UnloadCount);
        Assert.Equal(new[] { $"Hide:{FixtureId}:Error" }, _ribbon.Calls);
        Assert.Empty(loader.Modules);
    }

    [Fact]
    public void RemoveModule_AFileInItsFolderIsOpen_IsPending_AndKeepsItDisabledUntilTheNextStart()
    {
        var store = new FakeDisabledModulesStore();
        var loader = LoadOne(new FakeModuleActivator(_ => new NoOpModule()), store);
        var folder = Assert.Single(loader.Modules).DirectoryPath;

        RemovalResult result;
        using (File.Open(Path.Combine(folder, "module.huml"), FileMode.Open, FileAccess.Read, FileShare.Read))
            result = loader.RemoveModule(LifecycleFolder, StagingDir, ModulesDir);

        Assert.Equal(RemovalOutcome.Pending, result.Outcome);
        Assert.Empty(loader.Modules);
        Assert.Contains(ModuleGuid, store.Load()); // so it cannot load at the next start, even if the move fails again

        loader.FinishPendingRemovals(StagingDir, ModulesDir);

        Assert.False(Directory.Exists(folder));
        Assert.DoesNotContain(ModuleGuid, store.Load());
    }

    [Fact]
    public void RemoveModule_Refused_LeavesTheModuleRunning()
    {
        var loader = LoadOne(new FakeModuleActivator(_ => new NoOpModule()));
        Directory.CreateDirectory(StagingDir);
        File.WriteAllText(Path.Combine(StagingDir, ModuleGuid.ToString("D") + ".journal"), "step=begin");

        var result = loader.RemoveModule(LifecycleFolder, StagingDir, ModulesDir);

        Assert.Equal(RemovalOutcome.Refused, result.Outcome);
        Assert.Equal(ModuleState.Active, Assert.Single(loader.Modules).State);
        Assert.Empty(_ribbon.Calls);
    }

    [Fact]
    public void RemoveModule_UnknownModule_IsRefused()
    {
        var loader = LoadOne(new FakeModuleActivator(_ => new NoOpModule()));

        Assert.Equal(RemovalOutcome.Refused, loader.RemoveModule(Path.Combine(ModulesDir, "not-installed"), StagingDir, ModulesDir).Outcome);
        Assert.Single(loader.Modules);
    }

    // ---------------------------------------------------------------- TASK-293: a module whose OnRevitStartup throws
    // is hidden, unregistered and released at once, so no button of a module in Error runs its command.

    private (ModuleLoader Loader, List<StartupThrowingModule> Instances) LoadWithOnRevitStartupThrowing()
    {
        var instances = new List<StartupThrowingModule>();
        CopyFixture(Path.Combine(ModulesDir, "HappyFixtureModule"), version: "1.0.0");
        var loader = Load(FakeModuleActivator.ForRecords(_ => Track(instances, new StartupThrowingModule())),
            store: null, ModuleState.Active);
        loader.DispatchRevitStartup(new object());
        Assert.Equal(ModuleState.Error, Assert.Single(loader.Modules).State);
        Assert.Equal(1, Assert.Single(instances).UnloadCount); // released when it threw (TASK-293)
        _ribbon.Calls.Clear();
        return (loader, instances);
    }

    [Fact]
    public void OnRevitStartupThrew_AtStartUp_ItsPanelsAreHidden_ItsCommandsDropped_AndItIsReleasedAtOnce()
    {
        var instances = new List<StartupThrowingModule>();
        CopyFixture(Path.Combine(ModulesDir, "HappyFixtureModule"), version: "1.0.0");
        var loader = Load(FakeModuleActivator.ForRecords(_ => Track(instances, new StartupThrowingModule())),
            store: null, ModuleState.Active);
        Assert.True(IsRegistered(FixtureGuid)); // registered while Active
        _ribbon.Calls.Clear();

        loader.DispatchRevitStartup(new object());

        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Error, record.State);
        Assert.StartsWith("Module threw during OnRevitStartup()", record.ErrorMessage);
        Assert.Equal(1, Assert.Single(instances).UnloadCount);
        Assert.Equal(new[] { "Create:1.0.0", "Unload:1.0.0" }, _activator!.Events);
        Assert.Equal(new[] { $"Hide:{FixtureId}:Error" }, _ribbon.Calls);
        Assert.False(IsRegistered(FixtureGuid));
        Assert.False(record.HoldsLoadedCode);
        Assert.Equal(ErrorRecoveryKind.LoadFresh, ErrorRecovery.Classify(record)); // Retry loads it fresh
    }

    /// <summary>Whether the module's ALC is registered for its commands. Out of line: the registry hands back the ALC, which
    /// a test frame would keep alive across the release it then checks (loader.md).</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static bool IsRegistered(Guid moduleGuid) =>
        RadKit.Revit.Core.Ribbon.CommandRegistry.TryGetModuleAlc(moduleGuid, out _);

    [Fact]
    public void OnRevitStartupThrew_OnAReload_TheNewInstanceIsReleasedAtOnce()
    {
        var instances = new List<IRadKitModule>();
        CopyFixture(Path.Combine(ModulesDir, "HappyFixtureModule"), version: "1.0.0");
        var loader = Load(FakeModuleActivator.ForRecords(_ =>
                Track(instances, instances.Count == 0 ? new NoOpModule() : (IRadKitModule)new StartupThrowingModule())),
            store: null, ModuleState.Active);
        loader.DispatchRevitStartup(new object());
        _ribbon.Calls.Clear();

        loader.ReloadModule(FixtureGuid, new object(), out _);

        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Error, record.State);
        Assert.Equal(1, ((StartupThrowingModule)instances[1]).UnloadCount);
        Assert.Equal($"Hide:{FixtureId}:Error", _ribbon.Calls[^1]); // synced for the new load, then hidden
        Assert.False(IsRegistered(FixtureGuid));
        Assert.False(record.HoldsLoadedCode);
    }

    [Fact]
    public void OnRevitStartupThrew_ReloadModules_TheRescannedInstanceThrowsAndIsReleasedToo()
    {
        var (loader, instances) = LoadWithOnRevitStartupThrowing();

        loader.ReloadAll(ModulesDir, new object());

        Assert.Equal(new[] { "Create:1.0.0", "Unload:1.0.0", "Create:1.0.0", "Unload:1.0.0" }, _activator!.Events);
        Assert.All(instances, instance => Assert.Equal(1, instance.UnloadCount));
        Assert.Equal(ModuleState.Error, Assert.Single(loader.Modules).State);
    }

    // ---------------------------------------------------------------- TASK-336: a release that throws after OnUnload

    /// <summary>
    /// Throws in OnRevitStartup, so it is released at once; its OnUnload subscribes a throwing handler to its own ALC's
    /// Unloading event, so the release throws after OnUnload ran and before the record lets go of the instance. With
    /// <paramref name="everyTime"/> the handler re-subscribes itself, so every later release throws too.
    /// </summary>
    private sealed class UnloadingThrowsModule(ModuleRecordState record, bool everyTime) : IRadKitModule
    {
        public int UnloadCount { get; private set; }
        public bool Armed { get; set; } = true;
        public void OnLoad(IRadKitServiceProvider services) { }
        public void OnRevitStartup(object application) => throw new InvalidOperationException("Simulated OnRevitStartup failure.");
        public void OnRevitShutdown(object application) { }
        public void OnUnload()
        {
            UnloadCount++;
            if (UnloadCount == 1)
                record.LoadContext!.Unloading += Throw;
        }

        private void Throw(System.Runtime.Loader.AssemblyLoadContext context)
        {
            if (!Armed)
                return;
            if (everyTime)
                context.Unloading += Throw; // raised once per Unload call, then cleared: subscribe again for the next
            throw new InvalidOperationException("Simulated Unloading failure.");
        }
    }

    private readonly List<UnloadingThrowsModule> _unloadingThrowers = new();

    private (ModuleLoader Loader, UnloadingThrowsModule First) LoadWithAReleaseThatThrows(bool everyTime)
    {
        var instances = _unloadingThrowers;
        CopyFixture(Path.Combine(ModulesDir, "HappyFixtureModule"), version: "1.0.0");
        var loader = Load(FakeModuleActivator.ForRecords(r => Track(instances, new UnloadingThrowsModule(r, everyTime))),
            store: null, ModuleState.Active);
        loader.DispatchRevitStartup(new object()); // throws: released at once, and the release throws (logged)
        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Error, record.State);
        Assert.Equal(1, instances[0].UnloadCount);
        Assert.NotNull(record.LoadContext); // the release failed part-way
        return (loader, instances[0]);
    }

    private void Backstop(ModuleLoader loader, string how)
    {
        switch (how)
        {
            case "disable": loader.DisableModule(FixtureGuid); break;
            case "retry": loader.ReloadModule(FixtureGuid, new object(), out _); break;
            case "reload all": loader.ReloadAll(ModulesDir, new object()); break;
        }
    }

    [Theory]
    [InlineData("disable")]
    [InlineData("retry")]
    [InlineData("reload all")]
    public void AReleaseThatThrewAfterOnUnload_TheBackstopNeverGivesItOnUnloadAgain(string how)
    {
        var (loader, first) = LoadWithAReleaseThatThrows(everyTime: false);

        Backstop(loader, how);

        Assert.Equal(1, first.UnloadCount);
    }

    [Theory]
    [InlineData("disable")]
    [InlineData("retry")]
    [InlineData("reload all")]
    public void AReleaseThatAlwaysThrows_DoesNotEscapeTheBackstop(string how)
    {
        var (loader, first) = LoadWithAReleaseThatThrows(everyTime: true);

        Assert.Null(Record.Exception(() => Backstop(loader, how)));
        Assert.Equal(1, first.UnloadCount);
    }

    [Fact]
    public void AReleaseThatAlwaysThrows_ARetryLoadsNothingBesideIt_AndThenNeedsARestart()
    {
        var (loader, _) = LoadWithAReleaseThatThrows(everyTime: true);

        loader.ReloadModule(FixtureGuid, new object(), out var warning);

        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Error, record.State);
        Assert.Equal(new[] { "Create:1.0.0", "Unload:1.0.0" }, _activator!.Events); // no second instance created
        Assert.Contains("restart", warning, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(ErrorRecoveryKind.RestartRequired, ErrorRecovery.Classify(record));
    }

    // ---------------------------------------------------------------- TASK-271: a module in Error holding its instance

    /// <summary>
    /// A module in Error that still holds its instance after its OnLoad returned. No path leaves one there since TASK-329
    /// (a ribbon sync that throws releases it at once, as an OnRevitStartup that throws has since TASK-293); Disable,
    /// Reload Modules, an update, Remove and Retry still release one, for a release that failed part-way, so the state is
    /// set here as SetError leaves it. The activator's events and the ribbon calls start empty.
    /// </summary>
    private (ModuleLoader Loader, NoOpModule Held) LoadHoldingItsInstance()
    {
        var instances = new List<NoOpModule>();
        CopyFixture(Path.Combine(ModulesDir, "HappyFixtureModule"), version: "1.0.0");
        var loader = Load(FakeModuleActivator.ForRecords(_ => Track(instances, new NoOpModule())),
            store: null, ModuleState.Active);
        loader.DispatchRevitStartup(new object());
        var record = Assert.Single(loader.Modules);
        Assert.True(record.TransitionTo(ModuleState.Error, "test: a release that failed part-way"));
        record.ErrorMessage = "Its ribbon could not be synced: simulated";
        Assert.Equal(ModuleState.Error, record.State);
        Assert.Equal(ErrorRecoveryKind.ReleaseThenLoad, ErrorRecovery.Classify(record));
        Assert.True(record.HoldsLoadedCode);
        _activator!.Events.Clear();
        _ribbon.Calls.Clear();
        return (loader, instances[^1]);
    }

    [Fact]
    public void HoldingItsInstance_Disable_GivesItOnUnload_AndUnloadsItsAlc()
    {
        var (loader, held) = LoadHoldingItsInstance();

        loader.DisableModule(FixtureGuid);

        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Disabled, record.State);
        Assert.Equal(1, held.UnloadCount);
        Assert.Equal(new[] { "Unload:1.0.0" }, _activator!.Events);
        Assert.False(record.HoldsLoadedCode);
        Assert.Equal(new[] { $"Hide:{FixtureId}:Error" }, _ribbon.Calls);
    }

    [Fact]
    public void HoldingItsInstance_ReloadModules_GivesItOnUnload_BeforeTheNextLoad()
    {
        var (loader, held) = LoadHoldingItsInstance();

        loader.ReloadAll(ModulesDir, new object());

        Assert.Equal(1, held.UnloadCount);
        Assert.Equal(new[] { "Unload:1.0.0", "Create:1.0.0" }, _activator!.Events);
        Assert.Equal($"Hide:{FixtureId}:Error", _ribbon.Calls[0]);
        Assert.Equal(ModuleState.Active, Assert.Single(loader.Modules).State);
    }

    [Fact]
    public void HoldingItsInstance_AnInactiveUpdate_GivesItOnUnload_AndIsSwappedInPlace()
    {
        var (loader, held) = LoadHoldingItsInstance();
        var staging = StageFixtureUpdate("2.0.0");

        loader.UpdateInactiveModule(FixtureGuid, staging, out var outcome, out var message);

        Assert.True(outcome == ModuleLoader.ModuleUpdateOutcome.Updated, message);
        Assert.Equal(1, held.UnloadCount);
        Assert.Equal("2.0.0", InstalledVersionOnDisk(Assert.Single(loader.Modules)));
        Assert.Equal(new[] { $"Hide:{FixtureId}:Error" }, _ribbon.Calls);
    }

    [Fact]
    public void HoldingItsInstance_ARejectedInactiveUpdate_LeavesItsInstanceAlone()
    {
        // updater.md: CheckStaged runs before anything is hidden or unloaded, so a rejected update touches nothing.
        var (loader, held) = LoadHoldingItsInstance();
        var staging = StageFixtureUpdate("2.0.0");
        var huml = Path.Combine(StagingRoot, FixtureGuid.ToString("D"), "module.huml");
        var text = File.ReadAllText(huml);
        Assert.Contains("min-core-version: \"0.9.0\"", text);
        File.WriteAllText(huml, text.Replace("min-core-version: \"0.9.0\"", "min-core-version: \"9.0.0\""));

        loader.UpdateInactiveModule(FixtureGuid, staging, out var outcome, out var message);

        Assert.True(outcome == ModuleLoader.ModuleUpdateOutcome.NotApplied, message);
        Assert.Equal(0, held.UnloadCount);
        Assert.Empty(_activator!.Events);
        Assert.Empty(_ribbon.Calls);
        Assert.True(Assert.Single(loader.Modules).HoldsLoadedCode);
    }

    [Fact]
    public void HoldingItsInstance_AnInactiveUpdate_WhileAnotherRevitHoldsTheLock_Throws_LeavingItsInstanceAlone()
    {
        var (loader, held) = LoadHoldingItsInstance();
        StageFixtureUpdate("2.0.0");
        var staging = new UpdateStaging(StagingRoot, runningRevitYear: null, CoreVersionInfo.Current)
        { LockWait = TimeSpan.FromMilliseconds(100) };

        using (new OtherInstanceLock(StagingRoot))
            Assert.Throws<StagingBusyException>(() => loader.UpdateInactiveModule(FixtureGuid, staging, out _, out _));

        Assert.Equal(0, held.UnloadCount);
        Assert.Empty(_ribbon.Calls);
        Assert.True(Assert.Single(loader.Modules).HoldsLoadedCode);
    }

    [Fact]
    public void HoldingItsInstance_Remove_GivesItOnUnload_AndRemovesIt()
    {
        var (loader, held) = LoadHoldingItsInstance();

        var result = loader.RemoveModule(Path.Combine(ModulesDir, "HappyFixtureModule"), StagingDir, ModulesDir);

        Assert.Equal(RemovalOutcome.Removed, result.Outcome);
        Assert.Equal(1, held.UnloadCount);
        Assert.Empty(loader.Modules);
    }

    [Fact]
    public void UpdateInactiveModule_ModuleDisabledAfterAnUnloadThatTimedOut_IsStagedForRestart_FilesUntouched()
    {
        // Direction Check (TASK-159 Task 2): the leaked ALC is only visible through the record's weak reference.
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule(), pinContexts: true));
        loader.DisableModule(FixtureGuid);
        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Disabled, record.State);
        var staging = StageFixtureUpdate("2.0.0");

        loader.UpdateInactiveModule(FixtureGuid, staging, out var outcome, out _);

        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.StagedForRestart, outcome);
        Assert.Equal("1.0.0", InstalledVersionOnDisk(record));
        Assert.True(staging.HasStaged(FixtureGuid));
    }

    [Fact]
    public void UnloadModule_Collected_LeavesNoWeakReferenceOnTheRecord()
    {
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule()));
        loader.DisableModule(FixtureGuid);

        Assert.False(Assert.Single(loader.Modules).HoldsLoadedCode);
    }

    // Production Readiness I-1: an in-place update replaces the record's manifest, but the panels on the ribbon were
    // built from the old one, so Enable and Reload Modules must diff against what was built, not the new manifest.
    private const string RibbonV2 = """

        ribbon::
          - ::
            tab: "RAD·kit"
            panels::
              - ::
                name: "Fixture Panel"
                buttons::
                  - ::
                    type: "push"
                    name: "Added"
                    text: "Added"
                    command: "RadKit.Fixtures.HappyFixtureModule.HappyEntry"
        """;

    private UpdateStaging StageFixtureUpdateWithRibbon(string version)
    {
        var staging = StageFixtureUpdate(version);
        File.AppendAllText(Path.Combine(staging.StagedPathFor(FixtureGuid), "module.huml"), RibbonV2);
        return staging;
    }

    [Fact]
    public void EnableModule_AfterAnInPlaceUpdate_SyncsAgainstTheRibbonThePanelsWereBuiltFrom()
    {
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule()));
        var builtFrom = _ribbon.MarkBuilt(Assert.Single(loader.Modules));
        loader.DisableModule(FixtureGuid);
        var staging = StageFixtureUpdateWithRibbon("2.0.0");
        loader.UpdateInactiveModule(FixtureGuid, staging, out var outcome, out var message);
        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.Updated, outcome);

        loader.EnableModule(FixtureGuid, new object());

        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Active, record.State);
        Assert.Single(record.Manifest!.Ribbon);
        var synced = Assert.Single(_ribbon.Synced);
        Assert.Same(builtFrom, synced.Built); // v1's, which has no ribbon: the update did not move it
        Assert.Same(record.Manifest.Ribbon, synced.Declared);
    }

    [Fact]
    public void EnableModule_AfterAnInPlaceUpdateAndAReloadAll_StillRestoresAgainstTheBuiltRibbon()
    {
        // Pass 1 re-review R-1: Reload Modules rebuilds every record, so a Disabled one must carry the ribbon across.
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule()));
        var builtFrom = _ribbon.MarkBuilt(Assert.Single(loader.Modules));
        loader.DisableModule(FixtureGuid);
        loader.UpdateInactiveModule(FixtureGuid, StageFixtureUpdateWithRibbon("2.0.0"), out _, out _);
        loader.ReloadAll(ModulesDir, new object());

        var report = loader.EnableModule(FixtureGuid, new object());

        Assert.Same(builtFrom, Assert.Single(_ribbon.Synced).Built); // Reload Modules did not sync a Disabled module
        Assert.NotNull(report); // returned for the caller to publish (R-3)
    }

    [Fact]
    public void ReloadAll_AfterAnErrorModulesInPlaceUpdate_SyncsAgainstTheRibbonThePanelsWereBuiltFrom()
    {
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule()));
        var record = Assert.Single(loader.Modules);
        var builtFrom = _ribbon.MarkBuilt(record);
        var held = Path.Combine(record.DirectoryPath, "held.txt");
        File.WriteAllText(held, "held");
        var staging = StageFixtureUpdateWithRibbon("2.0.0");
        using (new FileStream(held, FileMode.Open, FileAccess.Read, FileShare.None))
            loader.UpdateModule(FixtureGuid, staging, new object(), out _, out _);
        Assert.Equal(ModuleState.Error, record.State); // its reload could not shadow-copy either
        File.Delete(held);
        loader.UpdateInactiveModule(FixtureGuid, staging, out var outcome, out _);
        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.Updated, outcome);
        Assert.Empty(_ribbon.Synced); // the failed update's reload never synced: the panels keep v1's ribbon

        loader.ReloadAll(ModulesDir, new object());

        var synced = Assert.Single(_ribbon.Synced);
        Assert.Equal(ModuleState.Active, Assert.Single(loader.Modules).State);
        Assert.Same(builtFrom, synced.Built);
        Assert.Single(synced.Declared);
    }

    [Fact]
    public void UpdateInactiveModule_ActiveModule_IsNotTouched()
    {
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule()));
        var staging = StageFixtureUpdate("2.0.0");

        loader.UpdateInactiveModule(FixtureGuid, staging, out var outcome, out _);

        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.NotApplied, outcome);
        Assert.True(staging.HasStaged(FixtureGuid));
        Assert.Equal("1.0.0", InstalledVersionOnDisk(Assert.Single(loader.Modules)));
    }

    [Fact]
    public void UpdateInactiveModule_WhileAnotherSameYearRevitHoldsTheLock_Throws_TouchingNothing()
    {
        CopyFixture(Path.Combine(ModulesDir, "HappyFixtureModule"), version: "1.0.0");
        var loader = Load(FakeModuleActivator.ForRecords(_ => new NoOpModule()),
            new FakeDisabledModulesStore(FixtureGuid), ModuleState.Disabled);
        var staged = StageFixtureUpdate("2.0.0");
        var staging = new UpdateStaging(Path.Combine(_tempRoot, "staging"), runningRevitYear: null, CoreVersionInfo.Current)
        { LockWait = TimeSpan.FromMilliseconds(100) };

        using (new OtherInstanceLock(Path.Combine(_tempRoot, "staging")))
            Assert.Throws<StagingBusyException>(() => loader.UpdateInactiveModule(FixtureGuid, staging, out _, out _));

        Assert.Equal("1.0.0", InstalledVersionOnDisk(Assert.Single(loader.Modules)));
        Assert.True(staged.HasStaged(FixtureGuid));
    }

    // A file held open in the installed folder (an Explorer window, an editor, an antivirus scan): the folder cannot be
    // moved aside, so nothing can be swapped. Found by TASK-159's AC#5 leg in Revit 2026.
    private static FileStream HoldFolderOpen(ModuleRecordState record)
    {
        var held = Path.Combine(record.DirectoryPath, "held.txt");
        File.WriteAllText(held, "held");
        return new FileStream(held, FileMode.Open, FileAccess.Read, FileShare.Read); // readable (the shadow copy), not deletable
    }

    [Fact]
    public void UpdateModule_InstalledFolderHeldOpen_ReloadsTheInstalledVersion_AndStagesTheUpdateForRestart()
    {
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule()));
        var staging = StageFixtureUpdate("2.0.0");
        var record = Assert.Single(loader.Modules);

        ModuleLoader.ModuleUpdateOutcome outcome;
        string message;
        using (HoldFolderOpen(record))
            loader.UpdateModule(FixtureGuid, staging, new object(), out outcome, out message);

        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.StagedForRestart, outcome);
        Assert.Equal(ModuleState.Active, record.State);
        Assert.Equal("1.0.0", InstalledVersionOnDisk(record));
        Assert.True(staging.HasStaged(FixtureGuid));
        Assert.Empty(Directory.EnumerateFiles(Path.Combine(_tempRoot, "staging"), "*.journal"));
        Assert.Empty(Directory.EnumerateDirectories(Path.Combine(_tempRoot, "staging"), "*.backup-*"));
        Assert.Contains("restart", message);
    }

    [Fact]
    public void UpdateModule_InstalledFolderHeldExclusively_SaysTheModuleCouldNotBeReloaded_UpdateStaysStaged()
    {
        // An exclusive holder blocks the shadow copy too, so the installed version cannot be loaded again either.
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule()));
        var staging = StageFixtureUpdate("2.0.0");
        var record = Assert.Single(loader.Modules);
        var held = Path.Combine(record.DirectoryPath, "held.txt");
        File.WriteAllText(held, "held");

        ModuleLoader.ModuleUpdateOutcome outcome;
        string message;
        using (new FileStream(held, FileMode.Open, FileAccess.Read, FileShare.None))
            loader.UpdateModule(FixtureGuid, staging, new object(), out outcome, out message);

        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.StagedForRestart, outcome);
        Assert.Equal(ModuleState.Error, record.State);
        Assert.True(staging.HasStaged(FixtureGuid));
        Assert.Contains("could not be loaded again", message);
        Assert.Contains("press Retry", message);
    }

    [Fact]
    public void UpdateInactiveModule_InstalledFolderHeldOpen_StagesTheUpdateForRestart_StateKept()
    {
        CopyFixture(Path.Combine(ModulesDir, "HappyFixtureModule"), version: "1.0.0");
        var loader = Load(FakeModuleActivator.ForRecords(_ => new NoOpModule()),
            new FakeDisabledModulesStore(FixtureGuid), ModuleState.Disabled);
        var staging = StageFixtureUpdate("2.0.0");
        var record = Assert.Single(loader.Modules);

        ModuleLoader.ModuleUpdateOutcome outcome;
        using (HoldFolderOpen(record))
            loader.UpdateInactiveModule(FixtureGuid, staging, out outcome, out _);

        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.StagedForRestart, outcome);
        Assert.Equal(ModuleState.Disabled, record.State);
        Assert.Equal("1.0.0", InstalledVersionOnDisk(record));
        Assert.True(staging.HasStaged(FixtureGuid));
        Assert.Empty(Directory.EnumerateFiles(Path.Combine(_tempRoot, "staging"), "*.journal"));
    }

    [Fact]
    public void UpdateModule_StagedVersionLoads_IsUpdated()
    {
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule()));
        var staging = StageFixtureUpdate("2.0.0");

        loader.UpdateModule(FixtureGuid, staging, new object(), out var outcome, out var message);

        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.Updated, outcome);
        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Active, record.State);
        Assert.Equal("2.0.0", record.Manifest!.Version);
        Assert.False(staging.HasStaged(FixtureGuid), message);
        Assert.Equal(new[] { $"Hide:{FixtureId}:Active", $"Sync:{FixtureId}:Active" }, _ribbon.Calls);
    }

    [Fact]
    public void UpdateModule_StagedVersionFailsToLoad_RollsBackToThePreviousVersion()
    {
        // The staged files pass every predictable check (real fixture DLL, entry type present), but
        // the new version throws in OnLoad — a failure only the unload → swap → load path can find.
        var loader = InstallFixture(FakeModuleActivator.ForRecords(
            r => r.Manifest!.Version == "2.0.0" ? new ThrowingModule() : new NoOpModule()));
        var staging = StageFixtureUpdate("2.0.0");

        loader.UpdateModule(FixtureGuid, staging, new object(), out var outcome, out var message);

        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.RolledBack, outcome);
        Assert.Contains("version 1.0.0 was restored", message);
        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Active, record.State);
        Assert.Equal("1.0.0", record.Manifest!.Version);
        Assert.Contains("version: \"1.0.0\"", File.ReadAllText(Path.Combine(record.DirectoryPath, "module.huml")));
        Assert.Equal(new[] { $"Hide:{FixtureId}:Active", $"Sync:{FixtureId}:Active" }, _ribbon.Calls);
        Assert.Single(_activator!.Events, e => e == "Unload:2.0.0"); // TASK-207: released once, where it failed
    }

    [Fact]
    public void UpdateModule_ANewVersionThatFailsToLoad_RollsBack_SyncingTheRestoredVersionAgainstWhatWasBuilt()
    {
        // TASK-192: the failed version never reached its panels, so they still hold what start-up built.
        var loader = InstallFixture(FakeModuleActivator.ForRecords(
            r => r.Manifest!.Version == "2.0.0" ? new ThrowingModule() : new NoOpModule()));
        var record = Assert.Single(loader.Modules);
        var builtFrom = _ribbon.MarkBuilt(record);

        loader.UpdateModule(FixtureGuid, StageFixtureUpdateWithRibbon("2.0.0"), new object(), out var outcome, out _);

        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.RolledBack, outcome);
        var synced = Assert.Single(_ribbon.Synced);
        Assert.Same(builtFrom, synced.Built);
        Assert.Equal("1.0.0", record.Manifest!.Version);
        Assert.Same(record.Manifest.Ribbon, synced.Declared);
    }

    [Fact]
    public void UpdateModule_ANewVersionThatFailsToStart_RollsBack_SyncingTheRestoredVersionAgainstTheFailedOnesRibbon()
    {
        // TASK-192: the failed version's OnLoad returned, so its ribbon was synced in before its OnRevitStartup threw;
        // the restored version's sync diffs against that.
        var loader = InstallFixture(FakeModuleActivator.ForRecords(
            r => r.Manifest!.Version == "2.0.0" ? new StartupThrowingModule() : new NoOpModule()));
        var record = Assert.Single(loader.Modules);
        var builtFrom = _ribbon.MarkBuilt(record);

        loader.UpdateModule(FixtureGuid, StageFixtureUpdateWithRibbon("2.0.0"), new object(), out var outcome, out _);

        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.RolledBack, outcome);
        Assert.Equal(2, _ribbon.Synced.Count);
        var (toFailed, toRestored) = (_ribbon.Synced[0], _ribbon.Synced[1]);
        Assert.Same(builtFrom, toFailed.Built);
        Assert.Single(toFailed.Declared); // 2.0.0 declares a panel
        Assert.Same(toFailed.Declared, toRestored.Built);
        Assert.Equal("1.0.0", record.Manifest!.Version);
        Assert.Same(record.Manifest.Ribbon, toRestored.Declared);
    }

    [Fact]
    public void UpdateModule_ANewVersionWhoseRibbonSyncThrows_IsReleasedOnce_AndRollsBack()
    {
        // TASK-329: the failed sync releases the new version at once, so the rollback finds it released and must not
        // give it OnUnload a second time, nor lose its shadow copy. A guard: before TASK-329 the rollback did that release,
        // with the same outcome.
        var instances = new List<NoOpModule>();
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => Track(instances, new NoOpModule())));
        var record = Assert.Single(loader.Modules);
        _ribbon.ThrowOnSyncWhen = r => r.Manifest!.Version == "2.0.0";

        loader.UpdateModule(FixtureGuid, StageFixtureUpdate("2.0.0"), new object(), out var outcome, out var message);

        Assert.True(outcome == ModuleLoader.ModuleUpdateOutcome.RolledBack, message);
        Assert.Equal(ModuleState.Active, record.State);
        Assert.Equal("1.0.0", record.Manifest!.Version);
        Assert.Single(_activator!.Events, e => e == "Unload:2.0.0");
        Assert.Equal(3, instances.Count); // installed, the new version, the restored one
        Assert.Equal(1, instances[1].UnloadCount);
        Assert.False(Directory.Exists(_activator.ShadowCopies[1]), "the released new version's shadow copy is deleted");
    }

    private string StagingRoot => Path.Combine(_tempRoot, "staging");

    private bool ApplyInProgressOnDisk() =>
        Directory.EnumerateFiles(StagingRoot, "*.journal").Any()
        && Directory.EnumerateDirectories(StagingRoot, "*.backup-*").Any();

    [Fact]
    public void UpdateModule_NewVersionThrowsInOnRevitStartup_RestoresAndStartsThePreviousVersion()
    {
        // TASK-163 AC#1: the in-session update committed before OnRevitStartup ran, so a throw there left the
        // module in Error with its backup already gone, reported as Updated.
        var restored = new List<NoOpModule>();
        var loader = InstallFixture(FakeModuleActivator.ForRecords(r => r.Manifest!.Version == "2.0.0"
            ? new StartupThrowingModule()
            : Track(restored, new NoOpModule())));
        var staging = StageFixtureUpdate("2.0.0");

        loader.UpdateModule(FixtureGuid, staging, new object(), out var outcome, out var message);

        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.RolledBack, outcome);
        Assert.Contains("OnRevitStartup", message);
        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Active, record.State);
        Assert.Equal("1.0.0", record.Manifest!.Version);
        Assert.Equal("1.0.0", InstalledVersionOnDisk(record));
        Assert.Equal(1, restored[^1].StartupCount); // the restored version was started
        Assert.False(ApplyInProgressOnDisk());
        // The new version's buttons were synced, then hidden when it threw (TASK-293) and again by the rollback
        // (idempotent), then the restored version's synced back.
        Assert.Equal(new[]
        {
            $"Hide:{FixtureId}:Active", $"Sync:{FixtureId}:Active", $"Hide:{FixtureId}:Error", $"Hide:{FixtureId}:Error",
            $"Sync:{FixtureId}:Active",
        }, _ribbon.Calls);
    }

    [Fact]
    public void UpdateModule_KeepsTheBackupUntilTheNewVersionsOnRevitStartupReturns()
    {
        bool? inProgressAtStartup = null;
        var loader = InstallFixture(FakeModuleActivator.ForRecords(r => r.Manifest!.Version == "2.0.0"
            ? new ProbeModule(() => inProgressAtStartup = ApplyInProgressOnDisk())
            : new NoOpModule()));
        var staging = StageFixtureUpdate("2.0.0");

        loader.UpdateModule(FixtureGuid, staging, new object(), out var outcome, out var message);

        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.Updated, outcome);
        Assert.True(inProgressAtStartup, "the journal and backup must survive until OnRevitStartup returns");
        Assert.False(ApplyInProgressOnDisk(), message);
    }

    [Fact]
    public void UpdateModule_NewVersionThrowsInOnLoad_ReleasesItsAlcBeforeThePreviousVersionLoads()
    {
        // TASK-163 AC#5: the failed version's ALC was left loaded beside the restored one.
        var failed = new ThrowingModule();
        var loader = InstallFixture(FakeModuleActivator.ForRecords(
            r => r.Manifest!.Version == "2.0.0" ? failed : new NoOpModule()));
        var staging = StageFixtureUpdate("2.0.0");

        loader.UpdateModule(FixtureGuid, staging, new object(), out var outcome, out _);

        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.RolledBack, outcome);
        Assert.Equal(new[] { "Create:1.0.0", "Unload:1.0.0", "Create:2.0.0", "Unload:2.0.0", "Create:1.0.0" },
            _activator!.Events);
        Assert.Equal(0, failed.UnloadCount); // its OnLoad threw, so OnUnload is not owed
    }

    [Fact]
    public void UpdateModule_RestoredVersionFailsToo_TheMessageNamesBothErrors()
    {
        // TASK-163 AC#4.
        var oldVersionLoads = 0;
        var loader = InstallFixture(FakeModuleActivator.ForRecords(r => r.Manifest!.Version == "2.0.0"
            ? new ThrowingModule()
            : ++oldVersionLoads == 1 ? new NoOpModule() : new StartupThrowingModule()));
        var staging = StageFixtureUpdate("2.0.0");

        loader.UpdateModule(FixtureGuid, staging, new object(), out var outcome, out var message);

        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.RolledBack, outcome);
        Assert.Contains("Simulated OnLoad failure", message);          // the new version's error
        Assert.Contains("did not start either", message);
        Assert.Contains("OnRevitStartup", message);                    // the restored version's error
        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Error, record.State);
        Assert.Equal("1.0.0", InstalledVersionOnDisk(record));
    }

    [Fact]
    public void UpdateModule_RollbackCannotFinish_IsFailed_NotRolledBack_AndKeepsTheRibbonItWasBuiltFrom()
    {
        // The new version holds a file of its folder open and throws in OnRevitStartup: its folder cannot be moved to
        // quarantine, so the rollback stops with its journal kept for the next start.
        FileStream? held = null;
        try
        {
            var loader = InstallFixture(FakeModuleActivator.ForRecords(r => r.Manifest!.Version == "2.0.0"
                ? new ProbeModule(() =>
                {
                    held = new FileStream(Path.Combine(r.DirectoryPath, "module.huml"), FileMode.Open, FileAccess.Read, FileShare.None);
                    throw new InvalidOperationException("Simulated OnRevitStartup failure.");
                })
                : new NoOpModule()));
            var builtFrom = _ribbon.MarkBuilt(Assert.Single(loader.Modules));
            var staging = StageFixtureUpdate("2.0.0");

            loader.UpdateModule(FixtureGuid, staging, new object(), out var outcome, out var message);

            Assert.Equal(ModuleLoader.ModuleUpdateOutcome.Failed, outcome);
            Assert.Contains("next start", message);
            var record = Assert.Single(loader.Modules);
            Assert.Equal(ModuleState.Error, record.State);
            // Its panels were synced to the failed version, then hidden, and never synced to the version the
            // rollback could not finish restoring: Enable and Reload Modules diff against the failed version's ribbon.
            var toFailed = Assert.Single(_ribbon.Synced);
            Assert.Same(builtFrom, toFailed.Built);
            Assert.Equal("2.0.0", record.Manifest!.Version);
            Assert.Same(record.Manifest.Ribbon, toFailed.Declared);
            Assert.Equal($"Hide:{FixtureId}:Error", _ribbon.Calls[^1]);
            Assert.Single(Directory.EnumerateFiles(StagingRoot, "*.journal"));
        }
        finally
        {
            held?.Dispose();
        }
    }

    [Fact]
    public void UpdateModule_SwapFailsAfterTheInstalledVersionMovedAside_RestoresIt_UpdateStaysStaged()
    {
        // TASK-163 AC#2: a file held in the staged copy fails the move into place after the installed folder was
        // moved aside. The I/O exception escaped UpdateModule, leaving the module unloaded and its folder gone.
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule()));
        var staging = StageFixtureUpdate("2.0.0");
        var held = Path.Combine(StagingRoot, FixtureGuid.ToString("D"), "held.txt");
        File.WriteAllText(held, "held");

        ModuleLoader.ModuleUpdateOutcome outcome;
        string message;
        using (new FileStream(held, FileMode.Open, FileAccess.Read, FileShare.None))
            loader.UpdateModule(FixtureGuid, staging, new object(), out outcome, out message);

        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.StagedForRestart, outcome);
        Assert.DoesNotContain("untouched", message); // files did move
        Assert.Contains("restored", message);
        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Active, record.State);
        Assert.Equal("1.0.0", InstalledVersionOnDisk(record));
        Assert.True(staging.HasStaged(FixtureGuid));
        Assert.False(ApplyInProgressOnDisk());
        Assert.Empty(Directory.EnumerateFiles(StagingRoot, "*.journal"));
    }

    [Theory]
    [InlineData(ModuleState.Disabled)]
    [InlineData(ModuleState.Error)]
    public void UpdateInactiveModule_SwapFailsAfterTheInstalledVersionMovedAside_RestoresIt_UpdateStaysStaged(ModuleState state)
    {
        // TASK-244: as TASK-163 for an Active module. The I/O exception escaped UpdateInactiveModule, and Update Modules
        // then said "The installed version is untouched" while the folder had been moved aside.
        CopyFixture(Path.Combine(ModulesDir, "HappyFixtureModule"), version: "1.0.0");
        var loader = state == ModuleState.Disabled
            ? Load(FakeModuleActivator.ForRecords(_ => new NoOpModule()), new FakeDisabledModulesStore(FixtureGuid), state)
            : Load(FakeModuleActivator.ForRecords(_ => throw new TypeLoadException("no entry type")), store: null, state);
        var staging = StageFixtureUpdate("2.0.0");
        var held = Path.Combine(StagingRoot, FixtureGuid.ToString("D"), "held.txt");
        File.WriteAllText(held, "held");

        ModuleLoader.ModuleUpdateOutcome outcome;
        string message;
        using (new FileStream(held, FileMode.Open, FileAccess.Read, FileShare.None))
            loader.UpdateInactiveModule(FixtureGuid, staging, out outcome, out message);

        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.StagedForRestart, outcome);
        Assert.DoesNotContain("untouched", message); // files did move
        Assert.Contains("restored", message);
        var record = Assert.Single(loader.Modules);
        Assert.Equal(state, record.State);
        Assert.Equal("1.0.0", record.Manifest!.Version);
        Assert.Equal("1.0.0", InstalledVersionOnDisk(record));
        Assert.Null(record.RestartRequiredReason); // the installed version is back: nothing waits for a restart
        Assert.True(staging.HasStaged(FixtureGuid));
        Assert.False(ApplyInProgressOnDisk());
        Assert.Empty(Directory.EnumerateFiles(StagingRoot, "*.journal"));
    }

    [Fact]
    public void UpdateModule_AnUnexpectedExceptionFromTheApply_ReloadsTheInstalledVersion_UpdateStaysStaged()
    {
        // TASK-268: only I/O exceptions were caught; anything else escaped after the unload, leaving the module Unloaded
        // with its panels hidden until the next start.
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule()));
        var staging = StageFixtureUpdate("2.0.0");
        var fault = "an unexpected fault " + Guid.NewGuid().ToString("N");
        staging.BeforeApply = _ => throw new InvalidOperationException(fault);
        LogCapture.Install();

        var exception = Record.Exception(() => loader.UpdateModule(FixtureGuid, staging, new object(), out var outcome, out var message));

        Assert.Null(exception);
        Assert.Single(LoggedWithException(fault)); // an unexpected type keeps its stack trace for diagnosis
        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Active, record.State);
        Assert.Equal("1.0.0", InstalledVersionOnDisk(record));
        Assert.True(staging.HasStaged(FixtureGuid));
        Assert.Empty(Directory.EnumerateFiles(StagingRoot, "*.journal"));
    }

    [Theory]
    [InlineData(ModuleState.Disabled)]
    [InlineData(ModuleState.Error)]
    public void UpdateInactiveModule_AnUnexpectedExceptionFromTheApply_KeepsItsState_UpdateStaysStaged(ModuleState state)
    {
        // TASK-268, as above for a module that is not running: Update Modules gets an outcome, never the exception.
        CopyFixture(Path.Combine(ModulesDir, "HappyFixtureModule"), version: "1.0.0");
        var loader = state == ModuleState.Disabled
            ? Load(FakeModuleActivator.ForRecords(_ => new NoOpModule()), new FakeDisabledModulesStore(FixtureGuid), state)
            : Load(FakeModuleActivator.ForRecords(_ => throw new TypeLoadException("no entry type")), store: null, state);
        var staging = StageFixtureUpdate("2.0.0");
        var fault = "an unexpected fault " + Guid.NewGuid().ToString("N");
        staging.BeforeApply = _ => throw new InvalidOperationException(fault);
        LogCapture.Install();

        ModuleLoader.ModuleUpdateOutcome outcome = default;
        string message = string.Empty;
        var exception = Record.Exception(() => loader.UpdateInactiveModule(FixtureGuid, staging, out outcome, out message));

        Assert.Null(exception);
        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.StagedForRestart, outcome);
        Assert.Contains(fault, message);
        Assert.Single(LoggedWithException(fault));
        var record = Assert.Single(loader.Modules);
        Assert.Equal(state, record.State);
        Assert.Equal("1.0.0", InstalledVersionOnDisk(record));
        Assert.True(staging.HasStaged(FixtureGuid));
        Assert.Empty(Directory.EnumerateFiles(StagingRoot, "*.journal"));
    }

    private static System.Collections.Generic.IEnumerable<Serilog.Events.LogEvent> LoggedWithException(string message) =>
        LogCapture.Matching("Operation", "UpdateModule").Concat(LogCapture.Matching("Operation", "UpdateInactiveModule"))
            .Where(e => e.Exception?.Message == message);

    [Fact]
    public void UpdateModule_UnloadTimesOut_StagesTheUpdateForRestart()
    {
        // The activator keeps every ALC alive, so the loader's bounded GC wait times out, as it
        // does for a module that leaks (a static field, an event subscription, a WPF object).
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule(), pinContexts: true));
        var staging = StageFixtureUpdate("2.0.0");

        loader.UpdateModule(FixtureGuid, staging, new object(), out var outcome, out var message);

        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.StagedForRestart, outcome);
        Assert.Contains("applied when Revit restarts", message);
        Assert.True(staging.HasStaged(FixtureGuid), "the update must stay staged for the startup reconciler");
        var record = Assert.Single(loader.Modules);
        Assert.Contains("restart Revit", record.ErrorMessage);
        Assert.Equal("1.0.0", record.Manifest!.Version);   // nothing was swapped under the live ALC
        Assert.Equal(new[] { $"Hide:{FixtureId}:Active" }, _ribbon.Calls);
    }

    // ---------------------------------------------------------------- helpers

    private const string FixtureId = "radkit.test.happy-fixture";
    private static readonly Guid FixtureGuid = Guid.Parse("a0260000-0000-0000-0000-000000000001");

    private static string FixtureDir =>
        Path.Combine(AppContext.BaseDirectory, "Fixtures", "HappyFixtureModule");

    private string ModulesDir => Path.Combine(_tempRoot, "modules");

    private static T Track<T>(List<T> instances, T module)
    {
        instances.Add(module);
        return module;
    }

    private ModuleLoader LoadOne(
        FakeModuleActivator activator, IDisabledModulesStore? store = null, ModuleState expected = ModuleState.Active)
    {
        WriteValidModule(ModulesDir, "lifecycle-module", ModuleGuid.ToString(), ModuleId);
        return Load(activator, store, expected);
    }

    /// <summary>
    /// Installs a copy of the compiled HappyFixtureModule: staging checks the entry type in the real
    /// DLL's metadata, so an update test needs real files even though the fake supplies the module.
    /// </summary>
    private ModuleLoader InstallFixture(FakeModuleActivator activator)
    {
        CopyFixture(Path.Combine(ModulesDir, "HappyFixtureModule"), version: "1.0.0");
        return Load(activator, store: null, ModuleState.Active);
    }

    private UpdateStaging StageFixtureUpdate(string version)
    {
        var stagingRoot = Path.Combine(_tempRoot, "staging");
        CopyFixture(Path.Combine(stagingRoot, FixtureGuid.ToString("D")), version);
        return new UpdateStaging(stagingRoot, runningRevitYear: null,
            CoreVersionInfo.Current);
    }

    private static void CopyFixture(string destination, string version)
    {
        Directory.CreateDirectory(destination);
        foreach (var file in Directory.EnumerateFiles(FixtureDir))
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)));
        var huml = Path.Combine(destination, "module.huml");
        File.WriteAllText(huml, File.ReadAllText(huml).Replace("version: \"1.0.0\"", $"version: \"{version}\""));
    }

    private ModuleLoader Load(FakeModuleActivator activator, IDisabledModulesStore? store, ModuleState expected)
    {
        _activator = activator;
        // StagingRoot as in production: the updates below stage there, so TASK-287's guard is on while they apply.
        _loader = new ModuleLoader(activator, store ?? new FakeDisabledModulesStore(), ribbonSync: _ribbon)
        {
            StagingRoot = StagingDir,
        };
        _loader.LoadAllWithoutStartup(ModulesDir, new object(), new CoreConfig { ModulesDirectory = ModulesDir });
        var record = Assert.Single(_loader.Modules);
        Assert.True(record.State == expected,
            $"expected {expected} after the initial load, got {record.State}: {record.ErrorMessage}");
        return _loader;
    }
}
