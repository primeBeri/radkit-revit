using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Versioning;

namespace RadKit.Revit.Core.Updates;

/// <summary>One installed module's identity, version and state, snapshotted on the UI thread.</summary>
/// <param name="ManifestUnreadable">The module.huml on disk no longer parses; <see cref="Version"/> is the last one that
/// did (TASK-159).</param>
/// <param name="HoldsLoadedCode">An inactive module whose code is still loaded (<see cref="ModuleRecordState.HoldsLoadedCode"/>):
/// its update waits for the next start (TASK-159).</param>
/// <param name="StagedVersion">The version staged for it in <c>Staging\{guid}</c>, applied at the next start; null when none
/// is (TASK-243). Set by <see cref="WithStaged"/>.</param>
internal sealed record InstalledModuleVersion(
    Guid Guid, string Id, string Version, ModuleState State = ModuleState.Active, bool ManifestUnreadable = false,
    bool HoldsLoadedCode = false, string? StagedVersion = null)
{
    /// <summary>
    /// The snapshot with each module's staged version (TASK-243), read from <c>{stagingRoot}\{guid}\module.huml</c>; a
    /// staged folder whose manifest is missing, does not parse or names another GUID counts as nothing staged. Disk
    /// reads: call it off the UI thread where one is at hand.
    /// </summary>
    public static IReadOnlyList<InstalledModuleVersion> WithStaged(IReadOnlyList<InstalledModuleVersion> installed, string stagingRoot)
        => installed.Select(m =>
                UpdateStaging.TryReadManifest(Path.Combine(stagingRoot, m.Guid.ToString("D"))) is { } staged && staged.Guid == m.Guid
                    ? m with { StagedVersion = staged.Version }
                    : m)
            .ToList();

    /// <summary>
    /// The modules an update can be offered for (TASK-156): Active, Disabled and Error modules whose
    /// <c>module.huml</c> parsed with a GUID and an id. Not a full <c>Validate()</c>: an Error module with,
    /// say, a bad ribbon entry is what an update may fix. A parse error has no identity to match, and a
    /// record mid-operation (Loading, Unloading, Unloaded) is not an installed state. A folder refused at scan because an
    /// earlier folder owns its GUID or id has no identity to update, so it is left out (TASK-288): the same
    /// <see cref="ModuleIdentity.FindOwner"/> rule over the same order, since <paramref name="records"/> is in scan order.
    /// </summary>
    public static IReadOnlyList<InstalledModuleVersion> From(IEnumerable<ModuleRecordState> records)
    {
        var all = records.ToList();
        return all
            .Where((r, index) => r.State is ModuleState.Active or ModuleState.Disabled or ModuleState.Error
                                 && r.Manifest is { } m && m.Guid != Guid.Empty && !string.IsNullOrWhiteSpace(m.Id)
                                 && ModuleIdentity.FindOwner(m, all.Take(index)) is null)
            .Select(r => new InstalledModuleVersion(r.Manifest!.Guid, r.Manifest.Id, r.Manifest.Version, r.State, r.ManifestParseFailed,
                r.State != ModuleState.Active && r.HoldsLoadedCode))
            .ToList();
    }
}

/// <summary>A newer version of an installed module offered by a source.</summary>
internal sealed record AvailableUpdate(
    string Id, string InstalledVersion, ModuleCatalogueEntry Entry, Guid Guid, ModuleState State, bool HoldsLoadedCode = false);

/// <summary>Result of the notify-only comparison. <see cref="Notes"/> = diagnostic skip reasons.</summary>
internal sealed record UpdateCheckReport(IReadOnlyList<AvailableUpdate> Updates, IReadOnlyList<string> Notes);

/// <summary>
/// Pure installed-vs-catalogue comparison for the notify-only startup check (UP-04, TASK-7).
/// Matching is by id (the design note's pre-download identity rule); a sidecar-supplied GUID that
/// contradicts the installed module's GUID disqualifies the entry (identity conflict — do not
/// advertise someone else's module as an update). Only updates for INSTALLED modules are
/// reported — surfacing not-installed catalogue modules is Module-Store territory (post-V1).
/// Keep Revit-free (headless-tested in <c>UpdateCheckerTests</c>).
/// </summary>
internal static class UpdateChecker
{
    public static UpdateCheckReport Compare(
        IReadOnlyList<ModuleCatalogueEntry> catalogue,
        IEnumerable<InstalledModuleVersion> installedModules)
    {
        var updates = new List<AvailableUpdate>();
        var notes = new List<string>();

        foreach (var installed in installedModules)
        {
            ModuleCatalogueEntry? match = null;
            foreach (var entry in catalogue)
            {
                if (string.Equals(entry.Id, installed.Id, StringComparison.OrdinalIgnoreCase))
                {
                    match = entry;
                    break; // the catalogue is already collapsed to one best entry per id
                }
            }
            if (match is null)
                continue;

            if (installed.ManifestUnreadable)
            {
                // Its folder no longer says what it holds, so an update cannot be matched to it safely (TASK-159).
                notes.Add($"'{installed.Id}': its module.huml could not be read, so no update is offered. " +
                          "Fix it, or reinstall the module with Add › Add from zip file… in Module Management.");
                continue;
            }

            // A backstop: the catalogue check drops these before reduction when it knows the installed modules.
            if (match.Guid is { } entryGuid && entryGuid != installed.Guid)
            {
                notes.Add(IdentityConflictText(installed.Id, match.SourceName));
                continue;
            }

            if (!SemVersion.TryParse(installed.Version, out var installedVersion))
            {
                notes.Add($"'{installed.Id}': installed version \"{installed.Version}\" is not a valid " +
                          "semantic version — cannot compare, skipped.");
                continue;
            }

            if (match.Version.CompareTo(installedVersion) <= 0)
                continue;

            // Staged for the next start at or above this version: downloading it again would stage what is there (TASK-243).
            if (installed.StagedVersion is { } stagedText && SemVersion.TryParse(stagedText, out var staged)
                && match.Version.CompareTo(staged) <= 0)
            {
                notes.Add($"'{installed.Id}' {staged} is already staged; it applies at the next Revit start.");
                continue;
            }

            updates.Add(new AvailableUpdate(
                installed.Id, installedVersion!.ToString(), match, installed.Guid, installed.State,
                installed.HoldsLoadedCode));
        }

        return new UpdateCheckReport(updates, notes);
    }

    /// <summary>
    /// The one sentence for an entry whose GUID is not the installed module of its id (TASK-173): logged at Information
    /// once per check, as a plan note, by the startup check and Update Modules.
    /// </summary>
    public static string IdentityConflictText(string id, string sourceName)
        => $"'{id}': {sourceName} offers a different module under this id (its GUID is not the installed module's), " +
           $"so {sourceName}'s '{id}' is not offered (identity conflict). Rename one of the two modules, or remove that " +
           $"module from {sourceName}.";

    /// <summary>
    /// Which Core the next restart brings (TASK-159): the staged Core when it is ahead of the running one, and the
    /// best bundle above both, offered only for a known year. The planner's Core row and
    /// <see cref="UpdateCatalogue.FutureCore"/> both use it, so the rows marked "after the Core restart" always
    /// match the Core the planner offers.
    /// </summary>
    public static (SemVersion? StagedAhead, CoreBundleEntry? Offered) CoreAhead(
        IReadOnlyList<CoreBundleEntry> bundles, int? runningRevitYear, SemVersion runningCore, SemVersion? stagedCore)
    {
        var stagedAhead = stagedCore is not null && stagedCore > runningCore ? stagedCore : null;
        var offered = runningRevitYear is null ? null : FindCoreUpdate(bundles, stagedAhead ?? runningCore);
        return (stagedAhead, offered);
    }

    /// <summary>
    /// Picks the best Core bundle STRICTLY newer than the installed Core version, or null
    /// (UP-06). Prerelease precedence follows SemVer via <see cref="SemVersion"/>.
    /// </summary>
    public static CoreBundleEntry? FindCoreUpdate(
        IReadOnlyList<CoreBundleEntry> bundles, SemVersion installedCoreVersion)
    {
        CoreBundleEntry? best = null;
        foreach (var bundle in bundles)
        {
            if (bundle.Version.CompareTo(installedCoreVersion) <= 0)
                continue;
            if (best is null || bundle.Version.CompareTo(best.Version) > 0)
                best = bundle;
        }
        return best;
    }
}
