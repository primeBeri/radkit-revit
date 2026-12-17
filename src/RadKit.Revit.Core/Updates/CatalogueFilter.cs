using System;
using System.Collections.Generic;
using System.Linq;
using RadKit.Revit.Core.Versioning;

namespace RadKit.Revit.Core.Updates;

/// <summary>
/// Pure catalogue reduction (UP-02, TASK-091) applied uniformly to every source's entries:
/// running-year filter → compatibility fields (when known — sidecar sources) → highest version
/// per id. Warnings are returned, not logged, so the logic stays pure and headless-testable
/// (<c>CatalogueFilterTests</c>). Compatibility knowledge here is best-effort pre-download —
/// GitHub entries carry no compat fields, and the load-time <c>ModuleCompatibilityGate</c>
/// remains the final enforcement regardless. Keep Revit-free.
/// </summary>
internal static class CatalogueFilter
{
    /// <summary>
    /// Reduces raw catalogue entries to at most one — the best compatible version — per module id.
    /// <paramref name="runningRevitYear"/> null (unknown) skips the year checks entirely
    /// (never drop entries on missing information — the compatibility-gate convention).
    /// </summary>
    public static IReadOnlyList<ModuleCatalogueEntry> Reduce(
        IEnumerable<ModuleCatalogueEntry> entries,
        int? runningRevitYear,
        SemVersion? installedCoreVersion,
        out IReadOnlyList<string> warnings)
    {
        var result = Partition(entries, runningRevitYear, installedCoreVersion, futureCore: null);
        warnings = result.Warnings;
        return result.Now;
    }

    /// <summary>
    /// <see cref="Reduce"/>, also keeping what a newer Core would allow (TASK-159 AC#3): an entry whose
    /// <c>min-core-version</c> is above <paramref name="installedCoreVersion"/> but not above
    /// <paramref name="futureCore"/> (the staged Core, or the one this check offers) is kept for after the Core
    /// restart, when it is higher than the id's best entry for now. Above both, it is dropped as before.
    /// An entry whose sidecar GUID is not the installed module of its id is dropped first (TASK-173): it is another
    /// module under the same id, and left in, it could win the reduction and hide a genuine entry from another source.
    /// Each such source is named once per id in <see cref="CataloguePartition.IdentityConflicts"/>. With
    /// <paramref name="installed"/> null (the scan did not finish) nothing is dropped. An entry recorded in
    /// <paramref name="refused"/> for the installed module's GUID is dropped too (TASK-289): its download was refused
    /// here as another module, and a note names it when it would have been newer.
    /// </summary>
    public static CataloguePartition Partition(
        IEnumerable<ModuleCatalogueEntry> entries,
        int? runningRevitYear,
        SemVersion? installedCoreVersion,
        SemVersion? futureCore,
        IReadOnlyCollection<InstalledModuleVersion>? installed = null,
        IReadOnlyCollection<RefusedModuleEntry>? refused = null)
    {
        var warn = new List<string>();
        var kept = new List<ModuleCatalogueEntry>();
        var later = new List<ModuleCatalogueEntry>();
        var conflicts = new List<string>();
        var refusedNotes = new List<string>();
        var conflicted = new HashSet<(string, string)>();
        // The first installed module per id is its owner: the snapshot is in scan order, as ModuleIdentity.FindOwner
        // decides. A later folder with the id is a refused duplicate (in Error) and gives the id no second GUID.
        var owners = new Dictionary<string, InstalledModuleVersion>(StringComparer.OrdinalIgnoreCase);
        foreach (var module in installed ?? [])
            owners.TryAdd(module.Id, module);

        foreach (var entry in entries)
        {
            if (runningRevitYear is int year)
            {
                if (entry.RevitYear != year)
                    continue; // another year's asset — not a warning, just not for this host

                if (entry.MinRevitVersion > 0 && year < entry.MinRevitVersion)
                    continue;
                if (entry.MaxRevitVersion is int max && year > max)
                    continue;
            }

            // Refused here as another module after its download (TASK-289): dropped while the installed module is still
            // the one it was refused for, before the highest version is chosen, so another source's entry can win.
            if (owners.TryGetValue(entry.Id, out var installedOwner)
                && refused?.FirstOrDefault(r => r.AssetRef == entry.AssetRef && r.Version.Equals(entry.Version)
                    && string.Equals(r.Id, entry.Id, StringComparison.OrdinalIgnoreCase) && r.Installed == installedOwner.Guid) is { } refusal)
            {
                var note = RefusedModuleEntries.NotOfferedText(entry, refusal, runningRevitYear);
                if (Newer(entry.Version, installedOwner.Version) && !refusedNotes.Contains(note))
                    refusedNotes.Add(note);
                continue;
            }

            if (entry.Guid is { } guid && owners.TryGetValue(entry.Id, out var owner) && owner.Guid != guid)
            {
                if (conflicted.Add((owner.Id, entry.SourceName)))
                    conflicts.Add(UpdateChecker.IdentityConflictText(owner.Id, entry.SourceName));
                continue;
            }

            if (!string.IsNullOrWhiteSpace(entry.MinCoreVersion))
            {
                if (!SemVersion.TryParse(entry.MinCoreVersion, out var minCore))
                {
                    // Mirrors the gate's hard-fail contract: an unreadable compatibility field
                    // must not be silently ignored — but at catalogue level the honest move is
                    // to drop the entry with a warning rather than surface an unusable update.
                    warn.Add($"{entry.SourceName}: '{entry.Id}' {entry.Version} skipped — " +
                             $"min-core-version \"{entry.MinCoreVersion}\" is not a valid version.");
                    continue;
                }
                if (installedCoreVersion is not null && minCore!.CompareTo(installedCoreVersion) > 0)
                {
                    if (futureCore is not null && minCore.CompareTo(futureCore) <= 0)
                        later.Add(entry);
                    continue;
                }
            }

            kept.Add(entry);
        }

        var now = HighestPerId(kept);
        var bestNow = now.ToDictionary(e => e.Id, e => e.Version, StringComparer.OrdinalIgnoreCase);
        var afterRestart = HighestPerId(later)
            .Where(e => !bestNow.TryGetValue(e.Id, out var best) || e.Version.CompareTo(best) > 0)
            .ToList();
        return new CataloguePartition(now, afterRestart, warn) { IdentityConflicts = conflicts, RefusedEntries = refusedNotes };
    }

    // An installed version that does not parse counts as older: the note is then said rather than lost.
    private static bool Newer(SemVersion offered, string installed)
        => !SemVersion.TryParse(installed, out var current) || offered.CompareTo(current) > 0;

    // Highest version per id (SemVer precedence — a prerelease ranks below its release).
    private static List<ModuleCatalogueEntry> HighestPerId(IEnumerable<ModuleCatalogueEntry> entries) => entries
        .GroupBy(e => e.Id, StringComparer.OrdinalIgnoreCase)
        .Select(g => g.OrderByDescending(e => e.Version).First())
        .ToList();
}

/// <summary>The reduced catalogue: one entry per id installable now, and those waiting for the Core restart.</summary>
internal sealed record CataloguePartition(
    IReadOnlyList<ModuleCatalogueEntry> Now,
    IReadOnlyList<ModuleCatalogueEntry> AfterCoreRestart,
    IReadOnlyList<string> Warnings)
{
    /// <summary>One sentence per source and id whose entries are another module under an installed id (TASK-173).</summary>
    public IReadOnlyList<string> IdentityConflicts { get; init; } = Array.Empty<string>();

    /// <summary>One note per entry dropped as refused here before (TASK-289) that would have been newer than installed.</summary>
    public IReadOnlyList<string> RefusedEntries { get; init; } = Array.Empty<string>();
}
