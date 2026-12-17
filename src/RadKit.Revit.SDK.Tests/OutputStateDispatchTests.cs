using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using RadKit.Revit.Core.Output;
using RadKit.Revit.SDK;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-158 (N-03, CQ-01): Output and Log writes from a worker thread must never block on the UI
/// thread. Each test runs on an STA thread that plays Revit's UI thread, with a real WPF dispatcher
/// behind the <see cref="IUiDispatcher"/> seam. The UI thread <b>waits on a worker</b> without
/// pumping, as Update Modules does in <c>GetAwaiter().GetResult()</c>: a blocking
/// <c>Dispatcher.Invoke</c> in the write path deadlocks there.
/// </summary>
public sealed class OutputStateDispatchTests
{
    private static readonly TimeSpan WorkerTimeout = TimeSpan.FromSeconds(2);

    /// <summary>How long the workers may go without one write landing before the test calls them blocked (TASK-386).</summary>
    private static readonly TimeSpan WorkerStallTimeout = TimeSpan.FromSeconds(10);
    private static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch;

    [StaFact]
    public void AppendLog_FromAWorker_CompletesWhileTheUiThreadWaitsOnIt()
    {
        var state = NewStateOnThisThread();

        var worker = Task.Run(() => state.AppendLog(Log("from the worker")));

        Assert.True(worker.Wait(WorkerTimeout),
            "The worker's log write blocked until the UI thread was free, while the UI thread was waiting " +
            "for the worker: the CQ-01 deadlock (a blocking Dispatcher.Invoke in OutputState).");
        PumpUntil(() => state.LogEntries.Count == 1);
        Assert.Equal("from the worker", Assert.Single(state.LogEntries).Message);
    }

    [StaFact]
    public void WorkerOutput_ThenEndCommandOnTheUiThread_LandsInTheBlockBeforeItCloses()
    {
        // A command on the UI thread waits for a worker that writes output, then ends. The worker's
        // writes are still queued when EndCommand runs: they must be applied first, or AppendEntry
        // finds no open block and drops them.
        var state = NewStateOnThisThread();
        state.BeginCommand("rad.test", "Cmd", "Title", Now);

        var worker = Task.Run(() =>
        {
            for (var i = 0; i < 3; i++)
                state.AppendOutput(Output($"line {i}"));
        });
        Assert.True(worker.Wait(WorkerTimeout), "the worker's output writes blocked on the UI thread");
        state.EndCommand("Succeeded", Now);

        var block = Assert.Single(state.History.Blocks);
        Assert.Equal(new[] { "line 0", "line 1", "line 2" }, block.Entries.Select(e => e.Text));
        Assert.False(block.IsOpen);
        Assert.Equal("Succeeded", block.Outcome);
    }

    [StaFact]
    public void WritesFromOneWorker_KeepTheirOrder()
    {
        var state = NewStateOnThisThread();

        var worker = Task.Run(() =>
        {
            for (var i = 0; i < 200; i++)
                state.AppendLog(Log($"entry {i}"));
        });
        Assert.True(worker.Wait(WorkerTimeout), "the worker's log writes blocked on the UI thread");
        PumpUntil(() => state.LogEntries.Count == 200);

        Assert.Equal(Enumerable.Range(0, 200).Select(i => $"entry {i}"), state.LogEntries.Select(e => e.Message));
    }

    [StaFact]
    public void ASubscriberThatThrows_NeitherStopsLaterWritesNorReachesTheWriter()
    {
        // A posted action that throws would surface as an unhandled dispatcher exception (fatal in
        // Revit), and on the UI thread it would fail the writing command. Both are contained.
        var state = NewStateOnThisThread();
        state.History.EntryAppended += (_, entry) =>
        {
            if (entry.Text.StartsWith("boom", StringComparison.Ordinal))
                throw new InvalidOperationException("subscriber failure");
        };
        state.BeginCommand("rad.test", "Cmd", "Title", Now);

        var worker = Task.Run(() =>
        {
            state.AppendOutput(Output("boom from the worker"));
            state.AppendOutput(Output("after the worker's boom"));
        });
        Assert.True(worker.Wait(WorkerTimeout), "the worker's output writes blocked on the UI thread");
        PumpUntil(() => state.History.Blocks.Count == 1 && state.History.Blocks[0].Entries.Count == 2);

        var onUiThread = Record.Exception(() => state.AppendOutput(Output("boom on the UI thread")));
        state.AppendOutput(Output("after the UI thread's boom"));

        Assert.Null(onUiThread);
        Assert.Equal(
            new[] { "boom from the worker", "after the worker's boom", "boom on the UI thread", "after the UI thread's boom" },
            Assert.Single(state.History.Blocks).Entries.Select(e => e.Text));
    }

    [StaFact]
    public void SeveralWorkersAndTheUiThread_LoseNothingAndKeepEachThreadsOrder()
    {
        var state = NewStateOnThisThread();
        const int workers = 4, perWorker = 100, uiWrites = 20; // 420 in all: under the Log pane's 500 cap

        var tasks = Enumerable.Range(0, workers).Select(w => Task.Run(() =>
        {
            for (var i = 0; i < perWorker; i++)
                state.AppendLog(Log($"w{w}:{i}"));
        })).ToArray();
        for (var i = 0; i < uiWrites; i++)
            state.AppendLog(Log($"ui:{i}")); // UI-thread writes drain whatever the workers queued so far
        Assert.True(Task.WaitAll(tasks, WorkerTimeout), "a worker's log writes blocked on the UI thread");

        PumpUntil(() => state.LogEntries.Count == workers * perWorker + uiWrites);
        for (var w = 0; w < workers; w++)
            AssertAllInOrder(state, $"w{w}:", perWorker);
        AssertAllInOrder(state, "ui:", uiWrites);
    }

    [Fact]
    public void WithNoDispatcher_WritesApplyInlineOnTheCaller()
    {
        // Before the WPF application exists (and headless), there is no UI thread to marshal to.
        var state = new OutputState(new WpfUiDispatcher(() => null));

        state.AppendLog(Log("before WPF is up"));

        Assert.Equal("before WPF is up", Assert.Single(state.LogEntries).Message);
    }

    // ------------------------------------------------- TASK-213: backpressure and a bounded drain

    [Fact]
    public void APostedDrain_AppliesABoundedBatch_ThenYieldsBehindInput_AndLosesNothing()
    {
        var ui = new ManualUi();
        var state = CountBoundOnly(ui);
        state.BeginCommand("rad.test", "Cmd", "Title", Now); // from a worker: queued, like the writes below
        for (var i = 0; i < 1_000; i++)
            state.AppendOutput(Output($"line {i}"));

        Assert.False(Assert.Single(ui.Posts).BehindInput); // output appears promptly when the queue was idle
        ui.RunNext();

        var block = Assert.Single(state.History.Blocks);
        Assert.Equal(OutputState.MaxDrainBatch - 1, block.Entries.Count); // BeginCommand was the batch's first write
        Assert.True(Assert.Single(ui.Posts).BehindInput,
            "the rest must wait behind input and rendering, or a busy writer starves Revit's UI thread");

        var drains = 1;
        while (ui.Posts.Count > 0)
        {
            Assert.All(ui.Posts, p => Assert.True(p.BehindInput));
            ui.RunNext();
            drains++;
        }
        Assert.Equal((1_001 + OutputState.MaxDrainBatch - 1) / OutputState.MaxDrainBatch, drains);
        Assert.Equal(Enumerable.Range(0, 1_000).Select(i => $"line {i}"), block.Entries.Select(e => e.Text));
    }

    [Fact]
    public void WritesMadeDuringADrain_PostNothingOfTheirOwn()
    {
        // A worker that keeps writing while the UI thread drains must not post a drain per write: each would run
        // at normal priority, ahead of input, and the bounded batch would gain nothing.
        var ui = new ManualUi();
        var state = CountBoundOnly(ui);
        state.BeginCommand("rad.test", "Cmd", "Title", Now);
        state.History.EntryAppended += (_, entry) =>
        {
            if (entry.Text == "line 0")
                ui.AsWorker(() => state.AppendOutput(Output("written during the drain")));
        };
        state.AppendOutput(Output("line 0"));
        state.AppendOutput(Output("line 1"));

        ui.RunNext();

        Assert.Empty(ui.Posts); // the mid-drain write joined the running batch instead of posting a drain
        Assert.Equal(new[] { "line 0", "line 1", "written during the drain" },
            Assert.Single(state.History.Blocks).Entries.Select(e => e.Text));
    }

    [Fact]
    public void ASlowWrite_EndsItsBatchWhenTheTimeBudgetIsSpent()
    {
        var ui = new ManualUi();
        var state = new OutputState(ui, TimeSpan.FromMilliseconds(5));
        state.BeginCommand("rad.test", "Cmd", "Title", Now);
        state.History.EntryAppended += (_, _) => Thread.Sleep(40); // well past the drain's budget
        for (var i = 0; i < 5; i++)
            state.AppendOutput(Output($"line {i}"));

        ui.RunNext();

        Assert.True(state.History.Blocks.Sum(b => b.Entries.Count) < 5, "one drain applied every slow write");
        Assert.True(Assert.Single(ui.Posts).BehindInput);
    }

    [Fact]
    public void AUiThreadWrite_StillAppliesTheWholeBacklogFirst_InOrder()
    {
        var ui = new ManualUi();
        var state = new OutputState(ui);
        state.BeginCommand("rad.test", "Cmd", "Title", Now);
        for (var i = 0; i < 1_000; i++)
            state.AppendOutput(Output($"line {i}"));

        ui.AsUiThread(() => state.EndCommand("Succeeded", Now));

        var block = Assert.Single(state.History.Blocks);
        Assert.Equal(Enumerable.Range(0, 1_000).Select(i => $"line {i}"), block.Entries.Select(e => e.Text));
        Assert.False(block.IsOpen);
    }

    [Fact]
    public void AUiThreadWrite_DrainsOnlyThroughItsOwnWrite_AndLeavesLaterOnesBehindInput()
    {
        // TASK-294: a worker that keeps writing while a UI-thread write drains must not hold that write (or a Serilog
        // event raised on the UI thread) for as long as it writes. Ordering needs only the writes queued before it.
        var ui = new ManualUi();
        var state = new OutputState(ui);
        state.BeginCommand("rad.test", "Cmd", "Title", Now);
        for (var i = 0; i < 1_000; i++)
            state.AppendOutput(Output($"line {i}"));
        state.History.EntryAppended += (_, entry) =>
        {
            if (entry.Text == "line 500")
                ui.AsWorker(() =>
                {
                    for (var i = 0; i < 1_000; i++)
                        state.AppendOutput(Output($"later {i}"));
                });
        };

        ui.AsUiThread(() => state.EndCommand("Succeeded", Now));

        var block = Assert.Single(state.History.Blocks); // the later writes wait: no ad hoc block yet
        Assert.False(block.IsOpen);
        Assert.Equal(Enumerable.Range(0, 1_000).Select(i => $"line {i}"), block.Entries.Select(e => e.Text));

        while (ui.Posts.Count > 0)
            ui.RunNext();
        Assert.Equal(Enumerable.Range(0, 1_000).Select(i => $"later {i}"),
            state.History.Blocks.Where(b => b != block).SelectMany(b => b.Entries).Select(e => e.Text));
    }

    [Fact]
    public void AUiThreadWrite_LeavesAWorkersMidDrainWrite_ToThatWorkersOwnDrain()
    {
        // With no drain posted, the worker's write posts one, as on an idle queue: the UI-thread write returns at once.
        var ui = new ManualUi();
        var state = new OutputState(ui);
        ui.AsUiThread(() => state.BeginCommand("rad.test", "Cmd", "Title", Now));
        state.History.EntryAppended += (_, entry) =>
        {
            if (entry.Text == "mine")
                ui.AsWorker(() => state.AppendOutput(Output("a worker's, mid-drain")));
        };

        ui.AsUiThread(() => state.AppendOutput(Output("mine")));

        Assert.Equal(new[] { "mine" }, Assert.Single(state.History.Blocks).Entries.Select(e => e.Text));
        Assert.Single(ui.Posts);
        ui.RunNext();
        Assert.Equal(new[] { "mine", "a worker's, mid-drain" }, Assert.Single(state.History.Blocks).Entries.Select(e => e.Text));
    }

    [Fact]
    public void ABurstOfLogWrites_NeverMaterialisesTheEntriesTheCapWouldEvict()
    {
        var ui = new ManualUi();
        var state = new OutputState(ui);
        var adds = 0;
        var removes = 0;
        state.LogEntries.CollectionChanged += (_, e) =>
        {
            if (e.Action == NotifyCollectionChangedAction.Add) adds += e.NewItems!.Count;
            else removes++;
        };
        for (var i = 0; i < 2_000; i++)
            state.AppendLog(Log($"entry {i}"));

        while (ui.Posts.Count > 0)
            ui.RunNext();

        Assert.Equal(OutputState.MaxLogEntries, adds);
        Assert.Equal(0, removes);
        Assert.Equal(Enumerable.Range(1_500, 500).Select(i => $"entry {i}"), state.LogEntries.Select(e => e.Message));
    }

    [Fact]
    public void LogWritesFromTheUiThread_StillApplyBeforeTheCallReturns()
    {
        var ui = new ManualUi();
        var state = new OutputState(ui);
        state.AppendLog(Log("from a worker")); // a flush is now queued, not yet run

        ui.AsUiThread(() => state.AppendLog(Log("from the UI thread")));

        Assert.Equal(new[] { "from a worker", "from the UI thread" }, state.LogEntries.Select(e => e.Message));
    }

    [Fact]
    public void ASteadyStreamOfLogWrites_StillLetsTheDrainYield()
    {
        // A worker that logs while the Log fills refills the pending queue as fast as a flush empties it (review C1):
        // the flush must hand back to the drain's bound, not loop until the worker stops.
        var ui = new ManualUi();
        var state = CountBoundOnly(ui);
        var produced = 0;
        const int giveUp = 200_000; // a runaway guard only
        state.LogEntries.CollectionChanged += (_, e) =>
        {
            if (e.Action == NotifyCollectionChangedAction.Add && produced < giveUp)
                ui.AsWorker(() => state.AppendLog(Log($"entry {produced++}")));
        };
        state.AppendLog(Log($"entry {produced++}"));

        ui.RunNext();

        Assert.True(produced <= OutputState.MaxDrainBatch * OutputState.MaxLogEntries + 1,
            $"one drain landed {produced} entries: the flush ran past its cap"); // at most a cap per flush, a batch of flushes
        Assert.True(Assert.Single(ui.Posts).BehindInput);
    }

    [Fact]
    public void AFailedPost_LetsTheNextLogWriteTryAgain()
    {
        var ui = new ManualUi { FailNextPost = true };
        var state = new OutputState(ui);

        Assert.Throws<InvalidOperationException>(() => state.AppendLog(Log("first")));
        state.AppendLog(Log("second"));
        while (ui.Posts.Count > 0)
            ui.RunNext();

        Assert.Equal(new[] { "first", "second" }, state.LogEntries.Select(e => e.Message));
    }

    [Fact]
    public void AFailedRepost_NeverThrowsFromTheDrain_AndTheNextWriteRecovers()
    {
        var ui = new ManualUi();
        var state = CountBoundOnly(ui);
        state.BeginCommand("rad.test", "Cmd", "Title", Now);
        for (var i = 0; i < 1_000; i++)
            state.AppendOutput(Output($"line {i}"));
        ui.FailNextPost = true;

        var thrown = Record.Exception(ui.RunNext); // a throw here is fatal to Revit
        state.AppendOutput(Output("line 1000"));
        while (ui.Posts.Count > 0)
            ui.RunNext();

        Assert.Null(thrown);
        Assert.Equal(Enumerable.Range(0, 1_001).Select(i => $"line {i}"),
            Assert.Single(state.History.Blocks).Entries.Select(e => e.Text));
    }

    [Fact]
    public void WhenTheDispatcherIsGone_TheRestDrainsInline_WithoutRecursingPerBatch()
    {
        var ui = new ManualUi();
        var state = CountBoundOnly(ui);
        state.BeginCommand("rad.test", "Cmd", "Title", Now);
        for (var i = 0; i < 2_000; i++)
            state.AppendOutput(Output($"line {i}"));
        ui.PostsInline = true; // what WpfUiDispatcher.Post does once Application.Current is gone

        ui.RunNext();

        Assert.Equal(2_000, Assert.Single(state.History.Blocks).Entries.Count);
        Assert.True(ui.DeepestInlinePost <= 1, $"posts nested {ui.DeepestInlinePost} deep");
        ui.PostsInline = false;
        state.AppendOutput(Output("after")); // the flag was released: a new write posts again
        Assert.Single(ui.Posts);
    }

    [Fact]
    public void ALogSubscriberThatLogs_KeepsTheLogInOrder()
    {
        var ui = new ManualUi();
        var state = new OutputState(ui);
        state.LogEntries.CollectionChanged += (_, e) =>
        {
            if (e.NewItems?[0] is LogEntry { Message: "first" })
                state.AppendLog(Log("logged by a subscriber"));
        };
        state.AppendLog(Log("first"));
        state.AppendLog(Log("second"));

        while (ui.Posts.Count > 0)
            ui.RunNext();

        // In the order written: "second" was queued before the subscriber logged, during the flush of "first".
        Assert.Equal(new[] { "first", "second", "logged by a subscriber" }, state.LogEntries.Select(e => e.Message));
    }

    [StaFact]
    public void ManyOutputWritesFromAWorker_DrainInBatches_OnARealDispatcher_InOrder()
    {
        // More than one batch, through WpfUiDispatcher's real Background re-post.
        var state = NewStateOnThisThread();
        state.BeginCommand("rad.test", "Cmd", "Title", Now);

        var worker = Task.Run(() =>
        {
            for (var i = 0; i < 2_000; i++)
                state.AppendOutput(Output($"line {i}"));
        });
        Assert.True(worker.Wait(WorkerTimeout), "the worker's output writes blocked on the UI thread");
        PumpUntil(() => state.History.Blocks.Count == 1 && state.History.Blocks[0].Entries.Count == 2_000);

        Assert.Equal(Enumerable.Range(0, 2_000).Select(i => $"line {i}"),
            state.History.Blocks[0].Entries.Select(e => e.Text));
    }

    // ------------------------------------------------- TASK-338: writes to a full command block are counted, not queued

    /// <summary>A worker's command whose block (cap 3) is full and has dropped one write, every write applied.</summary>
    private static OutputState FullBlock(ManualUi ui)
    {
        var state = new OutputState(ui, Timeout.InfiniteTimeSpan, entryCap: 3);
        state.BeginCommand("rad.test", "Cmd", "Title", Now);
        foreach (var text in new[] { "a", "b", "c", "d" })
            state.AppendOutput(Output(text));
        RunAll(ui);
        var block = Assert.Single(state.History.Blocks);
        Assert.Equal(1, block.TruncatedCount);
        return state;
    }

    private static void RunAll(ManualUi ui)
    {
        while (ui.Posts.Count > 0)
            ui.RunNext();
    }

    [Fact]
    public void WritesToAFullCommandBlock_AreCountedAtOnce_NotQueued()
    {
        // A module that keeps writing past the cap while Revit's UI thread is busy queued a closure per write, each
        // only to be counted when it ran: memory grew with the backlog for writes that are never shown.
        var ui = new ManualUi();
        var state = FullBlock(ui);

        for (var i = 0; i < 1_000; i++)
            state.AppendOutput(Output($"dropped {i}"));

        Assert.True(state.PendingWrites == 1, $"{state.PendingWrites} writes queued for a block that keeps none of them (one fold)");
        Assert.Single(ui.Posts);
        RunAll(ui);
        var block = Assert.Single(state.History.Blocks);
        Assert.Equal(new[] { "a", "b", "c" }, block.Entries.Select(e => e.Text));
        Assert.Equal(1_001, block.TruncatedCount);
    }

    [Fact]
    public void WritesCountedAtOnce_AreInTheCountTheClosedBlockShows()
    {
        var ui = new ManualUi();
        var state = FullBlock(ui);

        for (var i = 0; i < 5; i++)
            state.AppendOutput(Output($"dropped {i}"));
        state.EndCommand("Succeeded", Now);
        RunAll(ui);

        var block = Assert.Single(state.History.Blocks);
        Assert.False(block.IsOpen);
        Assert.Equal(6, block.TruncatedCount);
    }

    public static TheoryData<string> ChangesQueuedBeforeAWrite => new() { "EndCommand", "BeginCommand", "ClearOwn", "Clear" };

    [Theory]
    [MemberData(nameof(ChangesQueuedBeforeAWrite))]
    public void AWriteQueuedAfterAChangeOfBlock_IsNeverCountedAgainstTheFullOne(string change)
    {
        // The full block is the target only while nothing queued ahead of the write changes the open block.
        var ui = new ManualUi();
        var state = FullBlock(ui);
        var full = state.History.Blocks[0];

        switch (change)
        {
            case "EndCommand": state.EndCommand("Succeeded", Now); break;
            case "BeginCommand": state.BeginCommand("rad.test", "Cmd2", "Second", Now); break;
            case "ClearOwn": state.ClearOutput("rad.test", "Cmd"); break;
            default: state.ClearOutput(); break;
        }
        state.AppendOutput(Output("after"));
        RunAll(ui);

        Assert.Equal(1, full.TruncatedCount);
        Assert.Equal("after", Assert.Single(state.History.Current!.Entries).Text);
    }

    [Fact]
    public void AFullBlockAppliedAheadOfAQueuedEnd_IsNotCountedAgainst()
    {
        // The UI thread applies the write that fills the block while the command's end is still queued behind it: a
        // worker's write made then lands, at its turn, after the end, so it must be queued, not counted.
        var ui = new ManualUi();
        var state = new OutputState(ui, TimeSpan.Zero, entryCap: 3); // a zero budget: each posted drain applies one write
        state.BeginCommand("rad.test", "Cmd", "Title", Now);
        foreach (var text in new[] { "a", "b", "c", "d" })
            state.AppendOutput(Output(text));
        state.EndCommand("Succeeded", Now);
        for (var i = 0; i < 5; i++)
            ui.RunNext(); // Begin to d applied; the end still queued

        state.AppendOutput(Output("after"));
        RunAll(ui);

        Assert.Equal(1, state.History.Blocks.Single(b => !b.IsAdHoc).TruncatedCount);
        Assert.Equal("after", Assert.Single(state.History.Current!.Entries).Text);
    }

    [Fact]
    public void AFailedPostForACountedWrite_IsTriedAgainByTheNext()
    {
        var ui = new ManualUi();
        var state = FullBlock(ui);

        ui.FailNextPost = true;
        Assert.Throws<InvalidOperationException>(() => state.AppendOutput(Output("dropped 0"))); // as any worker write's
        for (var i = 1; i < 10; i++)
            state.AppendOutput(Output($"dropped {i}"));

        Assert.Single(ui.Posts); // the fold is not left waiting for some other write
        RunAll(ui);
        Assert.Equal(11, Assert.Single(state.History.Blocks).TruncatedCount);
    }

    [StaFact]
    public void ManyWorkersWritingPastTheCap_OnARealDispatcher_LoseNoCount()
    {
        var ui = Dispatcher.CurrentDispatcher;
        var state = new OutputState(new WpfUiDispatcher(() => ui), entryCap: 10);
        state.BeginCommand("rad.test", "Cmd", "Title", Now);
        const int workers = 4, perWorker = 5_000;
        var written = 0;

        var tasks = Enumerable.Range(0, workers).Select(w => Task.Run(() =>
        {
            for (var i = 0; i < perWorker; i++)
            {
                state.AppendOutput(Output($"w{w}:{i}"));
                Interlocked.Increment(ref written);
            }
        })).ToArray();
        // The UI thread keeps writing, and so draining and folding, until the workers finish: the fold races the counts.
        var all = Task.WhenAll(tasks);
        // This loop never pumps the dispatcher, so a worker write that waits for the UI thread never lands: a blocked
        // worker shows as no progress. A slow runner only makes progress slower, so total time is not the check (TASK-386).
        var uiWrites = 0;
        var seen = -1;
        var sinceProgress = Stopwatch.StartNew();
        while (!all.IsCompleted)
        {
            var now = Volatile.Read(ref written);
            if (now != seen)
            {
                seen = now;
                sinceProgress.Restart();
            }
            Assert.True(sinceProgress.Elapsed < WorkerStallTimeout,
                $"no worker write landed for {WorkerStallTimeout.TotalSeconds:0} s ({now} of {workers * perWorker} done): " +
                "a worker's output writes blocked on the UI thread");
            state.AppendOutput(Output($"ui:{uiWrites++}"));
        }
        state.EndCommand("Succeeded", Now);
        PumpUntil(() => state.PendingWrites == 0);

        var block = Assert.Single(state.History.Blocks);
        Assert.Equal(10, block.Entries.Count);
        Assert.Equal(workers * perWorker + uiWrites - 10, block.TruncatedCount);
    }

    /// <summary>A state whose posted drains stop on count only, so a busy test runner cannot end a batch early.</summary>
    private static OutputState CountBoundOnly(IUiDispatcher ui) => new(ui, Timeout.InfiniteTimeSpan);

    /// <summary>
    /// A UI thread under the test's control: <see cref="Posts"/> records each post and its priority, and
    /// <see cref="RunNext"/> runs the oldest as the UI thread would. Calls made outside it come from a worker.
    /// </summary>
    private sealed class ManualUi : IUiDispatcher
    {
        private bool _onUiThread;

        public List<(Action Action, bool BehindInput)> Posts { get; } = new();

        /// <summary>The next <see cref="Post"/> throws, as a dispatcher that is shutting down can.</summary>
        public bool FailNextPost { get; set; }

        /// <summary>Posts run at once on the caller, as <c>WpfUiDispatcher</c> does when the dispatcher is gone.</summary>
        public bool PostsInline { get; set; }

        public int DeepestInlinePost { get; private set; }

        private int _inlineDepth;

        public bool CheckAccess() => _onUiThread;

        // FIFO whatever the priority: no test has a Normal and a Background post pending at once.
        public void Post(Action action, bool behindInput)
        {
            if (FailNextPost)
            {
                FailNextPost = false;
                throw new InvalidOperationException("The dispatcher is shutting down.");
            }
            if (!PostsInline)
            {
                Posts.Add((action, behindInput));
                return;
            }
            DeepestInlinePost = Math.Max(DeepestInlinePost, ++_inlineDepth);
            try { AsUiThread(action); }
            finally { _inlineDepth--; }
        }

        public void RunNext()
        {
            var (action, _) = Posts[0];
            Posts.RemoveAt(0);
            AsUiThread(action);
        }

        public void AsUiThread(Action action)
        {
            var was = _onUiThread;
            _onUiThread = true;
            try { action(); }
            finally { _onUiThread = was; }
        }

        public void AsWorker(Action action)
        {
            var was = _onUiThread;
            _onUiThread = false;
            try { action(); }
            finally { _onUiThread = was; }
        }
    }

    // ---------------------------------------------------------------- helpers

    private static OutputState NewStateOnThisThread()
    {
        var ui = Dispatcher.CurrentDispatcher;
        return new OutputState(new WpfUiDispatcher(() => ui));
    }

    private static LogEntry Log(string message) => new(Now, RadKitLogLevel.Information, "rad.test", "Cmd", message);

    private static OutputEntry Output(string text) => new("rad.test", "Cmd", text, OutputEntryKind.Line);

    /// <summary>Asserts the Log holds exactly <c>{prefix}0</c> … <c>{prefix}{count-1}</c>, in that order.</summary>
    private static void AssertAllInOrder(OutputState state, string prefix, int count)
    {
        var seq = state.LogEntries.Where(e => e.Message.StartsWith(prefix, StringComparison.Ordinal))
            .Select(e => int.Parse(e.Message[prefix.Length..], CultureInfo.InvariantCulture));
        Assert.Equal(Enumerable.Range(0, count), seq);
    }

    /// <summary>Runs this thread's dispatcher until <paramref name="until"/> holds, or fails after a timeout.</summary>
    private static void PumpUntil(Func<bool> until)
    {
        var clock = Stopwatch.StartNew();
        while (!until())
        {
            Assert.True(clock.Elapsed < WorkerTimeout, "the queued writes were never applied on the UI thread");
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background,
                new Action(() => frame.Continue = false));
            Dispatcher.PushFrame(frame);
            Thread.Sleep(5);
        }
    }
}
