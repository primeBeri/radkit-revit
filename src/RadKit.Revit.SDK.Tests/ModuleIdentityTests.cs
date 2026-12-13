using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RadKit.Revit.Core.Config;
using RadKit.Revit.Core.Loader;
using Xunit;
using static RadKit.Revit.SDK.Tests.LoaderTestModules;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-179 (N-23): one GUID belongs to one module id and one folder, and one id belongs to one GUID. The rule is
/// shared with "Install from file" (TASK-168, N-13).
/// </summary>
public class ModuleIdentityTests
{
    private static readonly Guid G1 = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid G2 = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002");

    private static ModuleRecordState Installed(string folder, Guid guid, string id) => new()
    {
        DirectoryPath = Path.Combine(Path.GetTempPath(), "radkit-identity-tests", folder),
        Manifest = new ModuleManifest { Guid = guid, Id = id },
    };

    [Fact]
    public void FindConflict_SameGuidInAnotherFolder_NamesTheGuidAndThatFolder()
    {
        var owner = Installed("AlphaModule", G1, "rad.alpha");

        var conflict = ModuleIdentity.FindConflict(new ModuleManifest { Guid = G1, Id = "rad.alpha" }, new[] { owner });

        Assert.NotNull(conflict);
        Assert.Contains(G1.ToString(), conflict);
        Assert.Contains(owner.DirectoryPath, conflict);
    }

    [Fact]
    public void FindConflict_SameGuid_AlsoNamesTheOwnersId()
    {
        var owner = Installed("AlphaModule", G1, "rad.alpha");

        var conflict = ModuleIdentity.FindConflict(new ModuleManifest { Guid = G1, Id = "rad.other" }, new[] { owner });

        Assert.Contains("'rad.alpha'", conflict);
    }

    // ---------------------------------------------------------------- TASK-168: Install from file

    private static readonly string ModulesDir = Path.Combine(Path.GetTempPath(), "radkit-identity-tests");

    [Fact]
    public void ClassifyInstall_GuidAndIdBothInstalled_IsAnUpdateOfThatModule()
    {
        var owner = Installed("AlphaModule", G1, "rad.alpha");

        var verdict = ModuleIdentity.ClassifyInstall(new ModuleManifest { Guid = G1, Id = "RAD.Alpha" }, new[] { owner }, ModulesDir);

        Assert.Equal(InstallKind.Update, verdict.Kind);
        Assert.Same(owner, verdict.Installed);
        Assert.Null(verdict.Refusal);
    }

    [Fact]
    public void ClassifyInstall_GuidInstalledUnderAnotherId_IsRefused_NamingBoth()
    {
        var owner = Installed("AlphaModule", G1, "rad.alpha");

        var verdict = ModuleIdentity.ClassifyInstall(new ModuleManifest { Guid = G1, Id = "rad.other" }, new[] { owner }, ModulesDir);

        Assert.Equal(InstallKind.Refused, verdict.Kind);
        Assert.Contains("'rad.other'", verdict.Refusal);
        Assert.Contains("'rad.alpha'", verdict.Refusal);
        Assert.Contains(G1.ToString(), verdict.Refusal);
    }

    [Fact]
    public void ClassifyInstall_IdInstalledWithAnotherGuid_IsRefused_NamingBoth()
    {
        var owner = Installed("AlphaModule", G1, "rad.alpha");

        var verdict = ModuleIdentity.ClassifyInstall(new ModuleManifest { Guid = G2, Id = "rad.alpha" }, new[] { owner }, ModulesDir);

        Assert.Equal(InstallKind.Refused, verdict.Kind);
        Assert.Contains("'rad.alpha'", verdict.Refusal);
        Assert.Contains(G1.ToString(), verdict.Refusal);
        Assert.Contains(G2.ToString(), verdict.Refusal);
    }

    [Fact]
    public void ClassifyInstall_ANewIdentity_IsNew()
    {
        var owner = Installed("AlphaModule", G1, "rad.alpha");

        var verdict = ModuleIdentity.ClassifyInstall(new ModuleManifest { Guid = G2, Id = "rad.beta" }, new[] { owner }, ModulesDir);

        Assert.Equal(InstallKind.New, verdict.Kind);
        Assert.Null(verdict.Installed);
    }

    [Fact]
    public void ClassifyInstall_ANewModuleWhoseFolderHoldsAnotherModule_IsRefused_NamingTheFolderAndItsModule()
    {
        // The folder a new module goes to may hold another module under another id: never replace it.
        var modules = Path.Combine(Path.GetTempPath(), "radkit-identity-tests-" + Guid.NewGuid().ToString("N"));
        var holder = new ModuleRecordState
        {
            DirectoryPath = Path.Combine(modules, "rad.beta"),
            Manifest = new ModuleManifest { Guid = G1, Id = "rad.alpha" },
        };
        Directory.CreateDirectory(holder.DirectoryPath);
        try
        {
            var verdict = ModuleIdentity.ClassifyInstall(new ModuleManifest { Guid = G2, Id = "rad.beta" }, new[] { holder }, modules);

            Assert.Equal(InstallKind.Refused, verdict.Kind);
            Assert.Contains(holder.DirectoryPath, verdict.Refusal);
            Assert.Contains("'rad.alpha'", verdict.Refusal);
        }
        finally
        {
            Directory.Delete(modules, recursive: true);
        }
    }

    [Fact]
    public void ClassifyInstall_AFolderWhoseModuleDidNotRead_IsARepair_NamingItsRecord()
    {
        // A module whose module.huml was broken at start-up has no manifest on record: its zip reinstalls it, once the
        // user confirms (TASK-105 AC#7).
        var modules = Path.Combine(Path.GetTempPath(), "radkit-identity-tests-" + Guid.NewGuid().ToString("N"));
        var broken = new ModuleRecordState { DirectoryPath = Path.Combine(modules, "rad.beta"), State = ModuleState.Error };
        Directory.CreateDirectory(broken.DirectoryPath);
        try
        {
            var verdict = ModuleIdentity.ClassifyInstall(new ModuleManifest { Guid = G2, Id = "rad.beta" }, new[] { broken }, modules);

            Assert.Equal(InstallKind.Repair, verdict.Kind);
            Assert.Same(broken, verdict.Installed);
        }
        finally
        {
            Directory.Delete(modules, recursive: true);
        }
    }

    [Fact]
    public void ClassifyInstall_AFolderNoModuleRecordHolds_IsRefused()
    {
        // Every folder the scan saw has a record, a broken one included: one without appeared since, or is not a module.
        var modules = Path.Combine(Path.GetTempPath(), "radkit-identity-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(modules, "rad.beta"));
        try
        {
            var verdict = ModuleIdentity.ClassifyInstall(new ModuleManifest { Guid = G2, Id = "rad.beta" },
                Array.Empty<ModuleRecordState>(), modules);

            Assert.Equal(InstallKind.Refused, verdict.Kind);
            Assert.Contains(Path.Combine(modules, "rad.beta"), verdict.Refusal);
        }
        finally
        {
            Directory.Delete(modules, recursive: true);
        }
    }

    [Fact]
    public void FindConflict_SameIdWithAnotherGuid_NamesTheIdAndThatFolder()
    {
        var owner = Installed("beta-one", G1, "rad.beta");

        var conflict = ModuleIdentity.FindConflict(new ModuleManifest { Guid = G2, Id = "rad.beta" }, new[] { owner });

        Assert.NotNull(conflict);
        Assert.Contains("'rad.beta'", conflict);
        Assert.Contains(owner.DirectoryPath, conflict);
    }

    [Fact]
    public void FindConflict_IdsCompareIgnoringCase()
    {
        var owner = Installed("beta-one", G1, "rad.beta");

        Assert.NotNull(ModuleIdentity.FindConflict(new ModuleManifest { Guid = G2, Id = "RAD.Beta" }, new[] { owner }));
    }

    [Fact]
    public void FindConflict_DistinctIdentities_IsNull()
    {
        var owner = Installed("alpha", G1, "rad.alpha");

        Assert.Null(ModuleIdentity.FindConflict(new ModuleManifest { Guid = G2, Id = "rad.beta" }, new[] { owner }));
    }

    [Fact]
    public void FindConflict_IgnoresRecordsWithoutAManifest_AndEmptyIdentities()
    {
        var unparsed = new ModuleRecordState { DirectoryPath = Path.Combine(Path.GetTempPath(), "broken") };
        var empty = Installed("empty", Guid.Empty, string.Empty);

        Assert.Null(ModuleIdentity.FindConflict(new ModuleManifest { Guid = G1, Id = "rad.alpha" }, new[] { unparsed, empty }));
        // Validation, not the identity rule, reports an empty GUID or id.
        Assert.Null(ModuleIdentity.FindConflict(new ModuleManifest { Guid = Guid.Empty, Id = string.Empty }, new[] { empty }));
    }

    [Fact]
    public void FindConflict_AnEarlierDuplicateOwnsNothing()
    {
        // A owns G1/"a". B (G1/"b") is A's duplicate, so it never owns "b". C (G2/"b") is therefore no conflict.
        var a = Installed("A", G1, "a");
        var b = Installed("B", G1, "b");

        Assert.Null(ModuleIdentity.FindConflict(new ModuleManifest { Guid = G2, Id = "b" }, new[] { a, b }));
    }
}

/// <summary>TASK-179: the loader refuses a second folder with an identity it has already loaded.</summary>
public class ModuleLoaderDuplicateIdentityTests
{
    private static string TempRoot() => Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public void Scan_TwoFoldersWithOneGuid_LoadsOne_AndTheOtherIsAnErrorNamingTheFirst()
    {
        // A dev deploy named by AssemblyName beside a fresh install named by id (CQ-16).
        var root = TempRoot();
        WriteValidModule(root, "AlphaModule", "aaaaaaaa-0000-0000-0000-000000000001", "rad.alpha");
        WriteValidModule(root, "rad.alpha", "aaaaaaaa-0000-0000-0000-000000000001", "rad.alpha");
        var activated = 0;
        var loader = new ModuleLoader(new FakeModuleActivator(_ => { activated++; return new NoOpModule(); }),
            new FakeDisabledModulesStore());
        try
        {
            loader.LoadAllWithoutStartup(root, new object(), new CoreConfig());

            var owner = Assert.Single(loader.Modules, m => m.State == ModuleState.Active);
            var duplicate = Assert.Single(loader.Modules, m => m.State == ModuleState.Error);
            Assert.Contains(owner.DirectoryPath, duplicate.ErrorMessage);
            Assert.StartsWith("Duplicate module", duplicate.ErrorMessage);
            Assert.Equal(1, activated);   // refused before any shadow copy or ALC
            Assert.Same(owner, loader.FindRecord(owner.Manifest!.Guid));
        }
        finally
        {
            CleanUp(loader, root);
        }
    }

    [Theory]
    [InlineData(".radkit-consumed-0123456789abcdef")]
    [InlineData(".radkit-incoming-aaaaaaaa000000000000000000000001")]
    public void Scan_SkipsAnUpdateLeftover_SoTheInstalledFolderLoads(string leftover)
    {
        // The reconcile sweeps these, but one can outlive it (a held file, or another Revit holding the staging
        // lock). It sorts first, so loaded it would be the Active copy and the real module the duplicate (TASK-284).
        var root = TempRoot();
        WriteValidModule(root, leftover, "aaaaaaaa-0000-0000-0000-000000000001", "rad.alpha");
        WriteValidModule(root, "rad.alpha", "aaaaaaaa-0000-0000-0000-000000000001", "rad.alpha");
        var loader = new ModuleLoader(new FakeModuleActivator(_ => new NoOpModule()), new FakeDisabledModulesStore());
        try
        {
            loader.LoadAllWithoutStartup(root, new object(), new CoreConfig());

            var only = Assert.Single(loader.Modules);
            Assert.Equal(ModuleState.Active, only.State);
            Assert.Equal("rad.alpha", Path.GetFileName(only.DirectoryPath));
        }
        finally
        {
            CleanUp(loader, root);
        }
    }

    [Fact]
    public void Scan_TwoFoldersWithOneIdAndDifferentGuids_LoadsOne()
    {
        var root = TempRoot();
        WriteValidModule(root, "beta-one", "bbbbbbbb-0000-0000-0000-000000000001", "rad.beta");
        WriteValidModule(root, "beta-two", "bbbbbbbb-0000-0000-0000-000000000002", "rad.beta");
        var loader = new ModuleLoader(new FakeModuleActivator(_ => new NoOpModule()), new FakeDisabledModulesStore());
        try
        {
            loader.LoadAllWithoutStartup(root, new object(), new CoreConfig());

            var owner = Assert.Single(loader.Modules, m => m.State == ModuleState.Active);
            var duplicate = Assert.Single(loader.Modules, m => m.State == ModuleState.Error);
            Assert.Contains("'rad.beta'", duplicate.ErrorMessage);
            Assert.Contains(owner.DirectoryPath, duplicate.ErrorMessage);
        }
        finally
        {
            CleanUp(loader, root);
        }
    }

    [Fact]
    public void ReloadModule_OfTheOwner_KeepsItActive_AndTheDuplicateStaysAnError()
    {
        var root = TempRoot();
        WriteValidModule(root, "AlphaModule", "aaaaaaaa-0000-0000-0000-000000000001", "rad.alpha");
        WriteValidModule(root, "rad.alpha", "aaaaaaaa-0000-0000-0000-000000000001", "rad.alpha");
        var loader = new ModuleLoader(new FakeModuleActivator(_ => new NoOpModule()), new FakeDisabledModulesStore(),
            ribbonSync: new FakeModuleRibbonSync());
        try
        {
            loader.LoadAllWithoutStartup(root, new object(), new CoreConfig());
            var owner = loader.Modules.Single(m => m.State == ModuleState.Active);

            loader.ReloadModule(owner.Manifest!.Guid, new object());

            Assert.Equal(ModuleState.Active, owner.State);
            Assert.Single(loader.Modules, m => m.State == ModuleState.Error);
        }
        finally
        {
            CleanUp(loader, root);
        }
    }
}
