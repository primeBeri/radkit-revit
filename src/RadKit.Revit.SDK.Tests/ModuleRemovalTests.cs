using System;
using System.IO;
using System.Linq;
using RadKit.Revit.Core.Updates;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>TASK-171: removing a module's folder (moved to <c>Staging\removed\</c>, or pending while a file in it is open),
/// finishing a pending removal at the next start, and the shared data directory. Revit-free.</summary>
public sealed class ModuleRemovalTests : IDisposable
{
    private static readonly Guid ModuleGuid = Guid.Parse("17100000-0000-0000-0000-000000000001");

    private readonly string _root = Path.Combine(Path.GetTempPath(), "RadKit.Tests", "removal-" + Guid.NewGuid().ToString("N"));
    private string Staging => Path.Combine(_root, "Staging");
    private string Modules => Path.Combine(_root, "Modules");
    private string Removed => Path.Combine(Staging, ModuleRemoval.RemovedDirName);
    private string ModuleFolder => Path.Combine(Modules, "alpha-module");

    public ModuleRemovalTests()
    {
        Directory.CreateDirectory(ModuleFolder);
        File.WriteAllText(Path.Combine(ModuleFolder, "module.huml"), "id: \"alpha-module\"");
        Directory.CreateDirectory(Staging);
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch { /* best effort */ }
    }

    [Fact]
    public void Remove_MovesTheFolderIntoStagingRemoved()
    {
        var result = ModuleRemoval.Remove(Staging, Modules, ModuleFolder, ModuleGuid);

        Assert.Equal(RemovalOutcome.Removed, result.Outcome);
        Assert.False(Directory.Exists(ModuleFolder));
        var moved = Assert.Single(Directory.GetDirectories(Removed));
        Assert.StartsWith(ModuleGuid.ToString("N"), Path.GetFileName(moved));
        Assert.True(File.Exists(Path.Combine(moved, "module.huml")));
        Assert.Empty(Directory.GetFiles(Removed, "*" + ModuleRemoval.PendingExtension));
    }

    [Fact]
    public void Remove_WhileAFileInTheFolderIsOpen_IsPending_AndLeavesAMarkerNamingTheFolder()
    {
        using (File.Open(Path.Combine(ModuleFolder, "module.huml"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            var result = ModuleRemoval.Remove(Staging, Modules, ModuleFolder, ModuleGuid);

            Assert.Equal(RemovalOutcome.Pending, result.Outcome);
            Assert.Contains("next start", result.Message);
        }
        Assert.True(Directory.Exists(ModuleFolder), "nothing is half-moved");
        var marker = Assert.Single(Directory.GetFiles(Removed, "*" + ModuleRemoval.PendingExtension));
        Assert.Equal(ModuleGuid.ToString("D") + ModuleRemoval.PendingExtension, Path.GetFileName(marker));
        Assert.Equal("alpha-module", File.ReadAllText(marker).Trim());
    }

    [Fact]
    public void Remove_DiscardsAStagedUpdateOfTheModule_SoTheNextStartDoesNotReinstallIt()
    {
        var staged = Path.Combine(Staging, ModuleGuid.ToString("D"));
        Directory.CreateDirectory(staged);
        File.WriteAllText(Path.Combine(staged, "module.huml"), "id: \"alpha-module\"");

        Assert.Equal(RemovalOutcome.Removed, ModuleRemoval.Remove(Staging, Modules, ModuleFolder, ModuleGuid).Outcome);

        Assert.False(Directory.Exists(staged));
    }

    [Fact]
    public void Remove_WhileAnUpdateOfTheModuleIsStillJournalled_IsRefused_AndTouchesNothing()
    {
        File.WriteAllText(Path.Combine(Staging, ModuleGuid.ToString("D") + ".journal"), "step=begin");

        var result = ModuleRemoval.Remove(Staging, Modules, ModuleFolder, ModuleGuid);

        Assert.Equal(RemovalOutcome.Refused, result.Outcome);
        Assert.Contains("restart Revit", result.Message);
        Assert.True(Directory.Exists(ModuleFolder));
    }

    [Fact]
    public void Remove_AFolderOutsideTheModulesDirectory_IsRefused()
    {
        var outside = Path.Combine(_root, "elsewhere");
        Directory.CreateDirectory(outside);

        var result = ModuleRemoval.Remove(Staging, Modules, outside, ModuleGuid);

        Assert.Equal(RemovalOutcome.Refused, result.Outcome);
        Assert.True(Directory.Exists(outside));
    }

    [Fact]
    public void FinishPending_MovesTheFolderOnceItIsFree_AndReportsTheModuleFinished()
    {
        using (File.Open(Path.Combine(ModuleFolder, "module.huml"), FileMode.Open, FileAccess.Read, FileShare.Read))
            ModuleRemoval.Remove(Staging, Modules, ModuleFolder, ModuleGuid);

        var finished = ModuleRemoval.FinishPending(Staging, Modules);

        Assert.Equal(new[] { ModuleGuid }, finished);
        Assert.False(Directory.Exists(ModuleFolder));
        Assert.Empty(Directory.GetFiles(Removed, "*" + ModuleRemoval.PendingExtension));
    }

    [Fact]
    public void FinishPending_WhileTheFolderIsStillInUse_KeepsTheMarker()
    {
        var file = Path.Combine(ModuleFolder, "module.huml");
        using var open = File.Open(file, FileMode.Open, FileAccess.Read, FileShare.Read);
        ModuleRemoval.Remove(Staging, Modules, ModuleFolder, ModuleGuid);

        Assert.Empty(ModuleRemoval.FinishPending(Staging, Modules));

        Assert.True(Directory.Exists(ModuleFolder));
        Assert.Single(Directory.GetFiles(Removed, "*" + ModuleRemoval.PendingExtension));
    }

    [Fact]
    public void FinishPending_AMarkerNamingAFolderOutsideTheModulesDirectory_IsDropped_AndNothingIsMoved()
    {
        Directory.CreateDirectory(Removed);
        var victim = Path.Combine(_root, "victim");
        Directory.CreateDirectory(victim);
        File.WriteAllText(Path.Combine(Removed, ModuleGuid.ToString("D") + ModuleRemoval.PendingExtension), @"..\victim");

        var finished = ModuleRemoval.FinishPending(Staging, Modules);

        Assert.Equal(new[] { ModuleGuid }, finished); // nothing left to wait for: the module is no longer kept disabled
        Assert.True(Directory.Exists(victim));
        Assert.Empty(Directory.GetFiles(Removed, "*" + ModuleRemoval.PendingExtension));
    }

    [Fact]
    public void FinishPending_WithNothingPending_ReturnsNone_AndPrunesEarlierRemovals()
    {
        ModuleRemoval.Remove(Staging, Modules, ModuleFolder, ModuleGuid);
        Assert.Single(Directory.GetDirectories(Removed));

        Assert.Empty(ModuleRemoval.FinishPending(Staging, Modules));

        Assert.Empty(Directory.GetDirectories(Removed)); // a removed folder is deleted at the next start
    }

    [Fact]
    public void DeleteDataDirectory_DeletesTheModulesFolderUnderTheDataRoot()
    {
        var dataRoot = Path.Combine(_root, "Data");
        Directory.CreateDirectory(Path.Combine(dataRoot, "alpha-module"));
        File.WriteAllText(Path.Combine(dataRoot, "alpha-module", "settings.json"), "{}");
        Directory.CreateDirectory(Path.Combine(dataRoot, "beta-module"));

        Assert.Null(ModuleRemoval.DeleteDataDirectory(dataRoot, "alpha-module"));

        Assert.False(Directory.Exists(Path.Combine(dataRoot, "alpha-module")));
        Assert.True(Directory.Exists(Path.Combine(dataRoot, "beta-module")));
    }

    [Theory]
    [InlineData("..")]
    [InlineData(@"..\Modules")]
    [InlineData("")]
    public void DeleteDataDirectory_AnIdThatLeavesTheDataRoot_DeletesNothing(string id)
    {
        var dataRoot = Path.Combine(_root, "Data");
        Directory.CreateDirectory(dataRoot);

        Assert.NotNull(ModuleRemoval.DeleteDataDirectory(dataRoot, id));

        Assert.True(Directory.Exists(dataRoot));
        Assert.True(Directory.Exists(Modules));
    }

    // ---------------------------------------------------------------- TASK-171 review

    [Fact]
    public void Remove_WithoutAGuid_LeavesTheStagedUpdateAlone_AndRefusesWhenHeld()
    {
        // A duplicate of another module's GUID, or a folder whose manifest never parsed: nothing keyed by a GUID is its own.
        var staged = Path.Combine(Staging, ModuleGuid.ToString("D"));
        Directory.CreateDirectory(staged);

        RemovalResult held;
        using (File.Open(Path.Combine(ModuleFolder, "module.huml"), FileMode.Open, FileAccess.Read, FileShare.Read))
            held = ModuleRemoval.Remove(Staging, Modules, ModuleFolder, guid: null);

        Assert.Equal(RemovalOutcome.Refused, held.Outcome);
        Assert.Contains("Close it", held.Message);
        Assert.True(Directory.Exists(ModuleFolder));
        Assert.False(Directory.Exists(Removed) && Directory.GetFiles(Removed, "*" + ModuleRemoval.PendingExtension).Length > 0);

        Assert.Equal(RemovalOutcome.Removed, ModuleRemoval.Remove(Staging, Modules, ModuleFolder, guid: null).Outcome);
        Assert.False(Directory.Exists(ModuleFolder));
        Assert.True(Directory.Exists(staged), "another module's staged update stays");
    }

    [Fact]
    public void Remove_Succeeding_DropsAMarkerLeftByAnEarlierPendingRemoval()
    {
        Directory.CreateDirectory(Removed);
        var marker = Path.Combine(Removed, ModuleGuid.ToString("D") + ModuleRemoval.PendingExtension);
        File.WriteAllText(marker, "alpha-module");

        Assert.Equal(RemovalOutcome.Removed, ModuleRemoval.Remove(Staging, Modules, ModuleFolder, ModuleGuid).Outcome);

        Assert.False(File.Exists(marker), "a stale marker would remove whatever is later put in that folder");
    }

    [Fact]
    public void FinishPending_AFolderNowHoldingAnotherModule_IsLeftAlone_AndTheMarkerDropped()
    {
        Directory.CreateDirectory(Removed);
        var marker = Path.Combine(Removed, ModuleGuid.ToString("D") + ModuleRemoval.PendingExtension);
        File.WriteAllText(marker, "alpha-module");
        var other = Guid.Parse("17100000-0000-0000-0000-000000000002");
        File.WriteAllText(Path.Combine(ModuleFolder, "module.huml"), $"guid: \"{other:D}\"\nid: \"another-module\"\n");

        var finished = ModuleRemoval.FinishPending(Staging, Modules);

        Assert.True(Directory.Exists(ModuleFolder), "a module put in that folder since is not the one removed");
        Assert.False(File.Exists(marker));
        Assert.Equal(new[] { ModuleGuid }, finished);
    }

    [Fact]
    public void FinishPending_DeletesARemovedFolderHoldingAReadOnlyFile()
    {
        var earlier = Path.Combine(Removed, ModuleGuid.ToString("N") + "-1");
        Directory.CreateDirectory(earlier);
        var file = Path.Combine(earlier, "locked-by-attribute.dll");
        File.WriteAllText(file, "x");
        File.SetAttributes(file, FileAttributes.ReadOnly);

        ModuleRemoval.FinishPending(Staging, Modules);

        Assert.False(Directory.Exists(earlier));
    }

    [Theory]
    [InlineData("")]
    [InlineData(".")]
    [InlineData("sub\\child")]
    [InlineData("..\\Staging")]
    public void FinishPending_AMarkerNotNamingAFolderDirectlyInModules_TouchesNothing(string name)
    {
        var nested = Path.Combine(Modules, "sub", "child");
        Directory.CreateDirectory(nested);
        Directory.CreateDirectory(Removed);
        var marker = Path.Combine(Removed, ModuleGuid.ToString("D") + ModuleRemoval.PendingExtension);
        File.WriteAllText(marker, name);

        ModuleRemoval.FinishPending(Staging, Modules);

        Assert.True(Directory.Exists(Modules));
        Assert.True(Directory.Exists(nested));
        Assert.True(Directory.Exists(ModuleFolder));
        Assert.True(Directory.Exists(Staging));
        Assert.False(File.Exists(marker));
    }

    [Fact]
    public void CancelPending_DropsTheMarker_AndIsQuietWhenThereIsNone()
    {
        ModuleRemoval.CancelPending(Staging, ModuleGuid); // no removed folder at all
        Directory.CreateDirectory(Removed);
        var marker = Path.Combine(Removed, ModuleGuid.ToString("D") + ModuleRemoval.PendingExtension);
        File.WriteAllText(marker, "alpha-module");

        ModuleRemoval.CancelPending(Staging, ModuleGuid);

        Assert.False(File.Exists(marker));
    }

    [Fact]
    public void DeleteDataDirectory_AnIdThatIsNotAPlainFolderName_IsRefused()
    {
        var dataRoot = Path.Combine(_root, "Data");
        var other = Path.Combine(dataRoot, "b");
        Directory.CreateDirectory(other);

        var problem = ModuleRemoval.DeleteDataDirectory(dataRoot, "a\\..\\b");

        Assert.NotNull(problem);
        Assert.True(Directory.Exists(other), "another module's settings");
    }

    [Theory]
    [InlineData("D:\\", "D:\\X", "X")]
    [InlineData("D:\\Modules", "D:\\Modules\\X\\", "X")]
    [InlineData("D:\\Modules", "D:\\Modules", null)]
    [InlineData("D:\\Modules", "D:\\Modules\\X\\Y", null)]
    public void ContainedName_IsTheNameOfADirectChildOnly_ADriveRootIncluded(string root, string folder, string? expected)
    {
        Assert.Equal(expected, ModuleRemoval.ContainedName(root, folder));
    }
}
