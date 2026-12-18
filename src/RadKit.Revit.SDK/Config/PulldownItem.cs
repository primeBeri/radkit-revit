namespace RadKit.Revit.SDK.Config;

/// <summary>
/// Represents a nested item inside a pulldown button declared in <c>module.huml</c>.
/// Use <see cref="Type"/> to determine which fields apply:
/// <list type="bullet">
///   <item><see cref="ButtonType.ResourceLink"/> — <see cref="Url"/> is required; no <see cref="Command"/>.</item>
///   <item><see cref="ButtonType.Push"/> — <see cref="Command"/> is required; no <see cref="Url"/>.</item>
///   <item><see cref="ButtonType.Separator"/> — all other fields are ignored.</item>
/// </list>
/// </summary>
public class PulldownItem
{
    /// <summary>
    /// Item type discriminator.
    /// <para><b>Failure mode: hard-fail (deliberate, same rationale as
    /// <see cref="ButtonConfig.Type"/>).</b> Structural discriminator; no safe default. An
    /// unrecognised value throws and aborts the whole module's load — fixed via an actionable
    /// error message, not a silent default.</para>
    /// </summary>
    public ButtonType Type { get; set; }

    /// <summary>
    /// Programmatic name (used as Revit ribbon button name). Must be unique within the <b>panel</b>, not only the
    /// pulldown: it shares one namespace with the panel's buttons, stacked children and other dropdown items.
    /// <para><b>Failure mode: hard-fail at validation on a duplicate</b> (<see cref="RadKit.Revit.SDK.ModuleManifest.Validate"/>):
    /// two leaves with one name would share a command slot. Blank names are not checked for uniqueness.</para>
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Display text shown on the button face.
    /// <para><b>Failure mode: n/a (cosmetic string).</b></para>
    /// </summary>
    public string? Text { get; set; }

    /// <summary>
    /// URL to open on click. Applies to <see cref="ButtonType.ResourceLink"/> items only.
    /// <para><b>Failure mode: soft-fail-the-element.</b> Missing-when-required is a non-fatal warning
    /// from <see cref="RadKit.Revit.SDK.ModuleManifest.ValidateRibbon"/>.</para>
    /// </summary>
    public string? Url { get; set; }

    /// <summary>
    /// Icon name (maps to a file in the module's <c>icons/</c> directory).
    /// <para><b>Failure mode: n/a (cosmetic string).</b></para>
    /// </summary>
    public string? Icon { get; set; }

    /// <summary>
    /// Fully-qualified command class name. Applies to <see cref="ButtonType.Push"/> items only.
    /// <para><b>Failure mode: soft-fail-the-element (same as <see cref="Url"/>).</b></para>
    /// </summary>
    public string? Command { get; set; }

    /// <summary>
    /// Short tooltip text shown on hover.
    /// <para><b>Failure mode: n/a (cosmetic string).</b></para>
    /// </summary>
    public string? Tooltip { get; set; }

    /// <summary>
    /// Optional help URL wired to Revit's built-in tooltip help link. HUML key: <c>help-url</c>.
    /// Must be an absolute <c>http</c>/<c>https</c> URL. Ignored when null/blank.
    /// <para><b>Failure mode: soft-fail-the-element.</b> Non-fatal warning from
    /// <see cref="RadKit.Revit.SDK.ModuleManifest.ValidateRibbon"/>.</para>
    /// </summary>
    public string? HelpUrl { get; set; }

    /// <summary>
    /// Availability preset controlling when this item is enabled in the Revit UI.
    /// Applies to <see cref="ButtonType.Push"/> and <see cref="ButtonType.ResourceLink"/> items.
    /// Supported values: <c>"always"</c>, <c>"document-open"</c> (default), <c>"active-view"</c>,
    /// <c>"selection"</c>, <c>"no-document"</c>. Omitting this field is equivalent to
    /// <c>"document-open"</c>.
    /// <para><b>Failure mode: soft-fail (established precedent).</b> Plain <c>string?</c>, parsed
    /// later by <c>AvailabilityPresetParser.TryParse</c> (<c>RadKit.Revit.Core.Commands</c>) — an
    /// unrecognised preset logs a warning and falls back to <c>"document-open"</c>.</para>
    /// </summary>
    public string? Availability { get; set; }

    /// <summary>
    /// Optional per-item highlight badge override. <c>null</c> (omitted) means "inherit the
    /// module-level <see cref="RadKit.Revit.SDK.ModuleManifest.Highlight"/>"; an explicit value —
    /// including <see cref="ModuleHighlightMode.None"/> — overrides the module default for this
    /// dropdown item only. HUML key: <c>highlight</c>.
    /// <para><b>Failure mode: soft-fail (same behaviour as
    /// <see cref="ButtonConfig.Highlight"/>).</b> An unrecognised value warns and falls back to
    /// <see cref="ModuleHighlightMode.None"/> — indistinguishable from an explicit <c>"none"</c>.</para>
    /// </summary>
    public ModuleHighlightMode? Highlight { get; set; }

    /// <summary>
    /// Optional per-command output presentation for a <see cref="ButtonType.Push"/> item (TASK-394). <c>null</c>
    /// (omitted) inherits the module-level <see cref="RadKit.Revit.SDK.ModuleManifest.Output"/>, not the pulldown's.
    /// HUML key: <c>output</c>.
    /// <para><b>Failure mode: soft-fail (same as <see cref="ButtonConfig.Output"/>).</b></para>
    /// </summary>
    public OutputPresentation? Output { get; set; }
}
