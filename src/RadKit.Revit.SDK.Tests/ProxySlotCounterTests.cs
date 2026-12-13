using RadKit.Revit.Core.Commands;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Covers the Revit-free <see cref="ProxySlotCounter"/> (TASK-036): stable key→index dedup,
/// capacity cap (graceful exhaustion instead of a throw), and the utilisation/threshold maths that
/// drive the startup capacity audit. Loading <see cref="ProxyTypePool"/> itself drags
/// <c>RevitAPIUI.dll</c> and cannot run headless, so the allocation logic lives in this POCO and is
/// tested here as plain xUnit (no StaFact, no Revit).
/// </summary>
public class ProxySlotCounterTests
{
    // ---- Dedup: a repeated key returns its original index, consuming no extra slot ---------------

    [Fact]
    public void TryReserve_SameKey_ReturnsSameIndex_AndDoesNotAdvance()
    {
        var counter = new ProxySlotCounter("command", capacity: 4);

        Assert.True(counter.TryReserve("a", out var first));
        Assert.True(counter.TryReserve("a", out var second));

        Assert.Equal(first, second);
        Assert.Equal(1, counter.Used); // only one slot consumed despite two reservations
    }

    [Fact]
    public void TryReserve_DistinctKeys_AssignSequentialIndices()
    {
        var counter = new ProxySlotCounter("command", capacity: 4);

        Assert.True(counter.TryReserve("a", out var ia));
        Assert.True(counter.TryReserve("b", out var ib));
        Assert.True(counter.TryReserve("c", out var ic));

        Assert.Equal(0, ia);
        Assert.Equal(1, ib);
        Assert.Equal(2, ic);
        Assert.Equal(3, counter.Used); // Used tracks distinct keys
    }

    // ---- Capacity cap: exhaustion returns false (-1), it does not throw -------------------------

    [Fact]
    public void TryReserve_WhenFull_ReturnsFalseWithMinusOne()
    {
        var counter = new ProxySlotCounter("link", capacity: 2);

        Assert.True(counter.TryReserve("a", out _));
        Assert.True(counter.TryReserve("b", out _));

        Assert.False(counter.TryReserve("c", out var overflow));
        Assert.Equal(-1, overflow);
        Assert.Equal(2, counter.Used); // overflow key did not consume a slot
    }

    [Fact]
    public void TryReserve_AfterExhaustion_StillReturnsCachedKeys()
    {
        var counter = new ProxySlotCounter("link", capacity: 1);

        Assert.True(counter.TryReserve("a", out var ia));
        Assert.False(counter.TryReserve("b", out _)); // pool full

        // A previously-assigned key still resolves even after the pool is exhausted.
        Assert.True(counter.TryReserve("a", out var again));
        Assert.Equal(ia, again);
    }

    // ---- Utilisation + threshold maths (drives AC #1 / AC #2 logging) ---------------------------

    [Fact]
    public void Fraction_TracksUtilisation()
    {
        var counter = new ProxySlotCounter("availability", capacity: 4);
        Assert.Equal(0d, counter.Fraction);

        counter.TryReserve("a", out _);
        counter.TryReserve("b", out _);
        Assert.Equal(0.5d, counter.Fraction);
    }

    [Fact]
    public void Fraction_ZeroCapacity_IsZero_NotDivideByZero()
    {
        var counter = new ProxySlotCounter("empty", capacity: 0);
        Assert.Equal(0d, counter.Fraction);
        Assert.False(counter.ExceedsThreshold(0.80));
    }

    [Fact]
    public void ExceedsThreshold_OnlyWhenStrictlyAbove()
    {
        var counter = new ProxySlotCounter("command", capacity: 10);
        for (var i = 0; i < 8; i++)
            counter.TryReserve($"k{i}", out _); // exactly 80%

        Assert.False(counter.ExceedsThreshold(0.80)); // 0.80 is not "exceeds"

        counter.TryReserve("k8", out _); // 90%
        Assert.True(counter.ExceedsThreshold(0.80));
    }

    // ---- TASK-238: who holds the slots, and whether anyone was turned away -----------------------

    [Fact]
    public void Refused_CountsEachKeyTurnedAway_Once()
    {
        var counter = new ProxySlotCounter("link", capacity: 1);
        counter.TryReserve("m1|p|a", out _);

        Assert.False(counter.TryReserve("m2|p|b", out _));
        Assert.False(counter.TryReserve("m2|p|b", out _)); // a hot-reload re-registers the same leaf
        Assert.False(counter.TryReserve("m2|p|c", out _));

        Assert.Equal(2, counter.Refused);
    }

    [Fact]
    public void LargestUsers_GroupsByModule_LargestFirst_TiesInOrdinalOrder()
    {
        var counter = new ProxySlotCounter("link", capacity: 10);
        foreach (var key in new[] { "bb|p|1", "aa|p|1", "cc|p|1", "cc|p|2", "cc|q|3", "aa|p|2" })
            counter.TryReserve(key, out _);

        Assert.Equal(new[] { ("cc", 3), ("aa", 2), ("bb", 1) }, counter.LargestUsers(top: 3));
        Assert.Equal(new[] { ("cc", 3) }, counter.LargestUsers(top: 1));
    }

    [Fact]
    public void LargestUsers_CountsOnlyGrantedSlots_NotRefusedKeys()
    {
        var counter = new ProxySlotCounter("link", capacity: 2);
        counter.TryReserve("flood|p|1", out _);
        counter.TryReserve("flood|p|2", out _);
        counter.TryReserve("alpha|p|1", out _); // refused: the pool is full

        Assert.Equal(new[] { ("flood", 2) }, counter.LargestUsers(top: 3));
    }

    [Fact]
    public void DescribeLargestUsers_NamesEachOwner_FallingBackToTheRawOwner()
    {
        var counter = new ProxySlotCounter("link", capacity: 10);
        foreach (var key in new[] { "flood|p|1", "flood|p|2", "alpha|p|1", "ghost|p|1" })
            counter.TryReserve(key, out _);

        var text = counter.DescribeLargestUsers(owner => owner == "ghost" ? null : owner.ToUpperInvariant(), top: 3);

        Assert.Equal("FLOOD (2), ALPHA (1), ghost (1)", text);
    }

    [Fact]
    public void DescribeLargestUsers_EmptyPool_SaysNone()
    {
        Assert.Equal("none", new ProxySlotCounter("link", capacity: 4).DescribeLargestUsers(_ => null, top: 3));
    }
}
