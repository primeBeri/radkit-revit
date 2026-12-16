using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace RadKit.Revit.Core.Loader;

/// <summary>How a module in <see cref="ModuleState.Error"/> can be reloaded without a restart (TASK-105).</summary>
internal enum ErrorRecoveryKind
{
    /// <summary>The module is not in Error: a reload is an ordinary one, or none.</summary>
    NotError,

    /// <summary>It holds no instance of the module: load it fresh. It failed before an ALC existed (manifest, gate,
    /// shadow copy, activator), or its failed load was released (TASK-207), even if an exception still pins that ALC.</summary>
    LoadFresh,

    /// <summary>It still holds its instance and ALC after <c>OnLoad</c> returned: unregister it, run its <c>OnUnload</c>,
    /// unload and wait, as a normal reload does, then load. A backstop (TASK-271): one whose <c>OnRevitStartup</c>
    /// (TASK-293) or ribbon sync (TASK-329) threw is released at once, so only a release that failed part-way leaves this.</summary>
    ReleaseThenLoad,

    /// <summary>Only a restart clears its Error: an unload that timed out, so its code may still run
    /// (<see cref="ModuleRecordState.UnloadTimedOut"/>), or an update whose swap or rollback did not finish
    /// (<see cref="ModuleRecordState.RestartRequiredReason"/>).</summary>
    RestartRequired,
}

/// <summary>The rule for which Error records can be reloaded, and how (TASK-105). Revit-free, headless-tested.</summary>
internal static class ErrorRecovery
{
    /// <summary>
    /// The way <paramref name="record"/> can be reloaded. Reads <c>LoadContext</c>, so it must stay out of line: a
    /// read in the frame that waits for the unload would pin the ALC (loader.md).
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static ErrorRecoveryKind Classify(ModuleRecordState record)
    {
        if (record.State != ModuleState.Error)
            return ErrorRecoveryKind.NotError;
        if (NeedsRestart(record))
            return ErrorRecoveryKind.RestartRequired;
        return record.LoadContext is not null || record.Module is not null
            ? ErrorRecoveryKind.ReleaseThenLoad
            : ErrorRecoveryKind.LoadFresh;
    }

    /// <summary>
    /// Whether only a restart may load <paramref name="record"/> again: its last unload timed out, so its code may still
    /// run, or an update's swap or rollback did not finish. Retry and Enable both refuse it (TASK-303); Reload Modules,
    /// which rescans, loads a fresh copy beside a copy that did not unload.
    /// </summary>
    public static bool NeedsRestart(ModuleRecordState record) =>
        record.UnloadTimedOut || record.RestartRequiredReason is not null;

    /// <summary>
    /// Whether a reload of <paramref name="record"/> would retry it from Error: it is in Error, not disabled (INT-02), and
    /// it did not leak. Whether it may be retried by its GUID or its folder is the caller's to add: see the overload.
    /// </summary>
    public static bool CanRetry(ModuleRecordState record) =>
        record.State == ModuleState.Error && !record.IsDisabled && Classify(record) != ErrorRecoveryKind.RestartRequired;

    /// <summary>
    /// Whether <paramref name="record"/> has a GUID: false when its module.huml never parsed, or declared none. Such a
    /// record is found by its folder only (TASK-304), as a destructive action finds any record (loader.md).
    /// </summary>
    public static bool HasGuid(ModuleRecordState record) => record.Manifest is { } manifest && manifest.Guid != Guid.Empty;

    /// <summary><see cref="CanRetry(ModuleRecordState)"/>, and it owns its GUID among <paramref name="modules"/> (a duplicate
    /// copy never does, TASK-179) or has none, so its folder finds it (TASK-304): the rule
    /// <see cref="ModuleLoader.ReloadModuleAt"/> applies, for callers holding a snapshot (the developer watcher's thread,
    /// the reload queue).</summary>
    public static bool CanRetry(ModuleRecordState record, IEnumerable<ModuleRecordState> modules) =>
        CanRetry(record) && (!HasGuid(record) || ModuleLoader.OwnsGuid(record, modules));

    /// <summary>Why a retry of <paramref name="record"/>, classified <see cref="ErrorRecoveryKind.RestartRequired"/>, is
    /// refused; with <paramref name="enabling"/>, why Enable is (TASK-303). Reload Modules re-reads the disabled list, so
    /// a Disabled module needs Enable after it.</summary>
    public static string RefusalMessage(ModuleRecordState record, bool enabling = false)
    {
        var moduleId = record.IdOrFolder;
        if (!record.UnloadTimedOut)
            return $"'{moduleId}' was not {(enabling ? "enabled" : "reloaded")}. {record.RestartRequiredReason}";
        var held = KnownHoldCause(record) is { } cause ? $" ({cause})" : "";
        return $"'{moduleId}' did not unload when it was last stopped{held}, so its code may still be running. Restart Revit " +
               (enabling
                   ? "to enable it, or press Modules › Reload all and then Enable to load a fresh copy beside it now."
                   : "to load it again, or use Modules › Reload all to load a fresh copy beside it now.");
    }

    /// <summary>The note on a module a copy of which did not unload when it was stopped (TASK-105 AC#8): a reload goes on
    /// beside it, so two copies can be in memory.</summary>
    public const string LeakNote =
        "A copy of this module did not unload when it was stopped: something still holds it (an event subscription, a " +
        "static field or a WPF object), so it stays in memory. Restart Revit to free it.";

    /// <summary>
    /// The note in place of <see cref="LeakNote"/> when WPF held the module's own classes (TASK-312): the cause is known,
    /// and so is what its author can change.
    /// </summary>
    public static string WpfClassNote(IReadOnlyList<string> classes) => KnownCauseNote(WpfClassCause(classes), WpfClassAdvice);

    /// <summary>
    /// The note on a module whose last unload timed out: what held it, when <see cref="WpfTypeCachePins"/> or
    /// <see cref="TypeDescriptorPins"/> found it (TASK-312, TASK-335), with what its author can change; else
    /// <see cref="LeakNote"/>.
    /// </summary>
    public static string HoldNote(ModuleRecordState record)
    {
        if (KnownHoldCause(record) is not { } cause)
            return LeakNote;
        var advice = new List<string>();
        if (record.WpfClassesHoldingIt.Count > 0) advice.Add(WpfClassAdvice);
        if (record.BoundTypesHoldingIt.Count > 0) advice.Add(BindingAdvice);
        return KnownCauseNote(cause, string.Join(" ", advice));
    }

    /// <summary>Why the unload of <paramref name="record"/> did not finish, for a message: what held it when known.</summary>
    public static string HoldCause(ModuleRecordState record) =>
        KnownHoldCause(record) ?? "something still holds it (an event subscription, a static field or a WPF object)";

    /// <summary>What held the module's last unload, when it was found (TASK-312, TASK-335); otherwise null.</summary>
    public static string? KnownHoldCause(ModuleRecordState record)
    {
        var causes = new List<string>();
        if (record.WpfClassesHoldingIt.Count > 0) causes.Add(WpfClassCause(record.WpfClassesHoldingIt));
        if (record.BoundTypesHoldingIt.Count > 0) causes.Add(BoundTypeCause(record.BoundTypesHoldingIt));
        return causes.Count == 0 ? null : string.Join("; and ", causes);
    }

    /// <summary>
    /// The one wording of the TypeDescriptor cause (TASK-335): a window bound to a module type other than through
    /// INotifyPropertyChanged. The types are named, as the bindings that hold them can't be.
    /// </summary>
    public static string BoundTypeCause(IReadOnlyList<string> types) =>
        $".NET's TypeDescriptor holds on to {(types.Count == 1 ? "a type" : "types")} from its assemblies for the rest of " +
        $"the session ({string.Join(", ", types)}), typically a window bound to an object that does not implement " +
        "INotifyPropertyChanged, through a property of the module's own type, or showing a module object as content";

    private const string WpfClassAdvice =
        "Define no WPF class in the module; build each window from a plain Window in code, and ship no WPF control " +
        "library of its own.";

    private const string BindingAdvice =
        "Bind a window only to objects that implement INotifyPropertyChanged, through properties of plain types, and show " +
        "no module object as content; see 'Keep it unloadable' in the module authoring guide.";

    private static string KnownCauseNote(string cause, string advice) =>
        $"A copy of this module did not unload when it was stopped: {cause}, so it stays in memory. Restart Revit to free " +
        $"it. (For its author: {char.ToLowerInvariant(advice[0])}{advice[1..]})";

    /// <summary>
    /// The one wording of the WPF cause (TASK-312), for every message: the classes come from any of the module's
    /// assemblies, a WPF library it ships included, so the text says neither "window" nor "its own".
    /// </summary>
    public static string WpfClassCause(IReadOnlyList<string> classes) =>
        $"WPF holds on to {(classes.Count == 1 ? "a class" : "classes")} from its assemblies for the rest of the " +
        $"session ({string.Join(", ", classes)}), typically a window class it defined and showed";
}
