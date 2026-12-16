using Autodesk.Revit.Attributes;

namespace RadKit.Revit.Core.Commands;

/// <summary>Links › Open Modules Folder: the configured Modules directory in Explorer (LINK-01).</summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public sealed class OpenModulesFolderCommand : OpenFolderCommand
{
    /// <inheritdoc/>
    protected override string Label => "Modules";

    /// <inheritdoc/>
    protected override string? Folder => App.Current?.Config.ModulesDirectory;
}
