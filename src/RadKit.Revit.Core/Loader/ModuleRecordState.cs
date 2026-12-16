using System;
using System.Collections.Generic;
using RadKit.Revit.SDK;
using Serilog;

namespace RadKit.Revit.Core.Loader;

/// <summary>
/// Internal tracking record for a single module's <b>lifecycle</b> state throughout load/unload.
/// One per discovered module directory; persists across reload cycles.
/// </summary>
/// <remarks>
/// Deliberately free of Autodesk.Revit.UI / Autodesk.Revit.DB types so that loading this type
/// (e.g. when <see cref="ModuleLoader"/> is constructed) does not force <c>RevitAPIUI.dll</c> to
/// load — which lets the loader be exercised in a headless test process. Ribbon-presentation
/// state (owned panels, tracked buttons) lives in
/// <see cref="RadKit.Revit.Core.Ribbon.ModuleRibbonState"/>, owned by the ribbon layer. See
/// <c>.claude/rules/loader.md</c>.
/// </remarks>
internal sealed class ModuleRecordState
{
    /// <summary>Absolute path to the module's original directory (not the shadow copy).</summary>
    public required string DirectoryPath { get; init; }

    /// <summary>The module's id, or its folder's name when module.huml did not read.</summary>
    internal string IdOrFolder => Manifest?.Id ?? System.IO.Path.GetFileName(DirectoryPath);

    /// <summary>Absolute path to the current shadow copy directory under %TEMP%\RadKit\ShadowCopy\.</summary>
    public string ShadowCopyPath { get; set; } = string.Empty;

    /// <summary>Deserialized module.huml. Null only in Error: its module.huml never parsed, or a load claiming an identity
    /// (a retry, a reload that changed its GUID or id) was refused as a duplicate, so no lookup by GUID reaches it
    /// (TASK-304, TASK-376).</summary>
    public ModuleManifest? Manifest { get; set; }

    /// <summary>
    /// True when the last load could not parse <c>module.huml</c> (TASK-159). <see cref="Manifest"/> then still holds
    /// the last version that parsed, so the GUID lookups keep working, but it no longer describes the files on disk:
    /// no update is offered for the module.
    /// </summary>
    public bool ManifestParseFailed { get; set; }

    private ModuleState _state = ModuleState.Discovered;

    /// <summary>
    /// Current lifecycle state. Set once where a record is created; after that it changes only through
    /// <see cref="TransitionTo"/>, which applies <see cref="ModuleStateTransitions"/> (TASK-302).
    /// </summary>
    public ModuleState State { get => _state; init => _state = value; }

    /// <summary>Test seam: told of every refused transition (record, from, to, reason). Null in production.</summary>
    internal static Action<ModuleRecordState, ModuleState, ModuleState, string>? RefusedTransitionObserver;

    /// <summary>
    /// Changes <see cref="State"/> to <paramref name="to"/> when <see cref="ModuleStateTransitions"/> allows it; otherwise
    /// logs the refusal at Warning and leaves the state as it was. <paramref name="reason"/> names the caller. The caller's
    /// step carries on after a refusal: the table only refuses what no lifecycle path does, so a refusal means a loader bug
    /// (the headless suite fails on one), not a condition to handle.
    /// </summary>
    /// <returns>True when the state changed.</returns>
    internal bool TransitionTo(ModuleState to, string reason)
    {
        var from = _state;
        var module = Manifest?.Id ?? DirectoryPath;
        if (!ModuleStateTransitions.IsAllowed(from, to))
        {
            Log.Warning("Module {ModuleId}: refused state transition {From} -> {To} ({Reason})",
                module, from, to, reason);
            RefusedTransitionObserver?.Invoke(this, from, to, reason);
            return false;
        }

        _state = to;
        Log.Debug("Module {ModuleId}: {From} -> {To} ({Reason})", module, from, to, reason);
        return true;
    }

    /// <summary>
    /// True when the module has been explicitly disabled by the user.
    /// Persisted across Revit sessions via DisabledModulesStore.
    /// When true, State is always Disabled and the module is skipped during ReloadAll.
    /// </summary>
    public bool IsDisabled { get; set; }

    /// <summary>The module's IRadKitModule instance. Null when not in Active state.</summary>
    public IRadKitModule? Module { get; set; }

    /// <summary>
    /// The service provider injected into the module at OnLoad. Retained so the proxy
    /// can retrieve the per-module logger and create scoped output channels per command.
    /// Null when not in Active state.
    /// </summary>
    public IRadKitServiceProvider? Services { get; set; }

    /// <summary>The module's isolated AssemblyLoadContext. Null after successful unload.</summary>
    public ModuleLoadContext? LoadContext { get; set; }

    private readonly List<WeakReference> _leakedLoadContexts = [];

    /// <summary>
    /// Weak references to the module's ALCs that an unload, or the release of a failed load (TASK-207), left alive: every
    /// one, not only the oldest (TASK-311), so <see cref="HoldsLoadedCode"/> stays true while any of them may still run,
    /// and lazily load, from its shadow copy. The ones collected since are left out.
    /// </summary>
    public IReadOnlyList<WeakReference> LeakedLoadContexts
    {
        get { lock (_leakedLoadContexts) return [.. _leakedLoadContexts.Where(w => w.IsAlive)]; }
    }

    /// <summary>Whether any ALC in <see cref="LeakedLoadContexts"/> is still alive. Reads only: safe off the UI thread.</summary>
    public bool AnyLeakedLoadContextAlive
    {
        get { lock (_leakedLoadContexts) return _leakedLoadContexts.Any(w => w.IsAlive); }
    }

    /// <summary>Tracks an ALC that outlived its unload's wait (once; the collected ones are dropped here).</summary>
    public void TrackLeakedLoadContext(WeakReference weakRef)
    {
        lock (_leakedLoadContexts)
        {
            _leakedLoadContexts.RemoveAll(w => !w.IsAlive);
            if (weakRef.IsAlive && !_leakedLoadContexts.Contains(weakRef))
                _leakedLoadContexts.Add(weakRef);
        }
    }

    /// <summary>
    /// The record's Error is an unload that missed the bounded GC wait (TASK-105): its code may still run, so it is not
    /// reloaded beside it until Revit restarts (<see cref="ErrorRecoveryKind.RestartRequired"/>). Set by the unload, cleared
    /// when a load starts. A failed load whose exception pins its ALC (TASK-207) does not set it.
    /// </summary>
    public bool UnloadTimedOut { get; set; }

    /// <summary>
    /// The module's own WPF classes that WPF held when its unload timed out (TASK-312): a window class it defined and
    /// showed keeps it loaded until Revit restarts. Empty when the unload finished, or something else held it. Set with
    /// <see cref="UnloadTimedOut"/>, cleared when a load starts. Names only, never the types, which would pin the ALC.
    /// </summary>
    public IReadOnlyList<string> WpfClassesHoldingIt { get; set; } = [];

    /// <summary>
    /// The module's types .NET's TypeDescriptor held when its unload timed out (TASK-335): typically a window bound to one
    /// other than through INotifyPropertyChanged. Set and cleared with <see cref="WpfClassesHoldingIt"/>; names only.
    /// </summary>
    public IReadOnlyList<string> BoundTypesHoldingIt { get; set; } = [];

    /// <summary>
    /// Why the record's Error waits for a restart, when it is an update whose swap or rollback did not finish: its folder
    /// may hold the version being thrown away, and its journal finishes at the next start (TASK-163). A sentence, shown
    /// when a retry is refused (<see cref="ErrorRecoveryKind.RestartRequired"/>). Cleared when a load starts.
    /// </summary>
    public string? RestartRequiredReason { get; set; }

    /// <summary>
    /// True while any of the module's code may still be loaded: its ALC is held (in Error, not released yet: TASK-271, a
    /// backstop since TASK-329) or an unload, or the release of a failed load (TASK-207), has not
    /// finished collecting it. Its folder must not be swapped in session then (TASK-159). Best-effort: a record replaced
    /// by Reload Modules is not tracked; that is safe because modules run from a shadow copy.
    /// </summary>
    public bool HoldsLoadedCode => LoadContext is not null || Module is not null || AnyLeakedLoadContextAlive;

    private readonly List<string> _notes = new();

    /// <summary>
    /// Non-fatal notes Module Management shows on the module's row without changing <see cref="State"/> (TASK-214): a
    /// tab or panel Revit refused at start-up. Such a panel stays missing for the session, so Reload Modules carries
    /// the notes to the record it creates.
    /// </summary>
    public IReadOnlyList<string> Notes => _notes;

    /// <summary>Adds <paramref name="note"/> unless the record already has it.</summary>
    public void AddNote(string note)
    {
        if (!_notes.Contains(note, StringComparer.Ordinal))
            _notes.Add(note);
    }

    /// <summary>Human-readable error message. Set when State == Error.</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>The exception that caused the Error state, until a failed load is released: then null, since a module's
    /// exception pins its ALC (TASK-207). It is logged when set; <see cref="ErrorMessage"/> keeps the reason.</summary>
    public Exception? Error { get; set; }
}
