using System;
using System.Globalization;

namespace RadKit.Revit.Core.Output;

/// <summary>
/// Pure text formatters for the per-command output block header and footer (TASK-17).
/// Revit-free so they are unit-testable headless (unlike <see cref="CoreOutputChannel"/>,
/// which references the Revit API and cannot load without <c>RevitAPI.dll</c>).
/// </summary>
internal static class OutputBlockText
{
    private const string TimestampFormat = "yyyy-MM-dd HH:mm:ss.fff";

    /// <summary>Builds the block header (command title, attribution, millisecond start timestamp).</summary>
    public static string StartHeader(string moduleId, string commandName, string title, DateTimeOffset startedAt)
        => $"{title} — [{moduleId}] [{commandName}] — started "
         + startedAt.ToString(TimestampFormat, CultureInfo.InvariantCulture);

    /// <summary>Builds the block footer (attribution, outcome phrase, end timestamp, duration in seconds).</summary>
    public static string EndFooter(string moduleId, string commandName, string outcome, DateTimeOffset endedAt, TimeSpan duration)
        => $"[{moduleId}] [{commandName}] — Command {outcome} "
         + endedAt.ToString(TimestampFormat, CultureInfo.InvariantCulture)
         + " (Duration " + duration.TotalSeconds.ToString("F2", CultureInfo.InvariantCulture) + "s)";

    /// <summary>
    /// Builds the per-block truncation marker shown when a command's entry count exceeds the
    /// soft cap (TASK-29). <paramref name="n"/> is <see cref="OutputCommandBlock.TruncatedCount"/>.
    /// </summary>
    public static string TruncationMarker(int n) => $"…{n} entries truncated";

    /// <summary>
    /// The notice for a block that dropped entries: counted once the block has ended, and while it is open a notice
    /// without a count, which would go stale as the command keeps writing (TASK-200).
    /// </summary>
    public static string TruncationNotice(OutputCommandBlock block)
        => block.IsOpen ? $"…further entries are not kept (limit {block.EntryCap})" : TruncationMarker(block.TruncatedCount);
}
