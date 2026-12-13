namespace RadKit.Revit.Core.Commands;

/// <summary>
/// Declarative preset controlling when a RAD·kit ribbon button is enabled.
/// Declared via the <c>availability:</c> field in <c>module.huml</c>; evaluated at runtime by
/// <see cref="CommandAvailabilityProxy.IsCommandAvailable"/>.
/// </summary>
internal enum AvailabilityPreset
{
    /// <summary>
    /// Always enabled regardless of document state. Must be declared explicitly via
    /// <c>availability: "always"</c> — omitting the field defaults to <see cref="DocumentOpen"/>.
    /// </summary>
    Always,

    /// <summary>
    /// Enabled only when at least one document is open in the current session.
    /// This is the default when the <c>availability</c> field is absent from <c>module.huml</c>.
    /// </summary>
    DocumentOpen,

    /// <summary>Enabled only when there is an active graphical view in the active document.</summary>
    ActiveView,

    /// <summary>Enabled only when one or more elements are selected in the active document.</summary>
    Selection,

    /// <summary>Enabled only when no document is open (rare — for application-level tools).</summary>
    NoDocument,
}

/// <summary>
/// Parses HUML <c>availability:</c> string values into <see cref="AvailabilityPreset"/> values.
/// </summary>
internal static class AvailabilityPresetParser
{
    /// <summary>
    /// Maps a HUML <c>availability:</c> string to an <see cref="AvailabilityPreset"/>.
    /// </summary>
    /// <param name="value">The raw string from <c>module.huml</c>, or <see langword="null"/>.</param>
    /// <param name="preset">The resolved preset; always set, even on failure.</param>
    /// <returns>
    /// <see langword="true"/> if <paramref name="value"/> is null, empty, <c>"always"</c>, or a known
    /// preset name. Returns <see langword="false"/> — and sets <paramref name="preset"/> to
    /// <see cref="AvailabilityPreset.DocumentOpen"/> — when a non-null, non-empty, unknown value is
    /// supplied, so the caller can log a warning about the typo while the button still behaves sensibly.
    /// </returns>
    internal static bool TryParse(string? value, out AvailabilityPreset preset)
    {
        preset = value switch
        {
            null or "" => AvailabilityPreset.DocumentOpen,   // default: commands need a document
            "always" => AvailabilityPreset.Always,
            "document-open" => AvailabilityPreset.DocumentOpen,
            "active-view" => AvailabilityPreset.ActiveView,
            "selection" => AvailabilityPreset.Selection,
            "no-document" => AvailabilityPreset.NoDocument,
            _ => AvailabilityPreset.DocumentOpen,   // unknown → safe default + warning
        };

        // Return false only for a non-null, non-empty string that did not match a known preset.
        return value is null or "" or "always" or "document-open" or "active-view" or "selection" or "no-document";
    }
}
