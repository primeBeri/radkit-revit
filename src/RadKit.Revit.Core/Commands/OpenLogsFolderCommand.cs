using Autodesk.Revit.Attributes;

namespace RadKit.Revit.Core.Commands;

/// <summary>Links › Open Logs Folder: the configured Logs directory in Explorer (LINK-02).</summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public sealed class OpenLogsFolderCommand : OpenFolderCommand
{
    /// <inheritdoc/>
    protected override string Label => "Logs";

    /// <inheritdoc/>
    protected override string? Folder => App.Current?.Config.LogDirectory;
}
