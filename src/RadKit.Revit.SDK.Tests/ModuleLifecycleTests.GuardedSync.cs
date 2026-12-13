using System;
using System.Collections.Generic;
using System.Linq;
using RadKit.Revit.Core.Config;
using RadKit.Revit.Core.Loader;
using Xunit;
using static RadKit.Revit.SDK.Tests.LoaderTestModules;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-308: a load or ribbon sync that throws on a reload path ends only that module in Error, with Retry offered; it never
/// strands the record in Loading, skips the other modules, or escapes to the caller.
/// </summary>
public sealed partial class ModuleLifecycleTests
{
    private const string SecondId = "rad.test.second";

    // ---------------------------------------------------------------- AC#1: an exception escaping LoadModule

    [Fact]
    public void Reload_ALoadThatThrowsOutsideItsGuardedSteps_EndsInError_ReleasedAndRetryable()
    {
        var markers = new ArmableLoadMarkers();
        var (loader, instances) = LoadWithMarkers(markers);
        var record = Assert.Single(loader.Modules);
        markers.ThrowOnLeave = true; // OnLoad's marker: after the ALC exists, outside the steps LoadModule guards

        var thrown = Record.Exception(() => loader.ReloadModule(ModuleGuid, new object(), out _));

        Assert.Null(thrown);
        Assert.Equal(ModuleState.Error, record.State); // never left in Loading
        Assert.StartsWith("Unexpected failure loading module:", record.ErrorMessage);
        Assert.Equal(2, _activator!.Events.Count(e => e.StartsWith("Unload:"))); // the first copy, then the failed load (TASK-207)
        Assert.Equal(ErrorRecoveryKind.LoadFresh, ErrorRecovery.Classify(record));

        markers.ThrowOnLeave = false;
        loader.ReloadModule(ModuleGuid, new object(), out _);

        Assert.Equal(ModuleState.Active, record.State);
        Assert.Equal(1, instances[^1].StartupCount);
    }

    [Fact]
    public void Enable_ALoadThatThrowsOutsideItsGuardedSteps_EndsInError_ReleasedAndRetryable()
    {
        var markers = new ArmableLoadMarkers();
        var (loader, instances) = LoadWithMarkers(markers);
        var record = Assert.Single(loader.Modules);
        loader.DisableModule(ModuleGuid);
        markers.ThrowOnLeave = true;

        var thrown = Record.Exception(() => loader.EnableModule(ModuleGuid, new object()));

        Assert.Null(thrown);
        Assert.Equal(ModuleState.Error, record.State);
        Assert.StartsWith("Unexpected failure loading module:", record.ErrorMessage);
        Assert.Equal(2, _activator!.Events.Count(e => e.StartsWith("Unload:")));
        Assert.Equal(ErrorRecoveryKind.LoadFresh, ErrorRecovery.Classify(record));

        markers.ThrowOnLeave = false;
        loader.ReloadModule(ModuleGuid, new object(), out _); // Retry

        Assert.Equal(ModuleState.Active, record.State);
        Assert.Equal(1, instances[^1].StartupCount);
    }

    // ---------------------------------------------------------------- AC#2: a ribbon sync that throws

    [Fact]
    public void Reload_ARibbonSyncThatThrows_EndsInError_WithoutOnRevitStartup_AndRetryLoadsIt()
    {
        var (loader, instances) = LoadWithMarkers(new ArmableLoadMarkers());
        var record = Assert.Single(loader.Modules);
        _ribbon.ThrowOnSync = true;

        var thrown = Record.Exception(() => loader.ReloadModule(ModuleGuid, new object(), out _));

        Assert.Null(thrown);
        AssertSyncFailed(record, instances[^1]);

        _ribbon.ThrowOnSync = false;
        loader.ReloadModule(ModuleGuid, new object(), out _); // Retry

        Assert.Equal(ModuleState.Active, record.State);
        Assert.Equal(1, instances[^1].StartupCount);
    }

    [Fact]
    public void Enable_ARibbonSyncThatThrows_EndsInError_WithoutOnRevitStartup()
    {
        var (loader, instances) = LoadWithMarkers(new ArmableLoadMarkers());
        var record = Assert.Single(loader.Modules);
        loader.DisableModule(ModuleGuid);
        _ribbon.ThrowOnSync = true;

        var thrown = Record.Exception(() => loader.EnableModule(ModuleGuid, new object()));

        Assert.Null(thrown);
        AssertSyncFailed(record, instances[^1]);
    }

    [Fact]
    public void Retry_ARibbonSyncThatThrows_EndsInError_WithoutOnRevitStartup()
    {
        var (loader, instances) = LoadWithMarkers(new ArmableLoadMarkers());
        var record = Assert.Single(loader.Modules);
        _ribbon.ThrowOnSync = true;
        loader.ReloadModule(ModuleGuid, new object(), out _); // into Error, its instance released (TASK-329)

        var thrown = Record.Exception(() => loader.ReloadModule(ModuleGuid, new object(), out _)); // Retry, sync throws again

        Assert.Null(thrown);
        AssertSyncFailed(record, instances[^1]);
        Assert.Equal(3, instances.Count); // the retry loaded a fresh instance, and its failed sync released it too
    }

    [Fact]
    public void ReloadModules_ARibbonSyncThatThrows_ErrorsThatModuleOnly_AndStartsTheRest()
    {
        WriteValidModule(ModulesDir, "a-first", ModuleGuid.ToString(), ModuleId);
        WriteValidModule(ModulesDir, "b-second", "16100000-0000-0000-0000-000000000002", SecondId);
        var instances = new List<(string Id, NoOpModule Module)>();
        _activator = new FakeModuleActivator(id => { var m = new NoOpModule(); instances.Add((id, m)); return m; });
        _loader = new ModuleLoader(_activator, new FakeDisabledModulesStore(), ribbonSync: _ribbon,
            loadMarkers: new ArmableLoadMarkers());
        _loader.LoadAllWithoutStartup(ModulesDir, new object(), new CoreConfig { ModulesDirectory = ModulesDir });
        _ribbon.ThrowOnSyncFor.Add(ModuleId);

        var thrown = Record.Exception(() => _loader.ReloadAll(ModulesDir, new object()));

        Assert.Null(thrown);
        var first = Assert.Single(_loader.Modules, m => m.Manifest?.Id == ModuleId);
        AssertSyncFailed(first, instances.Last(i => i.Id == ModuleId).Module);
        var second = Assert.Single(_loader.Modules, m => m.Manifest?.Id == SecondId);
        Assert.Equal(ModuleState.Active, second.State);
        Assert.Contains($"Sync:{SecondId}:Active", _ribbon.Calls);
        Assert.Equal(1, instances.Last(i => i.Id == SecondId).Module.StartupCount);
    }

    [Fact]
    public void UpdateModule_NothingSwapped_ARibbonSyncThatThrows_SaysTheInstalledVersionLoadedButFailed()
    {
        // Review item 1: the reload of the installed version after a swap that never happened had no catch, so a sync
        // throw escaped UpdateModule; it now ends in Error, and the message must not say the version failed to load.
        var instances = new List<NoOpModule>();
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => Track(instances, new NoOpModule())));
        var staging = StageFixtureUpdate("2.0.0");
        var record = Assert.Single(loader.Modules);
        _ribbon.ThrowOnSync = true;

        ModuleLoader.ModuleUpdateOutcome outcome = default;
        string message = "";
        Exception? thrown;
        using (HoldFolderOpen(record))
            thrown = Record.Exception(() => loader.UpdateModule(FixtureGuid, staging, new object(), out outcome, out message));

        Assert.Null(thrown);
        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.StagedForRestart, outcome);
        Assert.True(staging.HasStaged(FixtureGuid));
        AssertSyncFailed(record, instances[^1]);
        Assert.Contains("The installed version was loaded again, but it then failed (Its ribbon could not be synced", message);
        Assert.DoesNotContain("could not be loaded again", message);
    }

    [Fact]
    public void Reload_BesideALeakedCopy_ARibbonSyncThatThrows_SaysTheReloadFailed()
    {
        // Review item 2: the leak warning was composed while the record was still Active, so it said "beside the new one"
        // over a reload that then failed.
        WriteValidModule(ModulesDir, "lifecycle-module", ModuleGuid.ToString(), ModuleId);
        _activator = FakeModuleActivator.ForRecords(_ => new NoOpModule(), pinContexts: true);
        _loader = new ModuleLoader(_activator, new FakeDisabledModulesStore(), ribbonSync: _ribbon,
            loadMarkers: new ArmableLoadMarkers());
        _loader.LoadAllWithoutStartup(ModulesDir, new object(), new CoreConfig { ModulesDirectory = ModulesDir });
        var record = Assert.Single(_loader.Modules);
        _ribbon.ThrowOnSync = true;

        _loader.ReloadModule(ModuleGuid, new object(), out var warning);

        Assert.Equal(ModuleState.Error, record.State);
        Assert.NotNull(warning);
        Assert.Contains("the reload failed", warning);
        Assert.DoesNotContain("beside the new one", warning);
    }

    // ---------------------------------------------------------------- TASK-315: a panel hide that throws

    [Fact]
    public void ReloadModules_APanelHideThatThrows_StillUnloadsRescansAndStartsEveryModule()
    {
        WriteValidModule(ModulesDir, "a-first", ModuleGuid.ToString(), ModuleId);
        WriteValidModule(ModulesDir, "b-second", "16100000-0000-0000-0000-000000000002", SecondId);
        var instances = new List<(string Id, NoOpModule Module)>();
        _activator = new FakeModuleActivator(id => { var m = new NoOpModule(); instances.Add((id, m)); return m; });
        _loader = new ModuleLoader(_activator, new FakeDisabledModulesStore(), ribbonSync: _ribbon,
            loadMarkers: new ArmableLoadMarkers());
        _loader.LoadAllWithoutStartup(ModulesDir, new object(), new CoreConfig { ModulesDirectory = ModulesDir });
        _ribbon.ThrowOnHide = true;

        var thrown = Record.Exception(() => _loader.ReloadAll(ModulesDir, new object()));

        Assert.Null(thrown);
        Assert.Equal(2, _activator.Events.Count(e => e.StartsWith("Unload:"))); // both old copies unloaded
        Assert.All(_loader.Modules, m => Assert.Equal(ModuleState.Active, m.State));
        Assert.Equal(4, instances.Count);
        Assert.All(instances.Skip(2), i => Assert.Equal(1, i.Module.StartupCount));
    }

    [Fact]
    public void Reload_APanelHideThatThrows_StillReloads()
    {
        var (loader, instances) = LoadWithMarkers(new ArmableLoadMarkers());
        var record = Assert.Single(loader.Modules);
        _ribbon.ThrowOnHide = true;

        var thrown = Record.Exception(() => loader.ReloadModule(ModuleGuid, new object(), out _));

        Assert.Null(thrown);
        Assert.Equal(ModuleState.Active, record.State);
        Assert.Equal(2, instances.Count);
        Assert.Equal(1, instances[^1].StartupCount);
    }

    [Fact]
    public void Disable_APanelHideThatThrows_StillDisables()
    {
        var store = new FakeDisabledModulesStore();
        var loader = LoadOne(new FakeModuleActivator(_ => new NoOpModule()), store);
        _ribbon.ThrowOnHide = true;

        var thrown = Record.Exception(() => loader.DisableModule(ModuleGuid));

        Assert.Null(thrown);
        Assert.Equal(ModuleState.Disabled, Assert.Single(loader.Modules).State);
        Assert.Contains(ModuleGuid, store.Load());
    }

    [Fact]
    public void UpdateModule_APanelHideThatThrows_StillUpdates()
    {
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule()));
        var staging = StageFixtureUpdate("2.0.0");
        _ribbon.ThrowOnHide = true;

        ModuleLoader.ModuleUpdateOutcome outcome = default;
        var thrown = Record.Exception(() => loader.UpdateModule(FixtureGuid, staging, new object(), out outcome, out _));

        Assert.Null(thrown);
        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.Updated, outcome);
        Assert.Equal("2.0.0", Assert.Single(loader.Modules).Manifest!.Version);
    }

    [Fact]
    public void ARibbonSyncThatThrows_WithAPanelHideThatThrows_IsStillReleased_AndRetryLoadsIt()
    {
        var (loader, instances) = LoadWithMarkers(new ArmableLoadMarkers());
        var record = Assert.Single(loader.Modules);
        _ribbon.ThrowOnSync = true;
        _ribbon.ThrowOnHide = true;

        var thrown = Record.Exception(() => loader.ReloadModule(ModuleGuid, new object(), out _));

        Assert.Null(thrown);
        Assert.Equal(ModuleState.Error, record.State);
        Assert.Equal(1, instances[^1].UnloadCount);
        Assert.False(record.HoldsLoadedCode);

        _ribbon.ThrowOnSync = false;
        loader.ReloadModule(ModuleGuid, new object(), out _); // Retry

        Assert.Equal(ModuleState.Active, record.State);
        Assert.Equal(3, instances.Count);
        Assert.Equal(1, instances[^1].StartupCount);
    }

    private void AssertSyncFailed(ModuleRecordState record, NoOpModule instance)
    {
        Assert.Equal(ModuleState.Error, record.State);
        Assert.StartsWith("Its ribbon could not be synced:", record.ErrorMessage);
        Assert.Contains("Simulated ribbon failure", record.ErrorMessage);
        Assert.Equal(0, instance.StartupCount); // OnRevitStartup is not run on a ribbon that did not sync
        // TASK-329: released at once, as after an OnRevitStartup that threw (TASK-293), so no button of a module in Error
        // can run its command: its panels hidden, its instance given OnUnload, its ALC unloaded.
        Assert.Contains($"Hide:{record.Manifest!.Id}:Error", _ribbon.Calls);
        Assert.False(IsRegistered(record.Manifest.Guid)); // its commands no longer reach its ALC
        Assert.Equal(1, instance.UnloadCount);
        Assert.False(record.HoldsLoadedCode);
        Assert.Equal(ErrorRecoveryKind.LoadFresh, ErrorRecovery.Classify(record)); // Retry still offered
    }

    private (ModuleLoader Loader, List<NoOpModule> Instances) LoadWithMarkers(ArmableLoadMarkers markers)
    {
        WriteValidModule(ModulesDir, "lifecycle-module", ModuleGuid.ToString(), ModuleId);
        var instances = new List<NoOpModule>();
        _activator = new FakeModuleActivator(_ => Track(instances, new NoOpModule()));
        _loader = new ModuleLoader(_activator, new FakeDisabledModulesStore(), ribbonSync: _ribbon, loadMarkers: markers)
        {
            StagingRoot = StagingDir,
        };
        _loader.LoadAllWithoutStartup(ModulesDir, new object(), new CoreConfig { ModulesDirectory = ModulesDir });
        Assert.Equal(ModuleState.Active, Assert.Single(_loader.Modules).State);
        return (_loader, instances);
    }
}
