using System;
using System.Collections.Generic;
using System.Linq;
using RadKit.Revit.Core.Loader;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// The modules whose DLLs were rebuilt and await the developer-reload prompt (TASK-191, CQ-34). Revit-free, so
/// headless-tested (<c>PendingReloadQueueTests</c>); <see cref="DevReloadHandler"/> drains it on the API thread.
/// </summary>
/// <remarks>
/// A SET, not a single slot (TASK-065, QC-02): a solution rebuild fires several modules' debounce timers on
/// thread-pool threads, and <c>ExternalEvent.Raise()</c> coalesces them into one Execute. With one field, the
/// last <see cref="Add"/> won and the other modules' prompts were silently dropped.
/// </remarks>
internal sealed class PendingReloadQueue
{
    private readonly List<Guid> _order = new();
    private readonly HashSet<Guid> _queued = new();
    private readonly object _lock = new();

    /// <summary>Queues a rebuilt module; a module already queued keeps its place.</summary>
    public void Add(Guid moduleGuid)
    {
        lock (_lock)
        {
            if (_queued.Add(moduleGuid))
                _order.Add(moduleGuid);
        }
    }

    /// <summary>Drops a queued module, if present (it was disabled before the prompt ran).</summary>
    public void Remove(Guid moduleGuid)
    {
        lock (_lock)
        {
            if (_queued.Remove(moduleGuid))
                _order.Remove(moduleGuid);
        }
    }

    /// <summary>
    /// Empties the queue and returns the queued modules that are still Active, or in Error and retryable (TASK-105), in
    /// the order they were queued. Any other state (Disabled, Unloaded…) or a module the loader no longer knows is
    /// skipped: it changed since its file did. While <paramref name="operationInProgress"/> (Module
    /// Management mid-operation, INT-01) nothing is drained: the modules stay rebuilt on disk, so the next
    /// raise still prompts for them.
    /// </summary>
    public IReadOnlyList<ModuleRecordState> Drain(bool operationInProgress, IEnumerable<ModuleRecordState> modules)
    {
        if (operationInProgress)
            return Array.Empty<ModuleRecordState>();

        List<Guid> pending;
        lock (_lock)
        {
            pending = new List<Guid>(_order);
            _order.Clear();
            _queued.Clear();
        }

        if (pending.Count == 0)
            return Array.Empty<ModuleRecordState>();

        var snapshot = modules.ToList();
        return pending
            .Select(guid => snapshot.FirstOrDefault(m => m.Manifest?.Guid == guid && ModuleChangeRouter.IsReloadable(m, snapshot)))
            .OfType<ModuleRecordState>()
            .ToList();
    }
}

/// <summary>The text of the one combined developer-reload prompt (TASK-191).</summary>
internal static class DevReloadPrompt
{
    /// <summary>The prompt's main content and the label of its reload command link.</summary>
    internal readonly record struct Text(string Content, string ReloadLabel);

    /// <summary>One prompt for the whole batch: N sequential dialogs are the interruption the debounce avoids.</summary>
    public static Text Build(IReadOnlyList<ModuleRecordState> records)
    {
        var names = records.Select(NameOf).ToList();
        return names.Count == 1
            ? new Text($"Module '{names[0]}' was rebuilt. Reload it now?", "Reload")
            : new Text($"{names.Count} modules were rebuilt:\n  • {string.Join("\n  • ", names)}\n\nReload them now?", "Reload all");
    }

    private static string NameOf(ModuleRecordState record) =>
        string.IsNullOrEmpty(record.Manifest?.Id)
            ? record.Manifest?.Guid.ToString() ?? "?"
            : record.Manifest.Id;
}
