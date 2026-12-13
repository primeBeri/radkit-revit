using Autodesk.Revit.Attributes;
using Autodesk.Revit.UI;
using Nice3point.Revit.Toolkit.External;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// Handles the "Reload Modules" ribbon button.
/// Shows pre-reload confirmation. On Proceed: unloads all modules, re-scans, reloads.
/// Shows post-reload failure dialog only if any module failed.
/// Silent on full success \u2014 no dialog when all modules reload cleanly.
/// </summary>
[Transaction(TransactionMode.Manual)]
public class ReloadModulesCommand : ExternalCommand
{
    public override void Execute()
    {
        // Pre-reload confirmation dialog (LOCKED \u2014 exact wording from UI-SPEC)
        var confirm = new TaskDialog("Reload Modules");
        confirm.MainContent =
            "Save and synchronise your model before reloading modules. " +
            "This operation may cause instability or Revit to become unresponsive. Proceed?";
        confirm.AddCommandLink(TaskDialogCommandLinkId.CommandLink1, "Reload Modules");
        confirm.AddCommandLink(TaskDialogCommandLinkId.CommandLink2, "Cancel");
        confirm.DefaultButton = TaskDialogResult.CommandLink2;

        var confirmResult = confirm.Show();
        if (confirmResult != TaskDialogResult.CommandLink1)
        {
            Result = Autodesk.Revit.UI.Result.Cancelled;
            return;
        }

        // Run reload
        var app = App.Current;
        if (app is null)
        {
            Result = Autodesk.Revit.UI.Result.Failed;
            return;
        }

        // No App.IsOperationInProgress check: Revit runs external commands one at a time, and Update Modules and Module
        // Management hold their modal windows inside their own command, so neither can be mid-run while this executes.
        // Only the dev watcher's idling reload is asynchronous, and it defers on the flag (TASK-160 AC#6).
        app.LastUiApplication = Application;
        var reports = app.ModuleLoader.ReloadAll(app.Config.ModulesDirectory, Application);

        // ONE coalesced non-modal advisory for the whole batch (TASK-106) — silent when
        // everything applied cleanly.
        Ribbon.RibbonSyncNotice.Publish(reports);

        // Post-reload: show dialog ONLY if there were failures (locked decision)
        var failed = app.ModuleLoader.FailedCount;
        var loaded = app.ModuleLoader.LoadedCount;

        if (failed > 0)
        {
            TaskDialog.Show("Reload Complete",
                $"Reload complete: {loaded} modules loaded, {failed} failed. Check the log for details.");
        }
        // Silent on full success \u2014 no dialog

        Result = Autodesk.Revit.UI.Result.Succeeded;
    }
}
