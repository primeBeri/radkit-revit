using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using RadKit.Revit.Core.Config;
using RadKit.Revit.Core.Loader;
using Xunit;
using static RadKit.Revit.SDK.Tests.LoaderTestModules;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-178: a per-module marker is on disk while the module's OnLoad or OnRevitStartup runs, so one that survives a
/// start names a module that was running when Revit stopped. At the next start that module is kept out (in Error)
/// until it is tried again, unless the version that crashed has been replaced. Markers are per process: another
/// Revit of the same year loading the same module is not a crash.
/// </summary>
[Collection(AlcCollectionTestGroup.Name)]
public sealed class ModuleLoadMarkerTests : IDisposable
{
    private const string ModuleId = "rad.test.marker";
    private const int ThisProcess = 4242;
    private const int DeadProcess = 9191;
    private const int OtherLiveRevit = 7373;
    private static readonly Guid ModuleGuid = Guid.Parse("17800000-0000-0000-0000-000000000001");
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", "marker-" + Guid.NewGuid().ToString("N"));
    private ModuleLoader? _loader;
    private FakeModuleActivator? _activator;

    private string ModulesDir => Path.Combine(_tempRoot, "Modules");
    private string MarkersDir => Path.Combine(_tempRoot, "Loading");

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

    private ModuleLoadMarkers Markers() =>
        new(MarkersDir, processIsRunning: (pid, _) => pid is ThisProcess or OtherLiveRevit, processId: ThisProcess);

    private string MarkerPath(int pid, Guid? guid = null) => Path.Combine(MarkersDir, $"{guid ?? ModuleGuid:N}-{pid}");

    private void PlantMarker(int pid, string phase = "OnLoad", string version = "1.0.0", Guid? guid = null)
    {
        Directory.CreateDirectory(MarkersDir);
        File.WriteAllText(MarkerPath(pid, guid),
            $"phase: {phase}\nid: {ModuleId}\nversion: {version}\nwritten: {DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture)}\n");
    }

    // ------------------------------------------------------------------ the marker store

    [Fact]
    public void Enter_WritesThisProcessMarker_NamingThePhaseModuleAndVersion()
    {
        var markers = Markers();

        markers.Enter(ModuleGuid, ModuleLoadPhase.OnRevitStartup, ModuleId, "1.2.0");

        var text = File.ReadAllText(MarkerPath(ThisProcess));
        Assert.Contains("phase: OnRevitStartup", text);
        Assert.Contains($"id: {ModuleId}", text);
        Assert.Contains("version: 1.2.0", text);
        Assert.Empty(markers.ReadCrashed()); // this process is running
    }

    [Fact]
    public void Leave_RemovesThisProcessMarker_AndTheModulesDeadOnes_ButNotALiveRevitsOrAnotherModules()
    {
        var other = Guid.NewGuid();
        PlantMarker(DeadProcess);
        PlantMarker(OtherLiveRevit);
        PlantMarker(DeadProcess, guid: other);
        var markers = Markers();
        markers.Enter(ModuleGuid, ModuleLoadPhase.OnLoad, ModuleId, "1.0.0");

        markers.Leave(ModuleGuid, "1.0.0", returned: true);

        Assert.False(File.Exists(MarkerPath(ThisProcess)));
        Assert.False(File.Exists(MarkerPath(DeadProcess))); // the call returned: the old crash is no longer evidence
        Assert.True(File.Exists(MarkerPath(OtherLiveRevit)));
        Assert.True(File.Exists(MarkerPath(DeadProcess, other)));
    }

    [Fact]
    public void ReadCrashed_ReturnsOnlyMarkersWhoseProcessEnded()
    {
        PlantMarker(DeadProcess, phase: "OnRevitStartup", version: "2.0.0");
        PlantMarker(OtherLiveRevit);

        var crashed = Assert.Single(Markers().ReadCrashed());

        Assert.Equal(ModuleGuid, crashed.Guid);
        Assert.Equal(ModuleLoadPhase.OnRevitStartup, crashed.Phase);
        Assert.Equal(ModuleId, crashed.ModuleId);
        Assert.Equal("2.0.0", crashed.Version);
        Assert.Equal(MarkerPath(DeadProcess), crashed.Path);
    }

    [Fact]
    public void ReadCrashed_AnUnreadableMarker_StillCounts_AndAStrayFileDoesNot()
    {
        Directory.CreateDirectory(MarkersDir);
        File.WriteAllText(MarkerPath(DeadProcess), "\0\0 not a marker");
        File.WriteAllText(Path.Combine(MarkersDir, "readme.txt"), "x");

        var crashed = Assert.Single(Markers().ReadCrashed());

        Assert.Equal(ModuleGuid, crashed.Guid);
        Assert.Null(crashed.Phase);
        Assert.Null(crashed.Version);
    }

    [Fact]
    public void AMarkerRemovedWhileItIsBeingRead_IsNotACrash()
    {
        // Review M-1: another same-year Revit's call returned between the listing and the read; a missing file is
        // gone, not unreadable (which would keep the module out).
        PlantMarker(DeadProcess);
        var markers = new ModuleLoadMarkers(MarkersDir, processIsRunning: (_, _) =>
        {
            File.Delete(MarkerPath(DeadProcess));
            return false;
        }, processId: ThisProcess);

        Assert.Empty(markers.ReadCrashed());
    }

    [Fact]
    public void Leave_AfterACallThatThrew_RemovesOnlyThisProcessMarker()
    {
        // Review I-2: a call that threw proves nothing about the crash an ended process's marker records.
        PlantMarker(DeadProcess);
        var markers = Markers();
        markers.Enter(ModuleGuid, ModuleLoadPhase.OnLoad, ModuleId, "1.0.0");

        markers.Leave(ModuleGuid, "1.0.0", returned: false);

        Assert.False(File.Exists(MarkerPath(ThisProcess)));
        Assert.True(File.Exists(MarkerPath(DeadProcess)));
    }

    [Fact]
    public void Leave_AfterACallThatReturned_RemovesOnlyEndedMarkersForThatVersion_OrUnreadable()
    {
        // Review re-check: a newer version's call that returned says nothing about whether the older one crashes,
        // and a start-up rollback may restore it. An unreadable marker names no version, so any return clears it.
        PlantMarker(DeadProcess, version: "1.0.0");
        PlantMarker(DeadProcess + 1, version: "2.0.0");
        Directory.CreateDirectory(MarkersDir);
        File.WriteAllText(MarkerPath(DeadProcess + 2), "");
        PlantMarker(OtherLiveRevit, version: "2.0.0");

        Markers().Leave(ModuleGuid, "2.0.0", returned: true);

        Assert.True(File.Exists(MarkerPath(DeadProcess)));
        Assert.False(File.Exists(MarkerPath(DeadProcess + 1)));
        Assert.False(File.Exists(MarkerPath(DeadProcess + 2)));
        Assert.True(File.Exists(MarkerPath(OtherLiveRevit)));
    }

    [Fact]
    public void AMarkerFolderThatCannotBeWritten_NeverThrows()
    {
        Directory.CreateDirectory(_tempRoot);
        File.WriteAllText(MarkersDir, "a file where the folder should be");
        var markers = Markers();

        markers.Enter(ModuleGuid, ModuleLoadPhase.OnLoad, ModuleId, "1.0.0");
        markers.Leave(ModuleGuid, "1.0.0", returned: true);
        Assert.Empty(markers.ReadCrashed());
    }

    // ------------------------------------------------------------------ the loader

    [Fact]
    public void OnLoadAndOnRevitStartup_RunWithTheMarker_WhichIsGoneAfterEach()
    {
        bool? duringLoad = null, duringStartup = null;
        var loader = Load(_ => new ProbeModuleWithLoad(
            onLoad: () => duringLoad = File.Exists(MarkerPath(ThisProcess)),
            onStartup: () => duringStartup = File.Exists(MarkerPath(ThisProcess))));
        Assert.False(File.Exists(MarkerPath(ThisProcess)));

        loader.DispatchRevitStartup(new object());

        Assert.True(duringLoad);
        Assert.True(duringStartup);
        Assert.False(File.Exists(MarkerPath(ThisProcess)));
    }

    [Fact]
    public void AThrowingOnLoad_LeavesNoMarker_AndKeepsAnEndedProcesssMarker()
    {
        PlantMarker(DeadProcess, version: "0.9.0");

        Load(_ => new ThrowingModule(), expected: ModuleState.Error);

        Assert.False(File.Exists(MarkerPath(ThisProcess)));
        Assert.True(File.Exists(MarkerPath(DeadProcess)));
    }

    [Fact]
    public void EnableAndReloadModule_RunTheModuleInsideItsMarker()
    {
        // Review M-6: the two other OnRevitStartup sites, EnableModule and FinishReload (ReloadModule, UpdateModule).
        var seen = new List<string>();
        var loader = Load(_ => new ProbeModuleWithLoad(
            onLoad: () => seen.Add($"load {File.Exists(MarkerPath(ThisProcess))}"),
            onStartup: () => seen.Add($"startup {File.Exists(MarkerPath(ThisProcess))}")),
            expected: ModuleState.Disabled, store: new FakeDisabledModulesStore(ModuleGuid));

        loader.EnableModule(ModuleGuid, new object());
        loader.ReloadModule(ModuleGuid, new object());

        Assert.Equal(new[] { "load True", "startup True", "load True", "startup True" }, seen);
        Assert.False(File.Exists(MarkerPath(ThisProcess)));
    }

    [Fact]
    public void AtStart_ADeadMarkerForTheInstalledVersion_KeepsTheModuleOut_NamingIt()
    {
        PlantMarker(DeadProcess, phase: "OnRevitStartup");

        var loader = Load(_ => new NoOpModule(), expected: ModuleState.Error);

        var record = Assert.Single(loader.Modules);
        Assert.Contains("OnRevitStartup", record.ErrorMessage);
        Assert.Contains(MarkerPath(DeadProcess), record.ErrorMessage);
        Assert.Empty(_activator!.Events); // never activated: the crash cannot repeat
        Assert.Equal(ModuleGuid, Assert.Single(loader.KeptOutAfterCrash).Guid);
        Assert.True(File.Exists(MarkerPath(DeadProcess))); // kept until it is tried again
    }

    [Fact]
    public void AtStart_AnUnreadableMarker_KeepsTheModuleOut()
    {
        Directory.CreateDirectory(MarkersDir);
        File.WriteAllText(MarkerPath(DeadProcess), "");

        var loader = Load(_ => new NoOpModule(), expected: ModuleState.Error);

        Assert.Contains("while it was loading", Assert.Single(loader.Modules).ErrorMessage);
    }

    [Fact]
    public void AtStart_TwoDeadMarkers_EitherForTheInstalledVersion_KeepsItOut()
    {
        // Review M-4: whichever the folder lists first.
        PlantMarker(DeadProcess, version: "0.9.0");
        PlantMarker(DeadProcess + 1, version: "1.0.0");

        var loader = Load(_ => new NoOpModule(), expected: ModuleState.Error);

        Assert.Equal(MarkerPath(DeadProcess + 1), Assert.Single(loader.KeptOutAfterCrash).Path);
    }

    [Fact]
    public void AStartThatFoundNoModulesFolder_StillNeverReadsTheMarkersAtALaterReload()
    {
        // Review M-3: the modules folder (on a share) was missing at start; Reload Modules is the user's retry.
        PlantMarker(DeadProcess);
        _activator = new FakeModuleActivator(_ => new NoOpModule());
        _loader = new ModuleLoader(_activator, new FakeDisabledModulesStore(), ribbonSync: new FakeModuleRibbonSync(),
            loadMarkers: Markers());
        _loader.LoadAllWithoutStartup(ModulesDir, new object(), new CoreConfig { ModulesDirectory = ModulesDir });
        WriteValidModule(ModulesDir, "marker-module", ModuleGuid.ToString(), ModuleId);

        _loader.ReloadAll(ModulesDir, new object());

        Assert.Equal(ModuleState.Active, Assert.Single(_loader.Modules).State);
        Assert.Empty(_loader.KeptOutAfterCrash);
    }

    [Fact]
    public void AtStart_ADeadMarkerForAnotherVersion_DoesNotKeepItOut_AndStaysAsThatVersionsEvidence()
    {
        // A staged update replaced the version that crashed: the new one gets its chance (and may be the fix). Its
        // return says nothing about 0.9.0, which a rollback or a downgrade could bring back.
        PlantMarker(DeadProcess, version: "0.9.0");

        var loader = Load(_ => new NoOpModule());
        loader.DispatchRevitStartup(new object());

        Assert.Empty(loader.KeptOutAfterCrash);
        Assert.True(File.Exists(MarkerPath(DeadProcess)));
    }

    [Fact]
    public void AtStart_AnotherLiveRevitsMarker_IsNotACrash()
    {
        PlantMarker(OtherLiveRevit);

        var loader = Load(_ => new NoOpModule());

        Assert.Empty(loader.KeptOutAfterCrash);
        Assert.True(File.Exists(MarkerPath(OtherLiveRevit)));
    }

    [Fact]
    public void ReloadModules_AfterItWasKeptOut_TriesItAgain_AndClearsTheMarker()
    {
        PlantMarker(DeadProcess);
        var loader = Load(_ => new NoOpModule(), expected: ModuleState.Error);

        loader.ReloadAll(ModulesDir, new object());

        Assert.Equal(ModuleState.Active, Assert.Single(loader.Modules).State);
        Assert.False(File.Exists(MarkerPath(DeadProcess)));
        Assert.Empty(loader.KeptOutAfterCrash);
    }

    [Fact]
    public void TheStartupNotice_NamesEachModuleItsPhaseAndHowToTryAgain()
    {
        var lines = CrashMarkerReport.Lines(new[]
        {
            new ModuleLoadMarker(ModuleGuid, ModuleLoadPhase.OnLoad, "alpha-module", "1.0.0", @"C:\x\Loading\a-1"),
            new ModuleLoadMarker(Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002"), null, null, null, @"C:\x\Loading\b-2"),
        });

        Assert.Equal(new[]
        {
            "alpha-module 1.0.0: Revit stopped while its OnLoad was running, so it was not loaded (crash marker: C:\\x\\Loading\\a-1).",
            "Module bbbbbbbb-0000-0000-0000-000000000002: Revit stopped while it was loading, so it was not loaded (crash marker: C:\\x\\Loading\\b-2).",
            "Use Modules › Reload all (RAD·kit tab, Core panel) to try again; until then it stays unloaded at every start.",
        }, lines);
    }

    private ModuleLoader Load(Func<string, IRadKitModule> module, ModuleState expected = ModuleState.Active,
        IDisabledModulesStore? store = null)
    {
        WriteValidModule(ModulesDir, "marker-module", ModuleGuid.ToString(), ModuleId);
        _activator = new FakeModuleActivator(module);
        _loader = new ModuleLoader(_activator, store ?? new FakeDisabledModulesStore(), ribbonSync: new FakeModuleRibbonSync(),
            loadMarkers: Markers());
        _loader.LoadAllWithoutStartup(ModulesDir, new object(), new CoreConfig { ModulesDirectory = ModulesDir });
        var record = Assert.Single(_loader.Modules);
        Assert.True(record.State == expected, $"expected {expected}, got {record.State}: {record.ErrorMessage}");
        return _loader;
    }

    /// <summary>A module that runs a probe from both OnLoad and OnRevitStartup.</summary>
    private sealed class ProbeModuleWithLoad(Action onLoad, Action onStartup) : IRadKitModule
    {
        public void OnLoad(IRadKitServiceProvider services) => onLoad();
        public void OnRevitStartup(object application) => onStartup();
        public void OnUnload() { }
    }
}
