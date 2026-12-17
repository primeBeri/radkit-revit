using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RadKit.Revit.Core.Versioning;

namespace RadKit.Revit.Core.Updates;

/// <summary>
/// A catalogue entry whose download was refused here as another module (TASK-289): the zip's module.huml declared
/// <paramref name="Declared"/> where the installed module of <paramref name="Id"/> is <paramref name="Installed"/>.
/// </summary>
/// <param name="AssetRef">The entry's <see cref="ModuleCatalogueEntry.AssetRef"/>: the download URL or file path, which
/// names this one asset, as a source's name may not.</param>
internal sealed record RefusedModuleEntry(Guid Installed, Guid Declared, string Id, SemVersion Version, string AssetRef);

/// <summary>
/// The entries Update Modules refused as another module (TASK-289), so a check stops offering them: a GitHub entry
/// carries no GUID, so the conflict shows only after the download, and left in, the entry is offered at every check and
/// hides another source's genuine, lower entry (<see cref="CatalogueFilter.Partition"/> drops it before the highest
/// version per id is chosen). A record applies only while the installed module of its id is the one it was refused
/// for. The file is the year's staging root's <see cref="FileName"/>, one tab-separated line per entry; deleting it
/// makes every entry offered again. Not a <c>*.journal</c>, which the reconciler sweeps. Revit-free; headless-tested
/// in <c>RefusedModuleEntriesTests</c>.
/// </summary>
internal static class RefusedModuleEntries
{
    /// <summary>The record's file in the year's staging root.</summary>
    public const string FileName = "module.refused-entries";

    /// <summary>The newest entries kept: the record cannot grow without bound.</summary>
    public const int Kept = 100;

    /// <summary>
    /// The recorded entries, oldest first. A line that does not read is skipped; with no file, or one that cannot be
    /// read, there are none: the check then offers what it would have, and the download is refused again.
    /// </summary>
    public static IReadOnlyList<RefusedModuleEntry> Read(string stagingRoot)
    {
        try
        {
            return ReadOrThrow(stagingRoot);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Array.Empty<RefusedModuleEntry>();
        }
    }

    // A missing file is no records; a file that cannot be read throws, so Record never replaces what it could not read.
    private static List<RefusedModuleEntry> ReadOrThrow(string stagingRoot)
    {
        var entries = new List<RefusedModuleEntry>();
        var path = Path.Combine(stagingRoot, FileName);
        if (!File.Exists(path))
            return entries;
        foreach (var line in File.ReadAllLines(path))
        {
            var fields = line.Split('\t');
            if (fields.Length == 5
                && Guid.TryParse(fields[0], out var installed)
                && Guid.TryParse(fields[1], out var declared)
                && fields[2].Length > 0
                && SemVersion.TryParse(fields[3], out var version)
                && fields[4].Length > 0)
                entries.Add(new RefusedModuleEntry(installed, declared, fields[2], version!, fields[4]));
        }
        return entries;
    }

    /// <summary>
    /// Adds <paramref name="entry"/>, replacing an earlier record of its asset, and keeps the newest <see cref="Kept"/>.
    /// The caller holds the staging lock and decides what a failed read or write costs: a file that cannot be read
    /// throws, rather than being replaced by this one record. A crash mid-write can truncate the file; the entries lost
    /// are refused again at their next download.
    /// </summary>
    public static void Record(string stagingRoot, RefusedModuleEntry entry)
    {
        var entries = ReadOrThrow(stagingRoot).Where(e => e.AssetRef != entry.AssetRef).Append(entry).TakeLast(Kept);
        Directory.CreateDirectory(stagingRoot);
        File.WriteAllLines(Path.Combine(stagingRoot, FileName), entries.Select(e => string.Join('\t',
            e.Installed.ToString("D"), e.Declared.ToString("D"), e.Id, e.Version.ToString(), e.AssetRef)));
    }

    /// <summary>The note for a dropped entry that would have been offered: what it was, and how to try it again.</summary>
    public static string NotOfferedText(ModuleCatalogueEntry entry, RefusedModuleEntry refused, int? revitYear) =>
        $"'{entry.Id}' {entry.Version} from {entry.SourceName} is not offered: when it was downloaded here, it was another " +
        $"module (its module.huml declared GUID {refused.Declared:D}). If {entry.SourceName} has fixed it, delete " +
        (revitYear is { } year ? $@"%APPDATA%\RadKit\Revit\{year}\Staging\{FileName}" : $"{FileName} in that year's Staging folder") +
        " to try it again (that offers every download refused here again).";
}
