using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RadKit.Revit.Core.Config;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Updates;
using RadKit.Revit.Core.Versioning;
using Xunit;
using static RadKit.Revit.SDK.Tests.LoaderTestModules;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-162 (V1-11): an update applied at start-up is kept only once its module is Active and its
/// <c>OnRevitStartup</c> has returned. Otherwise the previous version is restored in the same start-up
/// and the new one quarantined. Runs the real reconciler and loader with fake modules, in the order
/// <c>App</c>'s start-up steps use: Reconcile → scan → ResolveStartupUpdates(AfterLoad) → dispatch →
/// ResolveStartupUpdates(AfterStartup). Unloads real collectible ALCs, so it is in the ALC group.
/// </summary>
[Collection(AlcCollectionTestGroup.Name)]
public sealed class StartupUpdateResolutionTests : IDisposable
{
    private const string FixtureId = "radkit.test.happy-fixture";
    private static readonly Guid FixtureGuid = Guid.Parse("a0260000-0000-0000-0000-000000000001");

    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", "startup-update-" + Guid.NewGuid().ToString("N"));
    private readonly FakeModuleRibbonSync _ribbon = new();
    private ModuleLoader? _loader;
    private FakeModuleActivator? _activator;

    public void Dispose()
    {
        if (_loader is not null)
            CleanUp(_loader, _tempRoot);
        else
            try { Directory.Delete(_tempRoot, recursive: true); } catch { /* best-effort */ }
        if (_activator is not null)
            foreach (var copy in _activator.ShadowCopies)
                ShadowCopyHelper.TryDeleteCopy(copy);
    }

    // ---------------------------------------------------------------- the update is kept

    [Fact]
    public void NewVersionStarts_IsCommittedOnlyAfterStartup()
    {
        InstallFixture("1.0.0");
        StageFixture("2.0.0");
        var pending = Reconcile();
        var loader = Scan(_ => new NoOpModule());

        var afterLoad = loader.ResolveStartupUpdates(pending, new object(), StartupUpdatePhase.AfterLoad);

        Assert.Empty(afterLoad);                     // Active, but OnRevitStartup has not run yet
        Assert.Single(pending);
        Assert.True(File.Exists(JournalPath));

        loader.DispatchRevitStartup(new object());
        var result = Assert.Single(loader.ResolveStartupUpdates(pending, new object(), StartupUpdatePhase.AfterStartup));

        Assert.Equal(StagedUpdateOutcome.Applied, result.Outcome);
        Assert.Empty(pending);
        Assert.False(File.Exists(JournalPath));
        Assert.Empty(Directory.EnumerateDirectories(StagingRoot, "*.backup-*"));
        Assert.Equal("2.0.0", Assert.Single(loader.Modules).Manifest!.Version);
    }

    // ---------------------------------------------------------------- AC#3: OnLoad throws

    [Fact]
    public void NewVersionThrowsInOnLoad_PreviousVersionIsActiveInTheSameStartup_NewIsQuarantined()
    {
        InstallFixture("1.0.0");
        StageFixture("2.0.0");
        var pending = Reconcile();
        var failed = new ThrowingModule();
        var loader = Scan(r => r.Manifest!.Version == "2.0.0" ? failed : new NoOpModule());

        var result = Assert.Single(loader.ResolveStartupUpdates(pending, new object(), StartupUpdatePhase.AfterLoad));

        Assert.Equal(StagedUpdateOutcome.RolledBack, result.Outcome);
        Assert.Contains("OnLoad", result.Message);
        Assert.Empty(pending);
        Assert.Equal(0, failed.UnloadCount); // OnUnload is only for a module whose OnLoad returned
        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Active, record.State);
        Assert.Equal("1.0.0", record.Manifest!.Version);
        Assert.Null(record.ErrorMessage);
        Assert.Contains("version: \"2.0.0\"", QuarantinedManifest());
        Assert.False(File.Exists(JournalPath));
        Assert.Empty(_ribbon.Calls); // before BuildModuleRibbon: the restored version gets its ribbon normally
    }

    [Fact]
    public void ThePreviousVersionCrashedRevit_TheNewVersionThrowsInOnLoad_TheRollbackKeepsThePreviousVersionOut()
    {
        // TASK-178 review I-2: the restored version is the one this start's crash marker names, so it must not run.
        InstallFixture("1.0.0");
        StageFixture("2.0.0");
        var pending = Reconcile();
        var markersDir = Path.Combine(_tempRoot, "Loading");
        new ModuleLoadMarkers(markersDir, (_, _) => true, processId: 9191)
            .Enter(FixtureGuid, ModuleLoadPhase.OnRevitStartup, FixtureId, "1.0.0"); // left by a Revit that stopped
        var previous = new List<NoOpModule>();
        var loader = Scan(r => r.Manifest!.Version == "2.0.0" ? new ThrowingModule() : Track(previous, new NoOpModule()),
            markers: new ModuleLoadMarkers(markersDir, (pid, _) => pid == 4242, processId: 4242));

        var result = Assert.Single(loader.ResolveStartupUpdates(pending, new object(), StartupUpdatePhase.AfterLoad));

        Assert.Equal(StagedUpdateOutcome.RolledBack, result.Outcome);
        var record = Assert.Single(loader.Modules);
        Assert.Equal("1.0.0", record.Manifest!.Version);
        Assert.Equal(ModuleState.Error, record.State);
        Assert.Empty(previous); // never activated: the crash cannot repeat
        Assert.Equal("1.0.0", Assert.Single(loader.KeptOutAfterCrash).Version);
        Assert.True(File.Exists(Path.Combine(markersDir, $"{FixtureGuid:N}-9191")));
    }

    [Fact]
    public void ThePreviousVersionCrashedRevit_TheNewVersionThrowsInOnRevitStartup_ThePreviousVersionsMarkerStays()
    {
        // Review re-check: the new version's OnLoad returned, which must not erase the previous version's evidence:
        // the rollback restores it, and the next start must keep it out too.
        InstallFixture("1.0.0");
        StageFixture("2.0.0");
        var pending = Reconcile();
        var markersDir = Path.Combine(_tempRoot, "Loading");
        new ModuleLoadMarkers(markersDir, (_, _) => true, processId: 9191)
            .Enter(FixtureGuid, ModuleLoadPhase.OnRevitStartup, FixtureId, "1.0.0");
        var previous = new List<NoOpModule>();
        var loader = Scan(r => r.Manifest!.Version == "2.0.0" ? new StartupThrowingModule() : Track(previous, new NoOpModule()),
            markers: new ModuleLoadMarkers(markersDir, (pid, _) => pid == 4242, processId: 4242));
        Assert.Empty(loader.ResolveStartupUpdates(pending, new object(), StartupUpdatePhase.AfterLoad));
        loader.DispatchRevitStartup(new object());

        var result = Assert.Single(loader.ResolveStartupUpdates(pending, new object(), StartupUpdatePhase.AfterStartup));

        Assert.Equal(StagedUpdateOutcome.RolledBack, result.Outcome);
        Assert.Equal(ModuleState.Error, Assert.Single(loader.Modules).State);
        Assert.Empty(previous);
        Assert.True(File.Exists(Path.Combine(markersDir, $"{FixtureGuid:N}-9191")));
    }

    [Fact]
    public void AfterStartUp_ARollbackInSession_RestoresAVersionTheStartFoundCrashed_WhenTheUserHasRetriedIt()
    {
        // Review re-check: start-up evidence ends with start-up. Here the module was Disabled at start (so not kept
        // out), Enable retried it, and a failed in-session update later restores that same version.
        InstallFixture("1.0.0");
        var markersDir = Path.Combine(_tempRoot, "Loading");
        new ModuleLoadMarkers(markersDir, (_, _) => true, processId: 9191)
            .Enter(FixtureGuid, ModuleLoadPhase.OnLoad, FixtureId, "1.0.0");
        var loader = Scan(r => r.Manifest!.Version == "2.0.0" ? new StartupThrowingModule() : new NoOpModule(),
            store: new FakeDisabledModulesStore(FixtureGuid),
            markers: new ModuleLoadMarkers(markersDir, (pid, _) => pid == 4242, processId: 4242));
        loader.EndStartup();
        loader.EnableModule(FixtureGuid, new object());
        StageFixture("2.0.0");

        loader.UpdateModule(FixtureGuid, new UpdateStaging(StagingRoot, runningRevitYear: null, CoreVersionInfo.Current),
            new object(), out var outcome, out var message);

        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.RolledBack, outcome);
        var record = Assert.Single(loader.Modules);
        Assert.True(record.State == ModuleState.Active, $"{record.State}: {record.ErrorMessage} ({message})");
        Assert.Equal("1.0.0", record.Manifest!.Version);
    }

    [Fact]
    public void FreshInstallThrowsInOnLoad_IsRemoved_AndQuarantined()
    {
        StageFixture("2.0.0");
        var pending = Reconcile();
        var loader = Scan(_ => new ThrowingModule());

        var result = Assert.Single(loader.ResolveStartupUpdates(pending, new object(), StartupUpdatePhase.AfterLoad));

        Assert.Equal(StagedUpdateOutcome.RolledBack, result.Outcome);
        Assert.Empty(loader.Modules);
        Assert.False(Directory.Exists(Path.Combine(ModulesDir, FixtureId)));
        Assert.Contains("version: \"2.0.0\"", QuarantinedManifest());
    }

    // ---------------------------------------------------------------- AC#4: OnRevitStartup throws

    [Fact]
    public void NewVersionThrowsInOnRevitStartup_PreviousVersionIsRestoredAndStarted()
    {
        InstallFixture("1.0.0");
        StageFixture("2.0.0");
        var pending = Reconcile();
        var started = new List<NoOpModule>();
        var loader = Scan(r => r.Manifest!.Version == "2.0.0" ? new StartupThrowingModule() : Track(started, new NoOpModule()));
        Assert.Empty(loader.ResolveStartupUpdates(pending, new object(), StartupUpdatePhase.AfterLoad));

        loader.DispatchRevitStartup(new object()); // the real dispatch: the throw lands the module in Error
        var result = Assert.Single(loader.ResolveStartupUpdates(pending, new object(), StartupUpdatePhase.AfterStartup));

        Assert.Equal(StagedUpdateOutcome.RolledBack, result.Outcome);
        Assert.Contains("OnRevitStartup", result.Message);
        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Active, record.State);
        Assert.Equal("1.0.0", record.Manifest!.Version);
        Assert.Equal(1, Assert.Single(started).StartupCount);  // the restored version was started
        // Hidden when it threw (TASK-293) and again by the rollback (idempotent), then the restored version synced.
        Assert.Equal(new[] { $"Hide:{FixtureId}:Error", $"Hide:{FixtureId}:Error", $"Sync:{FixtureId}:Active" },
            _ribbon.Calls);
        Assert.Contains("version: \"2.0.0\"", QuarantinedManifest());
        Assert.False(File.Exists(JournalPath));
        Assert.Null(record.Error);        // the failed version's exception would keep its ALC alive
        Assert.Null(record.ErrorMessage); // and the restored, Active version is not in error
    }

    [Fact]
    public void RestoredVersionNeedsARestartForPartOfItsRibbon_TheResultSaysSo()
    {
        InstallFixture("1.0.0");
        StageFixture("2.0.0");
        var pending = Reconcile();
        var loader = Scan(r => r.Manifest!.Version == "2.0.0" ? new StartupThrowingModule() : new NoOpModule());
        loader.ResolveStartupUpdates(pending, new object(), StartupUpdatePhase.AfterLoad);
        loader.DispatchRevitStartup(new object());
        _ribbon.SyncTier = RadKit.Revit.Core.Ribbon.RibbonSyncTier.RestartRequired;

        var result = Assert.Single(loader.ResolveStartupUpdates(pending, new object(), StartupUpdatePhase.AfterStartup));

        Assert.Equal(StagedUpdateOutcome.RolledBack, result.Outcome);
        Assert.Contains("only after a Revit restart: Fixture Panel", result.Message);
    }

    [Fact]
    public void SettlingOneUpdateThrowsBeforeItsRollback_ItIsReportedNotFinished_TheJournalStays()
    {
        // One module's failure must not strand the start-up's other updates or lose the Output block.
        InstallFixture("1.0.0");
        StageFixture("2.0.0");
        var pending = Reconcile();
        var loader = Scan(r => r.Manifest!.Version == "2.0.0" ? new StartupThrowingModule() : new NoOpModule());
        loader.ResolveStartupUpdates(pending, new object(), StartupUpdatePhase.AfterLoad);
        loader.DispatchRevitStartup(new object());
        _ribbon.ThrowOnHide = true; // hiding the failed version's panels throws, before anything is rolled back

        var result = Assert.Single(loader.ResolveStartupUpdates(pending, new object(), StartupUpdatePhase.AfterStartup));

        Assert.Equal(StagedUpdateOutcome.Skipped, result.Outcome);
        Assert.Contains("'radkit.test.happy-fixture'", result.Message);
        Assert.Contains("Simulated ribbon failure", result.Message);
        Assert.Empty(pending);
        Assert.True(File.Exists(JournalPath)); // the next start rolls it back
    }

    [Fact]
    public void RestoredVersionFailsToStartAfterTheRollback_ResultIsRolledBack_ModuleIsInError()
    {
        // The rollback finished (journal gone, previous version on disk), so "not finished" would be false;
        // and a module left Active with its panels hidden and no OnRevitStartup would look healthy.
        InstallFixture("1.0.0");
        StageFixture("2.0.0");
        var pending = Reconcile();
        var loader = Scan(r => r.Manifest!.Version == "2.0.0" ? new StartupThrowingModule() : new NoOpModule());
        loader.ResolveStartupUpdates(pending, new object(), StartupUpdatePhase.AfterLoad);
        loader.DispatchRevitStartup(new object());
        _ribbon.ThrowOnSync = true; // the restored version's ribbon sync throws

        var result = Assert.Single(loader.ResolveStartupUpdates(pending, new object(), StartupUpdatePhase.AfterStartup));

        Assert.Equal(StagedUpdateOutcome.RolledBack, result.Outcome);
        Assert.Contains("The restored version did not start either", result.Message);
        Assert.Contains("Simulated ribbon failure", result.Message);
        Assert.Equal(ModuleState.Error, Assert.Single(loader.Modules).State);
        Assert.False(File.Exists(JournalPath));
    }

    [Fact]
    public void Unconfirmed_ReportsEachUpdateLeftPending_AsRolledBackAtTheNextStart()
    {
        InstallFixture("1.0.0");
        StageFixture("2.0.0");
        var pending = Reconcile();

        var result = Assert.Single(StartupUpdateReport.Unconfirmed(pending));

        Assert.Equal(StagedUpdateOutcome.Skipped, result.Outcome);
        Assert.Contains("'radkit.test.happy-fixture' from 1.0.0 to 2.0.0", result.Message);
        Assert.Contains("the next start rolls it back", result.Message);
    }

    [Fact]
    public void RestoredVersionAlsoFails_TheResultSaysSo()
    {
        InstallFixture("1.0.0");
        StageFixture("2.0.0");
        var pending = Reconcile();
        var loader = Scan(_ => new ThrowingModule()); // both versions throw in OnLoad

        var result = Assert.Single(loader.ResolveStartupUpdates(pending, new object(), StartupUpdatePhase.AfterLoad));

        Assert.Equal(StagedUpdateOutcome.RolledBack, result.Outcome);
        Assert.Contains("The restored version did not start either", result.Message);
        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Error, record.State);
        Assert.Equal("1.0.0", record.Manifest!.Version); // the files are the previous version's, as before the update
    }

    [Fact]
    public void RollbackCannotFinish_NothingIsReloadedOrRemoved_TheJournalStays()
    {
        InstallFixture("1.0.0");
        StageFixture("2.0.0");
        var pending = Reconcile();
        var loader = Scan(r => r.Manifest!.Version == "2.0.0" ? new ThrowingModule() : new NoOpModule());
        var locked = Path.Combine(ModulesDir, "HappyFixtureModule", "locked.txt");
        File.WriteAllText(locked, "held open");

        StagedUpdateResult result;
        using (new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.None)) // the quarantine move fails
            result = Assert.Single(loader.ResolveStartupUpdates(pending, new object(), StartupUpdatePhase.AfterLoad));

        Assert.Equal(StagedUpdateOutcome.Skipped, result.Outcome);
        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Error, record.State);
        Assert.Contains("OnLoad", record.ErrorMessage); // not reloaded: still the failed version's own error
        Assert.True(File.Exists(JournalPath));         // the next start finishes the rollback
    }

    // ---------------------------------------------------------------- other module states

    [Fact]
    public void DisabledModule_UpdateIsCommitted()
    {
        // A disabled module does not run, so there is nothing to confirm; enabling it later loads it the
        // usual way, failure included.
        InstallFixture("1.0.0");
        StageFixture("2.0.0");
        var pending = Reconcile();
        var loader = Scan(_ => new NoOpModule(), new FakeDisabledModulesStore(FixtureGuid));

        var result = Assert.Single(loader.ResolveStartupUpdates(pending, new object(), StartupUpdatePhase.AfterLoad));

        Assert.Equal(StagedUpdateOutcome.Applied, result.Outcome);
        Assert.False(File.Exists(JournalPath));
    }

    [Fact]
    public void ModuleNotFoundAfterTheScan_IsRolledBack()
    {
        InstallFixture("1.0.0");
        StageFixture("2.0.0");
        var pending = Reconcile();
        _activator = FakeModuleActivator.ForRecords(_ => new NoOpModule());
        _loader = new ModuleLoader(_activator, new FakeDisabledModulesStore(), ribbonSync: _ribbon); // never scanned

        var result = Assert.Single(_loader.ResolveStartupUpdates(pending, new object(), StartupUpdatePhase.AfterLoad));

        Assert.Equal(StagedUpdateOutcome.RolledBack, result.Outcome);
        Assert.Contains("version: \"1.0.0\"", File.ReadAllText(Path.Combine(ModulesDir, "HappyFixtureModule", "module.huml")));
    }

    // ---------------------------------------------------------------- helpers

    private string ModulesDir => Path.Combine(_tempRoot, "modules");
    private string StagingRoot => Path.Combine(_tempRoot, "staging");
    private string JournalPath => Path.Combine(StagingRoot, FixtureGuid.ToString("D") + ".journal");

    private static string FixtureDir => Path.Combine(AppContext.BaseDirectory, "Fixtures", "HappyFixtureModule");

    private static NoOpModule Track(List<NoOpModule> instances, NoOpModule module)
    {
        instances.Add(module);
        return module;
    }

    private void InstallFixture(string version) => CopyFixture(Path.Combine(ModulesDir, "HappyFixtureModule"), version);

    private void StageFixture(string version) => CopyFixture(Path.Combine(StagingRoot, FixtureGuid.ToString("D")), version);

    private List<UpdateStaging.ApplyTransaction> Reconcile()
    {
        Directory.CreateDirectory(ModulesDir);
        var staging = new UpdateStaging(StagingRoot, runningRevitYear: null, CoreVersionInfo.Current);
        var result = Assert.Single(staging.Reconcile(ModulesDir));
        Assert.Equal(StagedUpdateOutcome.Applied, result.Outcome);
        return new List<UpdateStaging.ApplyTransaction> { result.Pending! };
    }

    private ModuleLoader Scan(Func<ModuleRecordState, IRadKitModule> modules, IDisabledModulesStore? store = null,
        IModuleLoadMarkers? markers = null)
    {
        _activator = FakeModuleActivator.ForRecords(modules);
        _loader = new ModuleLoader(_activator, store ?? new FakeDisabledModulesStore(), ribbonSync: _ribbon,
            loadMarkers: markers);
        _loader.LoadAllWithoutStartup(ModulesDir, new object(), new CoreConfig { ModulesDirectory = ModulesDir });
        return _loader;
    }

    private string QuarantinedManifest()
    {
        var quarantined = Assert.Single(Directory.EnumerateDirectories(Path.Combine(StagingRoot, "quarantine")));
        return File.ReadAllText(Path.Combine(quarantined, "module.huml"));
    }

    private static void CopyFixture(string destination, string version)
    {
        Directory.CreateDirectory(destination);
        foreach (var file in Directory.EnumerateFiles(FixtureDir))
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)));
        var huml = Path.Combine(destination, "module.huml");
        File.WriteAllText(huml, File.ReadAllText(huml).Replace("version: \"1.0.0\"", $"version: \"{version}\""));
    }
}
