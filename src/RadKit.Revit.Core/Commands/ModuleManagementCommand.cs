using Autodesk.Revit.Attributes;
using Autodesk.Revit.UI;
using Nice3point.Revit.Toolkit.External;
using RadKit.Revit.Core.UI;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// Handles the ribbon's Modules button: the split button's face, and the first item of its menu (TASK-349).
/// Opens the <see cref="ModuleManagementDialog"/> modally with Revit as the owner window.
/// </summary>
[Transaction(TransactionMode.Manual)]
public class ModuleManagementCommand : ExternalCommand
{
    public override void Execute()
    {
        var app = App.Current;
        if (app is null)
        {
            Result = Autodesk.Revit.UI.Result.Failed;
            return;
        }

        app.LastUiApplication = Application;

        var dialog = new ModuleManagementDialog(Application);

        // Revit's frame as owner, so the dialog stays in front of Revit and is minimised/restored with it.
        RevitWindowOwner.Apply(dialog, Application);

        // ShowDialog() keeps execution on the Revit API thread for the full dialog lifetime
        // (G-09). Using Show() would require ExternalEvent for lifecycle callbacks and
        // introduces concurrency risk — do NOT change to Show().
        DialogChrome.ShowModal(dialog);

        Result = Autodesk.Revit.UI.Result.Succeeded;
    }
}
