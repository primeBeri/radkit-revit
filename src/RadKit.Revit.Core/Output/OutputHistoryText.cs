using System;
using System.Globalization;
using System.Text;

namespace RadKit.Revit.Core.Output;

/// <summary>
/// Plain-text serialiser for the output history (TASK-32), used by the Output pane's Save all /
/// Save current actions. Revit-free + WPF-free (it walks only POCO <see cref="OutputCommandBlock"/>/
/// <see cref="OutputEntry"/> and composes <see cref="OutputBlockText"/>), so it is unit-testable headless.
/// </summary>
/// <remarks>
/// The attribution + inline-composition rules are shared with the WPF renderer
/// (<see cref="UI.OutputPane.RenderEntryInto"/>) via <see cref="OutputLineLayout"/> (TASK-53) — this
/// class only translates each neutral <see cref="OutputSegment"/> into text. Deliberate, Save-only
/// divergences from the on-screen rendering (and from Copy): blocks are emitted <b>oldest-first</b>,
/// a <see cref="OutputEntryKind.Separator"/> renders as a visible rule string, and an
/// <see cref="OutputEntryKind.ElementLink"/> appends <c>(id: N)</c> so a dead text transcript stays
/// traceable. <c>OutputHistoryTextTests</c> pins these.
/// </remarks>
internal static class OutputHistoryText
{
    /// <summary>A visible horizontal rule for separators and between-block dividers in the text file.</summary>
    private const string Rule = "────────────────────────────────────────";

    /// <summary>Serialises a single command block: start header, body, truncation marker, and (if closed) footer.</summary>
    public static string Block(OutputCommandBlock block)
    {
        var sb = new StringBuilder();
        AppendBlock(sb, block);
        return sb.ToString();
    }

    /// <summary>Serialises every retained block oldest-first, separated by a blank line + rule + blank line.</summary>
    public static string All(OutputHistory history)
    {
        var sb = new StringBuilder();
        var blocks = history.Blocks; // oldest-first
        for (var i = 0; i < blocks.Count; i++)
        {
            if (i > 0)
                sb.Append('\n').Append(Rule).Append('\n').Append('\n');
            AppendBlock(sb, blocks[i]);
        }
        return sb.ToString();
    }

    private static void AppendBlock(StringBuilder sb, OutputCommandBlock block)
    {
        sb.Append(OutputBlockText.StartHeader(block.ModuleId, block.CommandName, block.Title, block.StartedAt))
          .Append('\n');

        var atLineStart = true;
        foreach (var entry in block.Entries)
            atLineStart = AppendEntry(sb, entry, atLineStart);

        // Terminate a still-open inline line (a trailing Write with no closing WriteLine).
        if (!atLineStart)
            sb.Append('\n');

        if (block.TruncatedCount > 0)
            sb.Append(OutputBlockText.TruncationMarker(block.TruncatedCount)).Append('\n');

        if (!block.IsOpen && !block.IsAdHoc) // an ad hoc block has no outcome, so no footer (TASK-186)
        {
            // End time is reconstructed from start + elapsed (the live end time is not retained),
            // matching OutputPane.RenderBlockInto.
            var elapsed = block.Elapsed ?? TimeSpan.Zero;
            sb.Append(OutputBlockText.EndFooter(
                  block.ModuleId, block.CommandName, block.Outcome ?? string.Empty,
                  block.StartedAt + elapsed, elapsed))
              .Append('\n');
        }
    }

    /// <summary>
    /// Appends one entry as text; returns the new "at line start" state for inline composition.
    /// The attribution + composition decisions come from the shared <see cref="OutputLineLayout"/>;
    /// this method only renders the resulting <see cref="OutputSegment"/> into the
    /// <see cref="StringBuilder"/> (with the Save-only divergences: rule text for separators and
    /// <c>(id: N)</c> on element links).
    /// </summary>
    private static bool AppendEntry(StringBuilder sb, OutputEntry entry, bool atLineStart)
    {
        var seg = OutputLineLayout.Resolve(entry, atLineStart, out var nextAtLineStart);
        switch (seg.Kind)
        {
            case OutputSegmentKind.None:
                break;

            case OutputSegmentKind.Header:
                if (seg.ClosesOpenLineFirst) sb.Append('\n');
                sb.Append("── ").Append(seg.Text).Append(" ──").Append('\n');
                break;

            case OutputSegmentKind.Separator:
                if (seg.ClosesOpenLineFirst) sb.Append('\n');
                sb.Append(Rule).Append('\n');
                break;

            case OutputSegmentKind.Error:
                if (seg.ClosesOpenLineFirst) sb.Append('\n');
                sb.Append(seg.Text).Append('\n');
                break;

            case OutputSegmentKind.ElementLink:
                if (seg.ClosesOpenLineFirst) sb.Append('\n');
                sb.Append(seg.Prefix).Append(seg.Text);
                if (seg.ElementId is { } id)
                    sb.Append(" (id: ").Append(id.ToString(CultureInfo.InvariantCulture)).Append(')');
                sb.Append('\n');
                break;

            default: // Text (a Line or Inline write)
                sb.Append(seg.Prefix).Append(seg.Text);
                if (seg.EndsLine) sb.Append('\n');
                break;
        }
        return nextAtLineStart;
    }
}
