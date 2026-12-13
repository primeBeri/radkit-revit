using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RadKit.Revit.SDK;

namespace BetaModule;

/// <summary>
/// Demonstration of RadKitCommandBase: opens the BetaModule window and writes
/// attribution headers to the Output pane via the injected IOutputChannel.
/// </summary>
public class BetaWindowCommand : RadKitCommandBase
{
    /// <inheritdoc/>
    protected override Result Run(ExternalCommandData data)
    {
        Output.WriteHeader("Beta — Show Window");
        Output.WriteLine("Opening BetaModule window…");
        Log.Info("BetaWindowCommand invoked");

        BetaModuleEntry.ShowWindow();

        return Result.Succeeded;
    }
}
