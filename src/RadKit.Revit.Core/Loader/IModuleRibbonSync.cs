using RadKit.Revit.Core.Ribbon;

namespace RadKit.Revit.Core.Loader;

/// <summary>
/// Seam over the ribbon side of the module lifecycle (TASK-161, N-06).
/// </summary>
/// <remarks>
/// <see cref="ModuleLoader"/>'s reload, update, disable and enable paths reach the ribbon only
/// through this interface, so the whole lifecycle (including the RolledBack and StagedForRestart
/// update outcomes) runs headless with a fake. The default <see cref="RibbonBuilderModuleSync"/>
/// wraps the <see cref="RibbonBuilder"/> statics, whose bodies need a running Revit (the
/// win-error-126 wall, see <c>.claude/rules/loader.md</c>). <see cref="CommandRegistry"/> stays
/// outside the seam: it is Revit-free and the loader tests rely on the real registry.
/// </remarks>
internal interface IModuleRibbonSync
{
    /// <summary>Hides the module's panels before it is unloaded or disabled.</summary>
    void HidePanels(ModuleRecordState record);

    /// <summary>
    /// Syncs the module's ribbon with its current manifest after a reload, an update or rollback, an enable or a retry
    /// (TASK-192): diffed against what was built for it, so hidden, shown, restored and built as needed, with every
    /// proxy re-registered. Call it only once the module is Active; until then its panels keep what they were built
    /// from, which the next sync diffs against.
    /// </summary>
    RibbonSyncReport SyncRibbon(ModuleRecordState record, object revitApplication);
}

/// <summary>
/// Production <see cref="IModuleRibbonSync"/>: the <see cref="RibbonBuilder"/> calls the loader made
/// inline before TASK-161, unchanged. Keep it field-free so constructing a <see cref="ModuleLoader"/>
/// stays headless-safe.
/// </summary>
internal sealed class RibbonBuilderModuleSync : IModuleRibbonSync
{
    /// <inheritdoc/>
    public void HidePanels(ModuleRecordState record) => RibbonBuilder.HideModulePanels(record);

    /// <inheritdoc/>
    public RibbonSyncReport SyncRibbon(ModuleRecordState record, object revitApplication)
        => RibbonBuilder.SyncModuleButtons(record, revitApplication);
}
