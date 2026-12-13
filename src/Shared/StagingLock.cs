using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

// LINKED SOURCE (TASK-172): compiled into BOTH RadKit.Revit.Bootstrap and RadKit.Revit.Core, like CoreStagingLayout.
// The lock name is part of the frozen Bootstrap-to-Core contract: an old Bootstrap and a new Core must agree on it.
#if RADKIT_BOOTSTRAP
namespace RadKit.Revit.Bootstrap;
#else
namespace RadKit.Revit.Core.Updates;
#endif

/// <summary>
/// The cross-process lock on one staging root (TASK-172, V1-47). Two Revits of the same year share the staging root,
/// its journals and the modules folder; whoever holds this lock may apply, recover, settle or stage updates there,
/// and the other waits a bounded time or leaves them for later. A per-user named mutex whose name is a hash of the
/// root's full path (<see cref="NameFor"/>), so each root has its own lock and a test's temporary root never meets
/// a running Revit's.
/// <para>
/// A mutex is owned by the thread that took it: release it on that same thread. Revit runs every caller on its main
/// thread. When a holder's process ends without releasing, the next holder gets the lock with
/// <see cref="WasAbandoned"/> set, and then recovers the journals as after any crash.
/// </para>
/// </summary>
internal sealed class StagingLock : IDisposable
{
    private const string NamePrefix = @"Local\RadKit.Revit.Staging.";
    private Mutex? _mutex;

    private StagingLock(Mutex mutex, bool wasAbandoned)
    {
        _mutex = mutex;
        WasAbandoned = wasAbandoned;
    }

    /// <summary>True when the previous holder ended without releasing the lock (its Revit crashed or was killed).</summary>
    public bool WasAbandoned { get; }

    /// <summary>
    /// The mutex name for <paramref name="stagingRoot"/>: the first 16 bytes, in hex, of the SHA-256 of the root's
    /// full path in upper case without a trailing separator. Frozen for 1.x.
    /// </summary>
    public static string NameFor(string stagingRoot)
    {
        var path = Path.GetFullPath(stagingRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .ToUpperInvariant();
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(path));
        return NamePrefix + Convert.ToHexString(hash, 0, 16);
    }

    /// <summary>
    /// Takes the lock on <paramref name="stagingRoot"/>, waiting at most <paramref name="wait"/>; null when another
    /// holder kept it that long. The thread that already holds it gets it again at once (dispose each one).
    /// </summary>
    public static StagingLock? TryAcquire(string stagingRoot, TimeSpan wait)
    {
        Mutex mutex;
        try
        {
            mutex = new Mutex(initiallyOwned: false, NameFor(stagingRoot));
        }
        catch (UnauthorizedAccessException)
        {
            // An elevated Revit of the same user created it, and its default security shuts this process out: it is
            // held by another Revit, and its holder cannot be waited for. Treat it as busy.
            return null;
        }
        try
        {
            if (mutex.WaitOne(wait))
                return new StagingLock(mutex, wasAbandoned: false);
            mutex.Dispose();
            return null;
        }
        catch (AbandonedMutexException)
        {
            // The wait succeeded: this thread owns the mutex now.
            return new StagingLock(mutex, wasAbandoned: true);
        }
        catch
        {
            mutex.Dispose();
            throw;
        }
    }

    /// <summary>Releases the lock. Call it on the thread that took it; a second call does nothing.</summary>
    public void Dispose()
    {
        var mutex = Interlocked.Exchange(ref _mutex, null);
        if (mutex is null)
            return;
        try
        {
            mutex.ReleaseMutex();
        }
        catch (ApplicationException)
        {
            // Not owned by this thread: the handle still closes, and Windows releases it when the owner ends.
        }
        mutex.Dispose();
    }
}
