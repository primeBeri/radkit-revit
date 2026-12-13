using System;
using System.Collections.Generic;
using RadKit.Revit.Core.Output;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-186 AC#1 (CQ-21, MANUAL-CHECKS decision): output written outside a command, through
/// <c>GetOutputChannel</c> from an event handler or <c>OnRevitStartup</c>, lands in an ad hoc block for its
/// channel instead of being dropped; and a channel's <c>Clear()</c> clears only its own block.
/// </summary>
public sealed class OutputOutsideACommandTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 10, 6, 0, 0, TimeSpan.Zero);

    private static OutputHistory NewHistory() => new() { Now = () => T0 };

    private static OutputEntry Line(string command, string text, string module = "mod")
        => new(module, command, text, OutputEntryKind.Line);

    [Fact]
    public void AWriteOutsideACommand_OpensAnAdHocBlockNamedForItsChannel()
    {
        var history = NewHistory();

        history.AppendEntry(Line("Watcher", "document opened"));

        var block = Assert.Single(history.Blocks);
        Assert.True(block.IsAdHoc);
        Assert.True(block.IsOpen);
        Assert.Equal("Watcher", block.CommandName);
        Assert.Equal("Watcher", block.Title);
        Assert.Equal(T0, block.StartedAt);
        Assert.Equal("document opened", Assert.Single(block.Entries).Text);
    }

    [Fact]
    public void LaterWritesFromTheSameChannel_AppendToItsAdHocBlock()
    {
        var history = NewHistory();

        history.AppendEntry(Line("Watcher", "one"));
        history.AppendEntry(Line("Watcher", "two"));

        Assert.Equal(2, Assert.Single(history.Blocks).Entries.Count);
    }

    [Fact]
    public void AWriteFromAnotherChannel_EndsTheAdHocBlock_AndOpensItsOwn()
    {
        var history = NewHistory();
        var ended = new List<OutputCommandBlock>();
        history.BlockEnded += ended.Add;

        history.AppendEntry(Line("Watcher", "one"));
        history.AppendEntry(Line("Sync", "two", module: "other"));

        Assert.Equal(2, history.Blocks.Count);
        Assert.False(history.Blocks[0].IsOpen);
        Assert.Same(history.Blocks[0], Assert.Single(ended));
        Assert.True(history.Blocks[1].IsAdHoc);
        Assert.Equal("Sync", history.Blocks[1].CommandName);
    }

    [Fact]
    public void ACommandBeginning_EndsTheAdHocBlock_AndItsOutputGetsAnOrdinaryBlock()
    {
        var history = NewHistory();
        history.AppendEntry(Line("Watcher", "one"));

        history.BeginCommand("mod", "Greet", "Greet", T0.AddSeconds(5));
        history.AppendEntry(Line("Greet", "hello"));

        Assert.False(history.Blocks[0].IsOpen);
        Assert.False(history.Blocks[1].IsAdHoc);
        Assert.Equal("Greet", history.Blocks[1].CommandName);
    }

    [Fact]
    public void AClosedAdHocBlock_HasNoCommandFooter()
    {
        var history = NewHistory();
        history.AppendEntry(Line("Watcher", "one"));
        history.BeginCommand("mod", "Greet", "Greet", T0.AddSeconds(5));

        var text = OutputHistoryText.Block(history.Blocks[0]);

        Assert.Contains("one", text);
        Assert.DoesNotContain("Command", text);
    }

    [Fact]
    public void ClearOwn_DuringACommand_RemovesOnlyThatCommandsBlock_AndTheCommandKeepsWriting()
    {
        var history = NewHistory();
        history.BeginCommand("other", "Report", "Report", T0);
        history.AppendEntry(Line("Report", "kept", module: "other"));
        history.EndCommand("completed successfully", T0.AddSeconds(1));
        history.BeginCommand("mod", "Greet", "Greet", T0.AddSeconds(2));
        history.AppendEntry(Line("Greet", "cleared"));
        var removed = new List<OutputCommandBlock>();
        var evicted = 0;
        history.BlockRemoved += removed.Add;
        history.BlockEvicted += _ => evicted++;

        history.ClearOwn("mod", "Greet");
        history.AppendEntry(Line("Greet", "after"));
        history.EndCommand("completed successfully", T0.AddSeconds(3));

        Assert.Equal("cleared", Assert.Single(Assert.Single(removed).Entries).Text);
        Assert.Equal(0, evicted); // eviction is the ring dropping its oldest; this is a removal
        Assert.Equal(2, history.Blocks.Count);
        Assert.Equal("kept", Assert.Single(history.Blocks[0].Entries).Text);
        Assert.Equal("after", Assert.Single(history.Blocks[1].Entries).Text);
        Assert.False(history.Blocks[1].IsOpen);
    }

    [Fact]
    public void ClearOwn_FromAChannelWithNoOpenBlock_RemovesNothing()
    {
        var history = NewHistory();
        history.BeginCommand("mod", "Greet", "Greet", T0);
        history.AppendEntry(Line("Greet", "hello"));
        var removed = 0;
        history.BlockRemoved += _ => removed++;

        history.ClearOwn("other", "Watcher");

        Assert.Equal(0, removed);
        Assert.Single(history.Blocks);
    }

    [Fact]
    public void ClearOwn_OfAnAdHocBlock_RemovesIt_AndTheNextWriteOpensANewOne()
    {
        var history = NewHistory();
        history.AppendEntry(Line("Watcher", "one"));

        history.ClearOwn("mod", "Watcher");
        Assert.Empty(history.Blocks);

        history.AppendEntry(Line("Watcher", "two"));
        Assert.Equal("two", Assert.Single(Assert.Single(history.Blocks).Entries).Text);
    }

    [Fact]
    public void AfterASilentCommand_AWriteOutsideACommand_IsStillAdHoc()
    {
        // A command that wrote nothing must not leave its block armed: the next write outside a command would
        // otherwise open a block under that command's title that nothing ever closes.
        var history = NewHistory();
        history.BeginCommand("mod", "Silent", "Silent", T0);
        history.EndCommand("completed successfully", T0.AddSeconds(1));

        history.AppendEntry(Line("Watcher", "document opened", module: "other"));

        var block = Assert.Single(history.Blocks);
        Assert.True(block.IsAdHoc);
        Assert.Equal("Watcher", block.CommandName);
    }

    [Fact]
    public void ALateWriteFromACommandsChannel_AfterItEnded_OpensAnAdHocBlockForIt()
    {
        var history = NewHistory();
        history.BeginCommand("mod", "Greet", "Greet", T0);
        history.AppendEntry(Line("Greet", "hello"));
        history.EndCommand("completed successfully", T0.AddSeconds(1));

        history.AppendEntry(Line("Greet", "background work finished"));

        Assert.Equal(2, history.Blocks.Count);
        Assert.False(history.Blocks[0].IsOpen);
        Assert.True(history.Blocks[1].IsAdHoc);
    }

    [Fact]
    public void ClearingEverything_WithAnAdHocBlockOpen_LeavesNoCommandArmed()
    {
        var history = NewHistory();
        history.AppendEntry(Line("Watcher", "one"));

        history.Clear();
        history.AppendEntry(Line("Watcher", "two"));

        Assert.True(Assert.Single(history.Blocks).IsAdHoc);
    }

    [Fact]
    public void ACommandsClear_RemovesLinesOtherChannelsWroteIntoItsBlock_TheirClearRemovesNothing()
    {
        var history = NewHistory();
        history.BeginCommand("mod", "Greet", "Greet", T0);
        history.AppendEntry(Line("Greet", "mine"));
        history.AppendEntry(Line("Watcher", "theirs", module: "other"));

        history.ClearOwn("other", "Watcher");
        Assert.Equal(2, Assert.Single(history.Blocks).Entries.Count);

        history.ClearOwn("mod", "Greet");
        Assert.Empty(history.Blocks);
    }
}
