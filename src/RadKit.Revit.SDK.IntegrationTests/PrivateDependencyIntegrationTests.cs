using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.CompilerServices;
using Autodesk.Revit.UI;
using NUnit.Framework;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Updates;
using RadKit.Revit.Core.Versioning;
using static RadKit.Revit.SDK.IntegrationTests.IntegrationTestSupport;

namespace RadKit.Revit.SDK.IntegrationTests;

/// <summary>
/// TASK-126/181/221 inside a live Revit: a module with a private NuGet dependency that the Default ALC cannot
/// serve (<c>Microsoft.IO.RecyclableMemoryStream</c>) and a private native one (<c>e_sqlite3</c>, which its OnLoad
/// calls) loads Active from its module folder and from an installed zip, resolves both from its own shadow copy,
/// and still collects on reload. The fixture is staged from
/// <c>RadKitResolveModulePayload</c>, the item set deploy and packaging use.
/// </summary>
public class PrivateDependencyIntegrationTests
{
    private const string Fixture = "PrivateDepFixtureModule";
    private const string Dependency = "Microsoft.IO.RecyclableMemoryStream";
    private const string NativeDependency = "e_sqlite3.dll";
    private static readonly Guid FixtureGuid = Guid.Parse("a1260000-0000-0000-0000-000000000001");

    private UIApplication _uiapp = null!;

    [OneTimeSetUp]
    public void Setup(UIApplication uiapp) => _uiapp = uiapp;

    [Test]
    public void Load_FromTheModuleFolder_ReachesActive_WithTheDependencyInTheModuleAlc()
    {
        var dir = BuildModulesDir(Fixture);
        var loader = new ModuleLoader();
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));

            var record = loader.SnapshotModules().Single();
            // OnLoad calls into the dependency: Active means it resolved.
            Assert.That(record.State, Is.EqualTo(ModuleState.Active), record.ErrorMessage);
            AssertDependencyLoadedPrivately(record);
        }
        finally { CleanUp(loader, dir); }
    }

    [Test]
    public void Reload_CollectsTheOldAlc_WithTheDependencyLoaded()
    {
        var dir = BuildModulesDir(Fixture);
        var loader = new ModuleLoader();
        try
        {
            loader.LoadAllWithoutStartup(dir, _uiapp, MakeConfig(dir));
            var record = loader.SnapshotModules().Single();
            Assert.That(record.State, Is.EqualTo(ModuleState.Active), record.ErrorMessage);
            AssertDependencyLoadedPrivately(record);

            // Weak ref taken in its own frame that returns before the reload (TASK-122).
            var oldAlcRef = WeakRefToAlc(record);
            loader.ReloadModule(FixtureGuid, _uiapp);

            Assert.That(record.State, Is.EqualTo(ModuleState.Active), "reload should re-activate the module");
            Assert.That(oldAlcRef.IsAlive, Is.False,
                "the private dependency must not pin the old module ALC past the loader's own WaitForUnload");
        }
        finally { CleanUp(loader, dir); }
    }

    [Test]
    public void InstallFromZip_ResolvesTheDependency()
    {
        // A zip of the module folder (TASK-182 packs the same payload) installed through the real path:
        // stage from the zip, then the start-up reconcile applies it into an empty modules directory.
        var root = Path.Combine(Path.GetTempPath(), "RadKit", "IntegrationTests", "zip-" + Guid.NewGuid().ToString("N"));
        var modulesDir = Path.Combine(root, "Modules");
        var stagingRoot = Path.Combine(root, "staging");
        var zipPath = Path.Combine(root, "radkit.test.private-dep-fixture-1.0.0-revit" + _uiapp.Application.VersionNumber + ".zip");
        Directory.CreateDirectory(modulesDir);
        ZipFile.CreateFromDirectory(StagedFixtureDir(Fixture), zipPath);
        var loader = new ModuleLoader();
        try
        {
            var staging = new UpdateStaging(stagingRoot, int.Parse(_uiapp.Application.VersionNumber), CoreVersionInfo.Current);
            using (var zip = File.OpenRead(zipPath))
                staging.StageFromZip(FixtureGuid, zip);
            var applied = staging.Reconcile(modulesDir).Single();
            Assert.That(applied.Outcome, Is.EqualTo(StagedUpdateOutcome.Applied), applied.Message);

            loader.LoadAllWithoutStartup(modulesDir, _uiapp, MakeConfig(modulesDir));

            var record = loader.SnapshotModules().Single();
            Assert.That(record.State, Is.EqualTo(ModuleState.Active), record.ErrorMessage);
            AssertDependencyLoadedPrivately(record);
        }
        finally { CleanUp(loader, root); }
    }

    /// <summary>
    /// The dependency is in the module's ALC, loaded from the module's shadow copy. Its own frame, so no
    /// Assembly reference outlives it to pin the ALC (TASK-122).
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void AssertDependencyLoadedPrivately(ModuleRecordState record)
    {
        var dependency = record.LoadContext!.Assemblies.SingleOrDefault(a => a.GetName().Name == Dependency);
        Assert.That(dependency, Is.Not.Null, $"{Dependency} should be loaded in the module's own ALC");
        Assert.That(Path.GetDirectoryName(dependency!.Location), Is.EqualTo(record.ShadowCopyPath).IgnoreCase,
            "the dependency should load from the module's shadow copy");

        // TASK-221: the native dependency OnLoad called came from this module's shadow copy, not Revit's folder or PATH.
        var shadowPrefix = record.ShadowCopyPath + Path.DirectorySeparatorChar;
        Assert.That(System.Diagnostics.Process.GetCurrentProcess().Modules.Cast<System.Diagnostics.ProcessModule>()
                .Any(m => string.Equals(m.ModuleName, NativeDependency, StringComparison.OrdinalIgnoreCase)
                          && m.FileName.StartsWith(shadowPrefix, StringComparison.OrdinalIgnoreCase)),
            Is.True, $"{NativeDependency} should load from the module's shadow copy ({record.ShadowCopyPath})");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference WeakRefToAlc(ModuleRecordState record)
        => new(record.LoadContext, trackResurrection: true);
}
