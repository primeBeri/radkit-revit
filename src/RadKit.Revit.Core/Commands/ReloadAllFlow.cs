using Autodesk.Revit.UI;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// Reload all: the ribbon's Modules › Reload all (TASK-349) and Module Management's Reload all (TASK-346). Asks the user to save first,
/// then unloads every module, rescans the modules folder and loads them again. Shows a dialog only when a module failed;
/// silent on full success.
/// </summary>
internal static class ReloadAllFlow
{
    public const string Title = "Reload Modules";

    public static Result Run(App app, UIApplication uiapp)
    {
        // Pre-reload confirmation dialog (LOCKED: exact wording from UI-SPEC)
        var confirm = new TaskDialog(Title);
        confirm.MainContent =
            "Save and synchronise your model before reloading modules. " +
            "This operation may cause instability or Revit to become unresponsive. Proceed?";
        confirm.AddCommandLink(TaskDialogCommandLinkId.CommandLink1, "Reload Modules");
        confirm.AddCommandLink(TaskDialogCommandLinkId.CommandLink2, "Cancel");
        confirm.DefaultButton = TaskDialogResult.CommandLink2;
        if (confirm.Show() != TaskDialogResult.CommandLink1)
            return Result.Cancelled;

        app.LastUiApplication = uiapp;
        var reports = app.ModuleLoader.ReloadAll(app.Config.ModulesDirectory, uiapp);

        // ONE coalesced non-modal advisory for the whole batch (TASK-106): silent when everything applied cleanly.
        Ribbon.RibbonSyncNotice.Publish(reports);

        // Post-reload: a dialog ONLY when a module failed (locked decision).
        var failed = app.ModuleLoader.FailedCount;
        if (failed > 0)
        {
            TaskDialog.Show("Reload Complete",
                $"Reload complete: {app.ModuleLoader.LoadedCount} modules loaded, {failed} failed. Check the log for details.");
        }
        return Result.Succeeded;
    }
}
