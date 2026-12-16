using System;

namespace RadKit.Revit.Core.Output;

/// <summary>
/// Lazy-flush state machine for one command's output block (TASK-17). Revit-free so it is
/// unit-testable headless. A block opens on the first body write and closes only if it opened,
/// so commands that print nothing produce no <c>CommandStart</c>/<c>CommandEnd</c> markers.
/// </summary>
internal sealed class OutputBlockState
{
    private bool _pendingStart;
    private bool _started;

    /// <summary>The command title captured at <see cref="Begin"/>.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>The start timestamp captured at <see cref="Begin"/>.</summary>
    public DateTimeOffset StartedAt { get; private set; }

    /// <summary>Records the command start; emits nothing until the first write.</summary>
    public void Begin(string title, DateTimeOffset startedAt)
    {
        _pendingStart = true;
        _started = false;
        Title = title ?? string.Empty;
        StartedAt = startedAt;
    }

    /// <summary>True while a <see cref="Begin"/> waits for the write that opens its block.</summary>
    public bool IsStartPending => _pendingStart;

    /// <summary>
    /// Returns <see langword="true"/> exactly once — on the first body write after <see cref="Begin"/> —
    /// signalling that the <c>CommandStart</c> header should be emitted now.
    /// </summary>
    public bool TryFlushStart()
    {
        if (!_pendingStart) return false;
        _pendingStart = false;
        _started = true;
        return true;
    }

    /// <summary>
    /// Returns <see langword="true"/> if the block was opened (i.e. something was written), signalling
    /// that the <c>CommandEnd</c> footer should be emitted. Returns <see langword="false"/> for a
    /// silent command or an unmatched end.
    /// </summary>
    public bool TryEnd()
    {
        // A silent command must not stay armed: the next write would open a block under its title that nothing
        // ever closes, instead of an ad hoc block for the writer's own channel (TASK-186).
        _pendingStart = false;
        if (!_started) return false;
        _started = false;
        return true;
    }
}
