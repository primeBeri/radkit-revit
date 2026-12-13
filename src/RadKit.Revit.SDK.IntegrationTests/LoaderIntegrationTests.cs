using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Autodesk.Revit.UI;
using NUnit.Framework;
using RadKit.Revit.Core.Config;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Ribbon;
using static RadKit.Revit.SDK.IntegrationTests.IntegrationTestSupport;

namespace RadKit.Revit.SDK.IntegrationTests;

/// <summary>
/// End-to-end coverage of the <see cref="ModuleLoader"/> running inside a live Revit (TASK-026):
/// real shadow-copy, real collectible <c>AssemblyLoadContext</c>, real hot-reload and disable/enable.
/// This is the complement to the headless unit tests, which fake the ALC via <c>IModuleActivator</c>;
/// here nothing is faked.
/// <para>
/// Each test news up its <b>own</b> <see cref="ModuleLoader"/> pointed at a fresh temp modules
/// directory assembled from the compiled fixture modules, and asserts on
/// <see cref="ModuleLoader.SnapshotModules"/>. The fixtures use deliberately unique GUIDs so they
/// never collide with the user's installed modules or the production RAD·kit add-in that is also
/// loaded in this Revit; every test cleans up the shared <see cref="CommandRegistry"/> and unloads
/// its ALCs in <c>finally</c>.
/// </para>
/// </summary>
public class LoaderIntegrationTests
{
    private static readonly Guid HappyGuid = Guid.Parse("a0260000-0000-0000-0000-000000000001");
    private static readonly Guid ThrowingGuid = Guid.Parse("a0260000-0000-0000-0000-000000000002");

    private UIApplication _uiapp = null!;

    [OneTimeSetUp]
    public void Setup(UIApplication uiapp) => _uiapp = uiapp;

    [Test]
    public void Load_HappyModule_ReachesActive_WithManifestParsed()
    {
        var dir = BuildModulesDir("HappyFixtureModule");
        var loader = new ModuleLoader();
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));

            var record = loader.SnapshotModules().Single();
            Assert.That(record.State, Is.EqualTo(ModuleState.Active));
            Assert.That(record.Manifest, Is.Not.Null);
            Assert.That(record.Manifest!.Guid, Is.EqualTo(HappyGuid));
            Assert.That(record.Manifest.Id, Is.EqualTo("radkit.test.happy-fixture"));
            Assert.That(record.Manifest.Version, Is.EqualTo("1.0.0"));
        }
        finally { CleanUp(loader, dir); }
    }

    [Test]
    public void Load_HappyModule_CreatesShadowCopy_AndCollectibleAlc()
    {
        var dir = BuildModulesDir("HappyFixtureModule");
        var loader = new ModuleLoader();
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));

            var record = loader.SnapshotModules().Single();
            Assert.That(record.State, Is.EqualTo(ModuleState.Active));

            // Shadow copy: a real copy under %TEMP%\RadKit\ShadowCopy\ containing the module DLL.
            Assert.That(record.ShadowCopyPath, Does.Contain("ShadowCopy"));
            Assert.That(Directory.Exists(record.ShadowCopyPath), Is.True);
            Assert.That(File.Exists(Path.Combine(record.ShadowCopyPath, "HappyFixtureModule.dll")), Is.True);

            // Collectible ALC: the module loaded into its own unloadable context.
            Assert.That(record.LoadContext, Is.Not.Null);
            Assert.That(record.LoadContext!.IsCollectible, Is.True);
        }
        finally { CleanUp(loader, dir); }
    }

    [Test]
    public void Reload_HappyModule_ReactivatesAndCollectsOldAlc()
    {
        var dir = BuildModulesDir("HappyFixtureModule");
        var loader = new ModuleLoader();
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            var record = loader.SnapshotModules().Single();
            Assert.That(record.State, Is.EqualTo(ModuleState.Active));

            // Dispatch startup so the module holds a real event subscription that OnUnload must
            // release — makes the ALC-collection assertion meaningful (a true leak test).
            loader.DispatchRevitStartup(_uiapp);

            // Production-shaped (TASK-122): Revit's UI parses XAML constantly, which makes WPF cache
            // every loaded assembly — do the same while the module is loaded.
            ParseXamlWhileLoaded();

            // CRITICAL: take the weak ref in its OWN NoInlining helper that RETURNS before the reload.
            // Reading record.LoadContext leaves a JIT temp live for the rest of whichever frame read
            // it; if that frame is still on the stack during the loader's WaitForUnload, it pins the
            // old ALC (TASK-122 — the original "weak ref + reload in one helper" pattern did exactly
            // this, and a test-side GC loop after the call hid it). See .claude/rules/integration-testing.md.
            var oldAlcRef = WeakRefToAlc(record);
            loader.ReloadModule(HappyGuid, _uiapp);

            Assert.That(record.State, Is.EqualTo(ModuleState.Active), "reload should re-activate the module");
            Assert.That(record.LoadContext, Is.Not.Null, "a fresh ALC should be in place after reload");

            // TASK-122: NO extra GC here — the loader's own wait must have collected the old ALC.
            Assert.That(oldAlcRef.IsAlive, Is.False,
                "the previous module ALC must already be collected by the loader's own WaitForUnload");
        }
        finally { CleanUp(loader, dir); }
    }

    [Test]
    public void Retry_AModuleWhoseOnRevitStartupThrew_FixedOnDisk_IsActiveAgain_WithoutARestart()
    {
        // TASK-105 AC#5: Error, fix, ReloadModule, Active. The instance is released when it throws (TASK-293); its
        // collection is not asserted: in Revit the exception it threw pins it (loader.md).
        var dir = BuildModulesDir("HappyFixtureModule");
        var marker = Path.Combine(dir, "HappyFixtureModule", "throw-on-startup");
        File.WriteAllText(marker, "TASK-105");
        var loader = new ModuleLoader();
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            var record = loader.SnapshotModules().Single();
            loader.DispatchRevitStartup(_uiapp);
            Assert.That(record.State, Is.EqualTo(ModuleState.Error), record.ErrorMessage);
            Assert.That(ErrorRecovery.Classify(record), Is.EqualTo(ErrorRecoveryKind.LoadFresh)); // released at once
            Assert.That(record.Module, Is.Null);

            File.Delete(marker); // the fix: the next shadow copy has no marker
            loader.ReloadModule(HappyGuid, _uiapp, out var warning);

            Assert.That(record.State, Is.EqualTo(ModuleState.Active), record.ErrorMessage);
            Assert.That(warning, Is.Null);
            Assert.That(record.Module, Is.Not.Null);
        }
        finally { CleanUp(loader, dir); }
    }

    [Test]
    public void UpdateModule_SwapsInSession_AndCollectsTheOldAlc()
    {
        var dir = BuildModulesDir("HappyFixtureModule");
        var stagingRoot = Path.Combine(Path.GetTempPath(), "RadKit", "IntegrationTests", "staging-" + Guid.NewGuid().ToString("N"));
        var loader = new ModuleLoader();
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            var record = loader.SnapshotModules().Single();
            Assert.That(record.State, Is.EqualTo(ModuleState.Active));

            // Stage 1.0.1 of the same module (same GUID) from a directory source.
            var source = Path.Combine(stagingRoot, "source");
            Directory.CreateDirectory(source);
            foreach (var file in Directory.EnumerateFiles(Path.Combine(dir, "HappyFixtureModule")))
                File.Copy(file, Path.Combine(source, Path.GetFileName(file)));
            var huml = Path.Combine(source, "module.huml");
            File.WriteAllText(huml, File.ReadAllText(huml).Replace("version: \"1.0.0\"", "version: \"1.0.1\""));
            var staging = new RadKit.Revit.Core.Updates.UpdateStaging(stagingRoot,
                int.Parse(_uiapp.Application.VersionNumber), RadKit.Revit.Core.Versioning.CoreVersionInfo.Current);
            staging.StageFromDirectory(HappyGuid, source);

            ParseXamlWhileLoaded();
            var oldAlcRef = WeakRefToAlc(record); // own frame, returns before the update (see reload test)
            loader.UpdateModule(HappyGuid, staging, _uiapp, out var outcome, out var message);

            Assert.That(outcome, Is.EqualTo(ModuleLoader.ModuleUpdateOutcome.Updated), message);
            Assert.That(record.Manifest!.Version, Is.EqualTo("1.0.1"));
            Assert.That(oldAlcRef.IsAlive, Is.False,
                "UpdateModule must collect the old ALC within the loader's own wait (no restart fallback)");
        }
        finally
        {
            CleanUp(loader, dir);
            try { Directory.Delete(stagingRoot, recursive: true); } catch { /* best effort */ }
        }
    }

    /// <summary>Stages 1.0.1 of the happy fixture from a directory source; <paramref name="throwOnStartup"/> adds its switch.</summary>
    private RadKit.Revit.Core.Updates.UpdateStaging StageHappyUpdate(string dir, string stagingRoot, bool throwOnStartup)
    {
        var source = Path.Combine(stagingRoot, "source");
        Directory.CreateDirectory(source);
        foreach (var file in Directory.EnumerateFiles(Path.Combine(dir, "HappyFixtureModule")))
            File.Copy(file, Path.Combine(source, Path.GetFileName(file)));
        var huml = Path.Combine(source, "module.huml");
        File.WriteAllText(huml, File.ReadAllText(huml).Replace("version: \"1.0.0\"", "version: \"1.0.1\""));
        if (throwOnStartup)
            File.WriteAllText(Path.Combine(source, "throw-on-startup"), "TASK-163");
        var staging = new RadKit.Revit.Core.Updates.UpdateStaging(stagingRoot,
            int.Parse(_uiapp.Application.VersionNumber), RadKit.Revit.Core.Versioning.CoreVersionInfo.Current);
        staging.StageFromDirectory(HappyGuid, source);
        return staging;
    }

    [Test]
    public void UpdateModule_NewVersionThrowsInOnRevitStartup_RestoresAndStartsThePreviousVersion()
    {
        // TASK-163 AC#1, with nothing faked: the in-session update used to commit before OnRevitStartup ran.
        var dir = BuildModulesDir("HappyFixtureModule");
        var stagingRoot = Path.Combine(Path.GetTempPath(), "RadKit", "IntegrationTests", "staging-" + Guid.NewGuid().ToString("N"));
        var loader = new ModuleLoader();
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            var record = loader.SnapshotModules().Single();
            var staging = StageHappyUpdate(dir, stagingRoot, throwOnStartup: true);

            loader.UpdateModule(HappyGuid, staging, _uiapp, out var outcome, out var message);

            Assert.That(outcome, Is.EqualTo(ModuleLoader.ModuleUpdateOutcome.RolledBack), message);
            Assert.That(message, Does.Contain("OnRevitStartup"));
            Assert.That(record.State, Is.EqualTo(ModuleState.Active), record.ErrorMessage);
            Assert.That(record.Manifest!.Version, Is.EqualTo("1.0.0"));
            Assert.That(File.Exists(Path.Combine(record.DirectoryPath, "throw-on-startup")), Is.False);
            Assert.That(Directory.EnumerateFiles(stagingRoot, "*.journal"), Is.Empty);
            Assert.That(Directory.EnumerateDirectories(stagingRoot, "*.backup-*"), Is.Empty);
        }
        finally
        {
            CleanUp(loader, dir);
            try { Directory.Delete(stagingRoot, recursive: true); } catch { /* best effort */ }
        }
    }

    [Test]
    public void UpdateModule_InstalledFolderHeldOpen_KeepsThePreviousVersion_AndStagesTheUpdateForRestart()
    {
        // TASK-163 AC#1's StagedForRestart outcome: a file held open in the installed folder (FileShare.Read, so the
        // shadow copy can still read it) stops the move aside; nothing is swapped.
        var dir = BuildModulesDir("HappyFixtureModule");
        var stagingRoot = Path.Combine(Path.GetTempPath(), "RadKit", "IntegrationTests", "staging-" + Guid.NewGuid().ToString("N"));
        var loader = new ModuleLoader();
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            var record = loader.SnapshotModules().Single();
            var staging = StageHappyUpdate(dir, stagingRoot, throwOnStartup: false);
            var held = Path.Combine(record.DirectoryPath, "held.txt");
            File.WriteAllText(held, "held");

            ModuleLoader.ModuleUpdateOutcome outcome;
            string message;
            using (new FileStream(held, FileMode.Open, FileAccess.Read, FileShare.Read))
                loader.UpdateModule(HappyGuid, staging, _uiapp, out outcome, out message);

            Assert.That(outcome, Is.EqualTo(ModuleLoader.ModuleUpdateOutcome.StagedForRestart), message);
            Assert.That(record.State, Is.EqualTo(ModuleState.Active), record.ErrorMessage);
            Assert.That(record.Manifest!.Version, Is.EqualTo("1.0.0"));
            Assert.That(staging.HasStaged(HappyGuid), Is.True);
        }
        finally
        {
            CleanUp(loader, dir);
            try { Directory.Delete(stagingRoot, recursive: true); } catch { /* best effort */ }
        }
    }

    [Test]
    public void StartupUpdate_ThrowsInOnRevitStartup_PreviousVersionIsRestoredInTheSameStartup()
    {
        // TASK-162 AC#4, with nothing faked: the reconciler applies 1.0.1, whose OnRevitStartup throws; the
        // startup steps' order (scan, resolve, dispatch, commit) restores and starts 1.0.0 in the same start.
        var dir = BuildModulesDir("HappyFixtureModule");
        var stagingRoot = Path.Combine(Path.GetTempPath(), "RadKit", "IntegrationTests", "staging-" + Guid.NewGuid().ToString("N"));
        var loader = new ModuleLoader();
        try
        {
            var staged = Path.Combine(stagingRoot, HappyGuid.ToString("D"));
            Directory.CreateDirectory(staged);
            foreach (var file in Directory.EnumerateFiles(Path.Combine(dir, "HappyFixtureModule")))
                File.Copy(file, Path.Combine(staged, Path.GetFileName(file)));
            var huml = Path.Combine(staged, "module.huml");
            File.WriteAllText(huml, File.ReadAllText(huml).Replace("version: \"1.0.0\"", "version: \"1.0.1\""));
            File.WriteAllText(Path.Combine(staged, "throw-on-startup"), "TASK-162");

            var staging = new RadKit.Revit.Core.Updates.UpdateStaging(stagingRoot,
                int.Parse(_uiapp.Application.VersionNumber), RadKit.Revit.Core.Versioning.CoreVersionInfo.Current);
            var pending = staging.Reconcile(dir).Select(r => r.Pending!).ToList();
            Assert.That(pending, Has.Count.EqualTo(1));

            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            Assert.That(loader.ResolveStartupUpdates(pending, _uiapp, StartupUpdatePhase.AfterLoad), Is.Empty);
            loader.DispatchRevitStartup(_uiapp);
            var result = loader.ResolveStartupUpdates(pending, _uiapp, StartupUpdatePhase.AfterStartup).Single();

            Assert.That(result.Outcome, Is.EqualTo(RadKit.Revit.Core.Updates.StagedUpdateOutcome.RolledBack), result.Message);
            var record = loader.SnapshotModules().Single();
            Assert.That(record.State, Is.EqualTo(ModuleState.Active), record.ErrorMessage);
            Assert.That(record.Manifest!.Version, Is.EqualTo("1.0.0"));
            Assert.That(File.Exists(Path.Combine(record.DirectoryPath, "throw-on-startup")), Is.False);
            Assert.That(Directory.EnumerateDirectories(Path.Combine(stagingRoot, "quarantine")).Count(), Is.EqualTo(1));
            // The failed version's ALC is NOT asserted collected: Revit's own first-chance exception logger
            // (UIFramework.ExceptionLogger) receives the exception it threw, and that pins it (TASK-162).
            Assert.That(record.Error, Is.Null, "the restored version must not keep the failed version's exception");
        }
        finally
        {
            CleanUp(loader, dir);
            try { Directory.Delete(stagingRoot, recursive: true); } catch { /* best effort */ }
        }
    }

    [Test]
    public void Load_ThrowingModule_LandsInError_WithoutTakingDownHostOrPeers()
    {
        var dir = BuildModulesDir("HappyFixtureModule", "ThrowingFixtureModule");
        var loader = new ModuleLoader();
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));

            var snapshot = loader.SnapshotModules();
            var throwing = snapshot.Single(r => r.Manifest?.Guid == ThrowingGuid);
            var happy = snapshot.Single(r => r.Manifest?.Guid == HappyGuid);

            Assert.That(throwing.State, Is.EqualTo(ModuleState.Error), "the throwing module must isolate to Error");
            Assert.That(throwing.ErrorMessage, Does.Contain("OnLoad"));
            Assert.That(throwing.ErrorMessage, Does.Contain("Deliberate OnLoad failure"), "the reason outlives the exception");
            // The failed load is released (TASK-207): its exception would pin the ALC, so the record drops it.
            Assert.That(throwing.Error, Is.Null);

            Assert.That(happy.State, Is.EqualTo(ModuleState.Active),
                "the host and the sibling module must survive a failing module");
        }
        finally { CleanUp(loader, dir); }
    }

    [Test]
    public void DisableThenEnable_RoundTripsTheModule()
    {
        var dir = BuildModulesDir("HappyFixtureModule");
        // A temporary store through the loader's seam (TASK-110 AC#10, 03 CQ-08): the test never writes the
        // user's real %APPDATA% disabled-modules list, even when it fails half-way.
        var storePath = Path.Combine(dir, "disabled-modules.txt");
        var loader = new ModuleLoader(disabledStore: new FileDisabledModulesStore(storePath));
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            Assert.That(loader.SnapshotModules().Single().State, Is.EqualTo(ModuleState.Active));

            loader.DisableModule(HappyGuid);
            var disabled = loader.SnapshotModules().Single();
            Assert.That(disabled.State, Is.EqualTo(ModuleState.Disabled));
            Assert.That(disabled.IsDisabled, Is.True);
            Assert.That(DisabledModulesStore.Load(storePath), Does.Contain(HappyGuid), "Disable must persist to the injected store");

            loader.EnableModule(HappyGuid, _uiapp);
            var enabled = loader.SnapshotModules().Single();
            Assert.That(enabled.State, Is.EqualTo(ModuleState.Active));
            Assert.That(enabled.IsDisabled, Is.False);
            Assert.That(DisabledModulesStore.Load(storePath), Is.Empty, "Enable must remove the GUID from the store");
        }
        finally { CleanUp(loader, dir); } // deletes the temp store with the modules directory
    }

    [Test]
    public void Remove_ActiveHappyModule_MovesItsFolderOut_CollectsTheAlc_AndForgetsIt()
    {
        // TASK-171 AC#1 in Revit: the module's ribbon is real here, and its ALC must unload as Disable's does.
        var dir = BuildModulesDir("HappyFixtureModule");
        var storePath = Path.Combine(dir, "disabled-modules.txt");
        var stagingRoot = Path.Combine(Path.GetTempPath(), "RadKit.IntegrationTests", "remove-" + Guid.NewGuid().ToString("N"));
        var loader = new ModuleLoader(disabledStore: new FileDisabledModulesStore(storePath));
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            var record = loader.SnapshotModules().Single();
            Assert.That(record.State, Is.EqualTo(ModuleState.Active), record.ErrorMessage);
            var folder = record.DirectoryPath;
            var alcRef = WeakRefToAlc(record); // its own NoInlining helper (TASK-122)

            var result = loader.RemoveModule(folder, stagingRoot, dir);

            Assert.That(result.Outcome, Is.EqualTo(RadKit.Revit.Core.Updates.RemovalOutcome.Removed), result.Message);
            Assert.That(Directory.Exists(folder), Is.False, "the module's folder leaves the modules directory");
            Assert.That(Directory.EnumerateDirectories(Path.Combine(stagingRoot, "removed")).Count(), Is.EqualTo(1));
            Assert.That(loader.SnapshotModules(), Is.Empty);
            Assert.That(alcRef.IsAlive, Is.False, "the loader's own wait must have collected the module's ALC");
        }
        finally
        {
            CleanUp(loader, dir);
            try { Directory.Delete(stagingRoot, recursive: true); } catch { /* best effort */ }
        }
    }

    [Test]
    public void Load_WithTheRunningYear_PassesTheRevitApiGate_AndScopesTheShadowCopyToThatYear()
    {
        // TASK-110 AC#6: every other test builds `new ModuleLoader()` with no year, which skips the year gates
        // and uses the un-scoped shadow root. Here the loader gets the running year, as App.OnStartup gives it.
        var year = int.Parse(_uiapp.Application.VersionNumber);
        var dir = BuildModulesDir("HappyFixtureModule");
        var storePath = Path.Combine(dir, "disabled-modules.txt");
        var loader = new ModuleLoader(
            disabledStore: new FileDisabledModulesStore(storePath), runningRevitYear: year);
        string? shadowCopy = null;
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));

            var record = loader.SnapshotModules().Single();
            Assert.That(record.State, Is.EqualTo(ModuleState.Active), record.ErrorMessage);
            shadowCopy = record.ShadowCopyPath;
            // TASK-233: Revit runs each session with its own %TEMP%\{guid}\; the shadow root is under the user's TEMP, its
            // parent, so every session of the year shares it and start-up CleanStale finds the ended sessions' copies.
            var sessionTemp = Path.GetTempPath().TrimEnd(Path.DirectorySeparatorChar);
            Assert.That(Guid.TryParse(Path.GetFileName(sessionTemp), out _), Is.True,
                $"precondition: Revit's TEMP is a per-session GUID folder, but it is '{sessionTemp}'");
            var yearRoot = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sessionTemp)!, "RadKit", "ShadowCopy", year.ToString()));
            Assert.That(Path.GetDirectoryName(Path.GetFullPath(shadowCopy!)), Is.EqualTo(Path.Combine(yearRoot, Environment.ProcessId.ToString())).IgnoreCase,
                "the shadow copy must sit in this process's folder of the running year's subtree, under the user's TEMP " +
                "(TASK-081, TASK-172, TASK-233)");
            Assert.That(DisabledModulesStore.DefaultPathFor(year),
                Does.EndWith(Path.Combine("RadKit", "Revit", year.ToString(), "disabled-modules.txt")));
        }
        finally
        {
            CleanUp(loader, dir);
            ShadowCopyHelper.TryDeleteCopy(shadowCopy); // best effort: a still-mapped DLL can stay (TASK-233)
        }
    }

    [Test]
    public void Load_WithAnotherYear_TheRevitApiGateRefusesTheModule_BeforeAnyCopyOrLoad()
    {
        // TASK-110 AC#6, the gate's other side: the fixture is compiled against this Revit's API, so a loader
        // told the year is one later must refuse it from the DLL's RevitAPI reference (TASK-127), not from the
        // manifest (the fixtures declare only a minimum year), and before the shadow copy or an ALC exists.
        var year = int.Parse(_uiapp.Application.VersionNumber);
        var dir = BuildModulesDir("HappyFixtureModule");
        var storePath = Path.Combine(dir, "disabled-modules.txt");
        var loader = new ModuleLoader(
            disabledStore: new FileDisabledModulesStore(storePath), runningRevitYear: year + 1);
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));

            var record = loader.SnapshotModules().Single();
            Assert.That(record.State, Is.EqualTo(ModuleState.Error));
            Assert.That(record.ErrorMessage, Does.StartWith("Incompatible module: Module assembly 'HappyFixtureModule.dll' is built against RevitAPI "));
            Assert.That(record.ErrorMessage, Does.Contain($"(Revit {year}); running Revit is {year + 1}."));
            Assert.That(record.ShadowCopyPath, Is.Null.Or.Empty, "the gate must run before the shadow copy");
            Assert.That(record.LoadContext, Is.Null, "the gate must run before any load context is created");
        }
        finally { CleanUp(loader, dir); }
    }

    // ---- helpers ----

    /// <summary>
    /// Weak-references the module's current ALC in a frame that RETURNS before the caller triggers the
    /// unload — the JIT temp from reading <c>record.LoadContext</c> dies with this frame, so nothing on
    /// the test's stack can pin the ALC during the loader's own WaitForUnload (TASK-122).
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference WeakRefToAlc(ModuleRecordState record)
        => new(record.LoadContext, trackResurrection: true);

    /// <summary>
    /// Makes WPF examine and cache every loaded assembly, as Revit's own UI does all the time: a
    /// never-seen xmlns forces the shared schema context to examine all assemblies, and a
    /// clr-namespace assembly= reference goes through WPF's SafeSecurityHelper cache (TASK-122).
    /// </summary>
    private static void ParseXamlWhileLoaded()
    {
        System.Windows.Markup.XamlReader.GetWpfSchemaContext()
            .GetXamlType(new System.Xaml.Schema.XamlTypeName("urn:radkit-task-122-" + Guid.NewGuid().ToString("N"), "Probe"));
        System.Windows.Markup.XamlReader.Parse(
            "<Grid xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
            "xmlns:s='clr-namespace:System;assembly=System.Runtime'><Grid.Tag><s:String>x</s:String></Grid.Tag></Grid>");
    }

}
