using Autodesk.Revit.Attributes;
using Autodesk.Revit.UI;
using Nice3point.Revit.Toolkit.External;

namespace RadKit.Revit.Core.Commands;

/// <summary>The ribbon's Modules › Update all (TASK-349): <see cref="UpdateModulesFlow"/> with every installable row checked.</summary>
[Transaction(TransactionMode.Manual)]
public class UpdateModulesCommand : ExternalCommand
{
    public override void Execute()
    {
        Result = App.Current is { } app
            ? UpdateModulesFlow.Run(app, Application)
            : Autodesk.Revit.UI.Result.Failed;
    }
}
