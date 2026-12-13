namespace RadKit.Revit.Core.Loader;

/// <summary>
/// Represents the current lifecycle state of a module in the RAD·kit loader. A record changes state only through
/// <see cref="ModuleRecordState.TransitionTo"/>; the allowed changes are <see cref="ModuleStateTransitions"/> (TASK-302).
/// </summary>
public enum ModuleState
{
    /// <summary>Module directory and module.huml found during scan; not yet loaded.</summary>
    Discovered,

    /// <summary>Shadow copy created; assembly being loaded into ModuleLoadContext.</summary>
    Loading,

    /// <summary>Assembly loaded, IRadKitModule.OnLoad() completed successfully. Module is operational.</summary>
    Active,

    /// <summary>Unload initiated; waiting for ALC GC collection.</summary>
    Unloading,

    /// <summary>ALC fully collected and unloaded. Module is no longer in memory.</summary>
    Unloaded,

    /// <summary>
    /// Intentionally disabled by user action. Skipped during ReloadAll until explicitly re-enabled.
    /// Persisted across Revit sessions via DisabledModulesStore.
    /// </summary>
    Disabled,

    /// <summary>
    /// An unrecoverable error occurred during module.huml parsing, assembly load, or OnLoad().
    /// See ModuleRecordState.ErrorMessage and ModuleRecordState.Error for details.
    /// </summary>
    Error
}
