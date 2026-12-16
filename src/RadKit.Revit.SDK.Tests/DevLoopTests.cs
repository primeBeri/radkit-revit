using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RadKit.Revit.Core.Commands;
using RadKit.Revit.Core.Loader;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>Builds loader records for the dev-loop tests; no module is loaded.</summary>
internal static class DevLoopRecords
{
    public static readonly string Root = Path.Combine(Path.GetTempPath(), "radkit-devloop-tests", "Modules");

    public static ModuleRecordState Record(string folder, ModuleState state = ModuleState.Active) => new()
    {
        DirectoryPath = Path.Combine(Root, folder),
        Manifest = new ModuleManifest { Guid = Guid.NewGuid(), Id = folder },
        State = state,
    };
}

/// <summary>TASK-191 (CQ-34): the developer-reload queue that DevReloadHandler drains on the API thread.</summary>
public class PendingReloadQueueTests
{
    [Fact]
    public void Drain_ReturnsEveryQueuedModule_WhenSeveralAreQueuedBeforeOneDrain()
    {
        // TASK-065 regression (commit 29ee1d9): a solution rebuild fires several debounce timers before
        // ExternalEvent.Raise() coalesces them into one Execute. A single pending slot kept only the last.
        var a = DevLoopRecords.Record("A");
        var b = DevLoopRecords.Record("B");
        var c = DevLoopRecords.Record("C");
        var queue = new PendingReloadQueue();

        queue.Add(a.DirectoryPath);
        queue.Add(b.DirectoryPath);
        queue.Add(c.DirectoryPath);
        var drained = queue.Drain(operationInProgress: false, new[] { a, b, c });

        Assert.Equal(new[] { a, b, c }, drained);
    }

    [Fact]
    public void Add_CoalescesRepeatsOfTheSameModule()
    {
        var a = DevLoopRecords.Record("A");
        var queue = new PendingReloadQueue();

        queue.Add(a.DirectoryPath);
        queue.Add(a.DirectoryPath);

        Assert.Equal(new[] { a }, queue.Drain(false, new[] { a }));
    }

    [Fact]
    public void Drain_EmptiesTheQueue()
    {
        var a = DevLoopRecords.Record("A");
        var queue = new PendingReloadQueue();
        queue.Add(a.DirectoryPath);

        queue.Drain(false, new[] { a });

        Assert.Empty(queue.Drain(false, new[] { a }));
    }

    [Fact]
    public void Drain_WhileAnOperationIsInProgress_DefersWithoutDraining()
    {
        // INT-01: Module Management is mid-operation. The modules are still rebuilt on disk, so the
        // next raise must still prompt for them.
        var a = DevLoopRecords.Record("A");
        var queue = new PendingReloadQueue();
        queue.Add(a.DirectoryPath);

        Assert.Empty(queue.Drain(operationInProgress: true, new[] { a }));
        Assert.Equal(new[] { a }, queue.Drain(operationInProgress: false, new[] { a }));
    }

    [Theory]
    [InlineData(ModuleState.Disabled)]
    [InlineData(ModuleState.Unloaded)]
    [InlineData(ModuleState.Unloading)]
    [InlineData(ModuleState.Loading)]
    public void Drain_SkipsModulesThatAreNoLongerActive(ModuleState state)
    {
        var active = DevLoopRecords.Record("Active");
        var other = DevLoopRecords.Record("Other", state);
        var queue = new PendingReloadQueue();
        queue.Add(active.DirectoryPath);
        queue.Add(other.DirectoryPath);

        Assert.Equal(new[] { active }, queue.Drain(false, new[] { active, other }));
    }

    [Fact]
    public void Drain_KeepsAModuleInErrorThatCanBeRetried_AndSkipsOnesThatCannot()
    {
        // TASK-105: rebuilding a module in Error prompts like any rebuild. Not when it is disabled (INT-02), did not
        // unload, or is a duplicate copy of another folder's GUID (TASK-179).
        var retry = DevLoopRecords.Record("Retry", ModuleState.Error);
        var disabled = DevLoopRecords.Record("Disabled", ModuleState.Error);
        disabled.IsDisabled = true;
        var leaked = DevLoopRecords.Record("Leaked", ModuleState.Error);
        leaked.UnloadTimedOut = true;
        var owner = DevLoopRecords.Record("Owner");
        var copy = DevLoopRecords.Record("Copy", ModuleState.Error);
        copy.Manifest = new ModuleManifest { Guid = owner.Manifest!.Guid, Id = "Copy" };
        var queue = new PendingReloadQueue();
        foreach (var record in new[] { retry, disabled, leaked, owner, copy })
            queue.Add(record.DirectoryPath);

        // Each entry names its own folder (TASK-304): the copy's is skipped, never routed to the owner by their GUID.
        Assert.Equal(new[] { retry, owner }, queue.Drain(false, new[] { retry, disabled, leaked, owner, copy }));
    }

    [Fact]
    public void Drain_KeepsAModuleWhoseManifestNeverParsed_FoundByItsFolder()
    {
        // TASK-304: no GUID to queue it by; once its module.huml is fixed, rebuilding it prompts like any rebuild.
        var neverParsed = DevLoopRecords.Record("NeverParsed", ModuleState.Error);
        neverParsed.Manifest = null;
        var queue = new PendingReloadQueue();
        queue.Add(neverParsed.DirectoryPath);

        Assert.Equal(new[] { neverParsed }, queue.Drain(false, new[] { neverParsed }));
    }

    [Fact]
    public void Add_CoalescesOneFolderWhateverItsCase()
    {
        // Windows paths: the watcher's spelling of a folder and the loader's may differ in case only.
        var a = DevLoopRecords.Record("A");
        var queue = new PendingReloadQueue();
        queue.Add(a.DirectoryPath.ToUpperInvariant());
        queue.Add(a.DirectoryPath.ToLowerInvariant());

        Assert.Equal(new[] { a }, queue.Drain(false, new[] { a }));
    }

    [Fact]
    public void Drain_SkipsAModuleTheLoaderNoLongerKnows()
    {
        var queue = new PendingReloadQueue();
        queue.Add(Path.Combine(DevLoopRecords.Root, "Gone"));

        Assert.Empty(queue.Drain(false, Array.Empty<ModuleRecordState>()));
    }

    [Fact]
    public void Remove_DropsAQueuedModule()
    {
        // A module disabled after its timer fired but before Execute ran must not be prompted for.
        var a = DevLoopRecords.Record("A");
        var b = DevLoopRecords.Record("B");
        var queue = new PendingReloadQueue();
        queue.Add(a.DirectoryPath);
        queue.Add(b.DirectoryPath);

        queue.Remove(a.DirectoryPath);

        Assert.Equal(new[] { b }, queue.Drain(false, new[] { a, b }));
    }

    [Fact]
    public async Task AddRacingDrain_YieldsEveryModuleExactlyOnce()
    {
        // FSW debounce timers Add on thread-pool threads while the API thread drains. Without the lock the
        // List/HashSet pair corrupts or a GUID is lost or drained twice.
        var records = Enumerable.Range(0, 2000).Select(i => DevLoopRecords.Record($"M{i}")).ToList();
        var queue = new PendingReloadQueue();
        var drained = new ConcurrentBag<ModuleRecordState>();
        var adding = true;

        var drainer = Task.Run(() =>
        {
            while (Volatile.Read(ref adding))
                foreach (var r in queue.Drain(false, records)) drained.Add(r);
        }, TestContext.Current.CancellationToken);
        Parallel.ForEach(records, r => queue.Add(r.DirectoryPath));
        Volatile.Write(ref adding, false);
        await drainer;
        foreach (var r in queue.Drain(false, records)) drained.Add(r);

        Assert.Equal(records.Count, drained.Count);
        Assert.Equal(records.Count, drained.Distinct().Count());
    }
}

/// <summary>TASK-191: the text of the one combined reload prompt.</summary>
public class DevReloadPromptTests
{
    [Fact]
    public void Build_ForOneModule_NamesItAndOffersReload()
    {
        var prompt = DevReloadPrompt.Build(new[] { DevLoopRecords.Record("Alpha") });

        Assert.Equal("Module 'Alpha' was rebuilt. Reload it now?", prompt.Content);
        Assert.Equal("Reload", prompt.ReloadLabel);
    }

    [Fact]
    public void Build_ForSeveralModules_ListsThemAndOffersReloadAll()
    {
        var prompt = DevReloadPrompt.Build(new[] { DevLoopRecords.Record("Alpha"), DevLoopRecords.Record("Beta") });

        Assert.Equal("2 modules were rebuilt:\n  • Alpha\n  • Beta\n\nReload them now?", prompt.Content);
        Assert.Equal("Reload all", prompt.ReloadLabel);
    }

    [Fact]
    public void Build_NamesAModuleWhoseManifestNeverParsed_ByItsFolder()
    {
        var record = DevLoopRecords.Record("Broken", ModuleState.Error);
        record.Manifest = null;

        Assert.Equal("Module 'Broken' was rebuilt. Reload it now?", DevReloadPrompt.Build(new[] { record }).Content);
    }

    [Fact]
    public void Build_FallsBackToTheGuid_WhenAModuleHasNoId()
    {
        var record = DevLoopRecords.Record("Alpha");
        record.Manifest!.Id = string.Empty;

        var prompt = DevReloadPrompt.Build(new[] { record });

        Assert.Contains(record.Manifest.Guid.ToString(), prompt.Content);
    }
}

/// <summary>TASK-191 (CQ-39): which module a changed file belongs to.</summary>
public class ModuleChangeRouterTests
{
    [Fact]
    public void RouteRebuild_TakesAModuleInErrorThatCanBeRetried_RouteForIconsDoesNot()
    {
        // TASK-105: a DLL rebuild reaches a module in Error; an icon refresh needs a live ribbon, so stays Active-only.
        var broken = DevLoopRecords.Record("Broken", ModuleState.Error);
        var file = Path.Combine(broken.DirectoryPath, "Broken.dll");

        Assert.Same(broken, ModuleChangeRouter.RouteRebuild(file, new[] { broken }));
        Assert.Null(ModuleChangeRouter.Route(file, new[] { broken }));

        broken.UnloadTimedOut = true;
        Assert.Null(ModuleChangeRouter.RouteRebuild(file, new[] { broken }));
    }

    [Fact]
    public void Route_ToTheModuleWhoseFolderHoldsTheFile_NotASiblingWithTheSamePrefix()
    {
        // X.Draw sorts first and is a bare-string prefix of X.DrawingSet's folder.
        var draw = DevLoopRecords.Record("X.Draw");
        var drawingSet = DevLoopRecords.Record("X.DrawingSet");

        var routed = ModuleChangeRouter.Route(
            Path.Combine(drawingSet.DirectoryPath, "X.DrawingSet.dll"), new[] { draw, drawingSet });

        Assert.Same(drawingSet, routed);
    }

    [Fact]
    public void Route_AFileUnderASiblingWithTheSamePrefix_RoutesNowhere_WhenOnlyTheShorterIsAModule()
    {
        // TASK-222: the longest match hides a missing separator check when both folders are modules. Here only Alpha is
        // (the updater's backup folder sits beside it), so a bare-string prefix would route the backup's DLL to Alpha.
        var alpha = DevLoopRecords.Record("Alpha");
        var backup = Path.Combine(DevLoopRecords.Root, "Alpha.backup-20261211", "Alpha.dll");

        Assert.Null(ModuleChangeRouter.Route(backup, new[] { alpha }));
        Assert.Null(ModuleChangeRouter.RouteRebuild(backup, new[] { alpha }));
    }

    [Fact]
    public void Route_PrefersTheLongestMatch_ForANestedModuleFolder()
    {
        var outer = DevLoopRecords.Record("Family");
        var inner = DevLoopRecords.Record(Path.Combine("Family", "Inner"));

        var routed = ModuleChangeRouter.Route(Path.Combine(inner.DirectoryPath, "Inner.dll"), new[] { outer, inner });

        Assert.Same(inner, routed);
    }

    [Fact]
    public void Route_MatchesFilesInSubfolders_AndIgnoresCase()
    {
        var alpha = DevLoopRecords.Record("Alpha");

        var routed = ModuleChangeRouter.Route(
            Path.Combine(alpha.DirectoryPath.ToUpperInvariant(), "icons", "run_D.png"), new[] { alpha });

        Assert.Same(alpha, routed);
    }

    [Fact]
    public void Route_TakesADirectoryPathWithATrailingSeparator()
    {
        var alpha = DevLoopRecords.Record("Alpha");
        var withSeparator = new ModuleRecordState
        {
            DirectoryPath = alpha.DirectoryPath + Path.DirectorySeparatorChar,
            Manifest = alpha.Manifest,
            State = ModuleState.Active,
        };

        Assert.Same(withSeparator, ModuleChangeRouter.Route(Path.Combine(alpha.DirectoryPath, "a.dll"), new[] { withSeparator }));
    }

    [Theory]
    [InlineData(ModuleState.Error)]
    [InlineData(ModuleState.Disabled)]
    [InlineData(ModuleState.Unloaded)]
    public void Route_IgnoresModulesThatAreNotActive(ModuleState state)
    {
        var alpha = DevLoopRecords.Record("Alpha", state);

        Assert.Null(ModuleChangeRouter.Route(Path.Combine(alpha.DirectoryPath, "Alpha.dll"), new[] { alpha }));
    }

    [Fact]
    public void Route_ReturnsNull_ForAFileOutsideEveryModule()
    {
        var alpha = DevLoopRecords.Record("Alpha");

        Assert.Null(ModuleChangeRouter.Route(Path.Combine(DevLoopRecords.Root, "stray.dll"), new[] { alpha }));
        Assert.Null(ModuleChangeRouter.Route(alpha.DirectoryPath, new[] { alpha }));
    }

    [Fact]
    public void IsActiveModuleIconDirectory_IsTrueOnlyForAnActiveModulesIconsFolder()
    {
        // IconRefreshHandler re-checks Active before refreshing a queued icon folder (icons.md).
        var alpha = DevLoopRecords.Record("Alpha");
        var beta = DevLoopRecords.Record("Beta", ModuleState.Disabled);
        var modules = new[] { alpha, beta };

        Assert.True(ModuleChangeRouter.IsActiveModuleIconDirectory(Path.Combine(alpha.DirectoryPath, "icons").ToUpperInvariant(), modules));
        Assert.False(ModuleChangeRouter.IsActiveModuleIconDirectory(Path.Combine(beta.DirectoryPath, "icons"), modules));
        Assert.False(ModuleChangeRouter.IsActiveModuleIconDirectory(Path.Combine(DevLoopRecords.Root, "Gamma", "icons"), modules));
    }

    [Fact]
    public void IsActiveModuleIconDirectory_MatchesAModulesDirectoryWrittenWithForwardSlashes()
    {
        // modules-directory is used as written (forward slashes avoid HUML escaping), and the watcher queues
        // Path.Combine(DirectoryPath, "icons"). Deriving the module folder back through GetDirectoryName
        // normalised '/' to the Windows separator and skipped every module (TASK-191 review).
        var alpha = new ModuleRecordState
        {
            // The FileSystemWatcher and EnumerateDirectories keep the root as written: "C:/…/Modules\Alpha".
            DirectoryPath = DevLoopRecords.Root.Replace(Path.DirectorySeparatorChar, '/') + Path.DirectorySeparatorChar + "Alpha",
            Manifest = new ModuleManifest { Guid = Guid.NewGuid(), Id = "Alpha" },
            State = ModuleState.Active,
        };

        Assert.True(ModuleChangeRouter.IsActiveModuleIconDirectory(Path.Combine(alpha.DirectoryPath, "icons"), new[] { alpha }));
    }
}
