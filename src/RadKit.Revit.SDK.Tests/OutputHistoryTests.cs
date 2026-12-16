using System;
using System.Collections.Generic;
using System.Linq;
using RadKit.Revit.Core.Output;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Covers the Revit-free <see cref="OutputHistory"/> ring buffer and its <see cref="OutputCommandBlock"/>
/// blocks (TASK-29): rollover, size clamping, the per-command entry cap, and the lazy-flush open/closed
/// model. All pure POCO logic, so it runs headless (plain xUnit, no StaFact) like
/// <see cref="CommandBlockTests"/>.
/// </summary>
public class OutputHistoryTests
{
    private static readonly DateTimeOffset T0 = new(2026, 6, 26, 9, 0, 0, TimeSpan.Zero);

    /// <summary>Enrols a closed command block named <paramref name="command"/> with one line of body.</summary>
    private static void RunCommand(OutputHistory history, string command, DateTimeOffset? startedAt = null)
    {
        var start = startedAt ?? T0;
        history.BeginCommand("mod", command, command, start);
        history.AppendEntry(new OutputEntry("mod", command, "body", OutputEntryKind.Line));
        history.EndCommand("completed successfully", start.AddSeconds(1));
    }

    // ---- TASK-338: the block a worker's write may be counted against -----------------------------

    [Fact]
    public void DroppingCommandBlock_IsTheOpenCommandBlock_OnlyOnceItHasDropped_AndNoStartIsArmed()
    {
        var history = new OutputHistory(entryCap: 2);
        history.BeginCommand("mod", "Cmd", "Cmd", T0);
        history.AppendEntry(new OutputEntry("mod", "Cmd", "a", OutputEntryKind.Line));
        history.AppendEntry(new OutputEntry("mod", "Cmd", "b", OutputEntryKind.Line));
        Assert.Null(history.DroppingCommandBlock); // full, but nothing dropped yet: the first drop goes through Add

        history.AppendEntry(new OutputEntry("mod", "Cmd", "c", OutputEntryKind.Line));
        var full = Assert.Single(history.Blocks);
        Assert.Same(full, history.DroppingCommandBlock);

        // A command begun while that block is open changes where the next write lands, though Current stays.
        history.BeginCommand("mod", "Next", "Next", T0);
        Assert.Same(full, history.Current);
        Assert.Null(history.DroppingCommandBlock);
    }

    [Fact]
    public void DroppingCommandBlock_IsNeverAnAdHocBlock_WhichRollsOverInstead()
    {
        var history = new OutputHistory(entryCap: 1);
        history.AppendEntry(new OutputEntry("mod", "", "a", OutputEntryKind.Line));
        history.AppendEntry(new OutputEntry("mod", "", "b", OutputEntryKind.Line));

        Assert.Null(history.DroppingCommandBlock);
    }

    // ---- AC #1: block carries name/start/outcome/elapsed/ordered entries -------------------------

    [Fact]
    public void Block_CarriesCommandMetadataAndOrderedEntries()
    {
        var history = new OutputHistory();
        history.BeginCommand("mod", "Greet", "Greet Title", T0);
        history.AppendEntry(new OutputEntry("mod", "Greet", "first", OutputEntryKind.Line));
        history.AppendEntry(new OutputEntry("mod", "Greet", "second", OutputEntryKind.Line));
        history.EndCommand("completed successfully", T0.AddSeconds(3));

        var block = Assert.Single(history.Blocks);
        Assert.Equal("Greet", block.CommandName);
        Assert.Equal("Greet Title", block.Title);
        Assert.Equal(T0, block.StartedAt);
        Assert.Equal("completed successfully", block.Outcome);
        Assert.Equal(TimeSpan.FromSeconds(3), block.Elapsed);
        Assert.Equal(new[] { "first", "second" }, block.Entries.Select(e => e.Text));
    }

    [Fact]
    public void ElementLinkEntry_RetainsRawLongId()
    {
        var history = new OutputHistory();
        history.BeginCommand("mod", "Pick", "Pick", T0);
        history.AppendEntry(new OutputEntry("mod", "Pick", "Wall", OutputEntryKind.ElementLink) { ElementIdValue = 1234L });
        history.EndCommand("completed successfully", T0.AddSeconds(1));

        var entry = Assert.Single(history.Blocks.Single().Entries);
        Assert.Equal(1234L, entry.ElementIdValue);
    }

    // ---- AC #2: rollover at configured size ------------------------------------------------------

    [Fact]
    public void Ring_RollsOver_DroppingOldest()
    {
        var history = new OutputHistory(size: 2);
        RunCommand(history, "A");
        RunCommand(history, "B");
        RunCommand(history, "C");

        Assert.Equal(new[] { "B", "C" }, history.Blocks.Select(b => b.CommandName));
    }

    // ---- AC #3: size clamped to [1, 1000] -------------------------------------------------------

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-5, 1)]
    [InlineData(1, 1)]
    [InlineData(20, 20)]
    [InlineData(1000, 1000)]
    [InlineData(5000, 1000)]
    public void Capacity_IsClampedToRange(int requested, int expected)
        => Assert.Equal(expected, new OutputHistory(requested).Capacity);

    [Fact]
    public void Capacity_DefaultsToTwenty()
        => Assert.Equal(20, new OutputHistory().Capacity);

    // ---- AC #4: per-command entry cap + marker --------------------------------------------------

    [Fact]
    public void EntryCap_TruncatesKeepingHead_AndCountsDropped()
    {
        var history = new OutputHistory(size: 5, entryCap: 3);
        history.BeginCommand("mod", "Chatty", "Chatty", T0);
        for (var i = 0; i < 5; i++)
            history.AppendEntry(new OutputEntry("mod", "Chatty", $"line{i}", OutputEntryKind.Line));
        history.EndCommand("completed successfully", T0.AddSeconds(1));

        var block = Assert.Single(history.Blocks);
        Assert.Equal(new[] { "line0", "line1", "line2" }, block.Entries.Select(e => e.Text)); // keep-head
        Assert.Equal(2, block.TruncatedCount);
    }

    [Fact]
    public void EntryAppended_IsRaisedOnlyForKeptEntries_AndTruncationOnceOnTheFirstDropped()
    {
        // TASK-200: a chatty command past the cap raised EntryAppended for every dropped entry, so the pane rendered
        // and scrolled for entries the history does not keep.
        var history = new OutputHistory(size: 5, entryCap: 3);
        var appended = new List<string>();
        var truncated = 0;
        history.EntryAppended += (_, e) => appended.Add(e.Text);
        history.BlockTruncated += _ => truncated++;

        history.BeginCommand("mod", "Chatty", "Chatty", T0);
        for (var i = 0; i < 6; i++)
            history.AppendEntry(new OutputEntry("mod", "Chatty", $"line{i}", OutputEntryKind.Line));

        Assert.Equal(new[] { "line0", "line1", "line2" }, appended);
        Assert.Equal(1, truncated);
        Assert.Equal(3, Assert.Single(history.Blocks).TruncatedCount);
    }

    [Fact]
    public void TruncationNotice_IsCountedOnlyOnceTheBlockHasEnded()
    {
        // While the command runs the count still grows, and the pane hears no more about it; the block's re-render
        // at its end shows the final count.
        var history = new OutputHistory(size: 5, entryCap: 1);
        history.BeginCommand("mod", "Chatty", "Chatty", T0);
        history.AppendEntry(new OutputEntry("mod", "Chatty", "kept", OutputEntryKind.Line));
        history.AppendEntry(new OutputEntry("mod", "Chatty", "dropped", OutputEntryKind.Line));
        var block = Assert.Single(history.Blocks);

        Assert.Equal("…further entries are not kept (limit 1)", OutputBlockText.TruncationNotice(block));
        history.EndCommand("completed successfully", T0.AddSeconds(1));
        Assert.Equal("…1 entries truncated", OutputBlockText.TruncationNotice(block));
    }

    [Fact]
    public void TruncationMarker_FormatsCount()
        => Assert.Equal("…2 entries truncated", OutputBlockText.TruncationMarker(2));

    // ---- AC #5: lazy-flush open/closed model ----------------------------------------------------

    [Fact]
    public void SilentCommand_EnrolsNoBlock()
    {
        var history = new OutputHistory();
        history.BeginCommand("mod", "Silent", "Silent", T0);
        history.EndCommand("completed successfully", T0.AddSeconds(1));

        Assert.Empty(history.Blocks);
        Assert.Null(history.Current);
    }

    [Fact]
    public void FirstWrite_OpensCurrentBlock_StillRunning()
    {
        var history = new OutputHistory();
        history.BeginCommand("mod", "Work", "Work", T0);

        Assert.Null(history.Current); // not yet flushed

        history.AppendEntry(new OutputEntry("mod", "Work", "body", OutputEntryKind.Line));

        Assert.NotNull(history.Current);
        Assert.True(history.Current!.IsOpen);
        Assert.Null(history.Current.Outcome);
        Assert.Null(history.Current.Elapsed);
    }

    [Fact]
    public void EndCommand_ClosesCurrentBlock()
    {
        var history = new OutputHistory();
        history.BeginCommand("mod", "Work", "Work", T0);
        history.AppendEntry(new OutputEntry("mod", "Work", "body", OutputEntryKind.Line));
        history.EndCommand("completed successfully", T0.AddSeconds(2));

        Assert.Null(history.Current);
        var block = Assert.Single(history.Blocks);
        Assert.False(block.IsOpen);
        Assert.Equal("completed successfully", block.Outcome);
        Assert.Equal(TimeSpan.FromSeconds(2), block.Elapsed);
    }

    // ---- Extras: sequence + clear ---------------------------------------------------------------

    [Fact]
    public void Sequence_IsMonotonic_AndSurvivesClear()
    {
        var history = new OutputHistory();
        RunCommand(history, "A");
        RunCommand(history, "B");
        Assert.Equal(new[] { 0L, 1L }, history.Blocks.Select(b => b.Sequence));

        history.Clear();
        Assert.Empty(history.Blocks);

        RunCommand(history, "C");
        Assert.Equal(2L, history.Blocks.Single().Sequence); // counter not reset
    }

    // ---- TASK-31: change notification events -----------------------------------------------------

    [Fact]
    public void BlockStarted_FiresOnceOnFirstAppend_BeforeFirstEntry()
    {
        var history = new OutputHistory();
        var order = new List<string>();
        OutputCommandBlock? started = null;
        history.BlockStarted += b => { started = b; order.Add("start"); };
        history.EntryAppended += (_, _) => order.Add("entry");

        history.BeginCommand("mod", "Work", "Work", T0);
        Assert.Empty(order); // BeginCommand enrols nothing

        history.AppendEntry(new OutputEntry("mod", "Work", "a", OutputEntryKind.Line));
        history.AppendEntry(new OutputEntry("mod", "Work", "b", OutputEntryKind.Line));

        Assert.Equal(new[] { "start", "entry", "entry" }, order); // started once, before any entry
        Assert.NotNull(started);
        Assert.Equal("Work", started!.CommandName);
    }

    [Fact]
    public void EntryAppended_CarriesOpenBlockAndEntry()
    {
        var history = new OutputHistory();
        (OutputCommandBlock Block, OutputEntry Entry)? captured = null;
        history.EntryAppended += (b, e) => captured = (b, e);

        history.BeginCommand("mod", "Pick", "Pick", T0);
        var entry = new OutputEntry("mod", "Pick", "Wall", OutputEntryKind.ElementLink) { ElementIdValue = 99L };
        history.AppendEntry(entry);

        Assert.NotNull(captured);
        Assert.Same(history.Current, captured!.Value.Block);
        Assert.Same(entry, captured.Value.Entry);
    }

    [Fact]
    public void BlockEnded_FiresOnClose_NotForSilentCommand()
    {
        var history = new OutputHistory();
        var ended = new List<OutputCommandBlock>();
        history.BlockEnded += ended.Add;

        // Silent command — no block, no BlockEnded.
        history.BeginCommand("mod", "Silent", "Silent", T0);
        history.EndCommand("completed successfully", T0.AddSeconds(1));
        Assert.Empty(ended);

        // Real command — BlockEnded fires once with the now-closed block.
        history.BeginCommand("mod", "Work", "Work", T0);
        history.AppendEntry(new OutputEntry("mod", "Work", "body", OutputEntryKind.Line));
        history.EndCommand("completed successfully", T0.AddSeconds(2));

        var block = Assert.Single(ended);
        Assert.False(block.IsOpen);
        Assert.Equal("completed successfully", block.Outcome);
    }

    [Fact]
    public void BlockEvicted_FiresWithDroppedBlock_OnOverflow()
    {
        var history = new OutputHistory(size: 2);
        var evicted = new List<string>();
        history.BlockEvicted += b => evicted.Add(b.CommandName);

        RunCommand(history, "A");
        RunCommand(history, "B");
        Assert.Empty(evicted); // ring exactly full

        RunCommand(history, "C"); // drops the oldest (A)
        Assert.Equal(new[] { "A" }, evicted);
    }

    [Fact]
    public void Cleared_FiresOnClear()
    {
        var history = new OutputHistory();
        var cleared = 0;
        history.Cleared += () => cleared++;

        RunCommand(history, "A");
        history.Clear();

        Assert.Equal(1, cleared);
    }

    // ---- TASK-32: Clear while a command is running (mid-run re-arm) ------------------------------

    [Fact]
    public void Clear_WhileRunning_DropsOpenBlock_AndFiresCleared()
    {
        var history = new OutputHistory();
        var cleared = 0;
        history.Cleared += () => cleared++;

        history.BeginCommand("mod", "Work", "Work", T0);
        history.AppendEntry(new OutputEntry("mod", "Work", "a", OutputEntryKind.Line));
        Assert.NotNull(history.Current);

        history.Clear();

        Assert.Empty(history.Blocks);
        Assert.Null(history.Current);
        Assert.Equal(1, cleared);
    }

    [Fact]
    public void Clear_WhileRunning_NextWrite_OpensFreshBlock_WithNextSequence()
    {
        var history = new OutputHistory();
        history.BeginCommand("mod", "Work", "Work", T0);
        history.AppendEntry(new OutputEntry("mod", "Work", "before", OutputEntryKind.Line)); // block #0

        history.Clear();

        history.AppendEntry(new OutputEntry("mod", "Work", "after", OutputEntryKind.Line)); // fresh block #1

        var block = Assert.Single(history.Blocks);
        Assert.Equal(1L, block.Sequence);                                  // next sequence, not reset
        Assert.Equal("Work", block.CommandName);                           // identity preserved
        Assert.Equal(new[] { "after" }, block.Entries.Select(e => e.Text)); // only post-clear output
        Assert.True(block.IsOpen);
    }

    [Fact]
    public void Clear_WhileRunning_ThenEndWithoutWrite_IsClean()
    {
        var history = new OutputHistory();
        var ended = 0;
        history.BlockEnded += _ => ended++;

        history.BeginCommand("mod", "Work", "Work", T0);
        history.AppendEntry(new OutputEntry("mod", "Work", "before", OutputEntryKind.Line));
        history.Clear();
        history.EndCommand("completed successfully", T0.AddSeconds(1));

        Assert.Empty(history.Blocks);
        Assert.Null(history.Current);
        Assert.Equal(0, ended); // nothing written after clear → no block to close
    }

    [Fact]
    public void Clear_WhileRunning_ThenWriteThenEnd_ClosesNewBlock()
    {
        var history = new OutputHistory();
        var ended = new List<long>();
        history.BlockEnded += b => ended.Add(b.Sequence);

        history.BeginCommand("mod", "Work", "Work", T0);
        history.AppendEntry(new OutputEntry("mod", "Work", "before", OutputEntryKind.Line)); // #0 (dropped)
        history.Clear();
        history.AppendEntry(new OutputEntry("mod", "Work", "after", OutputEntryKind.Line));  // #1
        history.EndCommand("completed successfully", T0.AddSeconds(3));

        var block = Assert.Single(history.Blocks);
        Assert.False(block.IsOpen);
        Assert.Equal("completed successfully", block.Outcome);
        Assert.Equal(new[] { 1L }, ended); // only the fresh block #1 closes; #0 was dropped, never closed
    }
}
