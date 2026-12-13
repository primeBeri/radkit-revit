namespace RadKit.Revit.Core.Loader;

/// <summary>
/// The module lifecycle's allowed state changes (TASK-302). <see cref="ModuleRecordState.TransitionTo"/> applies it to every
/// change; a refused one is logged and leaves the state as it was. Pinned pair by pair in <c>ModuleStateTransitionsTests</c>,
/// and the headless suite fails on any real path that makes a refused change, even one a loader catch-all swallows
/// (<c>RefusedTransitionGuard</c>, <c>RefusedTransitionCheck</c>).
/// </summary>
internal static class ModuleStateTransitions
{
    public static bool IsAllowed(ModuleState from, ModuleState to) => to switch
    {
        // A load starts from a fresh scan, after an unload, a retry from Error (TASK-105) or Enable.
        ModuleState.Loading => from is ModuleState.Discovered or ModuleState.Unloaded or ModuleState.Error
            or ModuleState.Disabled,
        ModuleState.Active => from == ModuleState.Loading,
        ModuleState.Unloading => from == ModuleState.Active,
        ModuleState.Unloaded => from == ModuleState.Unloading,
        // A failure can happen at any step, and a second one replaces the first one's reason.
        ModuleState.Error => true,
        // Disabled at the start-up scan, by the user once stopped, or kept stopped when a Remove is refused.
        ModuleState.Disabled => from is ModuleState.Discovered or ModuleState.Loading or ModuleState.Unloaded
            or ModuleState.Error or ModuleState.Disabled,
        // The state a record is created in, never returned to.
        _ => false,
    };
}
