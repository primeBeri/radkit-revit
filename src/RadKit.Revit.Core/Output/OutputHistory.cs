using System;
using System.Collections.Generic;

namespace RadKit.Revit.Core.Output;

/// <summary>
/// A bounded, command-keyed ring of <see cref="OutputCommandBlock"/>s for the Output-window v2
/// master/detail design (TASK-29). Revit-free and WPF-free, so it is unit-testable headless. Resolves
/// the unbounded-output-buffer concern from the architecture review (§4.2) by capping the number of
/// retained commands (default <see cref="DefaultSize"/>, hard ceiling <see cref="MaxSize"/>) and each
/// block's entry count (<see cref="EntryCap"/>).
/// </summary>
/// <remarks>
/// Lazy-flush is delegated to the existing <see cref="OutputBlockState"/>: a command's block is created
/// and enrolled only on its first body write, so a command that prints nothing produces no block —
/// matching <see cref="CoreOutputChannel"/>. The running command's block is exposed as
/// <see cref="Current"/> (also present at the tail of <see cref="Blocks"/>); it is closed by
/// <see cref="EndCommand"/>. Between commands, <see cref="Current"/> is the open ad hoc block, if any (below).
///
/// Precondition: commands run sequentially (one open at a time), mirroring the one-channel-per-run
/// model in <see cref="CoreOutputChannel"/>. There is no defensive handling for interleaved commands.
///
/// <b>Output outside a command (TASK-186).</b> A write with no command running opens an <i>ad hoc</i>
/// block named for its channel (<see cref="OutputCommandBlock.IsAdHoc"/>); later writes from that channel
/// join it, and the next command, or a write from another channel outside a command, ends it. A write from
/// another channel <i>while</i> a command runs lands in that command's block, attributed to its channel.
/// TASK-274: ad hoc blocks are kept apart from <see cref="Capacity"/>, in their own share of
/// <see cref="AdHocCapacity"/>; a full one rolls over to a fresh block for its channel; and "Last command" shows
/// <see cref="LastCommandBlock"/>, so a burst of them neither pushes out a command nor moves that view.
/// </remarks>
internal sealed class OutputHistory
{
    /// <summary>Smallest permitted ring size.</summary>
    public const int MinSize = 1;

    /// <summary>Largest permitted ring size (hard ceiling).</summary>
    public const int MaxSize = 1000;

    /// <summary>Default ring size when none is configured.</summary>
    public const int DefaultSize = 20;

    /// <summary>Default per-command entry soft cap (keep-head).</summary>
    public const int DefaultEntryCap = 5000;

    private readonly List<OutputCommandBlock> _blocks = new();
    private readonly OutputBlockState _pending = new();

    private long _nextSequence;
    private string _pendingModuleId = string.Empty;
    private string _pendingCommandName = string.Empty;

    /// <param name="size">Maximum retained commands; clamped to <c>[<see cref="MinSize"/>, <see cref="MaxSize"/>]</c>.</param>
    /// <param name="entryCap">Per-command entry soft cap; clamped to at least 1.</param>
    public OutputHistory(int size = DefaultSize, int entryCap = DefaultEntryCap)
    {
        Capacity = Math.Clamp(size, MinSize, MaxSize);
        EntryCap = Math.Max(1, entryCap);
    }

    /// <summary>The clock an ad hoc block's start and end are read from; a test replaces it.</summary>
    internal Func<DateTimeOffset> Now { get; init; } = static () => DateTimeOffset.Now;

    /// <summary>The clamped maximum number of command blocks retained in the ring (ad hoc blocks are counted apart).</summary>
    public int Capacity { get; }

    /// <summary>The clamped per-command entry soft cap.</summary>
    public int EntryCap { get; }

    /// <summary>
    /// The open command block when it has dropped an entry and no begun command waits to open its own, so the next
    /// write lands in it and is dropped; else null (TASK-338). An ad hoc block rolls over instead of dropping.
    /// </summary>
    internal OutputCommandBlock? DroppingCommandBlock =>
        !_pending.IsStartPending && Current is { IsAdHoc: false, TruncatedCount: > 0 } block ? block : null;

    /// <summary>The retained command blocks, oldest first, including the open <see cref="Current"/> block.</summary>
    public IReadOnlyList<OutputCommandBlock> Blocks => _blocks;

    /// <summary>
    /// The open block: the running command's, or between commands the open ad hoc block; otherwise
    /// <see langword="null"/>.
    /// </summary>
    public OutputCommandBlock? Current { get; private set; }

    /// <summary>
    /// How many blocks written outside a command are kept, apart from <see cref="Capacity"/> (TASK-274): their own
    /// share, so a burst of them never pushes out a command's block.
    /// </summary>
    public const int AdHocCapacity = 5;

    /// <summary>
    /// The block the "Last command" view shows (TASK-274): the newest command block, open or closed; while no command
    /// block exists, the newest block, so a window opened by output written outside a command never shows nothing.
    /// <see langword="null"/> when the history is empty.
    /// </summary>
    public OutputCommandBlock? LastCommandBlock
    {
        get
        {
            for (var i = _blocks.Count - 1; i >= 0; i--)
                if (!_blocks[i].IsAdHoc)
                    return _blocks[i];
            return _blocks.Count > 0 ? _blocks[^1] : null;
        }
    }

    // -----------------------------------------------------------------------
    // Change notification (TASK-31)
    // -----------------------------------------------------------------------
    //
    // Lightweight System-only events so the Output-window master/detail UI can react to ring
    // changes without polling. The model stays Revit-free + WPF-free (these use only Action<>),
    // so it remains headless-testable. The live path mutates this ring inside
    // OutputState.InvokeOnUiThread, so subscribers receive these on the WPF UI thread.

    /// <summary>
    /// Raised when a block is created, a command's or an ad hoc one (on its first <see cref="AppendEntry"/>), before
    /// the first <see cref="EntryAppended"/>.
    /// </summary>
    public event Action<OutputCommandBlock>? BlockStarted;

    /// <summary>Raised after each body entry is appended to the open block and kept (not past its <see cref="EntryCap"/>).</summary>
    public event Action<OutputCommandBlock, OutputEntry>? EntryAppended;

    /// <summary>
    /// Raised once per block, when its first entry past <see cref="EntryCap"/> is dropped (TASK-200). No event follows
    /// for the entries dropped after it; the block's end shows their count.
    /// </summary>
    public event Action<OutputCommandBlock>? BlockTruncated;

    /// <summary>
    /// Raised when the open block is closed: a command's by <see cref="EndCommand"/>; an ad hoc one by the next
    /// <see cref="BeginCommand"/> or another channel's write outside a command.
    /// </summary>
    public event Action<OutputCommandBlock>? BlockEnded;

    /// <summary>Raised for each block rolled out of the ring when it overflows <see cref="Capacity"/>: always the oldest.</summary>
    public event Action<OutputCommandBlock>? BlockEvicted;

    /// <summary>
    /// Raised when a channel removes its own open block with <see cref="ClearOwn"/> (TASK-186): the newest block,
    /// unlike an eviction, so a view showing the newest block must re-render.
    /// </summary>
    public event Action<OutputCommandBlock>? BlockRemoved;

    /// <summary>Raised when <see cref="Clear"/> empties the ring.</summary>
    public event Action? Cleared;

    /// <summary>
    /// Records the start of a command. Emits nothing — the block is created lazily on the first
    /// <see cref="AppendEntry"/>, so a silent command never enrols a block.
    /// </summary>
    public void BeginCommand(string moduleId, string commandName, string title, DateTimeOffset startedAt)
    {
        EndAdHoc();
        _pendingModuleId = moduleId ?? string.Empty;
        _pendingCommandName = commandName ?? string.Empty;
        _pending.Begin(title, startedAt);
    }

    /// <summary>
    /// Appends a body entry to the current command's block, creating and enrolling that block (and
    /// rolling the oldest out if the ring is full) on the first call after <see cref="BeginCommand"/>.
    /// With no command running, the entry goes to its channel's ad hoc block, opened if need be (TASK-186).
    /// </summary>
    public void AppendEntry(OutputEntry entry)
    {
        if (_pending.TryFlushStart())
        {
            Enrol(new OutputCommandBlock(
                _nextSequence++, _pendingModuleId, _pendingCommandName,
                _pending.Title, _pending.StartedAt, EntryCap));
        }
        else if (Current is null
                 || (Current.IsAdHoc && (!IsChannelOf(Current, entry.ModuleId, entry.CommandName) || Current.Entries.Count >= EntryCap)))
        {
            // TASK-186: no command is running, so the write gets a block of its own, named for its channel,
            // rather than being dropped. TASK-274: a channel's block that is full rolls over to a fresh one, so its
            // newest lines stay on screen (a command's block keeps its head instead).
            EndAdHoc();
            var name = string.IsNullOrEmpty(entry.CommandName) ? entry.ModuleId : entry.CommandName;
            Enrol(new OutputCommandBlock(
                _nextSequence++, entry.ModuleId, entry.CommandName, name, Now(), EntryCap, isAdHoc: true));
        }

        // TASK-200: only a kept entry is announced; a dropped one is announced once, when the block starts dropping.
        var current = Current!;
        if (current.Add(entry))
            EntryAppended?.Invoke(current, entry);
        else if (current.TruncatedCount == 1)
            BlockTruncated?.Invoke(current);
    }

    /// <summary>
    /// Removes the open block of the channel (<paramref name="moduleId"/>, <paramref name="commandName"/>): the
    /// running command's, or its ad hoc block. A no-op when that channel has no open block. A running command
    /// stays running, as after <see cref="Clear"/>: its next write opens a fresh block (TASK-186).
    /// </summary>
    public void ClearOwn(string moduleId, string commandName)
    {
        var own = Current;
        if (own is null || !IsChannelOf(own, moduleId, commandName)) return;

        _blocks.Remove(own);
        Current = null;
        if (!own.IsAdHoc)
            _pending.Begin(_pending.Title, _pending.StartedAt);
        BlockRemoved?.Invoke(own);
    }

    private void Enrol(OutputCommandBlock block)
    {
        Current = block;
        _blocks.Add(block);
        BlockStarted?.Invoke(block);

        // TASK-274: each kind evicts only its own oldest block, within its own share, so blocks written outside a
        // command never push out a command's. The evicted block is never the one just enrolled, so it is never the
        // newest of its kind and "Last command" (which ignores evictions) never shows it.
        var share = block.IsAdHoc ? AdHocCapacity : Capacity;
        while (CountOfKind(block.IsAdHoc) > share)
        {
            var evicted = _blocks.Find(b => b.IsAdHoc == block.IsAdHoc)!;
            _blocks.Remove(evicted);
            BlockEvicted?.Invoke(evicted);
        }
    }

    private int CountOfKind(bool adHoc)
    {
        var count = 0;
        foreach (var b in _blocks)
            if (b.IsAdHoc == adHoc)
                count++;
        return count;
    }

    /// <summary>Ends the open ad hoc block, if there is one. It gets no outcome, so no "Command …" footer.</summary>
    private void EndAdHoc()
    {
        if (Current is not { IsAdHoc: true } adHoc) return;

        adHoc.Close(string.Empty, Now() - adHoc.StartedAt);
        Current = null;
        BlockEnded?.Invoke(adHoc);
    }

    private static bool IsChannelOf(OutputCommandBlock block, string? moduleId, string? commandName)
        => block.ModuleId == (moduleId ?? string.Empty) && block.CommandName == (commandName ?? string.Empty);

    /// <summary>
    /// Closes the current command's block, recording the outcome and elapsed time. A no-op for a
    /// silent command (no block opened) or an unmatched end.
    /// </summary>
    /// <returns>The block closed, or <see langword="null"/> when the command wrote nothing (TASK-394: what it shows).</returns>
    public OutputCommandBlock? EndCommand(string outcome, DateTimeOffset endedAt)
    {
        if (!_pending.TryEnd() || Current is null) return null;

        var ended = Current;
        ended.Close(outcome, endedAt - ended.StartedAt);
        Current = null;
        BlockEnded?.Invoke(ended);
        return ended;
    }

    /// <summary>
    /// Empties the ring and discards any open block. The <see cref="OutputCommandBlock.Sequence"/>
    /// counter stays monotonic across clears so block ids remain stable identities for the lifetime
    /// of the session.
    /// </summary>
    /// <remarks>
    /// <b>Mid-run safety (TASK-32).</b> When a command is currently running (an open <see cref="Current"/>
    /// block exists — e.g. the command called <c>output.Clear()</c> itself), the open block is dropped but
    /// the command is kept <i>running</i>: the lazy-flush state is re-armed so the command's next write
    /// opens a <b>fresh</b> block (with the next sequence id), rather than silently dropping the remaining
    /// output. The re-armed block keeps the command's original <see cref="OutputBlockState.StartedAt"/>
    /// (truthful to when the command actually began).
    /// </remarks>
    public void Clear()
    {
        _blocks.Clear();
        var open = Current;
        Current = null;
        // A running command stays running: re-arm the pending state (module/command ids persist in the fields) so
        // its next AppendEntry flushes a new block instead of being dropped. An ad hoc block has no command to re-arm.
        if (open is { IsAdHoc: false })
            _pending.Begin(_pending.Title, _pending.StartedAt);
        Cleared?.Invoke();
    }
}
