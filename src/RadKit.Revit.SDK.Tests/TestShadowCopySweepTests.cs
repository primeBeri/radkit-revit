using System;
using System.IO;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-208: the end-of-run sweep removes the shadow copies test modules leave in the un-scoped root, but never a
/// production module's copy, and never a copy a running test process may still be using (TASK-320).
/// </summary>
public class TestShadowCopySweepTests
{
    [Fact]
    public void Sweep_RemovesTheTestCopiesInAFolder_KeepsProductionCopies()
    {
        var folder = Path.Combine(Path.GetTempPath(), "RadKit.Tests", "sweep-" + Guid.NewGuid().ToString("N"));
        string Make(string name)
        {
            var dir = Directory.CreateDirectory(Path.Combine(folder, name)).FullName;
            File.WriteAllText(Path.Combine(dir, "module.huml"), "x");
            return dir;
        }

        var fixture = Make("radkit.test.happy-fixture-1001");
        var fake = Make("rad.test.healthy-1003");
        var production = Make("alpha-module-1005");
        try
        {
            Assert.Equal(2, TestShadowCopySweep.Sweep(folder));
            Assert.False(Directory.Exists(fixture));
            Assert.False(Directory.Exists(fake));
            Assert.True(Directory.Exists(production), "only test-module ids (radkit.test.*, rad.test.*) are swept");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void SweepRoot_NeverTouchesARunningProcessesCopies_EvenOnesMadeAfterThisRunStarted()
    {
        // TASK-320: CI runs three test jobs at once on one machine, all sharing the un-scoped root. A run that ended
        // swept the copies a later-started run had just made, whose next load then failed (the module ended Error).
        var root = Path.Combine(Path.GetTempPath(), "RadKit.Tests", "sweeproot-" + Guid.NewGuid().ToString("N"));
        var now = DateTime.UtcNow;
        const int Own = 100, Running = 200, Ended = 300, EndedRecently = 400;
        string Make(int pid, string name, DateTime createdUtc)
        {
            var dir = Directory.CreateDirectory(Path.Combine(root, pid.ToString(), name)).FullName;
            File.WriteAllText(Path.Combine(dir, "module.huml"), "x");
            Directory.SetCreationTimeUtc(dir, createdUtc);
            return dir;
        }

        var own = Make(Own, "radkit.test.happy-fixture-1", now.AddMinutes(-1));
        var concurrent = Make(Running, "radkit.test.happy-fixture-2", now.AddMinutes(-1)); // made after this run began
        var ended = Make(Ended, "rad.test.healthy-3", now.AddHours(-2));
        var production = Make(Ended, "alpha-module-4", now.AddDays(-2));
        // Its process looks ended, but its folder was written to minutes ago: a PID check misled by a reused id or a
        // tunnelled creation time must never cost a live run its copies, so an hour of quiet is required too.
        var endedRecently = Make(EndedRecently, "radkit.test.happy-fixture-5", now.AddMinutes(-3));
        Directory.SetLastWriteTimeUtc(Path.Combine(root, Ended.ToString()), now.AddHours(-2));
        Directory.SetLastWriteTimeUtc(Path.Combine(root, Running.ToString()), now.AddHours(-2)); // only liveness keeps it
        Directory.SetLastWriteTimeUtc(Path.Combine(root, EndedRecently.ToString()), now.AddMinutes(-3));
        try
        {
            TestShadowCopySweep.SweepRoot(root, Own, (pid, _) => pid == Running, now);

            Assert.False(Directory.Exists(own), "this process's own test copies are swept");
            Assert.True(Directory.Exists(concurrent), "a running process's copies are never touched");
            Assert.False(Directory.Exists(ended), "an ended process's test copies are swept, once its folder is an hour quiet");
            Assert.True(Directory.Exists(endedRecently), "a folder written to within the hour is never swept by another process");
            Assert.True(Directory.Exists(production), "only test-module ids (radkit.test.*, rad.test.*) are swept");
            Assert.False(Directory.Exists(Path.Combine(root, Own.ToString())), "this process's emptied folder goes");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Sweep_AMissingRoot_RemovesNothing()
    {
        Assert.Equal(0, TestShadowCopySweep.Sweep(Path.Combine(Path.GetTempPath(), "RadKit.Tests", "absent-" + Guid.NewGuid().ToString("N"))));
    }
}
