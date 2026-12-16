using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using RadKit.Revit.Core.Versioning;

namespace RadKit.Revit.Core.Updates;

/// <summary>
/// A downloadable Core release bundle surfaced by an <see cref="IModuleSource"/> (UP-06).
/// The bundle contains every supported year's payload under <c>Contents/{year}/</c>; the stager
/// extracts only the running year's.
/// </summary>
internal sealed record CoreBundleEntry
{
    public required SemVersion Version { get; init; }
    public required string AssetRef { get; init; }
    /// <summary>Attribution label of the source that surfaced this bundle: for display only, as two sources may share it.</summary>
    public required string SourceName { get; init; }
    public string? Notes { get; init; }

    /// <summary>
    /// The Revit years whose <c>Contents/{year}/</c> payload the bundle carries, read from the zip where the source can
    /// without downloading it (a <c>path</c> source), or from the years marker beside it in its GitHub release (TASK-321);
    /// null when not known (a release with no marker, or a zip that cannot be read). The
    /// check leaves out a bundle known not to carry the running year (TASK-245); one of unknown years is offered, and a
    /// staging refusal for a missing payload is remembered (<see cref="CoreUpdateHistory.RecordUnsupported"/>).
    /// </summary>
    public IReadOnlyCollection<int>? RevitYears { get; init; }

    /// <summary>
    /// The source that listed this bundle, set by <see cref="UpdateCatalogue.CheckAsync"/>; downloads go through it
    /// (<see cref="UpdateDownloads"/>, TASK-237). Null for a bundle no check listed.
    /// </summary>
    public IModuleSource? Source { get; init; }
}

/// <summary>
/// Parser for the Core release artefact name <c>RADkit.bundle-{version}.zip</c>
/// (the existing pack-bundle.ps1 output — see .claude/rules/build.md §bundle and the UP-01
/// design note §2). Deliberately DISJOINT from <see cref="UpdateAssetName"/>: a bundle never
/// parses as a module asset and vice versa. Revit-free (headless-tested).
/// </summary>
internal static class CoreBundleAssetName
{
    // A file under Contents/{year}/, at the root or under one leading folder: pack-bundle.ps1 zips the .bundle folder
    // itself ("RADkit.bundle/Contents/{year}/…"; S6 smoke finding, 2026-07-05). A folder entry (ending in /) is not one.
    private static readonly Regex PayloadEntry = new(@"^(?:[^/]*/)?Contents/([0-9]{4})/(.*[^/])$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// A bundle entry's payload year and its path below <c>Contents/{year}/</c>; false for any other entry. The one rule
    /// for the stager (<see cref="CoreUpdateStager.StageFromBundleZip(Stream, string, int, SemVersion, SemVersion, Version?)"/>)
    /// and <see cref="ReadYears"/>, so a bundle is offered for exactly the years it can be staged for (TASK-245).
    /// </summary>
    public static bool TryGetPayloadEntry(string entryFullName, out int year, out string relative)
    {
        var match = PayloadEntry.Match(entryFullName.Replace('\\', '/'));
        if (!match.Success)
        {
            (year, relative) = (0, string.Empty);
            return false;
        }
        year = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        relative = match.Groups[2].Value;
        return true;
    }

    /// <summary>
    /// The years of the bundle at <paramref name="zipPath"/> (TASK-245): its central directory only, never the payload.
    /// Null when it cannot be read: not a zip (its staging refuses it anyway), or locked, gone or denied, for one zip
    /// never fails the source's whole listing. Unknown years leave the bundle offered; the stager decides.
    /// </summary>
    public static IReadOnlyCollection<int>? ReadYears(string zipPath)
    {
        try
        {
            using var archive = ZipFile.OpenRead(zipPath);
            var years = new SortedSet<int>();
            foreach (var entry in archive.Entries)
                if (TryGetPayloadEntry(entry.FullName, out var year, out _))
                    years.Add(year);
            return years.ToArray();
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            Serilog.Log.Debug(ex, "Could not read the Revit years of the Core bundle {Bundle}; treating them as unknown", zipPath);
            return null;
        }
    }

    private const string Prefix = "RADkit.bundle-";
    private const string ZipExtension = ".zip";
    private const string YearsToken = "-revit";
    private const string YearsExtension = ".years";

    /// <summary>
    /// The name of the years marker published beside a bundle (TASK-321): <c>RADkit.bundle-{version}-revit{y1}-{y2}….years</c>,
    /// years ascending. The years are in the name, so a GitHub check reads them from the release listing it already
    /// fetched, with no request. Older Cores pass over it: it is no <c>.zip</c>.
    /// </summary>
    public static string YearsMarkerName(SemVersion version, IEnumerable<int> years)
        => $"{Prefix}{version}{YearsToken}{string.Join('-', years.Order())}{YearsExtension}";

    /// <summary>Parses a <see cref="YearsMarkerName"/>; false for any other name, or one with no year or a year that is
    /// not four digits.</summary>
    public static bool TryParseYearsMarker(string assetName, out SemVersion? version, out IReadOnlyCollection<int>? years)
    {
        (version, years) = (null, null);
        if (string.IsNullOrWhiteSpace(assetName))
            return false;
        var name = Path.GetFileName(assetName.Trim());
        if (!name.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) ||
            !name.EndsWith(YearsExtension, StringComparison.OrdinalIgnoreCase))
            return false;

        var body = name[Prefix.Length..^YearsExtension.Length];
        var token = body.LastIndexOf(YearsToken, StringComparison.OrdinalIgnoreCase);
        if (token <= 0 || !SemVersion.TryParse(body[..token], out var parsed))
            return false;
        var parsedYears = new SortedSet<int>();
        foreach (var part in body[(token + YearsToken.Length)..].Split('-'))
        {
            if (part.Length != 4 || !part.All(char.IsAsciiDigit))
                return false;
            parsedYears.Add(int.Parse(part, CultureInfo.InvariantCulture));
        }
        (version, years) = (parsed, parsedYears.ToArray());
        return true;
    }

    public static bool TryParse(string assetName, out SemVersion? version)
    {
        version = null;
        if (string.IsNullOrWhiteSpace(assetName))
            return false;

        var name = Path.GetFileName(assetName.Trim());
        if (!name.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) ||
            !name.EndsWith(ZipExtension, StringComparison.OrdinalIgnoreCase))
            return false;

        var versionPart = name[Prefix.Length..^ZipExtension.Length];
        return SemVersion.TryParse(versionPart, out version);
    }
}
