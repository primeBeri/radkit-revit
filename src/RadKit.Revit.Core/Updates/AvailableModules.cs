using System;
using System.Collections.Generic;
using System.Linq;
using RadKit.Revit.SDK;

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
    public static IReadOnlyList<AvailableModule> List(SourceCheck check, IReadOnlyCollection<InstalledModuleVersion> installed)
    {
        var installedIds = installed.Select(m => m.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return check.Modules
            .Where(entry => !installedIds.Contains(entry.Id))
            .OrderBy(entry => entry.Id, StringComparer.OrdinalIgnoreCase)
            .Select(entry => new AvailableModule(entry, GuidRefusal(entry, entry.Guid, check, installed)))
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
            return $"{entry.SourceName} lists '{entry.Id}', but its zip holds '{manifest.Id}', so nothing was installed. " +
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
        var guids = declared.Select(d => d.Guid).Distinct().ToList();
        if (guids.Count > 1)
        {
            var sources = declared.Select(d => d.SourceName).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal);
            return $"'{entry.Id}': {string.Join(" and ", sources)} offer different modules under this id (their GUIDs " +
                   "differ), so it is not installed. Ask whoever publishes them to rename one, or remove it from one source.";
        }

        if (guid is { } known && installed.FirstOrDefault(m => m.Guid == known) is { } owner)
            return $"'{entry.Id}' from {entry.SourceName} has the GUID of the installed module '{owner.Id}': it is that " +
                   "module under another id, so it is not installed. Update the installed one instead.";
        return null;
    }
}
