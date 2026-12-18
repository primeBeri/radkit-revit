using System;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Threading;

namespace RadKit.Revit.Core.Output;

/// <summary>
/// Shared in-memory model for the Output &amp; Log window.
/// Holds the two observable collections that <see cref="UI.OutputWindow"/> binds to.
/// </summary>
/// <remarks>
/// Writers (<see cref="CoreOutputChannel"/> and the Serilog <c>OutputWindowSink</c>) append
/// entries through the thread-safe helper methods (<see cref="AppendOutput"/>,
/// <see cref="AppendLog"/>). Every mutation is applied on the UI thread, in the order it was
/// made, through one queue that never blocks the writer (TASK-158): a write from a background
/// thread returns at once and appears when the UI thread is next free. The window itself needs
/// no extra locking. (With no WPF dispatcher — only headless — writes apply inline on the caller
/// and are not serialised across threads.) A posted drain applies a bounded batch and yields behind input,
/// and Log writes beyond the Log's cap are dropped before they land, so a module that logs faster than the
/// UI thread can show neither grows memory without bound nor holds Revit's UI thread (TASK-213). Likewise, once the UI
/// thread has seen a command's block drop an entry, and while no change of the open block is queued, a worker's Output
/// write to it is only counted, with one queued fold per burst (TASK-338).
///
/// The singleton decouples the window's lifetime from writers: output written before the
/// window is opened is buffered here and shown when the window first appears.
/// </remarks>
internal sealed class OutputState
{
    // -----------------------------------------------------------------------
    // Singleton
    // -----------------------------------------------------------------------

    /// <summary>The single per-session instance. Safe to access from any thread.</summary>
    public static readonly OutputState Instance = new(new WpfUiDispatcher());

    private readonly IUiDispatcher _ui;

    /// <summary>
    /// Production code uses <see cref="Instance"/>; tests construct their own state over an STA test
    /// thread's dispatcher (TASK-158).
    /// </summary>
    internal OutputState(IUiDispatcher ui, TimeSpan? drainBudget = null, int entryCap = OutputHistory.DefaultEntryCap)
    {
        _ui = ui;
        _entryCap = entryCap;
        _drainBudget = drainBudget ?? DefaultDrainBudget;
        _flushLog = FlushLog;
    }

    private readonly TimeSpan _drainBudget;
    private readonly int _entryCap;

    // -----------------------------------------------------------------------
    // Output history (TASK-31) + Log collection (UI-thread-owned)
    // -----------------------------------------------------------------------

    private OutputHistory? _history;
    private int _historySize = OutputHistory.DefaultSize;

    /// <summary>
    /// The bounded, command-keyed ring backing the Output pane (TASK-31). Replaces the former flat
    /// <c>OutputEntries</c> stream: blocks own their entries, so the master/detail UI can slice the
    /// buffer per command. Mutated only via <see cref="AppendOutput"/>/<see cref="BeginCommand"/>/
    /// <see cref="EndCommand"/>/<see cref="ClearOutput"/>, all of which marshal to the UI thread — so
    /// the history's change events fire on the UI thread and the window subscribes to them directly.
    /// </summary>
    /// <remarks>
    /// Created <b>lazily</b> (TASK-33) so the configured ring size — injected by
    /// <c>App.OnStartup</c> via <see cref="ConfigureHistorySize"/> — is honoured. An eager field
    /// initializer would bake in <see cref="OutputHistory.DefaultSize"/> when the singleton is first
    /// constructed (e.g. the Serilog sink touching <see cref="LogEntries"/>), before config loads.
    /// Only ever created/accessed on the UI thread (every write is applied there by
    /// <see cref="InvokeOnUiThread"/>), so the lazy <c>??=</c> needs no lock.
    /// </remarks>
    public OutputHistory History => _history ??= new OutputHistory(_historySize, _entryCap);

    /// <summary>
    /// Sets the history ring size from <see cref="Config.CoreConfig.OutputHistorySize"/>. Call once at
    /// startup before any output is produced; a no-op once <see cref="History"/> has been created.
    /// <see cref="OutputHistory"/> clamps the value to [1, 1000].
    /// </summary>
    public void ConfigureHistorySize(int size)
    {
        if (_history is not null) return;
        _historySize = size;
    }

    /// <summary>
    /// Entries for the Log pane, produced by the Serilog <c>OutputWindowSink</c> (TASK-1.3).
    /// Present and ready to receive entries; empty until the sink is wired.
    /// Must only be mutated via <see cref="AppendLog"/>.
    /// </summary>
    public ObservableCollection<LogEntry> LogEntries { get; } = new();

    // -----------------------------------------------------------------------
    // Thread-safe write helpers
    // -----------------------------------------------------------------------

    /// <summary>Maximum number of <see cref="LogEntry"/> items retained in the ring buffer.</summary>
    internal const int MaxLogEntries = 500;

    /// <summary>The most writes one posted drain applies before it yields the UI thread (TASK-213).</summary>
    internal const int MaxDrainBatch = 256;

    /// <summary>How long one posted drain may hold the UI thread, about a frame, unless one write takes longer.</summary>
    private static readonly TimeSpan DefaultDrainBudget = TimeSpan.FromMilliseconds(15);

    /// <summary>
    /// Appends an <see cref="OutputEntry"/> to the running command's block in <see cref="History"/>,
    /// marshalling to the UI dispatcher when called from a background thread. The block is created
    /// lazily on the first append after <see cref="BeginCommand"/> (silent commands enrol nothing).
    /// </summary>
    public void AppendOutput(OutputEntry entry)
    {
        if (!_ui.CheckAccess() && TryCountDropped())
            return;
        InvokeOnUiThread(() =>
        {
            History.AppendEntry(entry);
            PublishFullBlock();
        });
    }

    /// <summary>
    /// Marks the start of a command in <see cref="History"/>. Emits nothing until the first
    /// <see cref="AppendOutput"/>. Marshals to the UI dispatcher.
    /// </summary>
    public void BeginCommand(string moduleId, string commandName, string title, DateTimeOffset startedAt) =>
        InvokeChangingTheOpenBlock(() => History.BeginCommand(moduleId, commandName, title, startedAt));

    /// <summary>
    /// Closes the running command's block in <see cref="History"/>, recording its outcome and elapsed
    /// time. A no-op for a silent command. Marshals to the UI dispatcher.
    /// </summary>
    /// <param name="ended">Called on the UI thread with the block closed (<see langword="null"/> for a silent command), in
    /// the same step, so it sees the block as the end left it (TASK-394).</param>
    public void EndCommand(string outcome, DateTimeOffset endedAt, Action<OutputCommandBlock?>? ended = null) =>
        InvokeChangingTheOpenBlock(() =>
        {
            var block = History.EndCommand(outcome, endedAt);
            ended?.Invoke(block);
        });

    /// <summary>Runs <paramref name="action"/> on the UI thread behind input, after the writes already queued (TASK-394).</summary>
    public void PostBehindInput(Action action) => _ui.Post(action, behindInput: true);

    // -----------------------------------------------------------------------
    // Writes to a full command block (TASK-338)
    // -----------------------------------------------------------------------
    //
    // A command block keeps its head: once it has dropped an entry it keeps none of the writes after it, so a
    // worker's write to it is counted at once instead of queued as a closure that would only be counted when the UI
    // thread ran it. That is sound only while the write's turn in the queue would reach that same block: the block
    // (OutputHistory.DroppingCommandBlock) is published from the UI thread only when no write that can change where
    // the next write lands (BeginCommand, EndCommand, a Clear) is queued, and queueing one withdraws it. The counts
    // reach the block through one queued fold per burst, which runs ahead of any later change. The bound starts once
    // the UI thread has applied a drop: while a command blocks the UI thread, its workers' writes still queue.

    private readonly object _fullBlockLock = new();

    /// <summary>The open command block past its cap, while no change of the open block is queued; else null.</summary>
    private OutputCommandBlock? _fullBlock;

    /// <summary>Changes of the open block queued and not applied yet. Guarded by <see cref="_fullBlockLock"/>.</summary>
    private int _openBlockChangesQueued;

    /// <summary>Writes counted against <see cref="_fullBlock"/> and not folded into it yet. Guarded likewise.</summary>
    private int _countedDrops;

    /// <summary>Off the UI thread: counts the write when it would be dropped anyway; false when it must be queued.</summary>
    private bool TryCountDropped()
    {
        if (Volatile.Read(ref _fullBlock) is null)
            return false;
        bool post;
        lock (_fullBlockLock)
        {
            if (_fullBlock is not { } block)
                return false;
            if (_countedDrops > 0)
            {
                // The fold queued for the first of them takes this one too. Saturated: a runaway writer must not wrap it.
                if (_countedDrops < int.MaxValue)
                    _countedDrops++;
                // Its drain may have failed to post (the writer that queued it saw the exception): try again, as a
                // queued write would.
                post = Volatile.Read(ref _drainPosted) == 0 && Interlocked.Exchange(ref _drainPosted, 1) == 0;
            }
            else
            {
                _countedDrops = 1;
                _pending.Enqueue(() => FoldCountedDrops(block));
                post = Interlocked.Exchange(ref _drainPosted, 1) == 0;
            }
        }
        if (post)
            PostDrain(behindInput: false);
        return true;
    }

    private void FoldCountedDrops(OutputCommandBlock block)
    {
        int count;
        lock (_fullBlockLock)
        {
            count = _countedDrops;
            _countedDrops = 0;
        }
        block.CountDropped(count);
    }

    /// <summary>UI thread, after an append: publishes the block the next write would be dropped into, if any.</summary>
    private void PublishFullBlock()
    {
        if (History.DroppingCommandBlock is not { } block)
            return;
        lock (_fullBlockLock)
        {
            if (_openBlockChangesQueued == 0)
                _fullBlock = block;
        }
    }

    /// <summary>
    /// <see cref="InvokeOnUiThread"/> for a write that can change where the next write lands: from now until it has
    /// applied, no write is counted against the full block, as the writes queued after it may reach another.
    /// </summary>
    private void InvokeChangingTheOpenBlock(Action change)
    {
        lock (_fullBlockLock)
        {
            _openBlockChangesQueued++;
            _fullBlock = null;
        }
        InvokeOnUiThread(() =>
        {
            try
            {
                change();
            }
            finally
            {
                lock (_fullBlockLock)
                    _openBlockChangesQueued--;
            }
        });
    }

    /// <summary><see langword="true"/> when the history holds at least one command block.</summary>
    public bool HasOutput => History.Blocks.Count > 0;

    /// <summary>
    /// Appends a <see cref="LogEntry"/> to <see cref="LogEntries"/>, which keeps the newest
    /// <see cref="MaxLogEntries"/>. The entry is queued and flushed on the UI thread in the order written; on the UI
    /// thread it lands before the call returns. Called by the Serilog <c>OutputWindowSink</c> (TASK-1.3).
    /// </summary>
    /// <remarks>
    /// Entries wait in their own queue, flushed by one queued write. Past <see cref="MaxLogEntries"/> waiting,
    /// the oldest is dropped at once: it would be evicted the moment it landed, so it is never added to the bound
    /// collection, and a burst costs the Log pane at most one cap's worth of work (TASK-213).
    /// </remarks>
    public void AppendLog(LogEntry entry)
    {
        _pendingLog.Enqueue(entry);
        if (Interlocked.Increment(ref _pendingLogCount) > MaxLogEntries && _pendingLog.TryDequeue(out _))
            Interlocked.Decrement(ref _pendingLogCount);

        // Same protocol as the drain: enqueue, then claim the flag; the flush clears it before it dequeues.
        if (Interlocked.Exchange(ref _logFlushQueued, 1) == 0)
        {
            try
            {
                InvokeOnUiThread(_flushLog);
            }
            catch
            {
                // The post failed: let the next log write try again, or Log-only writers wait for an Output write.
                Interlocked.Exchange(ref _logFlushQueued, 0);
                throw;
            }
        }
        else if (_ui.CheckAccess())
        {
            // A flush is claimed already. Run what is queued, then flush here too: the worker that claimed it may not
            // have queued it yet, and a UI-thread write must land before the call returns.
            DrainThrough(_flushLog);
        }
    }

    private readonly ConcurrentQueue<LogEntry> _pendingLog = new();

    /// <summary>Entries in <see cref="_pendingLog"/>: while writers race it can briefly read high or low (even -1);
    /// exact once they stop.</summary>
    private int _pendingLogCount;

    /// <summary>1 while a <see cref="FlushLog"/> is claimed and has not started (its claimer may not have queued it
    /// yet).</summary>
    private int _logFlushQueued;

    private void FlushLog()
    {
        // A full fence before the dequeue, as in DrainPosted: an entry queued after this either is dequeued
        // below or finds the flag clear and queues a fresh flush.
        Interlocked.Exchange(ref _logFlushQueued, 0);
        for (var n = 0; n < MaxLogEntries && _pendingLog.TryDequeue(out var entry); n++)
        {
            Interlocked.Decrement(ref _pendingLogCount);
            LogEntries.Add(entry);
            while (LogEntries.Count > MaxLogEntries)
                LogEntries.RemoveAt(0);
        }

        // A writer that keeps logging refills the queue as fast as it empties. Queue the rest as a further flush, so
        // the drain's bound governs the Log too, instead of looping here until the writer stops.
        if (!_pendingLog.IsEmpty && Interlocked.Exchange(ref _logFlushQueued, 1) == 0)
            QueueFromUiThread(_flushLog);
    }

    /// <summary>
    /// Queues a write from the UI thread to run after the ones already waiting. A running posted drain picks it up
    /// at its end; otherwise a drain is posted behind input.
    /// </summary>
    private void QueueFromUiThread(Action action)
    {
        _pending.Enqueue(action);
        if (Interlocked.Exchange(ref _drainPosted, 1) == 0)
            PostDrain(behindInput: true);
    }

    /// <summary>
    /// Clears the Output history ring. Does <em>not</em> touch <see cref="LogEntries"/> (AC #6).
    /// Marshals to the UI dispatcher when called from a background thread.
    /// </summary>
    public void ClearOutput() =>
        InvokeChangingTheOpenBlock(() => History.Clear());

    /// <summary>
    /// Clears only the open block of one channel: what <c>IOutputChannel.Clear()</c> does (TASK-186). Marshals to
    /// the UI dispatcher when called from a background thread.
    /// </summary>
    public void ClearOutput(string moduleId, string commandName) =>
        InvokeChangingTheOpenBlock(() => History.ClearOwn(moduleId, commandName));

    // -----------------------------------------------------------------------
    // Dispatcher helper
    // -----------------------------------------------------------------------

    /// <summary>Writes not yet applied, in the order they were made, from every thread.</summary>
    private readonly ConcurrentQueue<Action> _pending = new();

    /// <summary>Writes queued and not applied yet, for a test.</summary>
    internal int PendingWrites => _pending.Count;

    /// <summary>1 while a drain is posted to the UI thread or running there.</summary>
    private int _drainPosted;

    private readonly Action _flushLog;

    /// <summary>
    /// Applies <paramref name="action"/> on the UI thread without ever blocking the caller (TASK-158):
    /// a worker waiting for the UI thread while the UI thread waits for that worker hangs Revit (CQ-01).
    /// Every write joins one FIFO queue. On the UI thread the queue is drained at once, so earlier
    /// writes from workers land before this one (a worker's output is in its block before the UI
    /// thread's <see cref="EndCommand"/>), but only those: writes queued after it wait behind input
    /// (TASK-294). Off the UI thread one drain is posted and the call returns; the write appears when
    /// the UI thread is next free.
    /// </summary>
    private void InvokeOnUiThread(Action action)
    {
        if (_ui.CheckAccess())
        {
            DrainThrough(action);
            return;
        }

        _pending.Enqueue(action);
        if (Interlocked.Exchange(ref _drainPosted, 1) == 0)
            PostDrain(behindInput: false); // the queue was idle: show this promptly
    }

    /// <summary>
    /// On the UI thread: queues <paramref name="action"/>, applies the queue up to and including it, and leaves the
    /// writes made after it to a drain behind input. Draining until the queue is empty would hold the caller (a
    /// command, a Serilog event raised on the UI thread) for as long as a worker keeps writing (TASK-294).
    /// </summary>
    private void DrainThrough(Action action)
    {
        var applied = false;
        _pending.Enqueue(() =>
        {
            applied = true; // first: a write that throws has still had its turn
            action();
        });
        Drain(int.MaxValue, Timeout.InfiniteTimeSpan, () => applied);

        // A drain posted or running (the flag set) picks the rest up; otherwise post one, as a batch's end does.
        if (_pending.IsEmpty || Interlocked.Exchange(ref _drainPosted, 1) != 0)
            return;
        try
        {
            PostDrain(behindInput: true);
        }
        catch (Exception ex)
        {
            // The caller's own write has landed; the rest wait for the next write's drain.
            Trace.TraceError("RAD·kit OutputState: could not post the writes queued behind a UI-thread write: {0}", ex);
        }
    }

    private void PostDrain(bool behindInput)
    {
        try
        {
            _ui.Post(DrainPosted, behindInput);
        }
        catch
        {
            // Never leave the flag set with no drain on its way, or every later worker write waits
            // for a UI-thread write.
            Interlocked.Exchange(ref _drainPosted, 0);
            throw;
        }
    }

    /// <summary>True while a posted drain runs; UI-thread only.</summary>
    private bool _inPostedDrain;

    private void DrainPosted()
    {
        if (_inPostedDrain)
        {
            // The dispatcher has gone (shutdown) and Post ran this inline, inside the drain that re-posted it. Finish
            // here: recursing once per batch could overflow the stack, which would end Revit.
            do
            {
                Drain();
                Interlocked.Exchange(ref _drainPosted, 0);
            }
            while (!_pending.IsEmpty && Interlocked.Exchange(ref _drainPosted, 1) == 0);
            return;
        }

        _inPostedDrain = true;
        try
        {
            DrainABatch();
        }
        finally
        {
            _inPostedDrain = false;
        }
    }

    private void DrainABatch()
    {
        // The flag stays set while the batch runs, so a worker writing meanwhile posts nothing: a post per write
        // would run at normal priority, ahead of input, and the batch bound would gain nothing (TASK-213).
        Drain(MaxDrainBatch, _drainBudget);

        // Then clear it and look again. Both sides are a full fence followed by a load (the worker enqueues,
        // then exchanges; this exchanges, then reads the queue), so either the worker sees 0 and posts, or
        // this sees its write (the Dekker pattern; Volatile.Write would allow the reorder that strands it).
        Interlocked.Exchange(ref _drainPosted, 0);
        if (_pending.IsEmpty || Interlocked.Exchange(ref _drainPosted, 1) != 0)
            return;
        try
        {
            // The rest waits behind input and rendering: Revit stays responsive however fast modules write.
            PostDrain(behindInput: true);
        }
        catch (Exception ex)
        {
            // Thrown from a dispatcher callback this would be fatal to Revit. The writes wait for the next one.
            Trace.TraceError("RAD·kit OutputState: could not post the rest of the queued writes: {0}", ex);
        }
    }

    /// <summary>Applies every queued write: on the UI thread, a write lands after all earlier ones.</summary>
    private void Drain() => Drain(int.MaxValue, Timeout.InfiniteTimeSpan);

    /// <summary>Applies queued writes in order until <paramref name="maxWrites"/>, the budget, or
    /// <paramref name="until"/> (checked after each write) says stop, or the queue is empty.</summary>
    private void Drain(int maxWrites, TimeSpan budget, Func<bool>? until = null)
    {
        var start = Stopwatch.GetTimestamp();
        for (var applied = 0; applied < maxWrites; applied++)
        {
            // The bound is checked before a write is taken (the queue cannot take one back); the first always runs.
            if (applied > 0 && budget != Timeout.InfiniteTimeSpan && Stopwatch.GetElapsedTime(start) >= budget)
                break;
            if (!_pending.TryDequeue(out var action))
                break;
            try
            {
                action();
            }
            catch (Exception ex)
            {
                // A posted action that throws is an unhandled dispatcher exception, which Revit treats as
                // fatal; on the UI thread it would fail the writing command instead. Contain it. Trace,
                // not Serilog: the Serilog sink writes back into this queue.
                Trace.TraceError("RAD·kit OutputState: a queued write failed: {0}", ex);
            }
            if (until?.Invoke() == true)
                break;
        }
    }
}
