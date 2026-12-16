using System;
using System.Collections.Generic;

namespace RadKit.Revit.Core.Output;

/// <summary>
/// One command's output block in the <see cref="OutputHistory"/> ring (TASK-29): a sequence id,
/// the originating module/command, the start timestamp, the closed-state outcome/elapsed, and the
/// ordered body entries. Revit-free (it holds only <see cref="OutputEntry"/> POCOs, whose element
/// links carry a raw <see cref="long"/> id — never a Revit object) and WPF-free, so it is
/// unit-testable headless.
/// </summary>
/// <remarks>
/// A block is created the moment its command first writes (lazy-flush, see <see cref="OutputHistory"/>),
/// so it starts <see cref="IsOpen"/> with a null <see cref="Outcome"/>/<see cref="Elapsed"/>; it is
/// closed exactly once by <see cref="OutputHistory.EndCommand"/>. Mutation is restricted to
/// <see cref="OutputHistory"/> via the internal <see cref="Add"/>/<see cref="Close"/> members.
/// </remarks>
internal sealed class OutputCommandBlock
{
    private readonly List<OutputEntry> _entries = new();
    private readonly int _entryCap;

    internal OutputCommandBlock(
        long sequence, string moduleId, string commandName, string title, DateTimeOffset startedAt, int entryCap,
        bool isAdHoc = false)
    {
        IsAdHoc = isAdHoc;
        Sequence = sequence;
        ModuleId = moduleId ?? string.Empty;
        CommandName = commandName ?? string.Empty;
        Title = title ?? string.Empty;
        StartedAt = startedAt;
        _entryCap = entryCap;
    }

    /// <summary>Monotonic id assigned when the block is enrolled in the ring. Stable across the session.</summary>
    public long Sequence { get; }

    /// <summary>The originating module id, captured at command begin.</summary>
    public string ModuleId { get; }

    /// <summary>The originating command name, captured at command begin.</summary>
    public string CommandName { get; }

    /// <summary>The command title, captured at command begin.</summary>
    public string Title { get; }

    /// <summary>The command start timestamp.</summary>
    public DateTimeOffset StartedAt { get; }

    /// <summary>The outcome phrase set when the block is closed; <see langword="null"/> while open.</summary>
    public string? Outcome { get; private set; }

    /// <summary>The run duration set when the block is closed; <see langword="null"/> while open.</summary>
    public TimeSpan? Elapsed { get; private set; }

    /// <summary><see langword="true"/> from creation until <see cref="Close"/>; the running command's block.</summary>
    public bool IsOpen { get; private set; } = true;

    /// <summary>
    /// True for a block of output written outside any command (TASK-186): it is named for its channel, has no
    /// outcome, and ends when a command begins or another channel writes outside a command.
    /// </summary>
    public bool IsAdHoc { get; }

    /// <summary>The ordered body entries (insertion order), capped at the configured per-block soft limit.</summary>
    public IReadOnlyList<OutputEntry> Entries => _entries;

    /// <summary>
    /// Number of entries dropped by the per-block soft cap (keep-head). Zero unless the command
    /// produced more than the cap. Render with <see cref="OutputBlockText.TruncationMarker"/>.
    /// </summary>
    public int TruncatedCount { get; private set; }

    /// <summary>
    /// Appends an entry, honouring the per-block soft cap: the first <c>entryCap</c> entries are
    /// retained (keep-head) and every further entry is counted in <see cref="TruncatedCount"/> rather
    /// than stored. Internal — only <see cref="OutputHistory"/> drives this.
    /// </summary>
    /// <returns>Whether the entry was kept.</returns>
    internal bool Add(OutputEntry entry)
    {
        if (_entries.Count < _entryCap)
        {
            _entries.Add(entry);
            return true;
        }

        if (TruncatedCount < int.MaxValue) // saturated, as CountDropped is (TASK-338)
            TruncatedCount++;
        return false;
    }

    /// <summary>Counts <paramref name="count"/> entries dropped before they were queued (TASK-338). Internal: only
    /// <see cref="OutputState"/> drives this, for a block already past its cap.</summary>
    internal void CountDropped(int count) => TruncatedCount = (int)Math.Min((long)TruncatedCount + count, int.MaxValue);

    /// <summary>The per-block entry cap this block keeps the head of.</summary>
    public int EntryCap => _entryCap;

    /// <summary>Closes the block, recording its outcome and elapsed time. Internal; called once.</summary>
    internal void Close(string outcome, TimeSpan elapsed)
    {
        Outcome = outcome ?? string.Empty;
        Elapsed = elapsed;
        IsOpen = false;
    }
}
