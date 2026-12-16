using System;
using System.IO;
using System.Linq;
using RadKit.Revit.Core.Config;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.UI;
using Xunit;
using static RadKit.Revit.SDK.Tests.LoaderTestModules;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-304: a module whose module.huml never parsed has no GUID, so the developer loop and Retry find it by its folder.
/// Once fixed it loads, unless what it now declares belongs to another module: then it is refused like any duplicate.
/// </summary>
public sealed partial class ModuleLifecycleTests
{
    private const string BrokenHuml = "%HUML v0.2.0\nguid: [\n";

    [Fact]
    public void ReloadModuleAt_AModuleWhoseManifestNeverParsed_LoadsOnceItIsFixed()
    {
        var folder = LifecycleFolder;
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "module.huml"), BrokenHuml);
        var loader = Load(new FakeModuleActivator(_ => new NoOpModule()), store: null, ModuleState.Error);
        var record = Assert.Single(loader.Modules);
        Assert.Null(record.Manifest);

        WriteValidModule(ModulesDir, "lifecycle-module", ModuleGuid.ToString(), ModuleId);
        loader.ReloadModuleAt(folder, new object(), out var warning);

        Assert.True(record.State == ModuleState.Active, record.ErrorMessage);
        Assert.Equal(ModuleGuid, record.Manifest!.Guid);
        Assert.Null(warning);
        Assert.Contains($"Sync:{ModuleId}:Active", _ribbon.Calls);
    }

    [Fact]
    public void ReloadModuleAt_StillBroken_StaysError_WithTheParseFailure()
    {
        var folder = LifecycleFolder;
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "module.huml"), BrokenHuml);
        var loader = Load(new FakeModuleActivator(_ => new NoOpModule()), store: null, ModuleState.Error);
        var record = Assert.Single(loader.Modules);

        Assert.Null(loader.ReloadModuleAt(folder, new object(), out _));

        Assert.Equal(ModuleState.Error, record.State);
        Assert.StartsWith("Failed to parse module.huml", record.ErrorMessage);
    }

    [Theory]
    [InlineData(true)]  // it now declares the owner's GUID
    [InlineData(false)] // it now declares the owner's id, under a GUID of its own
    public void ReloadModuleAt_AFixedFolderDeclaringAnotherModulesIdentity_IsRefused_AndTheOwnerStaysTheOwner(bool byGuid)
    {
        // At the scan the broken folder had no identity, so the later folder took it. Ownership by scan order would hand
        // it to the fixed folder, which sorts first: two Active modules under one GUID, or, refused but keeping its
        // manifest, the owner's next reload refused as the duplicate, and its Disable or update reaching the copy.
        var (fixedRecord, owner) = RefuseARetryBesideALaterOwner(
            byGuid ? ModuleGuid : Guid.NewGuid(), byGuid ? "rad.test.other-id" : ModuleId);

        Assert.Equal(ModuleState.Error, fixedRecord.State);
        Assert.StartsWith("Duplicate module", fixedRecord.ErrorMessage);
        Assert.Contains("b-owner", fixedRecord.ErrorMessage);
        Assert.Null(fixedRecord.Manifest); // it keeps no identity
        Assert.Equal(ModuleState.Active, owner.State);
        Assert.True(_loader!.OwnsGuid(owner));
        var row = ModuleRowModel.From(fixedRecord, offeredVersion: null, _loader.OwnsGuid(fixedRecord));
        Assert.True(row.CanReload); // still retryable by its folder, once its identity is its own
        Assert.Equal("a-broken", row.Title);

        Assert.NotNull(_loader.ReloadModuleAt(owner.DirectoryPath, new object(), out _));
        Assert.Equal(ModuleState.Active, owner.State);
        _loader.DisableModule(ModuleGuid);
        Assert.Equal(ModuleState.Disabled, owner.State);
        Assert.Equal(ModuleState.Error, fixedRecord.State);
    }

    [Fact]
    public void ARefusedRetry_GivenAnIdentityOfItsOwn_Loads()
    {
        var (fixedRecord, owner) = RefuseARetryBesideALaterOwner(ModuleGuid, "rad.test.other-id");

        WriteValidModule(ModulesDir, "a-broken", Guid.NewGuid().ToString(), "rad.test.fixed");
        Assert.NotNull(_loader!.ReloadModuleAt(fixedRecord.DirectoryPath, new object(), out _));

        Assert.True(fixedRecord.State == ModuleState.Active, fixedRecord.ErrorMessage);
        Assert.Equal(ModuleState.Active, owner.State);
    }

    [Fact]
    public void ARetriedModuleOnTheDisabledList_EndsDisabled_AsTheScanWouldLeaveIt()
    {
        // Disabled in an earlier session, its module.huml broke since: the scan fails before reading the list.
        var folder = LifecycleFolder;
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "module.huml"), BrokenHuml);
        var loader = Load(new FakeModuleActivator(_ => new NoOpModule()), new FakeDisabledModulesStore(ModuleGuid), ModuleState.Error);
        var record = Assert.Single(loader.Modules);

        WriteValidModule(ModulesDir, "lifecycle-module", ModuleGuid.ToString(), ModuleId);
        Assert.Null(loader.ReloadModuleAt(folder, new object(), out _));

        Assert.Equal(ModuleState.Disabled, record.State);
        Assert.True(record.IsDisabled);
        Assert.DoesNotContain(_ribbon.Calls, call => call.StartsWith("Sync:", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(true)]  // its module.huml now declares the later module's GUID
    [InlineData(false)] // its module.huml now declares the later module's id, under its own GUID
    public void ReloadModuleAt_AnActiveModuleWhoseIdentityNowBelongsToALaterModule_IsRefused_AndTheOtherStaysTheOwner(bool byGuid)
    {
        // TASK-376: checked against the earlier records only, it loaded beside the later owner under one GUID.
        var otherGuid = Guid.NewGuid();
        WriteValidModule(ModulesDir, "a-edited", ModuleGuid.ToString(), ModuleId);
        WriteValidModule(ModulesDir, "b-other", otherGuid.ToString(), "rad.test.other");
        _loader = new ModuleLoader(new FakeModuleActivator(_ => new NoOpModule()), new FakeDisabledModulesStore(), ribbonSync: _ribbon);
        _loader.LoadAllWithoutStartup(ModulesDir, new object(), new CoreConfig { ModulesDirectory = ModulesDir });
        var edited = _loader.Modules.Single(m => m.DirectoryPath.EndsWith("a-edited", StringComparison.Ordinal));
        var other = _loader.Modules.Single(m => m.DirectoryPath.EndsWith("b-other", StringComparison.Ordinal));
        Assert.All(_loader.Modules, m => Assert.Equal(ModuleState.Active, m.State));

        WriteValidModule(ModulesDir, "a-edited", byGuid ? otherGuid.ToString() : ModuleGuid.ToString(), byGuid ? ModuleId : "rad.test.other");
        Assert.Null(_loader.ReloadModuleAt(edited.DirectoryPath, new object(), out _));

        Assert.Equal(ModuleState.Error, edited.State);
        Assert.StartsWith("Duplicate module", edited.ErrorMessage);
        Assert.Null(edited.Manifest); // it keeps no identity, so no lookup by GUID or scan order reaches it
        Assert.True(_loader.OwnsGuid(other));
        Assert.NotNull(_loader.ReloadModuleAt(other.DirectoryPath, new object(), out _));
        _loader.DisableModule(otherGuid);
        Assert.Equal(ModuleState.Disabled, other.State);
        Assert.Equal(ModuleState.Error, edited.State);
    }

    [Fact]
    public void ReloadModuleAt_AnActiveModuleGivenAnIdentityNoOtherModuleHas_Loads()
    {
        var loader = LoadOne(new FakeModuleActivator(_ => new NoOpModule()));
        var record = Assert.Single(loader.Modules);
        var fresh = Guid.NewGuid();

        WriteValidModule(ModulesDir, "lifecycle-module", fresh.ToString(), "rad.test.renamed");
        Assert.NotNull(loader.ReloadModuleAt(LifecycleFolder, new object(), out _));

        Assert.Equal(ModuleState.Active, record.State);
        Assert.Equal(fresh, record.Manifest!.Guid);
    }

    /// <summary>"a-broken" fails to parse at the scan, "b-owner" loads; "a-broken" is then fixed to declare
    /// <paramref name="guid"/> and <paramref name="id"/>, and its retry is refused.</summary>
    private (ModuleRecordState Fixed, ModuleRecordState Owner) RefuseARetryBesideALaterOwner(Guid guid, string id)
    {
        var broken = Path.Combine(ModulesDir, "a-broken");
        Directory.CreateDirectory(broken);
        File.WriteAllText(Path.Combine(broken, "module.huml"), BrokenHuml);
        WriteValidModule(ModulesDir, "b-owner", ModuleGuid.ToString(), ModuleId);
        _loader = new ModuleLoader(new FakeModuleActivator(_ => new NoOpModule()), new FakeDisabledModulesStore(), ribbonSync: _ribbon);
        _loader.LoadAllWithoutStartup(ModulesDir, new object(), new CoreConfig { ModulesDirectory = ModulesDir });
        var fixedRecord = _loader.Modules.Single(m => m.DirectoryPath == broken);
        var owner = _loader.Modules.Single(m => m.DirectoryPath.EndsWith("b-owner", StringComparison.Ordinal));
        Assert.Equal(ModuleState.Active, owner.State);

        WriteValidModule(ModulesDir, "a-broken", guid.ToString(), id);
        _ribbon.Calls.Clear();
        Assert.Null(_loader.ReloadModuleAt(broken, new object(), out _));
        Assert.Empty(_ribbon.Calls); // the owner was not touched
        return (fixedRecord, owner);
    }

    [Fact]
    public void ReloadModuleAt_AnActiveModule_ReloadsIt_AsByGuid()
    {
        var loader = LoadOne(new FakeModuleActivator(_ => new NoOpModule()));
        _ribbon.Calls.Clear();

        Assert.NotNull(loader.ReloadModuleAt(LifecycleFolder, new object(), out _));

        Assert.Equal(ModuleState.Active, Assert.Single(loader.Modules).State);
        Assert.Equal(new[] { $"Hide:{ModuleId}:Active", $"Sync:{ModuleId}:Active" }, _ribbon.Calls);
    }

    [Fact]
    public void ReloadModuleAt_AFolderTheLoaderDoesNotKnow_DoesNothing()
    {
        var loader = LoadOne(new FakeModuleActivator(_ => new NoOpModule()));

        Assert.Null(loader.ReloadModuleAt(Path.Combine(ModulesDir, "nowhere"), new object(), out var warning));
        Assert.Null(warning);
    }

    [Fact]
    public void ReloadModuleAt_ANeverParsedModuleWaitingForARestart_IsRefused_WithItsReason()
    {
        var folder = LifecycleFolder;
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "module.huml"), BrokenHuml);
        var loader = Load(new FakeModuleActivator(_ => new NoOpModule()), store: null, ModuleState.Error);
        var record = Assert.Single(loader.Modules);
        record.UnloadTimedOut = true; // by hand: the rule, not a path that reaches it today
        WriteValidModule(ModulesDir, "lifecycle-module", ModuleGuid.ToString(), ModuleId);

        Assert.Null(loader.ReloadModuleAt(folder, new object(), out var warning));

        Assert.Equal(ModuleState.Error, record.State);
        Assert.Contains("lifecycle-module", warning);
    }

    [Fact]
    public void ARecordWithNoGuid_IsRetryableByItsFolder_AndARebuildInItRoutesToIt()
    {
        var folder = LifecycleFolder;
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "module.huml"), BrokenHuml);
        var loader = Load(new FakeModuleActivator(_ => new NoOpModule()), store: null, ModuleState.Error);
        var record = Assert.Single(loader.Modules);

        Assert.True(ErrorRecovery.CanRetry(record, loader.Modules));
        Assert.Same(record, ModuleChangeRouter.RouteRebuild(Path.Combine(folder, "bin", "fake.dll"), loader.Modules));
    }
}
