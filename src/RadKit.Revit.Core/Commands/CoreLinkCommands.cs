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
/// subclass naming its <see cref="CoreLinks"/> URL. The URLs are Core's own constants, so no scheme check is needed, unlike
/// a module's resource link (<see cref="ResourceLinkCommand"/>).
/// </summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public abstract class CoreLinkCommand : IExternalCommand
{
    /// <summary>The page this item opens.</summary>
    protected abstract string Url { get; }

    /// <inheritdoc/>
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        try
        {
            // UseShellExecute: without it .NET does not hand a URL to the default browser (G-01).
            Process.Start(new ProcessStartInfo(Url) { UseShellExecute = true });
            Log.Information("Links: opened {Url}", Url);
            return Result.Succeeded;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            Log.Warning(ex, "Links: could not open {Url}", Url);
            message = $"RAD·kit could not open {Url}: {ex.Message}";
            return Result.Failed;
        }
    }
}

/// <summary>Links › RAD·kit Repo.</summary>
public sealed class RepositoryLinkCommand : CoreLinkCommand
{
    protected override string Url => CoreLinks.Repository;
}

/// <summary>Links › RAD·kit Help Documentation.</summary>
public sealed class HelpDocumentationLinkCommand : CoreLinkCommand
{
    protected override string Url => CoreLinks.HelpDocumentation;
}

/// <summary>Links › RAD·kit Developer Documentation.</summary>
public sealed class DeveloperDocumentationLinkCommand : CoreLinkCommand
{
    protected override string Url => CoreLinks.DeveloperDocumentation;
}

/// <summary>Links › Report Bugs.</summary>
public sealed class ReportBugsLinkCommand : CoreLinkCommand
{
    protected override string Url => CoreLinks.ReportBugs;
}

/// <summary>Links › About HUML.</summary>
public sealed class HumlLinkCommand : CoreLinkCommand
{
    protected override string Url => CoreLinks.Huml;
}
