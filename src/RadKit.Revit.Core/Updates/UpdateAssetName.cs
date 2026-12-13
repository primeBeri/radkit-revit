using System;
using System.IO;
using RadKit.Revit.Core.Versioning;

namespace RadKit.Revit.Core.Updates;

/// <summary>
/// Parser for the committed update-asset naming rule <c>{id}-{version}-revit{year}.zip</c>
/// (UP-01, docs/decisions/2026-07-05-update-sources-model.md). Parsing anchors from the right:
/// strip <c>.zip</c>, strip <c>-revit{yyyy}</c>, then the version starts at the right-most hyphen
/// whose following text starts with a digit and parses as a <see cref="SemVersion"/>. So an id may hold
/// hyphens (<c>my-tool-2-1.0.0</c>), and a prerelease tag may hold dots (<c>foo-1.2.0-beta.1</c>) but not
/// a hyphen before a digit: <c>foo-1.0.0-rc-1</c> reads as id <c>foo-1.0.0-rc</c>, version <c>1</c> (TASK-248).
/// The rule is frozen for 1.x (compatibility.md), so RadKitPack's RADKIT009 refuses such a version instead.
/// Names that don't parse are the caller's to skip with a warning.
/// Keep Revit-free (headless-tested in <c>UpdateAssetNameTests</c>).
/// </summary>
internal static class UpdateAssetName
{
    private const string ZipExtension = ".zip";
    private const string RevitToken = "-revit";

    /// <summary>
    /// The line a source logs for <see cref="IsUnrecognisedZip"/>, at Information (the level users' logs
    /// keep) and from its module listing only, which a check calls once (TASK-169). Braces are doubled
    /// because this is a Serilog template.
    /// </summary>
    public const string UnrecognisedZipMessage =
        "Update source {Source}: ignoring {Asset}: its name matches neither {{id}}-{{version}}-revit{{year}}.zip " +
        "(a module) nor RADkit.bundle-{{version}}.zip (RAD·kit)";

    /// <summary>
    /// True for a <c>.zip</c> that parses under neither asset rule: not a module asset, not a
    /// <see cref="CoreBundleAssetName"/>. Every other kind of file (checksums, sidecars) is expected.
    /// </summary>
    public static bool IsUnrecognisedZip(string assetName)
        => Path.GetFileName(assetName.Trim()).EndsWith(ZipExtension, StringComparison.OrdinalIgnoreCase)
           && !TryParse(assetName, out _, out _, out _)
           && !CoreBundleAssetName.TryParse(assetName, out _);

    public static bool TryParse(string assetName, out string id, out SemVersion? version, out int revitYear)
    {
        id = string.Empty;
        version = null;
        revitYear = 0;

        if (string.IsNullOrWhiteSpace(assetName))
            return false;

        var name = Path.GetFileName(assetName.Trim());
        if (!name.EndsWith(ZipExtension, StringComparison.OrdinalIgnoreCase))
            return false;
        var stem = name[..^ZipExtension.Length];

        var revitIdx = stem.LastIndexOf(RevitToken, StringComparison.OrdinalIgnoreCase);
        if (revitIdx <= 0)
            return false;
        var yearPart = stem[(revitIdx + RevitToken.Length)..];
        if (yearPart.Length != 4 || !int.TryParse(yearPart, out revitYear))
            return false;

        var head = stem[..revitIdx];

        // Right-most hyphen whose suffix is a valid SemVer wins: hyphenated ids (e.g. "my-tool") parse, and a
        // prerelease tag is safe without a hyphen before a digit (RADKIT009 mirrors this rule at pack time).
        for (var i = head.LastIndexOf('-'); i > 0; i = head.LastIndexOf('-', i - 1))
        {
            var candidate = head[(i + 1)..];
            if (candidate.Length == 0 || !char.IsAsciiDigit(candidate[0]))
                continue;
            if (SemVersion.TryParse(candidate, out version))
            {
                id = head[..i];
                return true;
            }
        }

        revitYear = 0;
        return false;
    }
}
