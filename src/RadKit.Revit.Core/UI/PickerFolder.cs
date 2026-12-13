using System.IO;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// The start folder RAD·kit's file and folder pickers pass to Windows (TASK-087). The Windows dialogs throw for some
/// unusable folders, such as an offline share or a malformed path, so a folder is passed only when it is a full path
/// that exists; otherwise Windows chooses. A module that remembers the last folder can then pass it back safely.
/// An offline share stalls <see cref="Directory.Exists"/> for the network timeout, as it would stall the dialog; keep
/// the check on the UI thread, before the dialog, rather than racing it.
/// </summary>
internal static class PickerFolder
{
    /// <summary><paramref name="path"/> when it is a fully qualified path to an existing folder; otherwise null.</summary>
    internal static string? Usable(string? path)
        => !string.IsNullOrWhiteSpace(path)
           && Path.IsPathFullyQualified(path)
           && Directory.Exists(path)
            ? path
            : null;
}
