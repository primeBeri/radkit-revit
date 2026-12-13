using System;
using RadKit.Revit.Core.Output;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Covers the per-command output-block helpers (TASK-17): the pure header/footer formatters
/// (<see cref="OutputBlockText"/>) and the lazy-flush state machine (<see cref="OutputBlockState"/>).
/// Both are Revit-free so they run headless (instantiating <c>CoreOutputChannel</c> would require
/// <c>RevitAPI.dll</c>, which the test runtime does not provide).
/// </summary>
public class CommandBlockTests
{
    [Fact]
    public void StartHeader_IncludesTitleAttributionAndMillisecondTimestamp()
    {
        var ts = new DateTimeOffset(2026, 6, 21, 16, 17, 48, 50, TimeSpan.Zero);
        var s = OutputBlockText.StartHeader("mod", "cmd", "My Title", ts);

        Assert.Contains("My Title", s);
        Assert.Contains("[mod] [cmd]", s);
        Assert.Contains("2026-06-21 16:17:48.050", s);
    }

    [Fact]
    public void EndFooter_IncludesOutcomeTimestampAndDurationSeconds()
    {
        var ts = new DateTimeOffset(2026, 6, 21, 16, 17, 50, 61, TimeSpan.Zero);
        var s = OutputBlockText.EndFooter("mod", "cmd", "completed successfully", ts, TimeSpan.FromSeconds(2.111));

        Assert.Contains("Command completed successfully", s);
        Assert.Contains("2026-06-21 16:17:50.061", s);
        Assert.Contains("(Duration 2.11s)", s);
    }

    [Fact]
    public void State_SilentCommand_NeverStarts_AndDoesNotEnd()
    {
        var state = new OutputBlockState();
        state.Begin("Silent", DateTimeOffset.UnixEpoch);

        // No body write → no flush → no end.
        Assert.False(state.TryEnd());
    }

    [Fact]
    public void State_FirstWriteFlushesOnce_ThenEndsOnce()
    {
        var state = new OutputBlockState();
        state.Begin("Worker", DateTimeOffset.UnixEpoch);

        Assert.True(state.TryFlushStart());   // first body write opens the block
        Assert.False(state.TryFlushStart());  // subsequent writes do not re-open
        Assert.True(state.TryEnd());          // block was opened → footer emitted
        Assert.False(state.TryEnd());         // idempotent
    }

    [Fact]
    public void State_EndWithoutBegin_ReturnsFalse()
    {
        var state = new OutputBlockState();
        Assert.False(state.TryEnd());
    }

    [Fact]
    public void State_CapturesTitleAndTimestamp()
    {
        var when = new DateTimeOffset(2026, 6, 21, 9, 0, 0, TimeSpan.Zero);
        var state = new OutputBlockState();
        state.Begin("Title", when);

        Assert.Equal("Title", state.Title);
        Assert.Equal(when, state.StartedAt);
    }
}
