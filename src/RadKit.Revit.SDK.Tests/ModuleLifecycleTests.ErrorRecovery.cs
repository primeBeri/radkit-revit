using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RadKit.Revit.Core.Loader;
using Xunit;
using static RadKit.Revit.SDK.Tests.LoaderTestModules;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-105: a module in Error is reloaded without a restart, by the cause of its Error: (a) it failed before an ALC
/// existed, so it loads fresh; (b) its <c>OnRevitStartup</c> threw and it still holds its ALC, so it is released first;
/// (c) its Error is an unload that timed out, so it is refused: its code may still be running.
/// </summary>
public sealed partial class ModuleLifecycleTests
{
    // ---------------------------------------------------------------- the rule

    [Fact]
    public void Classify_NamesEachCause()
    {
        var root = Path.Combine(_tempRoot, "classify");
        ModuleRecordState Record(ModuleState state) => new() { DirectoryPath = root, State = state };

        Assert.Equal(ErrorRecoveryKind.NotError, ErrorRecovery.Classify(Record(ModuleState.Active)));
        Assert.Equal(ErrorRecoveryKind.LoadFresh, ErrorRecovery.Classify(Record(ModuleState.Error)));

        var holding = Record(ModuleState.Error);
        holding.Module = new NoOpModule();
        Assert.Equal(ErrorRecoveryKind.ReleaseThenLoad, ErrorRecovery.Classify(holding));

        var timedOut = Record(ModuleState.Error);
        timedOut.UnloadTimedOut = true;
        Assert.Equal(ErrorRecoveryKind.RestartRequired, ErrorRecovery.Classify(timedOut));

        // An update whose swap or rollback did not finish: its folder may hold the unconfirmed version (TASK-163).
        var pending = Record(ModuleState.Error);
        pending.RestartRequiredReason = "Its update could not be undone yet.";
        pending.Module = new NoOpModule();
        Assert.Equal(ErrorRecoveryKind.RestartRequired, ErrorRecovery.Classify(pending));

        // A failed load whose ALC an exception still pins (Revit's exception logger, TASK-207) is not a leak: a fresh
        // ALC from a fresh shadow copy loads beside it, as Reload Modules already does.
        var pinnedByAThrow = Record(ModuleState.Error);
        var alive = new object();
        pinnedByAThrow.TrackLeakedLoadContext(new WeakReference(alive));
        Assert.Equal(ErrorRecoveryKind.LoadFresh, ErrorRecovery.Classify(pinnedByAThrow));
        GC.KeepAlive(alive);
    }

    [Fact]
    public void ReloadModule_AnUpdateWhoseRollbackDidNotFinish_IsRefused_EvenOnceItsFilesAreFree()
    {
        // Review I1: the rollback stops with its journal kept for the next start, so the folder may hold the version
        // being thrown away. A retry must not run it, even once the file that stopped the rollback is closed.
        FileStream? held = null;
        var started = 0;
        try
        {
            var loader = InstallFixture(FakeModuleActivator.ForRecords(r => r.Manifest!.Version == "2.0.0"
                ? new ProbeModule(() =>
                {
                    started++;
                    held = new FileStream(Path.Combine(r.DirectoryPath, "module.huml"), FileMode.Open, FileAccess.Read, FileShare.None);
                    throw new InvalidOperationException("Simulated OnRevitStartup failure.");
                })
                : new NoOpModule()));
            loader.UpdateModule(FixtureGuid, StageFixtureUpdate("2.0.0"), new object(), out var outcome, out _);
            Assert.Equal(ModuleLoader.ModuleUpdateOutcome.Failed, outcome);
            held!.Dispose();
            var record = Assert.Single(loader.Modules);

            Assert.Equal(ErrorRecoveryKind.RestartRequired, ErrorRecovery.Classify(record));
            Assert.False(ErrorRecovery.CanRetry(record, loader.Modules));
            var report = loader.ReloadModule(FixtureGuid, new object(), out var warning);

            Assert.Null(report);
            Assert.Equal(ModuleState.Error, record.State);
            Assert.Equal(1, started);
            Assert.Contains("was not reloaded", warning);
            Assert.Contains("Restart Revit", warning);
            Assert.Single(Directory.EnumerateFiles(StagingRoot, "*.journal"));
        }
        finally
        {
            held?.Dispose();
        }
    }

    // ---------------------------------------------------------------- (a) failed before an ALC existed

    [Fact]
    public void ReloadModule_AModuleInErrorBeforeItsAlc_FixedOnDisk_LoadsFresh_BuildsItsRibbon_AndStarts()
    {
        var instances = new List<NoOpModule>();
        WriteValidModule(ModulesDir, "lifecycle-module", ModuleGuid.ToString(), ModuleId, minCoreVersion: "999.0.0");
        var loader = Load(new FakeModuleActivator(_ => Track(instances, new NoOpModule())), store: null, ModuleState.Error);
        WriteValidModule(ModulesDir, "lifecycle-module", ModuleGuid.ToString(), ModuleId);

        loader.ReloadModule(ModuleGuid, new object(), out var warning);

        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Active, record.State);
        Assert.Null(warning);
        // Enable's tail: nothing was built for it, so the sync builds its panels.
        Assert.Equal(new[] { $"Sync:{ModuleId}:Active" }, _ribbon.Calls);
        Assert.Null(Assert.Single(_ribbon.Synced).Built);
        Assert.Equal(1, Assert.Single(instances).StartupCount);
    }

    [Fact]
    public void ReloadModule_AFailedReload_FixedAndRetried_DiffsAgainstTheRibbonItsPanelsWereBuiltFrom()
    {
        // The failed load had parsed the new manifest before it failed, so the record's manifest is no longer what the
        // panels were built from: the retry must diff against the ribbon of the last good build.
        var throwNext = false;
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => throwNext ? new ThrowingModule() : new NoOpModule()));
        var builtFrom = _ribbon.MarkBuilt(Assert.Single(loader.Modules));
        throwNext = true;
        loader.ReloadModule(FixtureGuid, new object());
        Assert.Equal(ModuleState.Error, Assert.Single(loader.Modules).State);
        throwNext = false;

        loader.ReloadModule(FixtureGuid, new object(), out _);

        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Active, record.State);
        var synced = Assert.Single(_ribbon.Synced); // the failed reload never synced
        Assert.Same(builtFrom, synced.Built);
        Assert.Same(record.Manifest!.Ribbon, synced.Declared);
    }

    [Fact]
    public void ReloadModule_ARetryAfterAReloadThatFailedOnItsManifest_DeletesTheLastActiveCopy()
    {
        // Review M2: the failed reload stopped before a new shadow copy, so the record still named the cleanly
        // unloaded copy; the retry's load replaced the name and nothing deleted the folder until the next start.
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule()));
        var record = Assert.Single(loader.Modules);
        var huml = Path.Combine(record.DirectoryPath, "module.huml");
        var good = File.ReadAllText(huml);
        var lastActiveCopy = record.ShadowCopyPath;
        Assert.True(Directory.Exists(lastActiveCopy));
        File.WriteAllText(huml, "not huml at all {{{");
        loader.ReloadModule(FixtureGuid, new object());
        Assert.Equal(ModuleState.Error, record.State);
        File.WriteAllText(huml, good);

        loader.ReloadModule(FixtureGuid, new object(), out _);

        Assert.Equal(ModuleState.Active, record.State);
        Assert.NotEqual(lastActiveCopy, record.ShadowCopyPath);
        Assert.False(Directory.Exists(lastActiveCopy), "the last Active run's shadow copy was left behind");
        Assert.True(Directory.Exists(record.ShadowCopyPath));
    }

    [Fact]
    public void ReloadAll_AModuleThatNowFailsToLoad_KeepsTheRibbonItsPanelsWereBuiltFrom_ForARetry()
    {
        var throwNext = false;
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => throwNext ? new ThrowingModule() : new NoOpModule()));
        var builtFrom = _ribbon.MarkBuilt(Assert.Single(loader.Modules));
        throwNext = true;

        loader.ReloadAll(ModulesDir, new object());

        Assert.Equal(ModuleState.Error, Assert.Single(loader.Modules).State);
        Assert.Empty(_ribbon.Synced);
        throwNext = false;
        loader.ReloadModule(FixtureGuid, new object(), out _);
        Assert.Equal(ModuleState.Active, Assert.Single(loader.Modules).State);
        Assert.Same(builtFrom, Assert.Single(_ribbon.Synced).Built);
    }

    // ---------------------------------------------------------------- (b) OnRevitStartup threw: the ALC is held

    [Fact]
    public void ReloadModule_AModuleWhoseOnRevitStartupThrew_ReleasedWhenItThrew_LoadsFreshAndStarts()
    {
        var instances = new List<IRadKitModule>();
        var throwOnStartup = true;
        CopyFixture(Path.Combine(ModulesDir, "HappyFixtureModule"), version: "1.0.0");
        var loader = Load(FakeModuleActivator.ForRecords(_ =>
            Track(instances, throwOnStartup ? new StartupThrowingModule() : (IRadKitModule)new NoOpModule())),
            store: null, ModuleState.Active);
        loader.DispatchRevitStartup(new object());
        Assert.Equal(ModuleState.Error, Assert.Single(loader.Modules).State);
        throwOnStartup = false;
        _ribbon.Calls.Clear();
        var heldAlc = WeakAlcOf(Assert.Single(loader.Modules));

        loader.ReloadModule(FixtureGuid, new object(), out var warning);

        Assert.Equal(ModuleState.Active, Assert.Single(loader.Modules).State);
        Assert.Null(warning);
        Assert.False(heldAlc.IsAlive, "the held ALC is released before the new one loads");
        Assert.Equal(1, ((StartupThrowingModule)instances[0]).UnloadCount);
        Assert.Equal(1, ((NoOpModule)instances[1]).StartupCount);
        Assert.Equal(new[] { "Create:1.0.0", "Unload:1.0.0", "Create:1.0.0" }, _activator!.Events);
        Assert.Equal(new[] { $"Sync:{FixtureId}:Active" }, _ribbon.Calls); // hidden when it threw (TASK-293)
    }

    [Fact]
    public void ReloadModule_AModuleWhoseOnRevitStartupThrew_ThrowingAgain_StaysError_ItsPanelsSyncedToTheNewLoad()
    {
        var instances = new List<StartupThrowingModule>();
        CopyFixture(Path.Combine(ModulesDir, "HappyFixtureModule"), version: "1.0.0");
        var loader = Load(FakeModuleActivator.ForRecords(_ => Track(instances, new StartupThrowingModule())),
            store: null, ModuleState.Active);
        loader.DispatchRevitStartup(new object());

        loader.ReloadModule(FixtureGuid, new object(), out _);

        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Error, record.State);
        Assert.Equal(1, instances[0].UnloadCount);
        Assert.Equal(1, instances[1].UnloadCount); // the second is released when it throws too (TASK-293)
        // The load succeeded and its panels were synced before OnRevitStartup threw again, then hidden: the panels match
        // the record's manifest, which the next retry diffs against.
        Assert.Equal(new[] { $"Sync:{FixtureId}:Active", $"Hide:{FixtureId}:Error" }, _ribbon.Calls.TakeLast(2));
        Assert.Same(record.Manifest!.Ribbon, _ribbon.Synced[^1].Declared);
        Assert.Equal(ErrorRecoveryKind.LoadFresh, ErrorRecovery.Classify(record));
    }

    [Fact]
    public void ReloadModule_AModuleInErrorBeforeItsAlc_StillBroken_StaysError_AndCanBeRetriedAgain()
    {
        WriteValidModule(ModulesDir, "lifecycle-module", ModuleGuid.ToString(), ModuleId, minCoreVersion: "999.0.0");
        var loader = Load(new FakeModuleActivator(_ => new NoOpModule()), store: null, ModuleState.Error);

        Assert.Null(loader.ReloadModule(ModuleGuid, new object(), out var warning));

        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Error, record.State);
        Assert.Null(warning);
        Assert.Equal(ErrorRecoveryKind.LoadFresh, ErrorRecovery.Classify(record));
        Assert.Empty(_ribbon.Calls);
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static WeakReference WeakAlcOf(ModuleRecordState record) => new(record.LoadContext);

    // ---------------------------------------------------------------- (c) the Error is an unload that timed out

    [Fact]
    public void ReloadModule_AnUpdateWhoseUnloadTimedOut_IsRefused_StaysError_AndItsCopyIsKept()
    {
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule(), pinContexts: true));
        var copy = Assert.Single(loader.Modules).ShadowCopyPath;
        loader.UpdateModule(FixtureGuid, StageFixtureUpdate("2.0.0"), new object(), out var outcome, out _);
        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.StagedForRestart, outcome);
        _ribbon.Calls.Clear();
        _activator!.Events.Clear();

        var report = loader.ReloadModule(FixtureGuid, new object(), out var warning);

        var record = Assert.Single(loader.Modules);
        Assert.Null(report);
        Assert.Equal(ModuleState.Error, record.State);
        Assert.Contains("Restart Revit", warning);
        Assert.Contains(FixtureId, warning);
        Assert.Empty(_activator.Events); // nothing loaded beside the live ALC
        Assert.Empty(_ribbon.Calls);
        Assert.True(Directory.Exists(copy), "the shadow copy the live ALC runs from is never deleted");
        Assert.Equal(ErrorRecoveryKind.RestartRequired, ErrorRecovery.Classify(record));
        Assert.Contains(ErrorRecovery.LeakNote, record.Notes); // the row says why
    }

    [Fact]
    public void UpdateModule_AnUnloadHeldByAWpfClass_NamesItInTheMessage_TheNote_AndTheRefusal()
    {
        // TASK-312 option B: a module whose WPF class WPF holds can't unload until Revit restarts; say which.
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule(), pinContexts: true));
        loader.FindWpfTypesHolding = _ => ["Fixture.InfoWindow"];

        loader.UpdateModule(FixtureGuid, StageFixtureUpdate("2.0.0"), new object(), out var outcome, out var message);

        var record = Assert.Single(loader.Modules);
        var cause = ErrorRecovery.WpfClassCause(["Fixture.InfoWindow"]);
        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.StagedForRestart, outcome);
        Assert.Contains(cause, message);
        Assert.Contains(ErrorRecovery.WpfClassNote(["Fixture.InfoWindow"]), record.Notes);
        Assert.DoesNotContain(ErrorRecovery.LeakNote, record.Notes); // the known cause replaces the generic one
        Assert.Contains("Restart Revit to free it", ErrorRecovery.WpfClassNote(["Fixture.InfoWindow"])); // true on every path
        Assert.Contains(cause, ErrorRecovery.RefusalMessage(record));

        loader.ReloadModule(FixtureGuid, new object(), out var refusal);
        Assert.Contains(cause, refusal);
    }

    [Fact]
    public void UpdateModule_AnUnloadHeldThroughTypeDescriptor_NamesTheTypeInTheMessage_TheNote_AndTheRefusal()
    {
        // TASK-335: a window bound to a module type other than through INotifyPropertyChanged keeps the module loaded
        // through .NET's TypeDescriptor; say which type, and point its author at the binding rule.
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule(), pinContexts: true));
        loader.FindBoundTypesHolding = _ => ["Fixture.Point"];

        loader.UpdateModule(FixtureGuid, StageFixtureUpdate("2.0.0"), new object(), out _, out var message);

        var record = Assert.Single(loader.Modules);
        var cause = ErrorRecovery.BoundTypeCause(["Fixture.Point"]);
        Assert.Contains(cause, message);
        Assert.Contains(ErrorRecovery.HoldNote(record), record.Notes);
        Assert.Contains(cause, ErrorRecovery.HoldNote(record));
        Assert.Contains("INotifyPropertyChanged", ErrorRecovery.HoldNote(record)); // what its author can change
        Assert.DoesNotContain(ErrorRecovery.LeakNote, record.Notes);
        Assert.Contains(cause, ErrorRecovery.RefusalMessage(record));
    }

    [Fact]
    public void AnUnloadHeldByBothWpfClassesAndTypeDescriptor_NamesBoth()
    {
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule(), pinContexts: true));
        loader.FindWpfTypesHolding = _ => ["Fixture.InfoWindow"];
        loader.FindBoundTypesHolding = _ => ["Fixture.Point"];

        loader.ReloadModule(FixtureGuid, new object(), out _);

        var note = Assert.Single(Assert.Single(loader.Modules).Notes);
        Assert.Contains(ErrorRecovery.WpfClassCause(["Fixture.InfoWindow"]), note);
        Assert.Contains(ErrorRecovery.BoundTypeCause(["Fixture.Point"]), note);
    }

    [Fact]
    public void WpfClassCause_SaysClassOrClasses()
    {
        Assert.Contains("a class from its assemblies", ErrorRecovery.WpfClassCause(["A.W"]));
        Assert.Contains("classes from its assemblies", ErrorRecovery.WpfClassCause(["A.W", "A.V"]));
        Assert.Contains("(A.W, A.V)", ErrorRecovery.WpfClassCause(["A.W", "A.V"]));
    }

    [Fact]
    public void UpdateModule_AnUnloadHeldByNothingWpfKnows_KeepsTheGenericCause()
    {
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule(), pinContexts: true));
        loader.FindWpfTypesHolding = _ => [];

        loader.UpdateModule(FixtureGuid, StageFixtureUpdate("2.0.0"), new object(), out _, out var message);

        var record = Assert.Single(loader.Modules);
        Assert.DoesNotContain("WPF holds on to", message);
        Assert.Contains(ErrorRecovery.LeakNote, record.Notes);
    }

    [Fact]
    public void ReloadModule_BesideACopyAWpfClassHolds_WarnsWithTheCause_AndTheFreshCopyStartsClear()
    {
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule(), pinContexts: true));
        loader.FindWpfTypesHolding = _ => ["Fixture.InfoWindow"];

        loader.ReloadModule(FixtureGuid, new object(), out var warning);

        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Active, record.State); // the reload goes on beside the held copy (TASK-105 AC#8)
        Assert.Contains(ErrorRecovery.WpfClassCause(["Fixture.InfoWindow"]), warning);
        Assert.Empty(record.WpfClassesHoldingIt); // the cause belongs to the old copy; the load cleared it
    }

    [Fact]
    public void ReloadModule_AnUnloadThatFinishes_NeverReadsWpfsRegistry()
    {
        // The check touches the ALC, so it runs only once the wait has timed out: never on the path that collects.
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule()));
        var reads = 0;
        loader.FindWpfTypesHolding = _ => { reads++; return []; };

        loader.ReloadModule(FixtureGuid, new object(), out _);

        Assert.Equal(ModuleState.Active, Assert.Single(loader.Modules).State);
        Assert.Equal(0, reads);
    }

    // ---------------------------------------------------------------- TASK-303: Enable follows Retry's rule

    [Fact]
    public void Enable_AModuleWhoseDisableTimedOut_IsRefused_StaysDisabled_AndNamesReloadModules()
    {
        var store = new FakeDisabledModulesStore();
        var loader = LoadOne(FakeModuleActivator.ForRecords(_ => new NoOpModule(), pinContexts: true), store);
        loader.DisableModule(ModuleGuid);
        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Disabled, record.State);
        Assert.True(record.UnloadTimedOut);
        _activator!.Events.Clear();

        var report = loader.EnableModule(ModuleGuid, new object(), out var warning);

        Assert.Null(report);
        Assert.Equal(ModuleState.Disabled, record.State);
        Assert.True(record.IsDisabled);
        Assert.Contains(ModuleGuid, store.Load()); // refused before the disabled list changes
        Assert.Contains("Restart Revit", warning);
        // Reload Modules alone brings it back Disabled (it re-reads the disabled list): then Enable loads it (review I1).
        Assert.Contains("Modules › Reload all and then Enable", warning);
        Assert.DoesNotContain(_activator.Events, e => e.StartsWith("Create:", StringComparison.Ordinal));
    }

    [Fact]
    public void Enable_AModuleWhoseUpdateDidNotFinish_IsRefused_WithTheReason()
    {
        var store = new FakeDisabledModulesStore();
        var loader = LoadOne(new FakeModuleActivator(_ => new NoOpModule()), store);
        loader.DisableModule(ModuleGuid);
        var record = Assert.Single(loader.Modules);
        record.RestartRequiredReason = "Its update could not be undone yet. Restart Revit to finish restoring it.";

        loader.EnableModule(ModuleGuid, new object(), out var warning);

        Assert.Equal(ModuleState.Disabled, record.State);
        Assert.Contains(record.RestartRequiredReason, warning);
        Assert.Contains("was not enabled", warning);
    }

    [Fact]
    public void ReloadModules_AfterAnUnloadThatTimedOut_LoadsAFreshCopyBesideIt_AndKeepsTheLeakNote()
    {
        // TASK-303 AC#2, decided: a leaked ALC does not block Reload Modules. It is the explicit way to load a fresh copy
        // beside one, as a developer reload is (AC#8); a module that showed its own window never unloads (TASK-312).
        var loader = LoadOne(FakeModuleActivator.ForRecords(_ => new NoOpModule(), pinContexts: true));

        loader.ReloadAll(ModulesDir, new object());

        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Active, record.State);
        Assert.Contains(ErrorRecovery.LeakNote, record.Notes);
    }

    // ---------------------------------------------------------------- AC#8: an Active reload whose unload times out

    [Fact]
    public void ReloadModule_WhoseUnloadTimesOut_StillLoads_ButNotesTheLeak_WarnsAndKeepsTheOldCopy()
    {
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule(), pinContexts: true));
        var oldCopy = Assert.Single(loader.Modules).ShadowCopyPath;

        loader.ReloadModule(FixtureGuid, new object(), out var warning);

        var record = Assert.Single(loader.Modules);
        Assert.Equal(ModuleState.Active, record.State);
        Assert.False(record.UnloadTimedOut); // the new load is healthy; the leak is the previous copy's
        Assert.Contains("Restart Revit", warning);
        Assert.Contains(ErrorRecovery.LeakNote, record.Notes);
        Assert.True(Directory.Exists(oldCopy), "the leaked copy's files are never deleted under it");
        Assert.NotEqual(oldCopy, record.ShadowCopyPath);
    }

    [Fact]
    public void TwoLeaksOnOneRecord_TheFirstCollected_ARetryKeepsTheCopyTheSecondRunsFrom()
    {
        // TASK-311: one slot kept the oldest live ALC, so a second leak went untracked; once the first was collected,
        // HoldsLoadedCode went false and a retry deleted the shadow copy the second still runs (and lazily loads) from.
        var throwNext = false;
        var activator = FakeModuleActivator.ForRecords(_ => throwNext ? new ThrowingModule() : new NoOpModule(), pinContexts: true);
        var loader = InstallFixture(activator);
        var record = Assert.Single(loader.Modules);

        // The unload leaks the first ALC; the new load fails and its release leaks the second (TASK-207: no restart needed).
        throwNext = true;
        loader.ReloadModule(FixtureGuid, new object(), out _);
        Assert.Equal(ModuleState.Error, record.State);
        var secondCopy = record.ShadowCopyPath;
        Assert.True(Directory.Exists(secondCopy), "a leaked copy is kept");

        var first = activator.ReleasePinned(0);
        for (var i = 0; i < 10 && first.IsAlive; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        Assert.False(first.IsAlive, "the first leak should end once released");
        Assert.True(record.HoldsLoadedCode, "the second leak is still alive");

        throwNext = false;
        loader.ReloadModule(FixtureGuid, new object(), out _);

        Assert.Equal(ModuleState.Active, record.State);
        Assert.True(Directory.Exists(secondCopy), "the copy a live leaked ALC runs from is never deleted");
    }

    [Fact]
    public void ACleanUnloadAfterALeak_KeepsTrackingTheLeakedAlc()
    {
        // Direction Check (Task 1): after AC#8's reload the old ALC is still alive; a later clean unload of the new copy
        // must not drop it, or HoldsLoadedCode goes false and the folder could be swapped under the leaked code.
        var loader = InstallFixture(FakeModuleActivator.ForRecords(_ => new NoOpModule()));
        var record = Assert.Single(loader.Modules);
        var leakedAlc = new object();
        var leaked = new WeakReference(leakedAlc);
        record.TrackLeakedLoadContext(leaked);

        loader.DisableModule(FixtureGuid);

        Assert.Equal(ModuleState.Disabled, record.State);
        Assert.Contains(leaked, record.LeakedLoadContexts);
        Assert.True(record.HoldsLoadedCode);
        GC.KeepAlive(leakedAlc);
    }

    // ---------------------------------------------------------------- which records

    [Fact]
    public void ReloadModule_AModuleInErrorThatIsDisabled_IsNotReloaded()
    {
        // INT-02: the user's Disable wins. Unreachable today (every IsDisabled = true also sets Disabled, and nothing moves
        // a disabled record to Error): the filter is defence in depth, so the test sets the record by hand.
        var loader = LoadOne(new FakeModuleActivator(_ => new ThrowingModule()), expected: ModuleState.Error);
        loader.DisableModule(ModuleGuid);
        var record = Assert.Single(loader.Modules);
        record.TransitionTo(ModuleState.Error, "test: set by hand");
        _ribbon.Calls.Clear();

        Assert.Null(loader.ReloadModule(ModuleGuid, new object(), out _));

        Assert.Equal(ModuleState.Error, record.State);
        Assert.True(record.IsDisabled);
        Assert.Empty(_ribbon.Calls);
    }

    [Fact]
    public void ReloadModule_ADuplicateCopyInError_IsNotReloaded_TheOwnerIs()
    {
        // TASK-179: the copy shares the owner's GUID and is in Error for it; a reload by GUID is the owner's.
        var (owner, copy, _) = LoadOwnerAndCopy();
        Assert.Equal(ModuleState.Error, copy.State);

        loader().ReloadModule(ModuleGuid, new object(), out _);

        Assert.Equal(ModuleState.Error, copy.State);
        Assert.Equal(ModuleState.Active, owner.State);
        Assert.Equal(new[] { $"Hide:{ModuleId}:Active", $"Sync:{ModuleId}:Active" }, _ribbon.Calls);

        ModuleLoader loader() => _loader!;
    }
}
