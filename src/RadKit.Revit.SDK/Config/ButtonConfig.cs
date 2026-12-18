using System.Collections.Generic;

namespace RadKit.Revit.SDK.Config;

/// <summary>
/// Union model for all button types in a module's ribbon panel.
/// A single class covers push, pulldown, resource-link, split, and stacked buttons.
/// Use <see cref="Type"/> to determine which fields apply:
/// <list type="bullet">
///   <item><see cref="ButtonType.Push"/> — <see cref="Command"/> required.</item>
///   <item><see cref="ButtonType.Pulldown"/> — <see cref="Items"/> populated.</item>
///   <item><see cref="ButtonType.ResourceLink"/> — <see cref="Url"/> required; no module C# code needed.</item>
///   <item><see cref="ButtonType.SplitButton"/> — <see cref="Items"/> populated (≥1); primary face is the last-clicked item.</item>
///   <item><see cref="ButtonType.Stack"/> — <see cref="Stacked"/> populated (2 or 3 children).</item>
///   <item><see cref="ButtonType.Slideout"/> — a marker only; all other fields ignored.</item>
///   <item><see cref="ButtonType.Separator"/> — all other fields ignored.</item>
/// </list>
/// </summary>
public class ButtonConfig
{
    /// <summary>
    /// Button type discriminator.
    /// <para><b>Failure mode: hard-fail (deliberate).</b> Structural discriminator
    /// that determines which other fields apply and how the button renders; there is no safe default
    /// to guess (a "push" button silently becoming a "pulldown" would be actively misleading). An
    /// unrecognised value throws <c>HumlDeserializeException</c> during manifest deserialization and
    /// aborts the whole module's load — the fix for this field is an actionable error message (see
    /// <c>ModuleLoader.LoadModule</c>'s Step-1 catch), not a silent default.</para>
    /// </summary>
    public ButtonType Type { get; set; }

    /// <summary>
    /// Programmatic name (used as Revit ribbon button name). Must be unique within the panel.
    /// It shares one namespace with the panel's stacked children and dropdown items.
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
    /// Fully-qualified command class name. Applies to <see cref="ButtonType.Push"/> only.
    /// <para><b>Failure mode: soft-fail-the-element.</b> Missing-when-required is non-fatal — enforced
    /// by <see cref="RadKit.Revit.SDK.ModuleManifest.ValidateRibbon"/>, which logs a warning per bad
    /// button rather than aborting the module (one malformed button must not take the rest down).</para>
    /// </summary>
    public string? Command { get; set; }

    /// <summary>
    /// Short tooltip text shown on hover.
    /// <para><b>Failure mode: n/a (cosmetic string).</b></para>
    /// </summary>
    public string? Tooltip { get; set; }

    /// <summary>
    /// Extended tooltip text (multi-line). Shown in the expanded tooltip balloon.
    /// <para><b>Failure mode: n/a (cosmetic string).</b></para>
    /// </summary>
    public string? TooltipLong { get; set; }

    /// <summary>
    /// Icon name (maps to a file in the module's <c>icons/</c> directory).
    /// <para><b>Failure mode: n/a (cosmetic string).</b> With no icon, or a missing icon file, the button shows the
    /// RAD·kit mark (<c>RadKit.Revit.Core.Icons.IconResolver</c>); a missing file is logged. Not a
    /// deserialization concern.</para>
    /// </summary>
    public string? Icon { get; set; }

    /// <summary>
    /// URL to open on click. Applies to <see cref="ButtonType.ResourceLink"/> only.
    /// <para><b>Failure mode: soft-fail-the-element (same as <see cref="Command"/>).</b> Enforced by
    /// <see cref="RadKit.Revit.SDK.ModuleManifest.ValidateRibbon"/>.</para>
    /// </summary>
    public string? Url { get; set; }

    /// <summary>
    /// Optional help URL wired to Revit's built-in tooltip help link (the "?" / F1 affordance
    /// on the expanded tooltip). HUML key: <c>help-url</c>. Must be an absolute <c>http</c>/<c>https</c>
    /// URL (unlike <see cref="Url"/>, which also permits <c>file:</c>). Ignored when null/blank.
    /// <para><b>Failure mode: soft-fail-the-element.</b> An invalid URL is a non-fatal warning from
    /// <see cref="RadKit.Revit.SDK.ModuleManifest.ValidateRibbon"/>; the button still loads, just
    /// without the help link.</para>
    /// </summary>
    public string? HelpUrl { get; set; }

    /// <summary>
    /// Availability preset controlling when this button is enabled in the Revit UI.
    /// Applies to <see cref="ButtonType.Push"/> and <see cref="ButtonType.ResourceLink"/> buttons.
    /// Supported values: <c>"always"</c>, <c>"document-open"</c> (default), <c>"active-view"</c>,
    /// <c>"selection"</c>, <c>"no-document"</c>. Omitting this field is equivalent to
    /// <c>"document-open"</c>.
    /// <para><b>Failure mode: soft-fail (established precedent).</b> Plain <c>string?</c>, parsed
    /// later by <c>AvailabilityPresetParser.TryParse</c> (<c>RadKit.Revit.Core.Commands</c>) — an
    /// unrecognised preset logs a warning and falls back to <c>"document-open"</c>; the button still
    /// works.</para>
    /// </summary>
    public string? Availability { get; set; }

    /// <summary>
    /// Optional per-button highlight badge override. <c>null</c> (omitted) means "inherit the
    /// module-level <see cref="RadKit.Revit.SDK.ModuleManifest.Highlight"/>"; an explicit value —
    /// including <see cref="ModuleHighlightMode.None"/> — overrides the module default for this
    /// button only. HUML key: <c>highlight</c>. Applies to <see cref="ButtonType.Push"/>/
    /// <see cref="ButtonType.ResourceLink"/> buttons, top-level or nested in a <see cref="ButtonType.Stack"/>.
    /// <para><b>Failure mode: soft-fail.</b> An unrecognised value logs a warning and
    /// falls back to <see cref="ModuleHighlightMode.None"/> via the shared
    /// <c>LenientEnumConverterFactory</c> (nullable auto-unwrap) — this is indistinguishable from an
    /// explicit <c>"none"</c>, so it suppresses this button's own badge rather than inheriting the
    /// module default.</para>
    /// </summary>
    public ModuleHighlightMode? Highlight { get; set; }

    /// <summary>
    /// Optional per-command output presentation (TASK-394). <c>null</c> (omitted) inherits the module-level
    /// <see cref="RadKit.Revit.SDK.ModuleManifest.Output"/>. HUML key: <c>output</c>. Applies to
    /// <see cref="ButtonType.Push"/> buttons, top-level or stacked; a dropdown item sets its own on
    /// <see cref="PulldownItem.Output"/>.
    /// <para><b>Failure mode: soft-fail.</b> An unrecognised value logs a warning and reads as absent, so the button
    /// inherits the module's value.</para>
    /// </summary>
    public OutputPresentation? Output { get; set; }

    /// <summary>
    /// Nested items for pulldown and split buttons. Applies to <see cref="ButtonType.Pulldown"/>
    /// and <see cref="ButtonType.SplitButton"/> only; either needs at least one, or
    /// <see cref="RadKit.Revit.SDK.ModuleManifest.ValidateRibbon"/> warns.
    /// </summary>
    public List<PulldownItem> Items { get; set; } = new();

    /// <summary>
    /// Stacked children for a <see cref="ButtonType.Stack"/> button (2 or 3 entries). Each is a
    /// full <see cref="ButtonConfig"/> so a stacked row may itself be a push, resource-link,
    /// pulldown, or split button. HUML key: <c>stacked</c>. Ignored for non-stack types.
    /// </summary>
    public List<ButtonConfig> Stacked { get; set; } = new();
}
