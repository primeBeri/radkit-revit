using System;
using System.IO;
using Autodesk.Revit.UI;
using RadKit.Revit.Core.Loader;

namespace RadKit.Revit.Core.Ribbon;

/// <summary>
/// The per-build values every button-construction helper needs (TASK-077, QC-08). Derived once
/// per panel instead of threaded as 5–6 loose parameters through
/// <c>BuildButton</c>/<c>CreateButtonData</c>/<c>BuildExhaustedPlaceholder</c>/<c>FinishButton</c>/
/// <c>BuildStack</c>/<c>BuildPulldownItem</c>. Adding a new per-build value means touching only
/// this record and <see cref="For"/> — helper signatures stay put.
/// </summary>
internal readonly record struct ButtonBuildContext(
    string PanelName,
    Guid ModuleGuid,
    string AssemblyPath,
    bool IsDark,
    string ModuleIconDir,
    ModuleRibbonState RibbonState,
    SDK.Config.OutputPresentation? ModuleOutput = null)
{
    /// <summary>
    /// Derives the context for one panel of <paramref name="record"/>'s ribbon — the same
    /// derivations <c>BuildButton</c> previously performed per button (theme cannot change
    /// mid-build on the UI thread, so once per panel is equivalent).
    /// </summary>
    public static ButtonBuildContext For(ModuleRecordState record, string panelName, string assemblyPath) =>
        new(
            panelName,
            record.Manifest!.Guid,
            assemblyPath,
            UIThemeManager.CurrentTheme == UITheme.Dark,
            Path.Combine(record.DirectoryPath, "icons"),
            ModuleRibbonRegistry.GetOrCreate(record),
            record.Manifest.Output);
}
