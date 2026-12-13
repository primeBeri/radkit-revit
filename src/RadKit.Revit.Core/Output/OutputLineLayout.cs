namespace RadKit.Revit.Core.Output;

/// <summary>
/// The neutral classification of one <see cref="OutputEntry"/> after the attribution +
/// inline-composition rules have been applied. Both the WPF renderer
/// (<see cref="UI.OutputPane"/>) and the plain-text serialiser (<see cref="OutputHistoryText"/>)
/// translate a <see cref="OutputSegmentKind"/> into their own medium.
/// </summary>
internal enum OutputSegmentKind
{
    /// <summary>An accented header line (<c>── text ──</c>).</summary>
    Header,
    /// <summary>A horizontal rule.</summary>
    Separator,
    /// <summary>A verbatim, self-headed error traceback block (no attribution prefix).</summary>
    Error,
    /// <summary>A clickable element link carrying a raw <see cref="OutputEntry.ElementIdValue"/>.</summary>
    ElementLink,
    /// <summary>Plain body text (a <c>Line</c> or <c>Inline</c> write).</summary>
    Text,
    /// <summary>A reserved/skipped entry (<c>CommandStart</c>/<c>CommandEnd</c>) — render nothing.</summary>
    None,
}

/// <summary>
/// A medium-neutral description of how one <see cref="OutputEntry"/> lays out, given the current
/// "at line start" cursor state. Produced by <see cref="OutputLineLayout.Resolve"/>.
/// </summary>
/// <param name="Kind">What sort of segment this is, so the consumer picks the right styling.</param>
/// <param name="Prefix">
/// The <c>[ModuleId] [CommandName] </c> attribution to emit before <see cref="Text"/>, or an empty
/// string when none applies (both fields empty, or this segment continues an already-prefixed line).
/// </param>
/// <param name="Text">The content text (raw — the consumer adds any framing such as <c>── ──</c>).</param>
/// <param name="ElementId">The raw element id for <see cref="OutputSegmentKind.ElementLink"/>; otherwise null.</param>
/// <param name="ContinuesOpenLine">
/// <see langword="true"/> when this segment appends to the currently-open inline line (no fresh
/// paragraph / no prefix). Only ever true for <see cref="OutputSegmentKind.Text"/>.
/// </param>
/// <param name="ClosesOpenLineFirst">
/// <see langword="true"/> when an open inline line precedes a stand-alone segment and must be
/// terminated first. The text consumer emits a newline; the WPF consumer ignores it (its paragraphs
/// are self-closing).
/// </param>
/// <param name="EndsLine"><see langword="true"/> when a line break follows this segment.</param>
internal readonly record struct OutputSegment(
    OutputSegmentKind Kind,
    string Prefix,
    string Text,
    long? ElementId,
    bool ContinuesOpenLine,
    bool ClosesOpenLineFirst,
    bool EndsLine);

/// <summary>
/// The single source of truth for the Output attribution + inline-composition state machine, shared
/// by the WPF renderer (<see cref="UI.OutputPane.RenderEntryInto"/>) and the text serialiser
/// (<see cref="OutputHistoryText"/>) — TASK-53. Previously the two hand-maintained twin copies of this
/// logic, pinned only by <c>OutputHistoryTextTests</c>; centralising it removes that divergence risk
/// and makes the rules (which were WPF-only before) headless-testable via <c>OutputLineLayoutTests</c>.
/// Revit-free + WPF-free POCO logic, so it stays headless-loadable (do not let any
/// <c>Autodesk.Revit.*</c> / <c>System.Windows.*</c> type in here — see <c>.claude/rules/testing.md</c>).
/// </summary>
internal static class OutputLineLayout
{
    /// <summary>
    /// The <c>[ModuleId] [CommandName] </c> attribution prefix, or an empty string when both fields
    /// are empty (matches the former <c>AppendAttributionRun</c> / <c>AppendPrefix</c> twins).
    /// </summary>
    public static string Prefix(string moduleId, string commandName)
        => string.IsNullOrEmpty(moduleId) && string.IsNullOrEmpty(commandName)
            ? string.Empty
            : $"[{moduleId}] [{commandName}] ";

    /// <summary>
    /// Maps one <paramref name="entry"/> plus the current <paramref name="atLineStart"/> cursor state
    /// to a neutral <see cref="OutputSegment"/>, reporting the next cursor state via
    /// <paramref name="nextAtLineStart"/>. Stand-alone kinds (header / separator / error / element
    /// link) always reset to line start; <c>Inline</c> leaves the line open; <c>Line</c> closes it.
    /// </summary>
    public static OutputSegment Resolve(OutputEntry entry, bool atLineStart, out bool nextAtLineStart)
    {
        switch (entry.Kind)
        {
            case OutputEntryKind.Header:
                nextAtLineStart = true;
                return new(OutputSegmentKind.Header, string.Empty, entry.Text, null,
                    ContinuesOpenLine: false, ClosesOpenLineFirst: !atLineStart, EndsLine: true);

            case OutputEntryKind.Separator:
                nextAtLineStart = true;
                return new(OutputSegmentKind.Separator, string.Empty, string.Empty, null,
                    ContinuesOpenLine: false, ClosesOpenLineFirst: !atLineStart, EndsLine: true);

            case OutputEntryKind.Error:
                // Already multi-line and self-headed ("[ERROR] mod · cmd") — no attribution prefix.
                nextAtLineStart = true;
                return new(OutputSegmentKind.Error, string.Empty, entry.Text, null,
                    ContinuesOpenLine: false, ClosesOpenLineFirst: !atLineStart, EndsLine: true);

            case OutputEntryKind.ElementLink:
                nextAtLineStart = true;
                return new(OutputSegmentKind.ElementLink,
                    Prefix(entry.ModuleId, entry.CommandName), entry.Text, entry.ElementIdValue,
                    ContinuesOpenLine: false, ClosesOpenLineFirst: !atLineStart, EndsLine: true);

            case OutputEntryKind.Inline:
                // No trailing break — the next Line/Inline composes onto this same line.
                nextAtLineStart = false;
                return new(OutputSegmentKind.Text,
                    atLineStart ? Prefix(entry.ModuleId, entry.CommandName) : string.Empty,
                    entry.Text, null,
                    ContinuesOpenLine: !atLineStart, ClosesOpenLineFirst: false, EndsLine: false);

            case OutputEntryKind.CommandStart:
            case OutputEntryKind.CommandEnd:
                // Reserved/unused — header and footer come from block metadata, not entries.
                nextAtLineStart = atLineStart;
                return new(OutputSegmentKind.None, string.Empty, string.Empty, null,
                    ContinuesOpenLine: false, ClosesOpenLineFirst: false, EndsLine: false);

            default: // Line
                nextAtLineStart = true;
                return new(OutputSegmentKind.Text,
                    atLineStart ? Prefix(entry.ModuleId, entry.CommandName) : string.Empty,
                    entry.Text, null,
                    ContinuesOpenLine: !atLineStart, ClosesOpenLineFirst: false, EndsLine: true);
        }
    }
}
