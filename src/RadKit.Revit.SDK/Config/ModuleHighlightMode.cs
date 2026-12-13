namespace RadKit.Revit.SDK.Config;

/// <summary>
/// Module-level visual highlight applied to all of the module's top-level ribbon buttons.
/// Surfaces the AdWindows "New" / "Updated" badge to flag recently added or changed tools.
/// HUML field: <c>highlight: new</c> (kebab-case, maps via <c>HumlNamingPolicy.KebabCase</c>).
/// </summary>
public enum ModuleHighlightMode
{
    /// <summary>No badge (default).</summary>
    None,

    /// <summary>"New" badge — flags a recently added module/tool.</summary>
    New,

    /// <summary>
    /// "Updated" badge — flags a recently changed module/tool. HUML value <c>"updated"</c>
    /// (renamed from <c>"update-available"</c> in RV1-B to match the badge's semantics and
    /// Autodesk's own <c>HighlightMode.Updated</c> member; the old value now soft-fails with
    /// the TASK-060 warning).
    /// </summary>
    Updated
}
