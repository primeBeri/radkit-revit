using System;
using System.Collections.Generic;
using RadKit.Revit.Core.Output;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Covers the Revit-free + WPF-free <see cref="OutputViewSelection"/> reducer (TASK-31): the
/// auto-advance rule (AC #3) and the per-event view-action decision table (AC #2/#4). Pure POCO logic,
/// so it runs headless (plain xUnit) like <see cref="OutputHistoryTests"/>.
/// </summary>
public class OutputViewSelectionTests
{
    private static readonly DateTimeOffset T0 = new(2026, 6, 26, 9, 0, 0, TimeSpan.Zero);

    private static OutputCommandBlock Open(long seq) => new(seq, "mod", "cmd", "title", T0, 5000);

    private static OutputCommandBlock Closed(long seq)
    {
        var block = Open(seq);
        block.Close("completed successfully", TimeSpan.FromSeconds(1));
        return block;
    }

    private static OutputViewSelection Sel(OutputViewMode mode)
    {
        var selection = new OutputViewSelection();
        selection.Select(mode);
        return selection;
    }

    // ---- defaults + auto-advance (AC #3) --------------------------------------------------------

    [Fact]
    public void Default_IsLastCommand()
        => Assert.Equal(OutputViewKind.LastCommand, new OutputViewSelection().Mode.Kind);

    [Fact]
    public void ShouldAutoAdvance_TrueForLast_FalseForAllAndPinned()
    {
        Assert.True(Sel(OutputViewMode.LastCommand).ShouldAutoAdvanceOnNewBlock());
        Assert.False(Sel(OutputViewMode.AllCommands).ShouldAutoAdvanceOnNewBlock());
        Assert.False(Sel(OutputViewMode.Pinned(1)).ShouldAutoAdvanceOnNewBlock());
    }

    // ---- OnBlockStarted (AC #3) -----------------------------------------------------------------

    [Fact]
    public void OnBlockStarted_LastCommand_AdvancesToNewest()
        => Assert.Equal(OutputViewAction.AdvanceToNewest, Sel(OutputViewMode.LastCommand).OnBlockStarted(Open(1), shown: Open(1)));

    [Fact]
    public void OnBlockStarted_AllCommands_RerendersAll()
        => Assert.Equal(OutputViewAction.RerenderAll, Sel(OutputViewMode.AllCommands).OnBlockStarted(Open(1), shown: Open(1)));

    [Fact]
    public void OnBlockStarted_Pinned_IsIgnored_NotHijacked()
        => Assert.Equal(OutputViewAction.Ignore, Sel(OutputViewMode.Pinned(0)).OnBlockStarted(Open(1), shown: Open(1)));

    // ---- OnEntryAppended (AC #4) ----------------------------------------------------------------

    [Fact]
    public void OnEntryAppended_LastCommand_AppendsLive()
        => Assert.Equal(OutputViewAction.AppendLive, Sel(OutputViewMode.LastCommand).OnEntryAppended(Open(5), shown: Open(5)));

    [Fact]
    public void OnEntryAppended_AllCommands_AppendsLive()
        => Assert.Equal(OutputViewAction.AppendLive, Sel(OutputViewMode.AllCommands).OnEntryAppended(Open(5), shown: Open(5)));

    [Fact]
    public void OnEntryAppended_PinnedRunningMatch_AppendsLive()
        => Assert.Equal(OutputViewAction.AppendLive, Sel(OutputViewMode.Pinned(5)).OnEntryAppended(Open(5), shown: Open(5)));

    [Fact]
    public void OnEntryAppended_PinnedOtherBlock_IsIgnored()
        => Assert.Equal(OutputViewAction.Ignore, Sel(OutputViewMode.Pinned(5)).OnEntryAppended(Open(6), shown: Open(6)));

    [Fact]
    public void OnEntryAppended_PinnedClosedBlock_IsIgnored()
        => Assert.Equal(OutputViewAction.Ignore, Sel(OutputViewMode.Pinned(5)).OnEntryAppended(Closed(5), shown: Closed(5)));

    // ---- OnBlockEnded ---------------------------------------------------------------------------

    [Fact]
    public void OnBlockEnded_LastCommand_AdvancesToNewest()
        => Assert.Equal(OutputViewAction.AdvanceToNewest, Sel(OutputViewMode.LastCommand).OnBlockEnded(Closed(1), shown: Closed(1)));

    [Fact]
    public void OnBlockEnded_PinnedMatch_RendersPinned()
        => Assert.Equal(OutputViewAction.RenderPinned, Sel(OutputViewMode.Pinned(1)).OnBlockEnded(Closed(1), shown: Closed(1)));

    [Fact]
    public void OnBlockEnded_PinnedOther_IsIgnored()
        => Assert.Equal(OutputViewAction.Ignore, Sel(OutputViewMode.Pinned(2)).OnBlockEnded(Closed(1), shown: Closed(1)));

    // ---- TASK-274: Last command follows only the block it shows ----------------------------------

    private static OutputCommandBlock AdHoc(long seq) => new(seq, "mod", "Watcher", "Watcher", T0, 5000, isAdHoc: true);

    [Fact]
    public void LastCommand_ShowingACommand_IgnoresABlockWrittenOutsideACommand_StartingGrowingOrEnding()
    {
        var selection = Sel(OutputViewMode.LastCommand);
        var shown = Closed(1);

        Assert.Equal(OutputViewAction.Ignore, selection.OnBlockStarted(AdHoc(2), shown));
        Assert.Equal(OutputViewAction.Ignore, selection.OnEntryAppended(AdHoc(2), shown));
        Assert.Equal(OutputViewAction.Ignore, selection.OnBlockEnded(AdHoc(2), shown));
    }

    [Fact]
    public void LastCommand_ShowingABlockWrittenOutsideACommand_FollowsIt_UntilACommandWrites()
    {
        var selection = Sel(OutputViewMode.LastCommand);

        Assert.Equal(OutputViewAction.AdvanceToNewest, selection.OnBlockStarted(AdHoc(1), shown: AdHoc(1)));
        Assert.Equal(OutputViewAction.AppendLive, selection.OnEntryAppended(AdHoc(1), shown: AdHoc(1)));
        Assert.Equal(OutputViewAction.AdvanceToNewest, selection.OnBlockStarted(Open(2), shown: Open(2)));
    }

    [Fact]
    public void AllCommands_StillShowsBlocksWrittenOutsideACommand()
    {
        var selection = Sel(OutputViewMode.AllCommands);
        var shown = Closed(1);

        Assert.Equal(OutputViewAction.RerenderAll, selection.OnBlockStarted(AdHoc(2), shown));
        Assert.Equal(OutputViewAction.AppendLive, selection.OnEntryAppended(AdHoc(2), shown));
        Assert.Equal(OutputViewAction.RerenderAll, selection.OnBlockEnded(AdHoc(2), shown));
    }

    [Fact]
    public void ABurstOutsideACommand_AfterACommand_NeverMovesOrAppendsToTheLastCommandView()
    {
        // Wired as OutputTabView wires it: every history event goes through the reducer with the history's
        // LastCommandBlock, read after the change.
        var history = new OutputHistory { Now = () => T0 };
        var selection = new OutputViewSelection();
        var actions = new List<OutputViewAction>();
        history.BlockStarted += b => actions.Add(selection.OnBlockStarted(b, history.LastCommandBlock));
        history.EntryAppended += (b, _) => actions.Add(selection.OnEntryAppended(b, history.LastCommandBlock));
        history.BlockEnded += b => actions.Add(selection.OnBlockEnded(b, history.LastCommandBlock));
        history.BlockEvicted += b => actions.Add(selection.OnBlockEvicted(b));

        history.BeginCommand("mod", "Greet", "Greet", T0);
        history.AppendEntry(new OutputEntry("mod", "Greet", "hello", OutputEntryKind.Line));
        history.EndCommand("completed successfully", T0.AddSeconds(1));
        Assert.Equal(new[] { OutputViewAction.AdvanceToNewest, OutputViewAction.AppendLive, OutputViewAction.AdvanceToNewest }, actions);
        actions.Clear();

        for (var i = 0; i < 12; i++)
            history.AppendEntry(new OutputEntry(i % 2 == 0 ? "mod" : "other", "Watcher", $"write {i}", OutputEntryKind.Line));

        Assert.NotEmpty(actions);
        Assert.All(actions, a => Assert.Equal(OutputViewAction.Ignore, a));
        Assert.Equal("Greet", history.LastCommandBlock?.Title);
    }

    // ---- OnBlockEvicted -------------------------------------------------------------------------

    [Fact]
    public void OnBlockEvicted_AllCommands_RerendersAll()
        => Assert.Equal(OutputViewAction.RerenderAll, Sel(OutputViewMode.AllCommands).OnBlockEvicted(Closed(0)));

    [Fact]
    public void OnBlockEvicted_LastCommand_IsIgnored()
        => Assert.Equal(OutputViewAction.Ignore, Sel(OutputViewMode.LastCommand).OnBlockEvicted(Closed(0)));

    [Fact]
    public void OnBlockEvicted_PinnedBlockEvicted_FallsBackToLastCommand()
    {
        var selection = Sel(OutputViewMode.Pinned(0));
        Assert.Equal(OutputViewAction.FallBackToLastCommand, selection.OnBlockEvicted(Closed(0)));
        Assert.Equal(OutputViewKind.LastCommand, selection.Mode.Kind);
    }

    [Fact]
    public void OnBlockEvicted_OtherBlockEvicted_PinnedRetained()
    {
        var selection = Sel(OutputViewMode.Pinned(5));
        Assert.Equal(OutputViewAction.Ignore, selection.OnBlockEvicted(Closed(0)));
        Assert.Equal(OutputViewKind.Pinned, selection.Mode.Kind);
        Assert.Equal(5L, selection.Mode.PinnedSequence);
    }

    // ---- OnCleared ------------------------------------------------------------------------------

    [Fact]
    public void OnCleared_ResetsToLastCommand()
    {
        var selection = Sel(OutputViewMode.Pinned(3));
        Assert.Equal(OutputViewAction.AdvanceToNewest, selection.OnCleared());
        Assert.Equal(OutputViewKind.LastCommand, selection.Mode.Kind);
    }

    // ---- a block removed by its own channel's Clear() (TASK-186) ----------------------------------

    [Fact]
    public void OnBlockRemoved_LastCommand_RerendersTheNewestLeft()
        // The removed block is the newest, so "Last command" now shows a different block (or nothing).
        => Assert.Equal(OutputViewAction.AdvanceToNewest, Sel(OutputViewMode.LastCommand).OnBlockRemoved(Open(4)));

    [Fact]
    public void OnBlockRemoved_AllCommands_RerendersAll()
        => Assert.Equal(OutputViewAction.RerenderAll, Sel(OutputViewMode.AllCommands).OnBlockRemoved(Open(4)));

    [Fact]
    public void OnBlockRemoved_ThePinnedBlock_FallsBackToLastCommand()
    {
        var selection = Sel(OutputViewMode.Pinned(4));

        Assert.Equal(OutputViewAction.FallBackToLastCommand, selection.OnBlockRemoved(Open(4)));
        Assert.Equal(OutputViewKind.LastCommand, selection.Mode.Kind);
    }

    [Fact]
    public void OnBlockRemoved_AnotherPinnedBlock_IsIgnored()
        => Assert.Equal(OutputViewAction.Ignore, Sel(OutputViewMode.Pinned(2)).OnBlockRemoved(Open(4)));
}
