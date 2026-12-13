using System;
using System.IO;
using System.Threading;
using RadKit.Revit.Core.Updates;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-172 AC#1: the cross-process lock on a staging root, which two same-year Revits share. Each test uses its own
/// temp root, so its lock is its own: a running Revit never contends with a test. Threads stand in for processes
/// (a named mutex is owned by a thread, and other threads of the same process wait like another process would).
/// </summary>
public class StagingLockTests
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"), "Staging");

    [Fact]
    public void NameFor_IsFrozen_SoEveryCoreAndBootstrapOfThe1xLineAgree()
    {
        // The Bootstrap is never updated, so an old Bootstrap and a new Core must compute the same name for the same
        // root. Changing the algorithm is a 1.x break (docs/conventions/compatibility.md, Bootstrap to Core).
        Assert.Equal(@"Local\RadKit.Revit.Staging.04E4FF5ADED13547065908389AC7DBC7",
            StagingLock.NameFor(@"C:\Users\someone\AppData\Roaming\RadKit\Revit\2026\Staging"));
    }

    [Fact]
    public void NameFor_IgnoresCaseAndATrailingSeparator_AndSeparatesRoots()
    {
        var name = StagingLock.NameFor(@"C:\Data\RadKit\Revit\2026\Staging");

        Assert.Equal(name, StagingLock.NameFor(@"c:\data\radkit\revit\2026\staging\"));
        Assert.NotEqual(name, StagingLock.NameFor(@"C:\Data\RadKit\Revit\2025\Staging"));
        Assert.StartsWith(@"Local\", name);
        Assert.DoesNotContain('\\', name[@"Local\".Length..]);
    }

    [Fact]
    public void WhileOneHolderHasIt_AnotherWaitsTheBoundedTime_ThenGetsNothing()
    {
        using var held = StagingLock.TryAcquire(_root, TimeSpan.Zero);
        Assert.NotNull(held);

        var started = DateTimeOffset.UtcNow;
        var other = OnOtherThread(() => StagingLock.TryAcquire(_root, TimeSpan.FromMilliseconds(300)));

        Assert.Null(other);
        Assert.True(DateTimeOffset.UtcNow - started >= TimeSpan.FromMilliseconds(250), "the second holder must wait its bounded time");
    }

    [Fact]
    public void AWaitingHolder_GetsTheLock_OnceTheFirstReleasesIt()
    {
        var first = StagingLock.TryAcquire(_root, TimeSpan.Zero)!;
        StagingLock? second = null;
        var waiter = new Thread(() =>
        {
            second = StagingLock.TryAcquire(_root, TimeSpan.FromSeconds(10));
            second?.Dispose();
        });
        waiter.Start();
        Thread.Sleep(200);
        first.Dispose();
        waiter.Join();

        Assert.NotNull(second);
        Assert.False(second!.WasAbandoned);
    }

    [Fact]
    public void AHolderThatEndsWithoutReleasing_LeavesTheLockAbandoned_AndTheNextHolderIsTold()
    {
        // A Revit that crashed inside its update window: the next holder gets the lock and recovers the journal.
        StagingLock? crashedLock = null;
        var crashed = new Thread(() => crashedLock = StagingLock.TryAcquire(_root, TimeSpan.Zero)); // never released
        crashed.Start();
        crashed.Join();
        try
        {
            Assert.NotNull(crashedLock);
            // TASK-266: the crashed holder's lock stays referenced, as a crashed Revit's handle stays open until Windows
            // ends the process. Dropped, a GC finalises its Mutex, closes the name's last handle and destroys it, and the
            // next holder sees a fresh mutex. This GC, which the full suite ran at random, now runs every time.
            GC.Collect();
            GC.WaitForPendingFinalizers();

            using var next = StagingLock.TryAcquire(_root, TimeSpan.FromSeconds(5));

            Assert.NotNull(next);
            Assert.True(next!.WasAbandoned);
        }
        finally
        {
            crashedLock?.Dispose(); // from another thread: closes the handle (StagingLock.Dispose)
        }
    }

    [Fact]
    public void TheHolderMayTakeItAgain_AndEachDisposeReleasesOnce()
    {
        var outer = StagingLock.TryAcquire(_root, TimeSpan.Zero)!;
        var inner = StagingLock.TryAcquire(_root, TimeSpan.Zero)!;

        inner.Dispose();
        Assert.Null(OnOtherThread(() => StagingLock.TryAcquire(_root, TimeSpan.Zero)));
        outer.Dispose();
        outer.Dispose(); // a second Dispose is harmless
        var after = OnOtherThread(() => StagingLock.TryAcquire(_root, TimeSpan.Zero));
        Assert.NotNull(after);
    }

    private static StagingLock? OnOtherThread(Func<StagingLock?> acquire)
    {
        StagingLock? result = null;
        var thread = new Thread(() => { result = acquire(); result?.Dispose(); });
        thread.Start();
        thread.Join();
        return result;
    }
}
