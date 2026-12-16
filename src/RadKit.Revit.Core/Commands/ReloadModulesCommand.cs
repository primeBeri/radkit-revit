using Autodesk.Revit.Attributes;
using Autodesk.Revit.UI;
using Nice3point.Revit.Toolkit.External;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// The ribbon's Modules › Reload all (TASK-349): <see cref="ReloadAllFlow"/>, which Module Management's Reload all runs too.
/// </summary>
[Transaction(TransactionMode.Manual)]
public class ReloadModulesCommand : ExternalCommand
{
    public override void Execute()
    {
        // No App.IsOperationInProgress check: Revit runs external commands one at a time, and Update Modules and Module
        // Management hold their modal windows inside their own command, so neither can be mid-run while this executes.
        // Only the dev watcher's idling reload is asynchronous, and it defers on the flag (TASK-160 AC#6).
        Result = App.Current is { } app
            ? ReloadAllFlow.Run(app, Application)
            : Autodesk.Revit.UI.Result.Failed;
    }
}
