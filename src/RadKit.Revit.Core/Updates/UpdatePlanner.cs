using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Versioning;

namespace RadKit.Revit.Core.Updates;

/// <summary>
/// One offered update: RAD·kit Core (<see cref="Core"/> set) or a module (<see cref="Module"/> set).
/// </summary>
internal sealed record UpdateRow
{
    public required string Name { get; init; }
    public required string InstalledVersion { get; init; }
    public required string OfferedVersion { get; init; }
    public required string SourceName { get; init; }

    /// <summary>The module's state; null for the Core row.</summary>
    public ModuleState? State => Module?.State;

    public CoreBundleEntry? Core { get; init; }
    public AvailableUpdate? Module { get; init; }

    /// <summary>Every row starts selected (TASK-160's window lets the user clear some), except one waiting for the Core
    /// restart and one whose version stopped Revit here (<see cref="StoppedRevitHere"/>).</summary>
    public bool SelectedByDefault { get; init; } = true;

    /// <summary>
    /// The crash marker the offered version left here (TASK-291): Revit stopped while one of its calls ran. A start-up
    /// rollback restores the previous version, whose calls clear only their own version's markers, so this one lasts
    /// until the offered version runs a call that returns. Such a row starts unselected; null for every other row.
    /// </summary>
    public ModuleLoadMarker? StoppedRevitHere { get; init; }

    public bool IsCore => Core is not null;

    /// <summary>
    /// The module's update needs the Core the next restart brings (TASK-159 AC#3): listed, never selected or
    /// downloaded in this session.
    /// </summary>
    public bool AfterCoreRestart { get; init; }

    /// <summary>
    /// Staged now and applied by the next Revit start: the Core, and a Disabled or Error module whose code is still
    /// loaded. Other inactive modules are swapped in place without loading (TASK-159).
    /// </summary>
    public bool AppliesAtNextStart =>
        IsCore || (!AfterCoreRestart && State is not ModuleState.Active && Module!.HoldsLoadedCode);

    /// <summary>A Disabled or Error module updated in this session without loading it.</summary>
    public bool InstalledWithoutLoading =>
        !AfterCoreRestart && State is ModuleState.Disabled or ModuleState.Error && !AppliesAtNextStart;

    /// <summary>What a row without notes says (TASK-170).</summary>
    public const string NoNotes = "No release notes";

    /// <summary>The release notes, trimmed: the GitHub release body or the path source's sidecar; null when there are
    /// none (TASK-170).</summary>
    public string? Notes => (Module?.Entry.Notes ?? Core?.Notes) is { } notes && !string.IsNullOrWhiteSpace(notes)
        ? notes.Trim()
        : null;

    /// <summary>The Updates window's notes: in full, or <see cref="NoNotes"/>.</summary>
    public string NotesText => Notes ?? NoNotes;

    /// <summary>The notes' first line with text, for the start-up notice; null without notes.</summary>
    public string? FirstNotesLine => Notes?.Split('\n').Select(line => line.Trim()).FirstOrDefault(line => line.Length > 0);

    /// <summary>The row's one-line description, shared by the startup notice and Update Modules.</summary>
    public string Describe()
    {
        var state = State is null or ModuleState.Active ? string.Empty : $" [{State}]";
        var timing = Timing.Length == 0 ? string.Empty : $" — {Timing}";
        var stopped = StoppedRevitHere is null ? string.Empty : " — stopped Revit here before, so not selected";
        return $"{Name}{state}: {InstalledVersion} → {OfferedVersion} (from {SourceName}){timing}{stopped}";
    }

    /// <summary>When the update takes effect, empty for an Active module updated now; the Updates window's When column.</summary>
    public string Timing =>
        AfterCoreRestart ? $"after the Core restart (needs {UpdatePlanner.CoreName} {Module!.Entry.MinCoreVersion})"
        : AppliesAtNextStart ? "applies at the next Revit start"
        : InstalledWithoutLoading ? "installs without loading it"
        : string.Empty;
}

/// <summary>The offered rows, Core first, and the notes explaining entries that were skipped.</summary>
/// <param name="LaterVersionNoted">A module offered an update for now also has a higher one waiting for the Core
/// restart, given as a note rather than a row (TASK-159).</param>
internal sealed record UpdatePlan(
    IReadOnlyList<UpdateRow> Rows, IReadOnlyList<string> Notes, bool ModulesCompared, bool LaterVersionNoted = false)
{
    public IReadOnlyList<UpdateRow> DefaultSelection => Rows.Where(r => r.SelectedByDefault).ToList();

    /// <summary>The rows that can be installed in this session.</summary>
    public IReadOnlyList<UpdateRow> InstallableNow => Rows.Where(r => !r.AfterCoreRestart).ToList();

    /// <summary>The module rows waiting for the Core restart (TASK-159 AC#3).</summary>
    public IReadOnlyList<UpdateRow> AwaitingCore => Rows.Where(r => r.AfterCoreRestart).ToList();

    /// <summary>Some module version, listed or noted, can be installed only after the Core restart.</summary>
    public bool WaitsForCore => LaterVersionNoted || Rows.Any(r => r.AfterCoreRestart);
}

/// <summary>
/// Works out which updates to offer, once, for both the startup notice (<c>App.StartUpdateCheck</c>, via
/// <see cref="StartupUpdateCheck"/>) and the Update Modules command, so the two can never disagree
/// (TASK-156, V1-07/V1-08). Revit-free; headless-tested in <c>UpdatePlannerTests</c>.
/// </summary>
internal static class UpdatePlanner
{
    public const string CoreName = "RAD·kit Core";

    /// <summary>
    /// <paramref name="installed"/> null means the module scan did not finish: only the Core is compared,
    /// since a partial snapshot would hide updates. The Core row needs a known
    /// <paramref name="runningRevitYear"/> (the bundle's payload is chosen by year when it is staged) and is
    /// offered only above both the running and the staged Core.
    /// </summary>
    public static UpdatePlan Plan(
        SourceCheck check,
        IReadOnlyList<InstalledModuleVersion>? installed,
        int? runningRevitYear,
        SemVersion runningCore,
        SemVersion? stagedCore,
        IReadOnlyCollection<ModuleLoadMarker>? crashMarkers = null)
    {
        var rows = new List<UpdateRow>();
        var notes = new List<string>();
        var laterVersionNoted = false;

        if (runningRevitYear is not null)
        {
            var (stagedAhead, core) = UpdateChecker.CoreAhead(check.CoreBundles, runningRevitYear, runningCore, stagedCore);
            if (core is not null)
                rows.Add(new UpdateRow
                {
                    Name = CoreName,
                    InstalledVersion = runningCore.ToString(),
                    OfferedVersion = core.Version.ToString(),
                    SourceName = core.SourceName,
                    Core = core,
                });
            else if (stagedAhead is not null)
                notes.Add(StagedCoreText.ForVersion(stagedAhead));

            // Both texts assume CoreUpdateHistory.FailuresBeforeNotOffered is 2 ("once more", "twice").
            if (core is not null && check.FailedBeforeCores.Any(core.Version.Equals))
                notes.Add($"{CoreName} {core.Version} did not install or start in Revit {runningRevitYear} here before. It is " +
                          "offered once more; if it fails again, it is not offered again.");

            // Said only when nothing newer is offered or staged: a later Core makes the skipped one moot.
            var ahead = core?.Version ?? stagedAhead ?? runningCore;
            void NotOffered(IEnumerable<SemVersion> versions, string why)
            {
                foreach (var version in versions.Where(v => v > ahead))
                    notes.Add($"{CoreName} {version} is not offered: {why}");
            }
            NotOffered(check.SkippedFailedCores, $"it did not install or start in Revit {runningRevitYear} here, twice. A later " +
                $"version is offered once one is published; to try it again, delete {CoreUpdateHistory.FailedFileName} in that " +
                "year's Staging folder.");
            NotOffered(check.UnsupportedCores,
                $"its bundle has no payload for Revit {runningRevitYear}, so it does not support this year.");
            NotOffered(check.RecordedUnsupportedCores, $"its bundle had no payload for Revit {runningRevitYear} when it was " +
                $"staged here. If a corrected bundle has been published, delete {CoreUpdateHistory.UnsupportedFileName} in " +
                "that year's Staging folder to try it again.");
        }

        if (installed is not null)
        {
            notes.AddRange(check.IdentityConflicts);
            notes.AddRange(check.RefusedEntries);
            var report = UpdateChecker.Compare(check.Modules, installed);
            notes.AddRange(report.Notes.Where(n => !notes.Contains(n)).ToList());
            rows.AddRange(report.Updates.Select(u => ModuleRow(u, afterCoreRestart: false)));

            // Updates that need the Core the next restart brings: listed, not selected. An id with an update for
            // now keeps that row, and the later version is a note. Their own notes (an unreadable module.huml, an
            // identity conflict) are added unless the first comparison already gave them.
            var offeredNow = report.Updates.Select(u => u.Guid).ToHashSet();
            var awaiting = UpdateChecker.Compare(check.ModulesAwaitingCore, installed);
            notes.AddRange(awaiting.Notes.Where(n => !notes.Contains(n)).ToList());
            foreach (var later in awaiting.Updates)
            {
                if (offeredNow.Contains(later.Guid))
                {
                    laterVersionNoted = true;
                    notes.Add($"'{later.Id}' {later.Entry.Version} is also available; it needs {CoreName} " +
                              $"{later.Entry.MinCoreVersion}, so it is offered after the Core restart.");
                }
                else
                    rows.Add(ModuleRow(later, afterCoreRestart: true));
            }
        }

        if (crashMarkers is { Count: > 0 })
            MarkVersionsThatStoppedRevit(rows, notes, crashMarkers);

        return new UpdatePlan(rows, notes, ModulesCompared: installed is not null, laterVersionNoted);
    }

    /// <summary>
    /// TASK-291: a module row whose offered version left a crash marker here starts unselected, with a note. A marker
    /// that names no version (unreadable) or another version says nothing about the offered one. Versions compare by
    /// SemVer precedence: the marker holds module.huml's text, the row the source's parsed version.
    /// </summary>
    private static void MarkVersionsThatStoppedRevit(
        List<UpdateRow> rows, List<string> notes, IReadOnlyCollection<ModuleLoadMarker> crashMarkers)
    {
        for (var i = 0; i < rows.Count; i++)
        {
            if (rows[i].Module is not { } update)
                continue;
            var marker = crashMarkers.FirstOrDefault(m => m.Guid == update.Guid
                && SemVersion.TryParse(m.Version, out var version) && version!.Equals(update.Entry.Version));
            if (marker is null)
                continue;

            rows[i] = rows[i] with { StoppedRevitHere = marker, SelectedByDefault = false };
            var running = marker.Phase is { } phase ? $"its {phase} was running" : "it was loading";
            notes.Add($"'{update.Id}' {update.Entry.Version} stopped Revit here while {running} (crash marker: " +
                      $"{marker.Path}), so it is not selected. Select it only if its release notes say that is fixed.");
        }
    }

    /// <summary>
    /// The version offered now for each module, by GUID: what a Module Management row shows as "Update available"
    /// (TASK-168 AC#9). Rows that wait for the Core restart, and the Core's own row, are left out.
    /// </summary>
    public static IReadOnlyDictionary<Guid, string> OfferedModuleVersions(UpdatePlan plan) =>
        plan.InstallableNow.Where(r => r.Module is not null)
            .DistinctBy(r => r.Module!.Guid)
            .ToDictionary(r => r.Module!.Guid, r => r.OfferedVersion);

    private static UpdateRow ModuleRow(AvailableUpdate update, bool afterCoreRestart) => new()
    {
        Name = update.Id,
        InstalledVersion = update.InstalledVersion,
        OfferedVersion = update.Entry.Version.ToString(),
        SourceName = update.Entry.SourceName,
        Module = update,
        AfterCoreRestart = afterCoreRestart,
        SelectedByDefault = !afterCoreRestart,
    };

    /// <summary>
    /// True when the next start must check whatever the throttle says (TASK-159 AC#3): a module waits for a Core
    /// that is staged, so the restart makes it installable. A staged Core the Bootstrap keeps refusing makes every
    /// start check until it is applied or removed: bounded, and the check is cheap (an ETag or a folder listing).
    /// </summary>
    public static bool NeedsCheckAtNextStart(UpdatePlan plan, SemVersion runningCore, SemVersion? stagedCore)
        => plan.WaitsForCore && stagedCore is not null && stagedCore > runningCore;

    /// <summary>Checks the sources once and plans from the answer: the single path both callers take.</summary>
    public static async Task<(SourceCheck Check, UpdatePlan Plan)> CheckAndPlanAsync(
        IReadOnlyList<IModuleSource> sources,
        IReadOnlyList<InstalledModuleVersion>? installed,
        int? runningRevitYear,
        SemVersion runningCore,
        SemVersion? stagedCore,
        CancellationToken cancellationToken = default,
        IReadOnlyCollection<FailedCore>? failedCores = null,
        IReadOnlyCollection<ModuleLoadMarker>? crashMarkers = null,
        IReadOnlyCollection<RefusedModuleEntry>? refused = null)
    {
        var check = await UpdateCatalogue.CheckAsync(sources, runningRevitYear, runningCore, stagedCore, cancellationToken,
            failedCores: failedCores, installed: installed, refused: refused).ConfigureAwait(false);
        return (check, Plan(check, installed, runningRevitYear, runningCore, stagedCore, crashMarkers));
    }
}

/// <summary>
/// The check's wording, shared by the log line, the startup notice and Update Modules (TASK-156 AC#4):
/// "up to date" is said only when every source answered afresh and the modules were compared.
/// </summary>
internal static class UpdateCheckText
{
    /// <summary>
    /// The sentences naming the sources that could not be checked, each once with its reason (TASK-157 AC#4), and those
    /// that served their last listing (TASK-167); null when every source answered afresh.
    /// </summary>
    public static string? SourceProblems(SourceCheck check)
    {
        var sentences = new List<string>();
        if (check.Failed.Count > 0)
            sentences.Add($"Could not check {NamedFailures(check)}; updates from there are not listed.");
        if (check.ServedFromCache.Count > 0)
            sentences.Add("Listed from the last answer of " +
                string.Join(", ", check.ServedFromCache.Select(p => $"{p.Key} ({p.Value.TrimEnd('.')})")) +
                "; an update published since may not be listed.");
        return sentences.Count == 0 ? null : string.Join(" ", sentences);
    }

    /// <summary>"github (did not answer within 10 s), nas (…)": each failed source once, with its reason when known.</summary>
    private static string NamedFailures(SourceCheck check) => string.Join(", ", check.Failed.Select(name =>
        check.FailureReasons.TryGetValue(name, out var reason) ? $"{name} ({reason.TrimEnd()})" : name));

    /// <summary>
    /// The plan's notes as a dialog section ("\n\nNotes:" and one bullet each), leaving out
    /// <paramref name="alreadyShown"/>; empty when there is nothing to add (TASK-159 Pass 1 I-2).
    /// </summary>
    public static string NotesBlock(UpdatePlan plan, string? alreadyShown)
    {
        var notes = plan.Notes.Where(n => n != alreadyShown).ToList();
        return notes.Count == 0 ? string.Empty : "\n\nNotes:\n" + string.Join("\n", notes.Select(n => "  • " + n));
    }

    /// <summary>One line describing the outcome when nothing (or nothing more) is listed.</summary>
    public static string Summary(UpdatePlan plan, SourceCheck check, int installedCount)
    {
        if (!check.AnyAnswered)
            return $"No update source could be checked: {NamedFailures(check)}.";

        var parts = new List<string>();
        var now = plan.InstallableNow.Count;
        var waiting = plan.AwaitingCore.Count;
        if (now > 0)
            parts.Add($"{now} update(s) available.");
        if (waiting > 0)
            parts.Add($"{waiting} module update(s) available after the {UpdatePlanner.CoreName} restart.");
        if (plan.Rows.Count == 0)
            parts.Add(check.Failed.Count == 0 && check.ServedFromCache.Count == 0 && plan.ModulesCompared
                ? $"All {installedCount} module(s) and {UpdatePlanner.CoreName} are up to date."
                : "No updates found on the sources that answered.");

        if (!plan.ModulesCompared)
            parts.Add("The modules were not compared: the module scan did not finish.");
        if (SourceProblems(check) is { } problems)
            parts.Add(problems);
        return string.Join(" ", parts);
    }
}
