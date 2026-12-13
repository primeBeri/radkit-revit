namespace RadKit.Revit.Core.Output;

/// <summary>
/// Immutable model for a single Output-pane entry.
/// Produced by <see cref="CoreOutputChannel"/> and consumed by <see cref="UI.OutputWindow"/>.
/// </summary>
/// <param name="ModuleId">
/// ID of the module that emitted this entry (e.g. <c>acme.roomsync</c>).
/// Empty string for Core framework writes.
/// </param>
/// <param name="CommandName">
/// Human-readable name of the command that emitted this entry.
/// Empty string for non-command writes or <see cref="OutputEntryKind.Separator"/> entries.
/// </param>
/// <param name="Text">
/// The display text.  Empty for <see cref="OutputEntryKind.Separator"/>.
/// </param>
/// <param name="Kind">How the entry should be rendered in the Output pane.</param>
internal sealed record OutputEntry(
    string ModuleId,
    string CommandName,
    string Text,
    OutputEntryKind Kind)
{
    /// <summary>
    /// Raw <c>ElementId.Value</c> for <see cref="OutputEntryKind.ElementLink"/> entries;
    /// <see langword="null"/> for every other kind. Stored as a plain <see cref="long"/> rather
    /// than an <c>ElementId</c>/<c>Element</c> so the buffered output history never retains a
    /// Revit object reference (which would be invalid after the document closes).
    /// </summary>
    public long? ElementIdValue { get; init; }
}
