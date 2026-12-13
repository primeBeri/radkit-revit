using System;
using System.Collections.Generic;
using System.Linq;

namespace RadKit.Revit.Core.Diagnostics;

/// <summary>The session's most recent module unload outcomes, newest first, for Copy Diagnostics (TASK-039 AC#4).</summary>
internal sealed class UnloadHistory
{
    /// <summary>How many outcomes are kept.</summary>
    internal const int Capacity = 20;

    private readonly Queue<UnloadOutcome> _outcomes = new();

    /// <summary>The session's history, which the loader records into.</summary>
    internal static UnloadHistory Session { get; } = new();

    public void Record(string moduleId, bool collected, DateTimeOffset at, bool failedLoad = false)
    {
        lock (_outcomes)
        {
            _outcomes.Enqueue(new UnloadOutcome(at, moduleId, collected, failedLoad));
            while (_outcomes.Count > Capacity)
                _outcomes.Dequeue();
        }
    }

    public IReadOnlyList<UnloadOutcome> MostRecentFirst()
    {
        lock (_outcomes)
            return _outcomes.Reverse().ToList();
    }
}
