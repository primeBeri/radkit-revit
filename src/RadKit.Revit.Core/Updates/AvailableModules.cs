using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RadKit.Revit.SDK;
using Serilog;

namespace RadKit.Revit.Core.Updates;

/// <summary>A module a configured source offers that is not installed (TASK-174): one row of the Available modules
/// window.</summary>
/// <param name="Refusal">Why it cannot be installed, naming the sources; null when it can.</param>
internal sealed record AvailableModule(ModuleCatalogueEntry Entry, string? Refusal)
{
    public string Id => Entry.Id;
    public string Version => Entry.Version.ToString();
    public string SourceName => Entry.SourceName;
    public string? Notes => string.IsNullOrWhiteSpace(Entry.Notes) ? null : Entry.Notes.Trim();
    public bool CanInstall => Refusal is null;
}

/// <summary>
/// What the configured sources offer that is not installed, and the identity rules for installing it (TASK-174).
/// A source must not install one module as another: the same id must not mean two modules in two sources, and a new id
/// must not carry an installed module's GUID. A <c>path</c> source's sidecar declares a GUID up front; a GitHub entry's
/// is known only from the downloaded manifest, so the rules run on the listing (<see cref="List"/>) and again on the
/// download (<see cref="Downloaded"/>). Staging then applies Install from file's own identity checks. Revit-free.
/// </summary>
internal static class AvailableModules
{
    /// <summary>The offered modules whose id is not installed, by id: the highest version the check kept for the running
    /// year, with a refusal where the listing already shows an identity clash.</summary>
    /// <param name="stagedIds">Modules an earlier install staged for the next start: listed, not offered again.</param>
    public static IReadOnlyList<AvailableModule> List(SourceCheck check, IReadOnlyCollection<InstalledModuleVersion> installed,
        IReadOnlyCollection<string>? stagedIds = null)
    {
        var installedIds = installed.Select(m => m.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var staged = (stagedIds ?? Array.Empty<string>()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return check.Modules
            .Where(entry => !installedIds.Contains(entry.Id))
            .OrderBy(entry => entry.Id, StringComparer.OrdinalIgnoreCase)
            .Select(entry => new AvailableModule(entry, staged.Contains(entry.Id)
                ? "Already installed for the next start: it loads when Revit next starts."
                : GuidRefusal(entry, entry.Guid, check, installed)))
            .ToList();
    }

    /// <summary>
    /// Checks the manifest of the zip downloaded for <paramref name="entry"/>: it must be the module the entry was listed
    /// as, and its GUID must clash neither with another source's declaration for the id nor with an installed module.
    /// Returns the refusal, or null.
    /// </summary>
    public static string? Downloaded(ModuleCatalogueEntry entry, ModuleManifest manifest, SourceCheck check,
        IReadOnlyCollection<InstalledModuleVersion> installed)
    {
        if (!string.Equals(manifest.Id, entry.Id, StringComparison.OrdinalIgnoreCase))
            return $"{entry.SourceName} lists '{entry.Id}', but its zip holds '{manifest.Id}'. Ask whoever publishes to " +
                   $"{entry.SourceName} to correct it.";
        // As Update Modules' staging does (offeredVersion, TASK-166): the zip must be the version it was listed as (TASK-342).
        if (!Versioning.SemVersion.TryParse(manifest.Version, out var version) || version!.CompareTo(entry.Version) != 0)
            return $"{entry.SourceName} lists '{entry.Id}' {entry.Version}, but its zip holds version \"{manifest.Version}\". " +
                   $"Ask whoever publishes to {entry.SourceName} to correct it.";
        return GuidRefusal(entry, manifest.Guid, check, installed);
    }

    private static string? GuidRefusal(ModuleCatalogueEntry entry, Guid? guid, SourceCheck check,
        IReadOnlyCollection<InstalledModuleVersion> installed)
    {
        // Every source's declaration for this id and year: two different GUIDs mean two modules under one id.
        var declared = check.AllModules
            .Where(e => e.RevitYear == entry.RevitYear && e.Guid is not null
                        && string.Equals(e.Id, entry.Id, StringComparison.OrdinalIgnoreCase))
            .Select(e => (Guid: e.Guid!.Value, e.SourceName))
            .ToList();
        if (guid is { } own)
            declared.Add((own, entry.SourceName));
        if (declared.Select(d => d.Guid).Distinct().Count() > 1)
        {
            var sources = declared.Select(d => d.SourceName).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
            return sources.Count == 1
                ? $"'{entry.Id}': {sources[0]} lists two different modules under this id (their GUIDs differ, between " +
                  $"versions or between a zip and its sidecar), so it cannot be installed from there. Ask whoever publishes " +
                  $"to {sources[0]} to correct it."
                : $"'{entry.Id}': {string.Join(" and ", sources)} offer different modules under this id (their GUIDs " +
                  "differ), so it cannot be installed. Ask whoever publishes them to rename one, or remove it from one source.";
        }

        if (guid is { } known && installed.FirstOrDefault(m => m.Guid == known) is { } owner)
            return $"'{entry.Id}' from {entry.SourceName} has the GUID of the installed module '{owner.Id}': it is that " +
                   "module under another id, so it cannot be installed. Update the installed one instead.";
        return null;
    }

    /// <summary>The ids of the modules staged under the staging root, from their manifests: an earlier install waiting
    /// for the next start is not offered again. Only GUID-named folders are staged modules (not quarantine or core).</summary>
    internal static IReadOnlyList<string> StagedIds(string stagingRoot)
    {
        try
        {
            return !Directory.Exists(stagingRoot)
                ? Array.Empty<string>()
                : Directory.EnumerateDirectories(stagingRoot)
                    .Where(dir => Guid.TryParse(Path.GetFileName(dir), out _))
                    .Select(UpdateStaging.TryReadManifest)
                    .Where(manifest => manifest is not null && !string.IsNullOrWhiteSpace(manifest.Id))
                    .Select(manifest => manifest!.Id)
                    .ToList();
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "AvailableModules: the staging root {Root} could not be read", stagingRoot);
            return Array.Empty<string>();
        }
    }
}
