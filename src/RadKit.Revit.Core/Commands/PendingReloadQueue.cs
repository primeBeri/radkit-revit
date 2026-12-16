using System;
using System.Collections.Generic;
using System.Linq;
using RadKit.Revit.Core.Loader;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// The modules whose DLLs were rebuilt and await the developer-reload prompt (TASK-191, CQ-34), by folder: a module whose
/// module.huml never parsed has no GUID, and a duplicate copy shares its owner's (TASK-304). Revit-free, so
/// headless-tested (<c>PendingReloadQueueTests</c>); <see cref="DevReloadHandler"/> drains it on the API thread.
/// </summary>
/// <remarks>
/// A SET, not a single slot (TASK-065, QC-02): a solution rebuild fires several modules' debounce timers on
/// thread-pool threads, and <c>ExternalEvent.Raise()</c> coalesces them into one Execute. With one field, the
/// last <see cref="Add"/> won and the other modules' prompts were silently dropped.
/// </remarks>
internal sealed class PendingReloadQueue
{
    private readonly List<string> _order = new();
    private readonly HashSet<string> _queued = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _lock = new();

    /// <summary>Queues a rebuilt module by its folder; a module already queued keeps its place.</summary>
    public void Add(string moduleDirectory)
    {
        lock (_lock)
        {
            if (_queued.Add(moduleDirectory))
                _order.Add(moduleDirectory);
        }
    }

    /// <summary>Drops a queued module, if present (it was disabled before the prompt ran).</summary>
    public void Remove(string moduleDirectory)
    {
        lock (_lock)
        {
            if (_queued.Remove(moduleDirectory))
                _order.RemoveAll(queued => string.Equals(queued, moduleDirectory, StringComparison.OrdinalIgnoreCase));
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

        List<string> pending;
        lock (_lock)
        {
            pending = new List<string>(_order);
            _order.Clear();
            _queued.Clear();
        }

        if (pending.Count == 0)
            return Array.Empty<ModuleRecordState>();

        var snapshot = modules.ToList();
        return pending
            .Select(directory => snapshot.FirstOrDefault(m =>
                string.Equals(m.DirectoryPath, directory, StringComparison.OrdinalIgnoreCase) && ModuleChangeRouter.IsReloadable(m, snapshot)))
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
        record.Manifest is not { } manifest ? record.IdOrFolder // its module.huml never parsed (TASK-304)
        : string.IsNullOrEmpty(manifest.Id) ? manifest.Guid.ToString()
        : manifest.Id;
}
