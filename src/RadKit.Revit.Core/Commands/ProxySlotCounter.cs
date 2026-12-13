using System;
using System.Collections.Generic;
using System.Linq;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// Revit-free allocation bookkeeping for a single proxy-slot pool: a stable key→index assignment
/// cache, a capacity cap, and utilisation reporting. Extracted from <see cref="ProxyTypePool"/> so
/// the allocation/exhaustion/threshold logic is unit-testable headless — loading
/// <see cref="ProxyTypePool"/> itself drags <c>RevitAPIUI.dll</c> (its slot types derive from
/// <see cref="RadKitCommandProxy"/>), which cannot load outside a running Revit process.
/// This class names no <c>Autodesk.Revit.*</c> / <c>System.Windows.*</c> type — keep it that way.
/// </summary>
internal sealed class ProxySlotCounter
{
    private readonly Dictionary<string, int> _assignments = new();
    private readonly HashSet<string> _refused = new();
    private int _next;

    /// <param name="name">Human-readable pool name used in utilisation logs (e.g. "command").</param>
    /// <param name="capacity">Number of pre-compiled slots backing this pool.</param>
    internal ProxySlotCounter(string name, int capacity)
    {
        Name = name;
        Capacity = capacity;
    }

    /// <summary>The pool's display name (e.g. "command", "link", "availability").</summary>
    internal string Name { get; }

    /// <summary>Total number of slots in the pool.</summary>
    internal int Capacity { get; }

    /// <summary>Number of distinct keys that have claimed a slot.</summary>
    internal int Used => _next;

    /// <summary>Number of distinct keys turned away because the pool was full: each is a disabled placeholder.</summary>
    internal int Refused => _refused.Count;

    /// <summary>Fraction of the pool consumed, in [0, 1].</summary>
    internal double Fraction => Capacity == 0 ? 0d : (double)_next / Capacity;

    /// <summary>True when utilisation is strictly above <paramref name="threshold"/> (e.g. 0.80 for 80%).</summary>
    internal bool ExceedsThreshold(double threshold) => Fraction > threshold;

    /// <summary>
    /// Reserves the slot index for <paramref name="key"/>. A repeated key returns its existing
    /// index (assignments are stable across hot-reload). Returns <c>false</c> with
    /// <paramref name="index"/> = -1 when the pool is exhausted — the caller renders a graceful
    /// placeholder instead of throwing.
    /// </summary>
    internal bool TryReserve(string key, out int index)
    {
        if (_assignments.TryGetValue(key, out index))
            return true;

        if (_next >= Capacity)
        {
            _refused.Add(key);
            index = -1;
            return false;
        }

        index = _next++;
        _assignments[key] = index;
        return true;
    }

    /// <summary>
    /// The owners holding the most slots, largest first (ties in ordinal order), at most <paramref name="top"/>.
    /// The owner is a key's text before its first <c>|</c>: <see cref="ProxyTypePool"/> keys are
    /// <c>{moduleGuid:N}|{panel}|{button}</c>, so this names the modules a full pool should be blamed on (TASK-238).
    /// </summary>
    internal IReadOnlyList<(string Owner, int Slots)> LargestUsers(int top) =>
        _assignments.Keys
            .GroupBy(key => key.Split('|')[0], StringComparer.Ordinal)
            .Select(group => (Owner: group.Key, Slots: group.Count()))
            .OrderByDescending(user => user.Slots)
            .ThenBy(user => user.Owner, StringComparer.Ordinal)
            .Take(top)
            .ToList();

    /// <summary>
    /// <see cref="LargestUsers"/> as log text, <c>"name (slots), ..."</c>: <paramref name="ownerName"/> names an owner,
    /// and an owner it returns <see langword="null"/> for is shown as is. <c>"none"</c> for an empty pool.
    /// </summary>
    internal string DescribeLargestUsers(Func<string, string?> ownerName, int top)
    {
        var users = LargestUsers(top);
        return users.Count == 0
            ? "none"
            : string.Join(", ", users.Select(user => $"{ownerName(user.Owner) ?? user.Owner} ({user.Slots})"));
    }
}
