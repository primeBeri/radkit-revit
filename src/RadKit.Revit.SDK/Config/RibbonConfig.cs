using System.Collections.Generic;

namespace RadKit.Revit.SDK.Config;

/// <summary>
/// Top-level ribbon configuration for a module. Maps to one entry in the <c>ribbon:</c> list in <c>module.huml</c>.
/// A module can declare multiple ribbon tabs; each entry in the list is one tab.
/// </summary>
public class RibbonConfig
{
    /// <summary>
    /// Ribbon tab name (e.g., <c>RAD·kit Architecture</c>).
    /// Multiple modules can declare the same tab name — Core merges their panels into one shared tab.
    /// <para><b>Failure mode: hard-fail at validation.</b> Cannot fail deserialization, but a blank
    /// value fails <see cref="RadKit.Revit.SDK.ModuleManifest.Validate"/> and the module lands in
    /// Error: Revit cannot create a tab with a blank name (TASK-145).</para>
    /// </summary>
    public string Tab { get; set; } = string.Empty;

    /// <summary>
    /// Panels to add to this tab. Ordered left-to-right by <see cref="PanelConfig.Order"/> weight.
    /// <para><b>Failure mode: n/a (structural).</b></para>
    /// </summary>
    public List<PanelConfig> Panels { get; set; } = new();
}

/// <summary>
/// Configuration for a single ribbon panel. Each panel belongs to exactly one module (decision-016):
/// if another module already owns a panel of this name in the tab, this one is skipped with a Warning
/// naming both modules. Panel names must be unique within a tab.
/// </summary>
public class PanelConfig
{
    /// <summary>
    /// Panel display name. Must be unique within the tab.
    /// <para><b>Failure mode: hard-fail at validation when blank</b> (see
    /// <see cref="RadKit.Revit.SDK.ModuleManifest.Validate"/>, TASK-145). Uniqueness is a Revit
    /// ribbon-registration concern, not validated here.</para>
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Panel ordering weight within its tab. Lower = further left.
    /// Ties are broken by alphabetical panel name.
    /// <para><b>Failure mode: hard-fail-but-implausible (not converted).</b> A non-integer HUML value
    /// throws and aborts the module's load like any other native scalar type mismatch; an absent
    /// field defaults to <c>0</c> uneventfully. Not worth a converter — a non-numeric <c>order:</c>
    /// is a HUML authoring error, not a realistic typo class (unlike an enum member name).</para>
    /// </summary>
    public int Order { get; set; }

    /// <summary>
    /// Buttons displayed in this panel.
    /// <para><b>Failure mode: n/a (structural).</b> Individual bad buttons are non-fatal — see
    /// <see cref="RadKit.Revit.SDK.ModuleManifest.ValidateRibbon"/>.</para>
    /// </summary>
    public List<ButtonConfig> Buttons { get; set; } = new();
}
