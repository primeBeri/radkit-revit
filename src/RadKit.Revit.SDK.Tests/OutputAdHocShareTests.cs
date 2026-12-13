using System;
using System.Collections.Generic;
using System.Linq;
using RadKit.Revit.Core.Output;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-274 (the owner's answer, MANUAL-CHECKS §2 item 4): blocks written outside a command get their own small share
/// of the history, so a burst of them never pushes out a command; "Last command" follows only command blocks; and a
/// chatty channel's block rolls over at the entry cap rather than hiding its newest lines.
/// </summary>
public sealed class OutputAdHocShareTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 10, 13, 0, 0, TimeSpan.Zero);

    private static OutputHistory NewHistory(int size = OutputHistory.DefaultSize, int entryCap = OutputHistory.DefaultEntryCap)
        => new(size, entryCap) { Now = () => T0 };

    private static OutputEntry Line(string command, string text, string module = "mod")
        => new(module, command, text, OutputEntryKind.Line);

    private static void RunCommand(OutputHistory history, string name)
    {
        history.BeginCommand("mod", name, name, T0);
        history.AppendEntry(Line(name, $"{name} ran"));
        history.EndCommand("completed successfully", T0.AddSeconds(1));
    }

    [Fact]
    public void ABurstFromTwoChannelsWritingInTurn_KeepsEveryCommand_AndOnlyTheNewestFiveOutsideACommand()
    {
        var history = NewHistory();
        var evicted = new List<OutputCommandBlock>();
        history.BlockEvicted += evicted.Add;
        RunCommand(history, "First");
        RunCommand(history, "Second");
        RunCommand(history, "Third");

        for (var i = 0; i < 30; i++)
            history.AppendEntry(Line(i % 2 == 0 ? "Watcher" : "Sync", $"write {i}", module: i % 2 == 0 ? "mod" : "other"));

        Assert.Equal(new[] { "First", "Second", "Third" },
            history.Blocks.Where(b => !b.IsAdHoc).Select(b => b.Title));
        var adHoc = history.Blocks.Where(b => b.IsAdHoc).ToList();
        Assert.Equal(OutputHistory.AdHocCapacity, adHoc.Count);
        Assert.Equal(Enumerable.Range(25, 5).Select(i => $"write {i}"), adHoc.Select(b => Assert.Single(b.Entries).Text));
        Assert.Equal(25, evicted.Count);
        Assert.All(evicted, b => Assert.True(b.IsAdHoc, "a write outside a command evicted a command block"));
    }

    [Fact]
    public void WithTheRingFullOfCommands_ANewCommandEvictsTheOldestCommand_NotABlockWrittenOutsideACommand()
    {
        var history = NewHistory(size: 2);
        var evicted = new List<OutputCommandBlock>();
        history.BlockEvicted += evicted.Add;

        RunCommand(history, "A");
        history.AppendEntry(Line("Watcher", "outside"));
        RunCommand(history, "B");
        RunCommand(history, "C");

        Assert.Equal("A", Assert.Single(evicted).Title);
        Assert.Equal(new[] { "Watcher", "B", "C" }, history.Blocks.Select(b => b.Title));
    }

    [Fact]
    public void TheShareOutsideACommand_IsApartFromTheConfiguredSize()
    {
        var history = NewHistory(size: 1);

        RunCommand(history, "Only");
        for (var i = 0; i < 8; i++)
            history.AppendEntry(Line($"Channel{i}", "x"));

        Assert.Equal(1 + OutputHistory.AdHocCapacity, history.Blocks.Count);
        Assert.Equal("Only", Assert.Single(history.Blocks, b => !b.IsAdHoc).Title);
    }

    [Fact]
    public void LastCommandBlock_IsNullWhenEmpty()
        => Assert.Null(NewHistory().LastCommandBlock);

    [Fact]
    public void LastCommandBlock_IsTheNewestBlock_WhileNoCommandHasWritten()
    {
        var history = NewHistory();
        history.AppendEntry(Line("Watcher", "one"));
        history.AppendEntry(Line("Sync", "two", module: "other"));

        Assert.Same(history.Blocks[^1], history.LastCommandBlock);
    }

    [Fact]
    public void LastCommandBlock_IsTheNewestCommandBlock_WithBlocksWrittenOutsideACommandAfterIt()
    {
        var history = NewHistory();
        RunCommand(history, "Older");
        RunCommand(history, "Newer");
        history.AppendEntry(Line("Watcher", "one"));
        history.AppendEntry(Line("Sync", "two", module: "other"));

        Assert.Equal("Newer", history.LastCommandBlock?.Title);
    }

    [Fact]
    public void LastCommandBlock_IsTheRunningCommandsBlock()
    {
        var history = NewHistory();
        history.AppendEntry(Line("Watcher", "before"));
        history.BeginCommand("mod", "Running", "Running", T0);
        history.AppendEntry(Line("Running", "working"));

        Assert.Same(history.Current, history.LastCommandBlock);
        Assert.False(history.LastCommandBlock!.IsAdHoc);
    }

    [Fact]
    public void ABlockWrittenOutsideACommand_AtTheEntryCap_EndsOnTheNextWrite_WhichOpensAFreshBlockForTheChannel()
    {
        var history = NewHistory(entryCap: 3);
        var ended = new List<OutputCommandBlock>();
        history.BlockEnded += ended.Add;

        for (var i = 1; i <= 4; i++)
            history.AppendEntry(Line("Watcher", $"line {i}"));

        Assert.Equal(2, history.Blocks.Count);
        var full = history.Blocks[0];
        Assert.Same(full, Assert.Single(ended));
        Assert.Equal(3, full.Entries.Count);
        Assert.Equal(0, full.TruncatedCount);
        var fresh = history.Blocks[1];
        Assert.True(fresh.IsAdHoc && fresh.IsOpen);
        Assert.Equal("Watcher", fresh.CommandName);
        Assert.Equal("line 4", Assert.Single(fresh.Entries).Text);
    }

    [Fact]
    public void RollingOver_StaysWithinTheShare()
    {
        var history = NewHistory(entryCap: 1);

        for (var i = 1; i <= 8; i++)
            history.AppendEntry(Line("Watcher", $"line {i}"));

        Assert.Equal(OutputHistory.AdHocCapacity, history.Blocks.Count);
        Assert.Equal("line 8", Assert.Single(history.Blocks[^1].Entries).Text);
    }

    [Fact]
    public void ACommandBlock_AtTheEntryCap_StillKeepsItsHead_AndCountsTheRest()
    {
        var history = NewHistory(entryCap: 3);
        history.BeginCommand("mod", "Chatty", "Chatty", T0);

        for (var i = 1; i <= 5; i++)
            history.AppendEntry(Line("Chatty", $"line {i}"));

        var block = Assert.Single(history.Blocks);
        Assert.Equal(new[] { "line 1", "line 2", "line 3" }, block.Entries.Select(e => e.Text));
        Assert.Equal(2, block.TruncatedCount);
    }
}
