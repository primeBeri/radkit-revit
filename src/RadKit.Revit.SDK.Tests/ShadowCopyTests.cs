using System.IO;
using RadKit.Revit.Core.Loader;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Covers LOAD-02: Shadow copy creates a complete copy of the module directory
/// under %TEMP%\RadKit\ShadowCopy\{moduleId}-{timestamp}\.
/// </summary>
public class ShadowCopyTests
{
    [Fact]
    public void ShadowCopy_CopiesAllFilesToTimestampedTempDirectory()
    {
        // LOAD-02: Given a module directory containing DLLs and support files,
        // ShadowCopyHelper.Copy(moduleDir, moduleId) must:
        // - Create %TEMP%\RadKit\ShadowCopy\{moduleId}-{timestamp}\
        // - Copy every file from the source directory (including subdirectories)
        // - Return the destination path
        // - Leave the source directory files intact (not moved)

        var sourceDir = Path.Combine(Path.GetTempPath(), "RadKit_ShadowCopyTest_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(sourceDir);

        // Create a subdirectory for nested file test
        var subDir = Path.Combine(sourceDir, "sub");
        Directory.CreateDirectory(subDir);

        // Write three dummy files (flat + nested)
        File.WriteAllText(Path.Combine(sourceDir, "module.dll"), "fake-dll-content");
        File.WriteAllText(Path.Combine(sourceDir, "module.deps.json"), "{}");
        File.WriteAllText(Path.Combine(subDir, "helper.dll"), "fake-helper-dll");

        string? destDir = null;

        try
        {
            destDir = ShadowCopyHelper.Copy(sourceDir, "test-module-id");

            // (a) Destination must exist
            Assert.True(Directory.Exists(destDir), $"Shadow copy directory does not exist: {destDir}");

            // (b) Destination must start with %TEMP%\RadKit\ShadowCopy
            var expectedPrefix = Path.Combine(Path.GetTempPath(), "RadKit", "ShadowCopy");
            Assert.StartsWith(expectedPrefix, destDir, StringComparison.OrdinalIgnoreCase);

            // (c) All three files must be present at same relative paths in destination
            Assert.True(File.Exists(Path.Combine(destDir, "module.dll")), "module.dll missing from shadow copy");
            Assert.True(File.Exists(Path.Combine(destDir, "module.deps.json")), "module.deps.json missing from shadow copy");
            Assert.True(File.Exists(Path.Combine(destDir, "sub", "helper.dll")), "sub/helper.dll missing from shadow copy");

            // (d) Source files must still exist (copy, not move)
            Assert.True(File.Exists(Path.Combine(sourceDir, "module.dll")), "Source module.dll was removed");
            Assert.True(File.Exists(Path.Combine(sourceDir, "module.deps.json")), "Source module.deps.json was removed");
            Assert.True(File.Exists(Path.Combine(subDir, "helper.dll")), "Source sub/helper.dll was removed");
        }
        finally
        {
            // Cleanup source
            if (Directory.Exists(sourceDir))
                Directory.Delete(sourceDir, recursive: true);

            // Cleanup destination
            if (destDir is not null && Directory.Exists(destDir))
                Directory.Delete(destDir, recursive: true);
        }
    }

    // ---- TASK-081 (MV-03): year-scoped shadow root ----

    [Fact]
    public void Copy_WithRevitYear_LandsUnderYearScopedSubtree()
    {
        var sourceDir = Path.Combine(Path.GetTempPath(), "RadKit_ShadowCopyTest_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(sourceDir);
        File.WriteAllText(Path.Combine(sourceDir, "module.dll"), "fake");
        string? destDir = null;

        try
        {
            destDir = ShadowCopyHelper.Copy(sourceDir, "year-scoped-module", 2026);

            // TASK-172 AC#2: under the year AND this process, so a same-year Revit's start-up never deletes it.
            var processRoot = Path.Combine(Path.GetTempPath(), "RadKit", "ShadowCopy", "2026", Environment.ProcessId.ToString());
            Assert.Equal(Path.GetFullPath(processRoot), Path.GetDirectoryName(Path.GetFullPath(destDir)), ignoreCase: true);
            Assert.True(File.Exists(Path.Combine(destDir, "module.dll")));
        }
        finally
        {
            Directory.Delete(sourceDir, recursive: true);
            if (destDir is not null && Directory.Exists(destDir))
                Directory.Delete(destDir, recursive: true);
        }
    }

    [Fact]
    public void CleanStale_OnlyTouchesItsOwnYearSubtree()
    {
        // Side-by-side isolation (the MV-03 headline): cleaning year A must never delete year B's
        // in-use copies. Use fake years to avoid interfering with real state on this machine.
        var root = Path.Combine(Path.GetTempPath(), "RadKit", "ShadowCopy");
        var mineDir = Path.Combine(root, "9026", DeadPid.ToString(), "mod-123");
        var otherDir = Path.Combine(root, "9025", DeadPid.ToString(), "mod-456");
        Directory.CreateDirectory(mineDir);
        Directory.CreateDirectory(otherDir);

        try
        {
            ShadowCopyHelper.CleanStale(9026);

            Assert.False(Directory.Exists(mineDir), "own-year stale copy should be removed");
            Assert.True(Directory.Exists(otherDir), "other year's copy must never be touched");
        }
        finally
        {
            foreach (var d in new[] { Path.Combine(root, "9026"), Path.Combine(root, "9025") })
                if (Directory.Exists(d)) Directory.Delete(d, recursive: true);
        }
    }

    [Fact]
    public void CleanStale_NullYear_DeletesNothing()
    {
        // No year information → no deletion: the un-scoped base root CONTAINS the year subtrees,
        // so a null-year sweep would wipe every running version's copies.
        var root = Path.Combine(Path.GetTempPath(), "RadKit", "ShadowCopy");
        var yearDir = Path.Combine(root, "9024", "mod-789");
        Directory.CreateDirectory(yearDir);

        try
        {
            ShadowCopyHelper.CleanStale(null);

            Assert.True(Directory.Exists(yearDir));
        }
        finally
        {
            if (Directory.Exists(Path.Combine(root, "9024")))
                Directory.Delete(Path.Combine(root, "9024"), recursive: true);
        }
    }

    // ---- TASK-172 AC#2: per-process shadow copies; clean-up only of ended processes ----

    /// <summary>A process id no process has: Windows ids are multiples of 4 and stay far below this.</summary>
    private const int DeadPid = 2_000_000_001;

    [Fact]
    public void CleanStale_KeepsARunningProcessesCopies_DeletesAnEndedOnes_AndAgeGatesTheOldLayout()
    {
        var yearRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"), "2026");
        var now = DateTime.UtcNow;
        string Make(string relative, DateTime? createdUtc = null)
        {
            var dir = Directory.CreateDirectory(Path.Combine(yearRoot, relative)).FullName;
            File.WriteAllText(Path.Combine(dir, "module.dll"), "x");
            if (createdUtc is { } at)
            {
                Directory.SetCreationTimeUtc(dir, at);
                Directory.SetLastWriteTimeUtc(dir, at);
            }
            return dir;
        }

        var running = Make(Path.Combine("111", "alpha-module-1"));
        var ended = Make(Path.Combine("222", "alpha-module-2"));
        var oldLayoutRecent = Make("beta-module-3");                      // before TASK-172: no process folder
        var oldLayoutStale = Make("beta-module-4", now.AddDays(-2));
        try
        {
            ShadowCopyHelper.CleanStale(yearRoot, ownerIsRunning: (pid, _) => pid == 111, now);

            Assert.True(Directory.Exists(running), "another same-year Revit is still using these");
            Assert.False(Directory.Exists(Path.GetDirectoryName(ended)), "that Revit has ended");
            Assert.True(Directory.Exists(oldLayoutRecent), "an older Core of this year may still be running from it");
            Assert.False(Directory.Exists(oldLayoutStale), "the old layout's copies go once they are a day old");
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(yearRoot)!, recursive: true);
        }
    }

    [Fact]
    public void Copy_IntoAFolderLeftByAnEndedProcessWithThisId_ClaimsIt_SoAnotherInstanceKeepsIt()
    {
        // An earlier process with this id left its folder (its clean-up hit a locked file). Unclaimed, the folder's
        // old creation time would make a same-year Revit's CleanStale delete this live process's copies.
        const int year = 9031;
        var processRoot = ShadowCopyHelper.ProcessRootFor(year, Environment.ProcessId);
        var started = System.Diagnostics.Process.GetCurrentProcess().StartTime.ToUniversalTime();
        Directory.CreateDirectory(processRoot);
        Directory.SetCreationTimeUtc(processRoot, started.AddHours(-3));
        var sourceDir = Path.Combine(Path.GetTempPath(), "RadKit_ShadowCopyTest_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(sourceDir);
        File.WriteAllText(Path.Combine(sourceDir, "module.dll"), "fake");
        try
        {
            ShadowCopyHelper.Copy(sourceDir, "claimed-module", year);

            Assert.True(ShadowCopyHelper.ProcessIsRunning(Environment.ProcessId, Directory.GetCreationTimeUtc(processRoot)),
                "the folder must read as this live process's");
        }
        finally
        {
            Directory.Delete(sourceDir, recursive: true);
            Directory.Delete(ShadowCopyHelper.RootFor(year), recursive: true);
        }
    }

    [Fact]
    public void ProcessIsRunning_ThisProcess_ButNotAReusedIdOrAnEndedOne()
    {
        var started = System.Diagnostics.Process.GetCurrentProcess().StartTime.ToUniversalTime();

        Assert.True(ShadowCopyHelper.ProcessIsRunning(Environment.ProcessId, folderCreatedUtc: DateTime.UtcNow));
        // A folder older than the process that now has its id belonged to an earlier process with the same id.
        Assert.False(ShadowCopyHelper.ProcessIsRunning(Environment.ProcessId, folderCreatedUtc: started.AddHours(-1)));
        Assert.False(ShadowCopyHelper.ProcessIsRunning(DeadPid, folderCreatedUtc: DateTime.UtcNow));
    }

    // ---- TASK-041: opportunistic single-copy cleanup ----

    [Fact]
    public void TryDeleteCopy_RemovesCopyInsideShadowRoot()
    {
        var dir = Path.Combine(Path.GetTempPath(), "RadKit", "ShadowCopy", "9023", "mod-1");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "module.dll"), "fake");

        try
        {
            ShadowCopyHelper.TryDeleteCopy(dir);
            Assert.False(Directory.Exists(dir));
        }
        finally
        {
            var yearRoot = Path.Combine(Path.GetTempPath(), "RadKit", "ShadowCopy", "9023");
            if (Directory.Exists(yearRoot)) Directory.Delete(yearRoot, recursive: true);
        }
    }

    [Fact]
    public void TryDeleteCopy_RefusesPathsOutsideShadowRoot()
    {
        var outside = Path.Combine(Path.GetTempPath(), "RadKit_Outside_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(outside);

        try
        {
            ShadowCopyHelper.TryDeleteCopy(outside);
            Assert.True(Directory.Exists(outside), "a path outside the shadow root must never be deleted");
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    [Fact]
    public void TryDeleteCopy_MissingOrEmptyPath_DoesNotThrow()
    {
        ShadowCopyHelper.TryDeleteCopy(null);
        ShadowCopyHelper.TryDeleteCopy(string.Empty);
        ShadowCopyHelper.TryDeleteCopy(
            Path.Combine(Path.GetTempPath(), "RadKit", "ShadowCopy", "9022", "never-existed"));
    }

    [Theory]
    [InlineData(@"..\escape")]
    [InlineData(@"..\..\escape")]
    [InlineData(@"C:\absolute-escape")]
    public void ShadowCopy_HostileModuleId_ThrowsBeforeWritingAnything(string hostileId)
    {
        // QC-05 (TASK-067) defence in depth: ModuleManifest.Validate() rejects these ids upstream,
        // but the shadow destination itself must also refuse to resolve outside the shadow root.
        var sourceDir = Path.Combine(Path.GetTempPath(), "RadKit_ShadowCopyTest_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(sourceDir);

        try
        {
            // The guard runs before Directory.CreateDirectory, so a throw here proves nothing
            // was written anywhere. Escaped destinations would land as "escape-<timestamp>"
            // dirs one level above the shadow root — assert none appeared.
            Assert.Throws<InvalidOperationException>(() => ShadowCopyHelper.Copy(sourceDir, hostileId));

            var radkitTempRoot = Path.Combine(Path.GetTempPath(), "RadKit");
            if (Directory.Exists(radkitTempRoot))
                Assert.Empty(Directory.GetDirectories(radkitTempRoot, "escape-*"));
        }
        finally
        {
            if (Directory.Exists(sourceDir))
                Directory.Delete(sourceDir, recursive: true);
        }
    }
}
