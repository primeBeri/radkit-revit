using System;
using System.ComponentModel;
using System.Diagnostics;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RadKit.Revit.Core.Ribbon;
using Serilog;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// A Links menu item (TASK-349): opens its page in the default browser. Revit needs a class per button, so each link is a
/// subclass; its URL is the one <see cref="CorePanelLayout"/> gives its item, where <c>CorePanelLayoutTests</c> pins it.
/// The URLs are Core's own constants, so no scheme check is needed, unlike a module's resource link
/// (<see cref="ResourceLinkCommand"/>). Each subclass carries its own <see cref="TransactionAttribute"/>, as every
/// command Revit binds directly does.
/// </summary>
public abstract class CoreLinkCommand : IExternalCommand
{
    /// <inheritdoc/>
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var command = GetType().FullName!;
        var url = CorePanelLayout.UrlFor(command);
        if (url is null)
        {
            Log.Error("Links: {Command} has no page in Core's panel layout", command);
            message = "RAD·kit: this link has no page.";
            return Result.Failed;
        }

        try
        {
            // UseShellExecute: without it .NET does not hand a URL to the default browser (G-01). The shell hands the URL
            // off, so the Process returned, when there is one, is only released.
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose();
            Log.Information("Links: opened {Url}", url);
            return Result.Succeeded;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            Log.Warning(ex, "Links: could not open {Url}", url);
            message = $"RAD·kit could not open {url}: {ex.Message}";
            return Result.Failed;
        }
    }
}

/// <summary>Links › RAD·kit Repo.</summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public sealed class RepositoryLinkCommand : CoreLinkCommand;

/// <summary>Links › RAD·kit Help Documentation.</summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public sealed class HelpDocumentationLinkCommand : CoreLinkCommand;

/// <summary>Links › RAD·kit Developer Documentation.</summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public sealed class DeveloperDocumentationLinkCommand : CoreLinkCommand;

/// <summary>Links › Report Bugs.</summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public sealed class ReportBugsLinkCommand : CoreLinkCommand;

/// <summary>Links › About HUML.</summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public sealed class HumlLinkCommand : CoreLinkCommand;
