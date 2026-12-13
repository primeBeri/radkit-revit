using System;
using System.Threading;
using RadKit.Revit.Core.Updates;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Stands in for another same-year Revit holding a staging root's lock (TASK-172): takes it on its own thread and
/// keeps it until disposed. A named mutex belongs to the thread that took it, so other threads wait as another
/// process would.
/// </summary>
internal sealed class OtherInstanceLock : IDisposable
{
    private readonly ManualResetEventSlim _taken = new();
    private readonly ManualResetEventSlim _release = new();
    private readonly Thread _thread;
    private volatile bool _gotIt;
    private int _disposed;

    public OtherInstanceLock(string stagingRoot)
    {
        _thread = new Thread(() =>
        {
            using var held = StagingLock.TryAcquire(stagingRoot, TimeSpan.FromSeconds(10));
            _gotIt = held is not null;
            _taken.Set();
            _release.Wait();
        })
        { IsBackground = true };
        _thread.Start();
        if (!_taken.Wait(TimeSpan.FromSeconds(15)) || !_gotIt)
        {
            Dispose();
            throw new TimeoutException("the stand-in instance could not take the staging lock");
        }
    }

    /// <summary>Lets the lock go (from any thread); safe to call more than once.</summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;
        _release.Set();
        _thread.Join();
        _taken.Dispose();
        _release.Dispose();
    }
}
