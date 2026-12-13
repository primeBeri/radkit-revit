using System.Diagnostics;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.UI;
using Nice3point.Revit.Toolkit.External;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// Opens the configured Logs directory in Windows Explorer.
/// Satisfies LINK-02: quick-link to logs folder from Core ribbon.
/// </summary>
[Transaction(TransactionMode.Manual)]
public class OpenLogsFolderCommand : ExternalCommand
{
    public override void Execute()
    {
        var dir = App.Current?.Config.LogDirectory;

        if (!string.IsNullOrWhiteSpace(dir))
        {
            // UseShellExecute = true is mandatory on .NET 8.
            // The two-argument Process.Start overload silently fails because
            // .NET 8 defaults UseShellExecute to false (G-01).
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"\"{dir}\"",
                UseShellExecute = true
            });
        }

        Result = Autodesk.Revit.UI.Result.Succeeded;
    }
}
