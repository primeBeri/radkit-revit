using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RadKit.Revit.Core.Config;

namespace RadKit.Revit.Core.Diagnostics;

/// <summary>
/// Replaces each configured update source's location in text Copy Diagnostics quotes (TASK-328): a path source's folder,
/// as configured and expanded, and a GitHub source's repository, which may be private. The report leaves the machine;
/// the log and the Updates window keep the full text, which the admin here needs to fix the source.
/// </summary>
internal sealed class SourceRedaction
{
    private readonly Regex? _pattern;
    private readonly Dictionary<string, string> _labels;

    private SourceRedaction(Dictionary<string, string> labels)
    {
        _labels = labels;
        // One pass, longest first: a location inside another is matched as the longer, and a label is never searched.
        _pattern = labels.Count == 0 ? null : new Regex(
            string.Join("|", labels.Keys.OrderByDescending(key => key.Length).Select(Regex.Escape)),
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    /// <summary>The redaction for <paramref name="sources"/>; none when config.huml did not load.</summary>
    public static SourceRedaction For(IEnumerable<UpdateSourceConfig>? sources)
    {
        var labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var source in sources ?? [])
        {
            if (source is null)
                continue;
            // Not the source's name when it has none: an unnamed source is named by its location in the log.
            var label = $"[{source.Type} source {(string.IsNullOrWhiteSpace(source.Name) ? "(unnamed)" : $"'{source.Name}'")}]";
            IEnumerable<string?> values = source.IsGitHubRepo ? [source.Repo]
                : source.IsPath ? [source.Location, Environment.ExpandEnvironmentVariables(source.Location ?? string.Empty)]
                : [];
            foreach (var value in values)
            {
                var trimmed = value?.Trim().TrimEnd('\\', '/');
                if (!string.IsNullOrEmpty(trimmed))
                    labels.TryAdd(trimmed, label);
            }
        }
        return new SourceRedaction(labels);
    }

    /// <summary><paramref name="text"/> with each source's location replaced by its label.</summary>
    public string Apply(string text) =>
        _pattern is null ? text : _pattern.Replace(text, match => _labels[match.Value]);
}
