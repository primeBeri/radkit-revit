using Autodesk.Revit.Attributes;
using Nice3point.Revit.Toolkit.External;
using RadKit.Revit.Core.UI;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// Handles the "Output / Log" ribbon button.
/// Opens the floating Output &amp; Log viewer, or activates the existing instance.
/// </summary>
[Transaction(TransactionMode.Manual)]
public class ShowOutputWindowCommand : ExternalCommand
{
    public override void Execute()
    {
        OutputWindow.ShowOrActivate();
        Result = Autodesk.Revit.UI.Result.Succeeded;
    }
}
