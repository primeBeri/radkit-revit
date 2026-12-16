using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using RadKit.Revit.Core.Config;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Ribbon;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-122: a module's collectible ALC must actually be collected when it is unloaded. Uses a REAL
/// compiled module (HappyFixtureModule, staged into Fixtures\ by the csproj) loaded into a real
/// <see cref="ModuleLoadContext"/> — fakes cannot reproduce either root cause:
/// (1) a reference to the module kept live in <c>UnloadModule</c>'s own frame across its GC wait, and
/// (2) WPF's process-wide assembly caches holding the module assembly once XAML has been parsed.
/// </summary>
[Collection(AlcCollectionTestGroup.Name)]
public sealed class ModuleUnloadCollectionTests : IDisposable
{
    private static readonly Guid HappyGuid = Guid.Parse("a0260000-0000-0000-0000-000000000001");
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", "unload-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        CommandRegistry.UnregisterModule(HappyGuid);
        try { Directory.Delete(_tempRoot, recursive: true); } catch { /* shadow copy may still be locked by a pinned ALC */ }
    }

    // ---------------------------------------------------------------- (1) the loader's own wait

    [Fact]
    public void UnloadModule_AfterTheModuleSavedAndReadItsSettings_CollectsTheAlc()
    {
        // TASK-086 AC#4: settings of the module's own types (an enum, a list, a nested class) pass through Core's
        // settings store, which must keep no reference to them, Huml.Net's static caches included.
        var dataRoot = Path.Combine(_tempRoot, "data");
        var loader = new ModuleLoader { ModuleDataRoot = dataRoot };
        var record = LoadHappyFixture(loader, "use-settings");
        CommandRegistry.UnregisterModule(HappyGuid);

        var settingsFile = Path.Combine(dataRoot, record.Manifest!.Id, "settings.huml");
        Assert.True(File.Exists(settingsFile), "the fixture's OnLoad should have saved its settings");
        Assert.Contains("north wing", File.ReadAllText(settingsFile), StringComparison.OrdinalIgnoreCase);

        var alcRef = WeakRefToAlc(record);
        loader.UnloadModule(record);

        Assert.False(alcRef.IsAlive,
            "A module that used GetSettings/SaveSettings did not collect: something in the settings path keeps one " +
            "of its types (Huml.Net's static caches hold any type passed to HumlSerializer; see SettingsTree).");
    }

    [Fact]
    public void UnloadModule_CollectsTheAlc_WithinTheLoadersOwnWait()
    {
        var loader = new ModuleLoader();
        var record = LoadHappyFixture(loader);
        CommandRegistry.UnregisterModule(HappyGuid); // production callers unregister before unloading

        var alcRef = WeakRefToAlc(record);
        loader.UnloadModule(record);

        // No extra GC here: the loader's WaitForUnload must have finished the job by itself.
        Assert.False(alcRef.IsAlive,
            "UnloadModule returned but the module ALC is still alive — something in the unload path " +
            "(e.g. a reference to the module kept live in UnloadModule's own frame) pins it during WaitForUnload.");
        Assert.Equal(ModuleState.Unloaded, record.State);
    }

    [StaFact]
    public void UnloadModule_AfterXamlParsedWhileLoaded_CollectsTheAlc_WithinTheLoadersOwnWait()
    {
        var loader = new ModuleLoader();
        var record = LoadHappyFixture(loader);
        CommandRegistry.UnregisterModule(HappyGuid);
        CacheEveryLoadedAssemblyInWpf();

        var alcRef = WeakRefToAlc(record);
        loader.UnloadModule(record);

        Assert.False(alcRef.IsAlive,
            "XAML was parsed while the module was loaded (as Revit's UI always does) and the loader's own " +
            "wait did not collect the ALC — a WPF cache the scrubber misses, or a non-static root.");
        Assert.Equal(ModuleState.Unloaded, record.State);
    }

    // ---------------------------------------------------------------- TASK-124: check before unloading

    [Fact]
    public void UpdateModule_IncompatibleStagedUpdate_IsRejectedBeforeAnyUnload()
    {
        var loader = new ModuleLoader();
        var record = LoadHappyFixture(loader);
        var originalAlc = WeakRefToAlc(record);

        // Stage an incompatible update straight into the staging area (as an older Core might have).
        var stagingRoot = Path.Combine(_tempRoot, "staging");
        var staged = Path.Combine(stagingRoot, HappyGuid.ToString("D"));
        Directory.CreateDirectory(staged);
        foreach (var file in Directory.EnumerateFiles(FixtureDir))
            File.Copy(file, Path.Combine(staged, Path.GetFileName(file)));
        var huml = Path.Combine(staged, "module.huml");
        File.WriteAllText(huml, File.ReadAllText(huml).Replace("min-core-version: \"0.9.0\"", "min-core-version: \"9.0.0\""));
        var staging = new RadKit.Revit.Core.Updates.UpdateStaging(stagingRoot, runningRevitYear: null,
            RadKit.Revit.Core.Versioning.CoreVersionInfo.Current);

        // The rejection must happen before RibbonBuilder / unload — so this path is headless-safe.
        loader.UpdateModule(HappyGuid, staging, new object(), out var outcome, out var message);

        Assert.Equal(ModuleLoader.ModuleUpdateOutcome.NotApplied, outcome);
        Assert.Contains("requires RAD·kit Core 9.0.0", message);
        Assert.Equal(ModuleState.Active, record.State);
        Assert.True(originalAlc.IsAlive && ReferenceEquals(originalAlc.Target, record.LoadContext),
            "the installed module must never have been unloaded");
    }

    // ---------------------------------------------------------------- (2) WPF assembly caches

    [StaFact]
    public void XamlParsedWhileLoaded_PinsTheAlc_UntilWpfCachesAreReleased()
    {
        var alcRef = LoadParseXamlThenUnload(_tempRoot, scrub: false);
        Assert.True(GcUntilCollected(alcRef) is false,
            "Canary: WPF no longer pins a collectible assembly after a XAML parse. If this fails after a " +
            ".NET/WPF update, the WpfAssemblyCacheScrubber may no longer be needed — re-check TASK-122.");
    }

    [StaFact]
    public void WpfAssemblyCacheScrubber_ReleasesXamlPinnedAssembly()
    {
        var alcRef = LoadParseXamlThenUnload(_tempRoot, scrub: true);
        Assert.True(GcUntilCollected(alcRef),
            "The ALC stayed alive after WpfAssemblyCacheScrubber.Release — a WPF cache still holds the assembly.");
    }

    // ---------------------------------------------------------------- (3) WPF's binding engine (TASK-327)

    // A module view model that reports its own changes, bound through a text or a number property: the binding engine
    // caches an accessor for the view model's type, which WpfAssemblyCacheScrubber removes (owner decision (b)).
    public static TheoryData<string, string, System.Windows.Data.BindingMode> SupportedBindings => new()
    {
        { "Status", "Ready", System.Windows.Data.BindingMode.OneWay },
        { "Status", "Ready", System.Windows.Data.BindingMode.OneTime },
        { "Count", "3", System.Windows.Data.BindingMode.OneWay },
        { "Count", "3", System.Windows.Data.BindingMode.OneTime },
    };

    [StaTheory]
    [MemberData(nameof(SupportedBindings))]
    public void BoundToAModuleViewModel_PinsTheAlc_WithoutTheRelease(string path, string shown, System.Windows.Data.BindingMode mode)
    {
        var alcRef = LoadBindThenUnload(_tempRoot, path, shown, mode, release: false);
        Assert.True(GcUntilCollected(alcRef) is false,
            "Canary: WPF's binding engine no longer pins a module view model a binding used as its source. If this fails " +
            "after a .NET/WPF update, the binding-engine part of WpfAssemblyCacheScrubber may no longer be needed: re-check " +
            "TASK-325 and TASK-327.");
    }

    [StaTheory]
    [MemberData(nameof(SupportedBindings))]
    public void WpfAssemblyCacheScrubber_ReleasesAModuleViewModelABindingUsed(string path, string shown, System.Windows.Data.BindingMode mode)
    {
        var alcRef = LoadBindThenUnload(_tempRoot, path, shown, mode, release: true);
        Assert.True(GcUntilCollected(alcRef),
            $"The ALC stayed alive after WpfAssemblyCacheScrubber.Release: a cache of WPF's binding engine still holds the " +
            $"module view model bound through '{path}' (TASK-327). wpf.md allows exactly this binding.");
    }

    /// <summary>
    /// The private WPF fields the binding-engine release reads (TASK-327). If a .NET update renames one, the release logs a
    /// warning and frees nothing, and module windows that bind would keep their module loaded again.
    /// </summary>
    [Fact]
    public void TheBindingEngineFieldsTheReleaseReads_StillExist()
    {
        const System.Reflection.BindingFlags instance = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        const System.Reflection.BindingFlags shared = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
        var engine = typeof(System.Windows.Data.Binding).Assembly.GetType("MS.Internal.Data.DataBindEngine");
        Assert.True(engine is not null, "WPF no longer has MS.Internal.Data.DataBindEngine: update WpfAssemblyCacheScrubber.ReleaseFromBindingEngine (TASK-327).");
        var accessorTable = engine.GetField("_accessorTable", instance);
        foreach (var (field, name) in new[]
                 {
                     (engine.GetField("_currentEngine", shared), "DataBindEngine._currentEngine"),
                     (accessorTable, "DataBindEngine._accessorTable"),
                     (accessorTable?.FieldType.GetField("_table", instance), "AccessorTable._table"),
                     (engine.GetField("_valueConverterTable", instance), "DataBindEngine._valueConverterTable"),
                 })
        {
            Assert.True(field is not null,
                $"WPF's {name} is gone: update WpfAssemblyCacheScrubber.ReleaseFromBindingEngine, or a module window that " +
                "binds to its view model keeps the module loaded again (TASK-327).");
        }
    }

    /// <summary>
    /// The limit of option (b): a binding through a property of a module enum type also goes through .NET's
    /// <c>TypeDescriptor</c>, whose type tables keep the enum, so the module stays loaded even after the release. wpf.md
    /// forbids it. If this starts failing, that holder is gone, and the guidance can allow module-type properties.
    /// </summary>
    [StaFact]
    public void BoundThroughAModuleEnumProperty_StillPinsTheAlc_AfterTheRelease()
    {
        var alcRef = LoadBindThenUnload(_tempRoot, "Units", "Metres", System.Windows.Data.BindingMode.OneWay, release: true);
        Assert.True(GcUntilCollected(alcRef) is false,
            "A binding through a module enum property no longer pins the module after WpfAssemblyCacheScrubber.Release. " +
            "wpf.md's 'no module-type properties' rule (TASK-327) may be relaxable: re-check and update the guidance.");
    }

    /// <summary>
    /// The other limit of option (b): a source that does not implement <c>INotifyPropertyChanged</c> is read through
    /// .NET's <c>TypeDescriptor</c>, whose caches keep its type, so the module stays loaded after the release, even through
    /// a number property. wpf.md forbids it.
    /// </summary>
    [StaFact]
    public void BoundToAModuleObjectWithoutPropertyChanged_StillPinsTheAlc_AfterTheRelease()
    {
        var alcRef = LoadBindThenUnload(_tempRoot, "X", "0", System.Windows.Data.BindingMode.OneWay, release: true, typeName: "FixturePoint");
        Assert.True(GcUntilCollected(alcRef) is false,
            "A binding to a module object without INotifyPropertyChanged no longer pins the module after the release. " +
            "wpf.md's rule (TASK-327) may be relaxable: re-check and update the guidance.");
    }

    /// <summary>
    /// TASK-335: what pins the two cases above is .NET's TypeDescriptor, so an unload that times out can name the type
    /// it holds: the non-INPC class, or the enum whose converter the binding looked up.
    /// </summary>
    [StaTheory]
    [InlineData("X", "0", "FixturePoint", "RadKit.Fixtures.HappyFixtureModule.FixturePoint")]
    [InlineData("Units", "Metres", "FixtureViewModel", "RadKit.Fixtures.HappyFixtureModule.FixtureUnits")]
    public void ABindingThatPinsTheAlc_TypeDescriptorIsNamedAsItsHolder(string path, string shown, string typeName, string held)
    {
        var alcRef = LoadBindThenUnload(_tempRoot, path, shown, System.Windows.Data.BindingMode.OneWay, release: true, typeName);
        Assert.False(GcUntilCollected(alcRef), "the binding no longer pins the module: see the two tests above");

        Assert.Contains(held, TypeDescriptorTypesOf(alcRef));
    }

    /// <summary>TASK-335: a module object shown as content is held the same way, and named.</summary>
    [StaFact]
    public void AModuleViewModelShownAsContent_TypeDescriptorIsNamedAsItsHolder()
    {
        var alcRef = LoadShowThenUnload(_tempRoot, asContent: true);
        Assert.False(GcUntilCollected(alcRef), "content no longer pins the module: see AModuleViewModelShownAsContent_StillPinsTheAlc");

        Assert.Contains("RadKit.Fixtures.HappyFixtureModule.FixtureViewModel", TypeDescriptorTypesOf(alcRef));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static IReadOnlyList<string> TypeDescriptorTypesOf(WeakReference alcRef)
        => TypeDescriptorPins.FindModuleTypes(((AssemblyLoadContext)alcRef.Target!).Assemblies.ToList());

    /// <summary>The baseline for the content test below: a shown window displaying a module view model's text, bound, collects.</summary>
    [StaFact]
    public void AShownWindowBoundToAModuleViewModel_CollectsAfterTheRelease()
    {
        var alcRef = LoadShowThenUnload(_tempRoot, asContent: false);
        Assert.True(GcUntilCollected(alcRef),
            "A shown and closed window whose text was bound to a module view model stayed alive after the release (TASK-327).");
    }

    /// <summary>
    /// A module object shown as a ContentControl's content: WPF picks its template through <c>TypeDescriptor</c>, which
    /// keeps the type, so the module stays loaded after the release even though it implements INotifyPropertyChanged.
    /// wpf.md forbids it; items without DisplayMemberPath and a DataGrid's generated columns do the same.
    /// </summary>
    [StaFact]
    public void AModuleViewModelShownAsContent_StillPinsTheAlc_AfterTheRelease()
    {
        var alcRef = LoadShowThenUnload(_tempRoot, asContent: true);
        Assert.True(GcUntilCollected(alcRef) is false,
            "A module object shown as content no longer pins the module after the release. wpf.md's rule (TASK-327) may be " +
            "relaxable: re-check and update the guidance.");
    }

    [Theory]
    [InlineData(typeof(ModuleUnloadCollectionTests), true)]
    [InlineData(typeof(System.Collections.Generic.List<ModuleUnloadCollectionTests>), true)]
    [InlineData(typeof(ModuleUnloadCollectionTests[]), true)]
    [InlineData(typeof(System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<ModuleUnloadCollectionTests>>), true)]
    [InlineData(typeof(System.Collections.Generic.List<string>), false)]
    [InlineData(typeof(System.Collections.Generic.List<>), false)]
    public void NamesAny_FindsATargetType_ThroughGenericArgumentsAndArrays(Type type, bool expected) =>
        Assert.Equal(expected, WpfAssemblyCacheScrubber.NamesAny(type, [typeof(ModuleUnloadCollectionTests).Assembly]));

    // TASK-267: an entry type that cannot be resolved or created. No module code throws in these, so the context can be
    // asserted collected (testing.md: a module that threw is never asserted collected).
    [Theory]
    [InlineData("RadKit.Fixtures.HappyFixtureModule.Missing")]        // not in the assembly
    [InlineData("RadKit.Fixtures.HappyFixtureModule.OutputProbe")]    // a static class: cannot be created
    [InlineData("RadKit.Fixtures.HappyFixtureModule.FixtureSettings")] // created, but not an IRadKitModule
    public void AnEntryTypeThatCannotBeCreated_ItsContextIsUnloadedBeforeTheFailureIsReported_AndCollected(string entryType)
    {
        var (alcRef, unloadedBeforeReturn, record) = LoadWithEntryType(entryType);

        Assert.Equal(ModuleState.Error, record.State);
        Assert.Contains("Failed to load module assembly or instantiate entry type", record.ErrorMessage);
        Assert.Null(record.Error); // Core keeps the reason as text, never an exception that may hold module code
        Assert.True(unloadedBeforeReturn, "The activator left its context to the finalizer instead of unloading it.");
        Assert.True(GcUntilCollected(alcRef), "The failed entry type's context stayed alive.");
    }

    /// <summary>
    /// Loads the fixture through a real <see cref="ModuleLoader"/> and activator with <paramref name="entryType"/>.
    /// The context is observed through the AppDomain's assembly-load event, kept only weakly.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private (WeakReference Alc, bool UnloadedBeforeReturn, ModuleRecordState Record) LoadWithEntryType(string entryType)
    {
        var id = "radkit.test.task-267-" + Guid.NewGuid().ToString("N");
        var modulesDir = Path.Combine(_tempRoot, "modules");
        var dest = Path.Combine(modulesDir, id);
        Directory.CreateDirectory(dest);
        foreach (var file in Directory.EnumerateFiles(FixtureDir))
            File.Copy(file, Path.Combine(dest, Path.GetFileName(file)));
        var manifest = Path.Combine(dest, "module.huml");
        File.WriteAllText(manifest, File.ReadAllText(manifest)
            .Replace("id: \"radkit.test.happy-fixture\"", $"id: \"{id}\"")
            .Replace("RadKit.Fixtures.HappyFixtureModule.HappyEntry", entryType));

        WeakReference? alcRef = null;
        var unloaded = new StrongBox<bool>();
        AssemblyLoadEventHandler onLoad = (_, e) =>
        {
            if (AssemblyLoadContext.GetLoadContext(e.LoadedAssembly) is ModuleLoadContext alc
                && e.LoadedAssembly.Location.Contains(id, StringComparison.OrdinalIgnoreCase))
            {
                alcRef = new WeakReference(alc, trackResurrection: true);
                alc.Unloading += _ => unloaded.Value = true;
            }
        };
        AppDomain.CurrentDomain.AssemblyLoad += onLoad;
        var loader = new ModuleLoader();
        try
        {
            loader.LoadAllWithoutStartup(modulesDir, new object(), new CoreConfig { ModulesDirectory = modulesDir });
        }
        finally
        {
            AppDomain.CurrentDomain.AssemblyLoad -= onLoad;
        }
        Assert.NotNull(alcRef);
        return (alcRef, unloaded.Value, loader.SnapshotModules().Single());
    }

    /// <summary>
    /// Loads a private copy of the fixture into a bare collectible ALC, binds a <c>TextBlock</c> to the fixture's view
    /// model through <paramref name="path"/>, drops the binding, optionally releases WPF's caches, and unloads.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference LoadBindThenUnload(
        string tempRoot, string path, string shown, System.Windows.Data.BindingMode mode, bool release,
        string typeName = "FixtureViewModel")
    {
        var (alc, assembly) = LoadBareFixture(tempRoot, "task-327-binding");
        BindAndDrop(Activator.CreateInstance(assembly.GetType("RadKit.Fixtures.HappyFixtureModule." + typeName, throwOnError: true)!)!,
            path, shown, mode);

        if (release)
            WpfAssemblyCacheScrubber.Release(alc.Assemblies.ToList());

        return UnloadAndTrack(alc);
    }

    /// <summary>
    /// Loads a private copy of the fixture into a bare collectible ALC and shows its view model in an off-screen window:
    /// as a ContentControl's content, or through a TextBlock bound to its Status. Closes the window, pumps, releases
    /// WPF's caches and unloads.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference LoadShowThenUnload(string tempRoot, bool asContent)
    {
        var (alc, assembly) = LoadBareFixture(tempRoot, "task-327-content");
        ShowAndClose(Activator.CreateInstance(assembly.GetType("RadKit.Fixtures.HappyFixtureModule.FixtureViewModel", throwOnError: true)!)!, asContent);
        WpfAssemblyCacheScrubber.Release(alc.Assemblies.ToList());

        return UnloadAndTrack(alc);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ShowAndClose(object viewModel, bool asContent)
    {
        System.Windows.UIElement content;
        if (asContent)
        {
            content = new System.Windows.Controls.ContentControl { Content = viewModel };
        }
        else
        {
            var text = new System.Windows.Controls.TextBlock();
            text.SetBinding(System.Windows.Controls.TextBlock.TextProperty, new System.Windows.Data.Binding("Status") { Source = viewModel });
            content = text;
        }
        var window = new System.Windows.Window
        {
            Content = content,
            Width = 200,
            Height = 100,
            Left = -10000,
            Top = -10000,
            ShowInTaskbar = false,
            ShowActivated = false,
            WindowStyle = System.Windows.WindowStyle.None,
        };
        window.Show();
        window.UpdateLayout();
        window.Close();
        window.Content = null;

        var frame = new System.Windows.Threading.DispatcherFrame();
        System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(
            System.Windows.Threading.DispatcherPriority.ContextIdle, () => frame.Continue = false);
        System.Windows.Threading.Dispatcher.PushFrame(frame);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void BindAndDrop(object source, string path, string shown, System.Windows.Data.BindingMode mode)
    {
        var text = new System.Windows.Controls.TextBlock();
        text.SetBinding(System.Windows.Controls.TextBlock.TextProperty,
            new System.Windows.Data.Binding(path) { Source = source, Mode = mode });
        Assert.Equal(shown, text.Text); // the binding ran, so the engine has cached what it uses
        System.Windows.Data.BindingOperations.ClearAllBindings(text);

        // Run what the binding engine queued, as Revit's message loop would: an STA test thread pumps nothing, and a
        // queued task keeps its binding, and so the module object, reachable.
        var frame = new System.Windows.Threading.DispatcherFrame();
        System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(
            System.Windows.Threading.DispatcherPriority.ContextIdle, () => frame.Continue = false);
        System.Windows.Threading.Dispatcher.PushFrame(frame);
    }

    // ---------------------------------------------------------------- helpers

    /// <summary>A private copy of the fixture in a new bare collectible ALC: each test needs its own assembly identity.</summary>
    private static (AssemblyLoadContext Alc, System.Reflection.Assembly Fixture) LoadBareFixture(string tempRoot, string alcName)
    {
        var dir = Path.Combine(tempRoot, "bare-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var copy = Path.Combine(dir, "HappyFixtureModule.dll");
        File.Copy(Path.Combine(FixtureDir, "HappyFixtureModule.dll"), copy);
        var alc = new AssemblyLoadContext(alcName, isCollectible: true);
        return (alc, alc.LoadFromAssemblyPath(copy));
    }

    /// <summary>Takes a weak reference to <paramref name="alc"/>, then unloads it; the caller returns before any GC wait.</summary>
    private static WeakReference UnloadAndTrack(AssemblyLoadContext alc)
    {
        var weak = new WeakReference(alc, trackResurrection: true);
        alc.Unload();
        return weak;
    }

    private static string FixtureDir =>
        Path.Combine(AppContext.BaseDirectory, "Fixtures", "HappyFixtureModule");

    private ModuleRecordState LoadHappyFixture(ModuleLoader loader, params string[] markers)
    {
        var modulesDir = Path.Combine(_tempRoot, "modules");
        var dest = Path.Combine(modulesDir, "HappyFixtureModule");
        Directory.CreateDirectory(dest);
        foreach (var file in Directory.EnumerateFiles(FixtureDir))
            File.Copy(file, Path.Combine(dest, Path.GetFileName(file)));
        foreach (var marker in markers)
            File.WriteAllText(Path.Combine(dest, marker), string.Empty);

        loader.LoadAllWithoutStartup(modulesDir, new object(), new CoreConfig { ModulesDirectory = modulesDir });
        var record = loader.SnapshotModules().Single();
        Assert.True(record.State == ModuleState.Active, $"fixture failed to load: {record.ErrorMessage}");
        return record;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference WeakRefToAlc(ModuleRecordState record)
        => new(record.LoadContext, trackResurrection: true);

    /// <summary>
    /// Loads a private copy of the fixture into a bare collectible ALC, parses XAML while it is loaded
    /// (WPF then examines every loaded assembly and caches it), optionally releases WPF's caches, and
    /// unloads. NoInlining + returning only a WeakReference keeps no strong root in the test frame.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference LoadParseXamlThenUnload(string tempRoot, bool scrub)
    {
        var (alc, _) = LoadBareFixture(tempRoot, "task-122-xaml");

        CacheEveryLoadedAssemblyInWpf();

        if (scrub)
            Assert.True(WpfAssemblyCacheScrubber.Release(alc.Assemblies.ToList()) > 0,
                "Release removed nothing — either WPF did not cache the assembly (test precondition) or a cache was missed.");

        return UnloadAndTrack(alc);
    }

    /// <summary>
    /// Deterministically make WPF cache every loaded assembly (Revit's own UI does this constantly):
    /// resolving a never-seen xmlns forces the shared schema context to examine every not-yet-examined
    /// assembly into _xmlnsInfo; a clr-namespace assembly= reference goes through SafeSecurityHelper.
    /// </summary>
    private static void CacheEveryLoadedAssemblyInWpf()
    {
        System.Windows.Markup.XamlReader.GetWpfSchemaContext()
            .GetXamlType(new System.Xaml.Schema.XamlTypeName("urn:radkit-task-122-" + Guid.NewGuid().ToString("N"), "Probe"));
        System.Windows.Markup.XamlReader.Parse(
            "<Grid xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
            "xmlns:s='clr-namespace:System;assembly=System.Runtime'><Grid.Tag><s:String>x</s:String></Grid.Tag></Grid>");
    }

    /// <summary>
    /// Bounded wait on the condition (collection). Yields between later passes, as the loader's own
    /// <c>WaitForUnload</c> does: collectible-ALC unloading partly runs on background threads, and
    /// back-to-back collections starve it — under CPU load this failed ~1 in 10 runs with no sleep.
    /// </summary>
    internal static bool GcUntilCollected(WeakReference weak, int maxPasses = 30)
    {
        for (var i = 0; weak.IsAlive && i < maxPasses; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            if (weak.IsAlive && i >= 2)
                System.Threading.Thread.Sleep(100);
        }
        return !weak.IsAlive;
    }
}

/// <summary>
/// Runs <see cref="ModuleUnloadCollectionTests"/> alone, after the parallel tests: they assert that an
/// ALC is collected within a bounded GC wait (some of them the loader's own, production-length wait),
/// and other tests running in parallel starve the background unloading work of CPU — on the 4-vCPU CI
/// runner that failed these tests intermittently.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class AlcCollectionTestGroup
{
    public const string Name = "ALC collection (non-parallel)";
}
