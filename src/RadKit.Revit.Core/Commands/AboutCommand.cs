using System;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.UI;
using Nice3point.Revit.Toolkit.External;
using RadKit.Revit.Core.Diagnostics;
using RadKit.Revit.Core.Updates;
using RadKit.Revit.Core.Versioning;
using Serilog;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// Handles the "About" ribbon button: the Core, Revit and .NET versions, the loaded and failed module counts, a staged
/// Core update waiting for the restart (TASK-159), and Copy Diagnostics (TASK-039), which copies a support report to the
/// clipboard and saves it in the logs folder.
/// </summary>
[Transaction(TransactionMode.Manual)]
public class AboutCommand : ExternalCommand
{
    public override void Execute()
    {
        var app = App.Current;
        var revit = $"{Application.Application.SubVersionNumber} (build {Application.Application.VersionBuild})";
        var loaded = app?.ModuleLoader.LoadedCount ?? 0;
        var failed = app?.ModuleLoader.FailedCount ?? 0;
        var staged = StagedCoreText.Line(UpdateStaging.DefaultRootFor(app?.RunningRevitYear), CoreVersionInfo.Current);

        var about = new TaskDialog("RAD\u00B7kit")
        {
            MainInstruction = $"RAD\u00B7kit {CoreVersionInfo.Current}",
            MainContent = $"Revit {revit}\n.NET {Environment.Version}\n\n{loaded} modules loaded, {failed} failed." +
                          (staged is null ? string.Empty : $"\n\n{staged}"),
            CommonButtons = TaskDialogCommonButtons.Close,
        };
        if (app is not null)
            about.AddCommandLink(TaskDialogCommandLinkId.CommandLink1, "Copy Diagnostics",
                "Copies a support report (versions, modules, recent errors, folders) to the clipboard and saves it in the logs folder.");

        if (about.Show() == TaskDialogResult.CommandLink1 && app is not null)
            TaskDialog.Show("RAD\u00B7kit", CopyDiagnostics(app, revit));

        Result = Autodesk.Revit.UI.Result.Succeeded;
    }

    /// <summary>Collects, saves and copies the report; returns what happened, for the user. Never throws.</summary>
    private static string CopyDiagnostics(App app, string revitVersion)
    {
        string report;
        try
        {
            report = DiagnosticsReport.Format(app.CollectDiagnostics(revitVersion));
        }
        catch (Exception ex) // each section is guarded; this is the backstop, so the command never throws (AC#5)
        {
            Log.Error(ex, "The diagnostics report could not be made");
            return $"The diagnostics report could not be made ({ex.Message}). The log has the details.";
        }

        string? savedTo = null, saveProblem = null, copyProblem = null;
        try
        {
            savedTo = DiagnosticsReport.Save(report, app.DiagnosticsDirectory, app.RunningRevitYear, DateTimeOffset.Now);
            Log.Information("Diagnostics report saved to {Path}", savedTo);
        }
        catch (Exception ex)
        {
            saveProblem = ex.Message;
            Log.Warning(ex, "The diagnostics report could not be saved in the logs folder");
        }

        try
        {
            System.Windows.Clipboard.SetText(report);
        }
        catch (Exception ex) // the clipboard is held by another application, typically (COMException)
        {
            copyProblem = ex.Message;
            Log.Warning(ex, "The diagnostics report could not be copied to the clipboard");
        }

        return DiagnosticsReport.Outcome(savedTo, saveProblem, copyProblem);
    }
}
