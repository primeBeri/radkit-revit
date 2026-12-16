using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Serilog;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// Opens one of RAD·kit's folders in Explorer (Links › Open Modules Folder, Open Logs Folder). A folder that is not set or
/// does not exist is reported, not opened (<see cref="FolderOpenCheck"/>). Each subclass carries its own
/// <c>[Transaction]</c>, as every command Revit binds directly does.
/// </summary>
public abstract class OpenFolderCommand : IExternalCommand
{
    /// <summary>The folder's name for the user: Modules or Logs.</summary>
    protected abstract string Label { get; }

    /// <summary>The folder, from Core's configuration; null before Core has started.</summary>
    protected abstract string? Folder { get; }

    /// <inheritdoc/>
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var folder = Folder;
        if (FolderOpenCheck.Problem(Label, folder, Directory.Exists) is { } problem)
        {
            Log.Warning("Folders: {Label} folder not opened: {Problem}", Label, problem);
            message = problem;
            return Result.Failed;
        }

        try
        {
            // UseShellExecute: the two-argument Process.Start fails silently without it on .NET (G-01). The Process
            // returned, when there is one, is only released: Explorer may hand the window to its running instance.
            Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = $"\"{folder}\"", UseShellExecute = true })?.Dispose();
            Log.Information("Folders: opened {Folder}", folder);
            return Result.Succeeded;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            Log.Warning(ex, "Folders: could not open {Folder}", folder);
            message = $"RAD·kit could not open {folder}: {ex.Message}";
            return Result.Failed;
        }
    }
}
