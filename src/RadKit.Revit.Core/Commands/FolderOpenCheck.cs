using System;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// Whether Open Modules Folder or Open Logs Folder can open its folder (TASK-360). Revit-free, so it is tested headless.
/// It must run before Explorer starts: <c>explorer.exe</c> given a missing path does not fail, it opens a default folder,
/// so the user would see the wrong folder and no message.
/// </summary>
internal static class FolderOpenCheck
{
    /// <summary>The message to show instead of opening the folder, or null when it can be opened.</summary>
    /// <param name="label">The folder's name for the user: Modules or Logs.</param>
    /// <param name="path">The folder, from Core's configuration.</param>
    /// <param name="exists">Whether a folder exists (<c>Directory.Exists</c> in Revit).</param>
    public static string? Problem(string label, string? path, Func<string, bool> exists)
    {
        if (string.IsNullOrWhiteSpace(path))
            return $"RAD·kit has no {label} folder set. It is set in config.huml.";
        return exists(path) ? null : $"The {label} folder does not exist: {path}";
    }
}
