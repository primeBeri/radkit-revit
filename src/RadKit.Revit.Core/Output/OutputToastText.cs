using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RadKit.Revit.Core.Output;

/// <summary>
/// A toast's text (TASK-394): the block's lines as the Output window composes them (<see cref="OutputLineLayout"/>),
/// without the attribution prefix, and the hint under the first. Revit-free and WPF-free, so it is headless-tested.
/// </summary>
internal static class OutputToastText
{
    /// <summary>The block's non-blank lines, in order: inline writes joined to the line they open.</summary>
    public static IReadOnlyList<string> Lines(OutputCommandBlock block)
    {
        var lines = new List<string>();
        var open = new StringBuilder(); // a line of many inline writes stays linear
        var atLineStart = true;

        void Flush()
        {
            lines.AddRange(open.ToString().Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0));
            open.Clear();
        }

        foreach (var entry in block.Entries)
        {
            var segment = OutputLineLayout.Resolve(entry, atLineStart, out atLineStart);
            if (segment.Kind is OutputSegmentKind.None)
                continue;
            if (segment.ClosesOpenLineFirst)
                Flush();
            if (segment.Kind is not OutputSegmentKind.Separator)
                open.Append(segment.Text);
            if (segment.EndsLine)
                Flush();
        }
        Flush();
        return lines;
    }

    /// <summary>"and N more lines · Click to open Output", for a block of <paramref name="lines"/> lines.</summary>
    public static string Hint(int lines)
    {
        var more = lines - 1;
        return more <= 0 ? "Click to open Output" : $"and {more} more line{(more == 1 ? "" : "s")} · Click to open Output";
    }
}
