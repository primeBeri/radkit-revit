using System;
using System.Collections.Generic;
using System.IO;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Ribbon;
using RadKit.Revit.SDK.Config;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Fake activator that returns in-memory modules instead of loading a real assembly. The
/// supplied factory maps a module record to the <see cref="IRadKitModule"/> to return, letting a
/// test choose a no-op, an OnLoad-thrower, or a startup-thrower per module (and per version).
/// </summary>
internal sealed class FakeModuleActivator : IModuleActivator
{
    private readonly Func<ModuleRecordState, IRadKitModule> _factory;
    private readonly List<ModuleLoadContext>? _pinned;

    /// <summary>Chooses the module by manifest id.</summary>
    public FakeModuleActivator(Func<string, IRadKitModule> factory)
        : this(record => factory(record.Manifest!.Id), pinContexts: false) { }

    private FakeModuleActivator(Func<ModuleRecordState, IRadKitModule> factory, bool pinContexts)
    {
        _factory = factory;
        _pinned = pinContexts ? new List<ModuleLoadContext>() : null;
    }

    /// <summary>
    /// Chooses the module from the whole record (e.g. by <c>Manifest.Version</c>). With
    /// <paramref name="pinContexts"/>, the activator keeps a strong reference to every ALC it
    /// creates, so an unload can never collect it — the bounded GC wait then times out, the way a
    /// leaking module's would.
    /// </summary>
    public static FakeModuleActivator ForRecords(
        Func<ModuleRecordState, IRadKitModule> factory, bool pinContexts = false)
        => new(factory, pinContexts);

    /// <summary>
    /// Lets go of the <paramref name="index"/>th pinned ALC (creation order), so a GC can collect it once it is unloaded:
    /// a leak that ends while another is still alive (TASK-311). Returns a weak reference to it.
    /// </summary>
    public WeakReference ReleasePinned(int index)
    {
        var released = new WeakReference(_pinned![index]);
        _pinned[index] = null!;
        return released;
    }

    /// <summary>
    /// Every shadow copy the loader activated from. A failed load's copy is overwritten on the
    /// record by the next load, so a test that reloads must delete these itself.
    /// </summary>
    public List<string> ShadowCopies { get; } = new();

    /// <summary>
    /// Each ALC's life, in order: "Create:{version}" when the loader activates a version and
    /// "Unload:{version}" when that ALC's unload is initiated (TASK-163: the failed version is released first).
    /// </summary>
    public List<string> Events { get; } = new();

    public (ModuleLoadContext LoadContext, IRadKitModule Module) CreateModule(ModuleRecordState record)
    {
        // Construct a throwaway collectible ALC from the shadow-copy directory. There is no
        // .deps.json there, which is safe at construction (cf. ModuleLoadContextTests); it is
        // never used to load an assembly because we supply the module directly.
        ShadowCopies.Add(record.ShadowCopyPath);
        var loadContext = new ModuleLoadContext(record.ShadowCopyPath);
        _pinned?.Add(loadContext);
        var version = record.Manifest!.Version;
        var events = Events; // the handler holds the list, never this activator or the record
        events.Add($"Create:{version}");
        loadContext.Unloading += _ => events.Add($"Unload:{version}");
        return (loadContext, _factory(record));
    }
}

/// <summary>
/// In-memory <see cref="IDisabledModulesStore"/> — supplies a fixed disabled set and records
/// saves, so the disabled branches are testable without the real per-user file (TASK-043).
/// </summary>
internal sealed class FakeDisabledModulesStore : IDisabledModulesStore
{
    private readonly HashSet<Guid> _guids;

    public FakeDisabledModulesStore(params Guid[] disabled) => _guids = new HashSet<Guid>(disabled);

    public HashSet<Guid> Load() => new(_guids);

    public bool Change(Action<HashSet<Guid>> change)
    {
        change(_guids);
        return true;
    }
}

/// <summary>
/// Recording <see cref="IModuleRibbonSync"/> (TASK-161): stands in for the RibbonBuilder statics,
/// which cannot run outside Revit, and records each call as "Verb:moduleId:state" in order. The
/// record's state at the call pins the order against the loader's own state changes: panels are
/// hidden while the module is still Active (before the unload), and synced only once it is Active
/// again. Unregistering does not change the state, so it is not pinned here.
/// <para>
/// Like <c>ModuleRibbonState.Materialised</c> (TASK-192) it keeps, per module folder, the ribbon the panels were
/// built from: set by <see cref="MarkBuilt"/> (start-up's <c>BuildAll</c>, which is not on the seam) and by each
/// sync that returns. <see cref="Synced"/> records what each sync diffed: the built ribbon (null: nothing built)
/// against the declared one.
/// </para>
/// </summary>
internal sealed class FakeModuleRibbonSync : IModuleRibbonSync
{
    private readonly Dictionary<string, List<RibbonConfig>> _built = new(StringComparer.OrdinalIgnoreCase);

    public List<string> Calls { get; } = new();

    /// <summary>Each SyncRibbon call's (built, declared) ribbons, in order.</summary>
    public List<(List<RibbonConfig>? Built, List<RibbonConfig> Declared)> Synced { get; } = new();

    /// <summary>Makes <see cref="SyncRibbon"/> throw, as the AdWindows bridge can.</summary>
    public bool ThrowOnSync { get; set; }

    /// <summary>Makes <see cref="SyncRibbon"/> throw for these module ids only (TASK-308).</summary>
    public HashSet<string> ThrowOnSyncFor { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Makes <see cref="SyncRibbon"/> throw for the records this picks, e.g. one version (TASK-329).</summary>
    public Func<ModuleRecordState, bool>? ThrowOnSyncWhen { get; set; }

    /// <summary>When set, <see cref="SyncRibbon"/> reports one item of this tier.</summary>
    public RibbonSyncTier? SyncTier { get; set; }

    /// <summary>Makes <see cref="HidePanels"/> throw.</summary>
    public bool ThrowOnHide { get; set; }

    /// <summary>Records the record's ribbon as built, as start-up's <c>BuildAll</c> does.</summary>
    /// <returns>The ribbon recorded as built, for the test to assert each sync's baseline against.</returns>
    public List<RibbonConfig> MarkBuilt(ModuleRecordState record) => _built[record.DirectoryPath] = record.Manifest!.Ribbon;

    public void HidePanels(ModuleRecordState record)
    {
        Calls.Add($"Hide:{record.Manifest?.Id}:{record.State}");
        if (ThrowOnHide)
            throw new InvalidOperationException("Simulated ribbon failure.");
    }

    public RibbonSyncReport SyncRibbon(ModuleRecordState record, object revitApplication)
    {
        Calls.Add($"Sync:{record.Manifest!.Id}:{record.State}");
        Synced.Add((_built.GetValueOrDefault(record.DirectoryPath), record.Manifest.Ribbon));
        if (ThrowOnSync || ThrowOnSyncFor.Contains(record.Manifest.Id) || ThrowOnSyncWhen?.Invoke(record) == true)
            throw new InvalidOperationException("Simulated ribbon failure.");
        _built[record.DirectoryPath] = record.Manifest.Ribbon;
        var report = new RibbonSyncReport(record.Manifest.Id);
        if (SyncTier is { } tier)
            report.Add(tier, "Fixture Panel", string.Empty, "left out until a restart");
        return report;
    }
}

/// <summary>In-memory module whose OnLoad throws — drives the LOAD-04 error path.</summary>
internal sealed class ThrowingModule : IRadKitModule
{
    public int UnloadCount { get; private set; }
    public void OnLoad(IRadKitServiceProvider services)
        => throw new InvalidOperationException("Simulated OnLoad failure.");
    public void OnRevitStartup(object application) { }
    public void OnRevitShutdown(object application) { }
    public void OnUnload() => UnloadCount++;
}

/// <summary>
/// In-memory module that loads cleanly but throws from OnRevitStartup — drives the LOAD-04
/// error path for the startup-dispatch phase (DispatchRevitStartup).
/// </summary>
internal sealed class StartupThrowingModule : IRadKitModule
{
    public int UnloadCount { get; private set; }
    public void OnLoad(IRadKitServiceProvider services) { }
    public void OnRevitStartup(object application)
        => throw new InvalidOperationException("Simulated OnRevitStartup failure.");
    public void OnRevitShutdown(object application) { }
    public void OnUnload() => UnloadCount++;
}

/// <summary>In-memory module that runs a probe from OnRevitStartup (TASK-163: what the disk holds at that moment).</summary>
internal sealed class ProbeModule(Action onStartup) : IRadKitModule
{
    public void OnLoad(IRadKitServiceProvider services) { }
    public void OnRevitStartup(object application) => onStartup();
    public void OnRevitShutdown(object application) { }
    public void OnUnload() { }
}

/// <summary>
/// TASK-185: a module that implements only the required hook, <c>OnLoad</c>; the other three are the
/// interface's empty defaults.
/// </summary>
internal sealed class OnLoadOnlyModule : IRadKitModule
{
    public int LoadCount { get; private set; }
    public void OnLoad(IRadKitServiceProvider services) => LoadCount++;
}

/// <summary>In-memory module that hands its <c>OnLoad</c> service provider to a probe (TASK-185: services resolve in OnLoad).</summary>
internal sealed class ServiceProbeModule(Action<IRadKitServiceProvider> onLoad) : IRadKitModule
{
    public void OnLoad(IRadKitServiceProvider services) => onLoad(services);
}

/// <summary>
/// Load markers that write nothing; armed, <see cref="Leave"/> throws, as a marker file the disk refuses could. A throw there
/// escapes <c>LoadModule</c>'s guarded steps after the module's ALC exists, its manifest intact (TASK-308).
/// </summary>
internal sealed class ArmableLoadMarkers : IModuleLoadMarkers
{
    public bool ThrowOnLeave { get; set; }
    /// <summary>When set, only this module's <see cref="Leave"/> throws.</summary>
    public Guid? OnlyFor { get; set; }
    public void Enter(Guid guid, ModuleLoadPhase phase, string moduleId, string version) { }
    public void Leave(Guid guid, string version, bool returned)
    {
        if (ThrowOnLeave && (OnlyFor is null || OnlyFor == guid))
            throw new IOException("Simulated marker failure.");
    }
    public IReadOnlyList<ModuleLoadMarker> ReadCrashed() => [];
}

/// <summary>In-memory module that loads cleanly and counts its OnRevitStartup and OnUnload calls.</summary>
internal sealed class NoOpModule : IRadKitModule
{
    public int StartupCount { get; private set; }
    public int UnloadCount { get; private set; }
    public void OnLoad(IRadKitServiceProvider services) { }
    public void OnRevitStartup(object application) => StartupCount++;
    public void OnRevitShutdown(object application) { }
    public void OnUnload() => UnloadCount++;
}

/// <summary>Temp module directories and their clean-up, shared by the loader test classes.</summary>
internal static class LoaderTestModules
{
    /// <summary>
    /// Writes a temp module directory with a syntactically valid, validation-passing module.huml.
    /// The assembly is a bare filename (never loaded — the fake activator supplies the module).
    /// Compatibility fields are parameterisable for the TASK-079/062 gate tests; the defaults
    /// pass the gate (min-core 0.9.0 = the current central Version; min-revit omitted). Pass an
    /// empty <paramref name="minCoreVersion"/> to omit the field.
    /// </summary>
    public static void WriteValidModule(
        string root, string dirName, string guid, string id,
        string minCoreVersion = "0.9.0", int? minRevitVersion = null, int? maxRevitVersion = null,
        string assembly = "fake.dll", string version = "1.0.0")
    {
        var dir = Path.Combine(root, dirName);
        Directory.CreateDirectory(dir);
        File.WriteAllText(
            Path.Combine(dir, "module.huml"),
            "%HUML v0.2.0\n" +
            $"guid: \"{guid}\"\n" +
            $"id: \"{id}\"\n" +
            "name: \"Test Module\"\n" +
            $"version: \"{version}\"\n" +
            "status: \"development\"\n" +
            "author: \"Test\"\n" +
            (minCoreVersion.Length > 0 ? $"min-core-version: \"{minCoreVersion}\"\n" : "") +
            (minRevitVersion is int min ? $"min-revit-version: {min}\n" : "") +
            (maxRevitVersion is int max ? $"max-revit-version: {max}\n" : "") +
            $"assembly: \"{assembly}\"\n" +
            $"entry-type: \"Test.{dirName}.Entry\"\n");
    }

    /// <summary>
    /// Unregisters each module's (throwaway) ALC from the AppDomain-backed <see cref="CommandRegistry"/>
    /// and unloads it, deletes each shadow copy, then deletes the temp directory — so static registry
    /// state, collectible ALCs, and shadow-copy debris do not leak between tests. Best-effort
    /// throughout. The shadow-copy delete matters since MV-03 (TASK-081): production CleanStale is
    /// year-scoped now, so nothing else ever sweeps the copies these tests write to the REAL
    /// %TEMP% shadow roots — without this, every suite run leaks a set of rad.test.* directories.
    /// </summary>
    public static void CleanUp(ModuleLoader loader, string tempRoot)
    {
        foreach (var record in loader.SnapshotModules())
        {
            if (record.Manifest is not null)
                try { CommandRegistry.UnregisterModule(record.Manifest.Guid); } catch { /* best-effort */ }
            try { record.LoadContext?.Unload(); } catch { /* best-effort */ }
            ShadowCopyHelper.TryDeleteCopy(record.ShadowCopyPath);
        }
        try { Directory.Delete(tempRoot, recursive: true); } catch { /* best-effort */ }
    }
}
