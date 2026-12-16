using System;
using System.Runtime.CompilerServices;
using RadKit.Revit.Core.Loader;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>TASK-311: a record tracks every ALC of its module that an unload or a failed load's release left alive.</summary>
public class LeakedLoadContextTests
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference Collectable() => new(new object());

    private static void Collect(WeakReference reference)
    {
        for (var i = 0; i < 10 && reference.IsAlive; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        Assert.False(reference.IsAlive, "the test's own object should be collected");
    }

    [Fact]
    public void TwoLeaks_TheFirstCollected_StillHoldsLoadedCode()
    {
        var record = new ModuleRecordState { DirectoryPath = @"X:\Modules\Alpha" };
        var first = Collectable();
        var secondAlc = new object();
        var second = new WeakReference(secondAlc);
        record.TrackLeakedLoadContext(first);
        record.TrackLeakedLoadContext(second);

        Collect(first);

        Assert.True(record.HoldsLoadedCode);
        Assert.Equal([second], record.LeakedLoadContexts);
        GC.KeepAlive(secondAlc);
    }

    [Fact]
    public void EveryLeakCollected_HoldsNoCode()
    {
        var record = new ModuleRecordState { DirectoryPath = @"X:\Modules\Alpha" };
        var first = Collectable();
        record.TrackLeakedLoadContext(first);

        Collect(first);

        Assert.False(record.HoldsLoadedCode);
        Assert.Empty(record.LeakedLoadContexts);
    }

    [Fact]
    public void ALeakTrackedTwice_IsOne()
    {
        var record = new ModuleRecordState { DirectoryPath = @"X:\Modules\Alpha" };
        var alc = new object();
        var leak = new WeakReference(alc);

        record.TrackLeakedLoadContext(leak);
        record.TrackLeakedLoadContext(leak);

        Assert.Single(record.LeakedLoadContexts);
        GC.KeepAlive(alc);
    }
}
