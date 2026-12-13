using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Serilog;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// Assigns pre-compiled proxy and link slot classes to module ribbon buttons.
/// Replaces runtime Reflection.Emit: all slot types (<see cref="RadKitProxy_0000"/> … etc.)
/// are compiled into RadKit.Revit.Core.dll, so Revit can load them by path at click time.
/// Assignments are stable across hot-reload — the same (module, panel, button) key always
/// returns the same slot type.
/// </summary>
/// <remarks>
/// Allocation bookkeeping (dedup cache, capacity cap, utilisation) lives in the Revit-free
/// <see cref="ProxySlotCounter"/> so it can be unit-tested headless; this class only maps a
/// reserved index onto the corresponding pre-compiled <see cref="Type"/>. On exhaustion the
/// <c>Assign*</c> methods return <see langword="null"/> rather than throwing — the ribbon builder
/// renders a disabled placeholder so one overflowing button never fails the whole load (TASK-036).
/// </remarks>
internal static class ProxyTypePool
{
    /// <summary>Pools at or above this fraction log a capacity warning at startup (AC #2).</summary>
    private const double WarnThreshold = 0.80;

    /// <summary>How many modules a capacity warning names (TASK-238).</summary>
    private const int LargestUsersShown = 3;

    private static readonly Type[] _commandSlots;
    private static readonly Type[] _linkSlots;
    private static readonly Type[] _availabilitySlots;

    private static readonly ProxySlotCounter _commandCounter;
    private static readonly ProxySlotCounter _linkCounter;
    private static readonly ProxySlotCounter _availabilityCounter;

    private static readonly object _lock = new();

    static ProxyTypePool()
    {
        // Prefixes/counts come from ProxySlotPoolSpec — the headless drift-guard test asserts the
        // generated RadKitProxySlots.cs matches the same constants (TASK-075).
        var asm = typeof(ProxyTypePool).Assembly;
        _commandSlots = LoadSlots(asm,
            $"{ProxySlotPoolSpec.SlotNamespace}.{ProxySlotPoolSpec.CommandClassPrefix}", ProxySlotPoolSpec.CommandSlotCount);
        _linkSlots = LoadSlots(asm,
            $"{ProxySlotPoolSpec.SlotNamespace}.{ProxySlotPoolSpec.LinkClassPrefix}", ProxySlotPoolSpec.LinkSlotCount);
        _availabilitySlots = LoadSlots(asm,
            $"{ProxySlotPoolSpec.SlotNamespace}.{ProxySlotPoolSpec.AvailabilityClassPrefix}", ProxySlotPoolSpec.AvailabilitySlotCount);

        _commandCounter = new ProxySlotCounter("command", _commandSlots.Length);
        _linkCounter = new ProxySlotCounter("link", _linkSlots.Length);
        _availabilityCounter = new ProxySlotCounter("availability", _availabilitySlots.Length);
    }

    private static Type[] LoadSlots(Assembly asm, string prefix, int count)
    {
        var slots = new Type[count];
        for (var i = 0; i < count; i++)
        {
            var name = $"{prefix}{i:D4}";
            slots[i] = asm.GetType(name)
                ?? throw new InvalidOperationException($"Proxy slot type '{name}' not found in assembly.");
        }
        return slots;
    }

    /// <summary>
    /// Returns the pre-compiled proxy type for a push-button command, assigning a new slot if needed,
    /// or <see langword="null"/> if the command pool is exhausted.
    /// </summary>
    internal static Type? AssignCommandSlot(Guid moduleGuid, string panelName, string buttonName)
        => Assign(_commandCounter, _commandSlots, moduleGuid, panelName, buttonName);

    /// <summary>
    /// Returns the pre-compiled proxy type for a resource-link button, assigning a new slot if needed,
    /// or <see langword="null"/> if the link pool is exhausted.
    /// </summary>
    internal static Type? AssignLinkSlot(Guid moduleGuid, string panelName, string buttonName)
        => Assign(_linkCounter, _linkSlots, moduleGuid, panelName, buttonName);

    /// <summary>
    /// Returns the pre-compiled proxy type for an availability rule, assigning a new slot if needed,
    /// or <see langword="null"/> if the availability pool is exhausted.
    /// </summary>
    internal static Type? AssignAvailabilitySlot(Guid moduleGuid, string panelName, string buttonName)
        => Assign(_availabilityCounter, _availabilitySlots, moduleGuid, panelName, buttonName);

    private static Type? Assign(
        ProxySlotCounter counter,
        Type[] slots,
        Guid moduleGuid,
        string panelName,
        string buttonName)
    {
        var key = $"{moduleGuid:N}|{panelName}|{buttonName}";
        lock (_lock)
        {
            return counter.TryReserve(key, out var index) ? slots[index] : null;
        }
    }

    /// <summary>Each pool's use now, for Copy Diagnostics (TASK-039 AC#3).</summary>
    internal static IReadOnlyList<Diagnostics.PoolUse> Utilisation()
    {
        lock (_lock)
            return new[] { _commandCounter, _linkCounter, _availabilityCounter }
                .Select(counter => new Diagnostics.PoolUse(counter.Name, counter.Used, counter.Capacity, counter.Refused))
                .ToList();
    }

    /// <summary>
    /// Logs each pool's slot utilisation at startup (AC #1), raising a warning for any pool above
    /// <see cref="WarnThreshold"/> (AC #2) or one that turned a button away. Both warnings name the modules holding
    /// the most slots (TASK-238): the pools are global and the ribbon builds by tab, so the module whose buttons became
    /// placeholders is not necessarily the one that filled the pool. Call once after the initial ribbon build.
    /// </summary>
    /// <param name="moduleName">Names a module by its GUID, or <see langword="null"/> to show the GUID.</param>
    internal static void LogUtilisation(Func<Guid, string?> moduleName)
    {
        string? NameOf(string owner) => Guid.TryParseExact(owner, "N", out var guid) ? moduleName(guid) : null;

        lock (_lock)
        {
            foreach (var counter in new[] { _commandCounter, _linkCounter, _availabilityCounter })
            {
                var pct = (int)(counter.Fraction * 100);
                if (counter.Refused > 0)
                {
                    Log.Warning(
                        "RAD·kit proxy-slot pool '{Pool}' is full ({Used}/{Total}): {Refused} button(s) render as " +
                        "disabled placeholders. Largest users: {LargestUsers}",
                        counter.Name, counter.Used, counter.Capacity, counter.Refused,
                        counter.DescribeLargestUsers(NameOf, LargestUsersShown));
                }
                else if (counter.ExceedsThreshold(WarnThreshold))
                {
                    Log.Warning(
                        "RAD·kit proxy-slot pool '{Pool}' at {Pct}% ({Used}/{Total}) — approaching capacity; " +
                        "further buttons in this pool will render as disabled placeholders. Largest users: {LargestUsers}",
                        counter.Name, pct, counter.Used, counter.Capacity,
                        counter.DescribeLargestUsers(NameOf, LargestUsersShown));
                }
                else
                {
                    Log.Information(
                        "RAD·kit proxy-slot pool '{Pool}': {Used}/{Total} slots used ({Pct}%)",
                        counter.Name, counter.Used, counter.Capacity, pct);
                }
            }
        }
    }
}
