using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RadKit.Revit.Core.Config;
using RadKit.Revit.Core.Versioning;
using Serilog;

namespace RadKit.Revit.Core.Updates;

/// <summary>
/// Builds <see cref="IModuleSource"/>s from config and gathers their catalogues with per-source
/// failure isolation (UP-02, TASK-091): any source that throws — unreachable share, network
/// down, rate-limited, malformed response — or does not answer within the check's bound degrades
/// to ONE logged warning and the rest still contribute (TASK-157). Nothing here can fail Revit
/// startup or hold the UI thread: both callers run the check on the thread pool (the startup check
/// in the background, Update Modules behind its progress window).
/// </summary>
internal static class UpdateCatalogue
{
    /// <summary>The check's overall bound when the caller gives none (TASK-157): every source answers within it or is named as not answering.</summary>
    public static readonly TimeSpan DefaultBound = TimeSpan.FromSeconds(10);

    /// <summary>Year-scoped cache directory for GitHub release-check ETags/bodies.</summary>
    public static string DefaultCacheDirFor(int? revitYear) => new RadKitPaths(revitYear).UpdateCache;

    /// <summary>
    /// Maps validated config source entries to <see cref="IModuleSource"/> instances. Entries the
    /// config layer soft-skipped are already gone; anything still unusable is skipped defensively.
    /// </summary>
    public static IReadOnlyList<IModuleSource> CreateSources(
        IEnumerable<UpdateSourceConfig> sources, string? cacheDirectory, SemVersion? runningCore = null)
    {
        var result = new List<IModuleSource>();
        foreach (var source in sources)
        {
            if (source is null || source.Validate() is not null)
                continue;

            if (source.IsGitHubRepo)
            {
                var cacheFile = cacheDirectory is null
                    ? null
                    : Path.Combine(cacheDirectory, source.Repo.Replace('/', '_') + ".releases.cache");
                result.Add(new GitHubReleasesSource(source.DisplayName, source.Repo, cacheFile));
            }
            else if (source.IsPath)
            {
                result.Add(new FileSystemSource(source.DisplayName, source.Location, runningCore: runningCore));
            }
        }
        return result;
    }

    /// <summary>
    /// Asks every source for its module entries and Core bundles, and reduces the module entries via
    /// <see cref="CatalogueFilter"/>. A source that throws on either listing is named in
    /// <see cref="SourceCheck.Failed"/> and logged once; the rest still contribute. Never throws for a
    /// source's failure, only for cancellation. Entries that need a newer Core than
    /// <paramref name="installedCoreVersion"/>, but not newer than the staged Core or the Core this check offers,
    /// are kept in <see cref="SourceCheck.ModulesAwaitingCore"/> (TASK-159). With <paramref name="installed"/>, an entry
    /// whose sidecar GUID is another module under an installed id is left out and named in
    /// <see cref="SourceCheck.IdentityConflicts"/> (TASK-173).
    /// </summary>
    /// <remarks>
    /// Bounded (TASK-157): the sources are asked all at once, each on the thread pool, and the whole check returns
    /// within <paramref name="bound"/> (default <see cref="DefaultBound"/>). A source still listing then, even one
    /// blocked in synchronous I/O that ignores its token, is abandoned: named as not answering, its late result
    /// ignored. Cancelling <paramref name="cancellationToken"/> throws at once, whatever the sources are doing.
    /// Each failed source gives exactly one warning on <paramref name="log"/> (default: the global logger).
    /// </remarks>
    public static async Task<SourceCheck> CheckAsync(
        IReadOnlyList<IModuleSource> sources,
        int? runningRevitYear,
        SemVersion? installedCoreVersion,
        SemVersion? stagedCore = null,
        CancellationToken cancellationToken = default,
        TimeSpan? bound = null,
        ILogger? log = null,
        IReadOnlyCollection<FailedCore>? failedCores = null,
        IReadOnlyCollection<InstalledModuleVersion>? installed = null,
        IReadOnlyCollection<RefusedModuleEntry>? refused = null)
    {
        log ??= Log.Logger;
        var limit = bound ?? DefaultBound;
        cancellationToken.ThrowIfCancellationRequested();

        using var stopAtBound = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        stopAtBound.CancelAfter(limit);
        var token = stopAtBound.Token;
        var listings = sources
            .Select(source => Task.Run(() => source.ListAsync(token), CancellationToken.None))
            .ToArray();

        // Returns at the first of: every source answered, or the token cancelled (the bound, or the caller).
        var all = Task.WhenAll(listings);
        all.ObserveFaults();
        await Task.WhenAny(all, Task.Delay(Timeout.InfiniteTimeSpan, token)).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        var boundReached = !all.IsCompleted;
        stopAtBound.Cancel(); // before the dispose, so an abandoned listing always sees it

        var modules = new List<ModuleCatalogueEntry>();
        var bundles = new List<CoreBundleEntry>();
        var answered = new List<string>();
        var failed = new List<string>();
        var reasons = new Dictionary<string, string>(StringComparer.Ordinal);
        var fromCache = new Dictionary<string, string>(StringComparer.Ordinal);
        var notAnswering = string.Create(CultureInfo.InvariantCulture, $"did not answer within {limit.TotalSeconds:0.#} s");

        for (var i = 0; i < listings.Length; i++)
        {
            var source = sources[i];
            var name = source.Name;
            var listing = listings[i];
            if (listing.IsCompletedSuccessfully)
            {
                // Each entry carries the source that listed it: downloads go there, as names may repeat (TASK-237).
                modules.AddRange(listing.Result.Modules.Select(entry => entry with { Source = source }));
                bundles.AddRange(listing.Result.CoreBundles.Select(bundle => bundle with { Source = source }));
                answered.Add(name);
                if (listing.Result.FromCache is { } why)
                    fromCache[name] = why;
                continue;
            }

            failed.Add(name);
            if (listing.IsFaulted)
            {
                var ex = listing.Exception!.GetBaseException();
                reasons[name] = ex.Message;
                log.Warning(ex, "Update source {Source} could not be checked — skipping it this time", name);
                continue;
            }

            // Cancelled on its own before the bound (an HTTP client's own timeout, say): a failure like any other.
            if (listing.IsCanceled && !boundReached)
            {
                reasons[name] = "was cancelled";
                log.Warning("Update source {Source} could not be checked — it was cancelled; skipping it this time", name);
                continue;
            }

            // Still running at the bound, or stopped by the bound's token: abandoned, its late result dropped.
            reasons[name] = notAnswering;
            listing.ObserveFaults();
            log.Warning("Update source {Source} could not be checked — it {Reason}; skipping it this time", name, notAnswering);
        }

        // A Core that failed to install or start here too often is not offered again (TASK-255), and so no module waits
        // for it. One that failed once is still offered; the plan says so. Nor is one whose bundle is known, or was found
        // at staging, to have no payload for this year (TASK-245).
        // Judged per bundle: a zip that shows the year outweighs a record made from another copy of the version.
        var failedHere = failedCores ?? [];
        var failedTooOften = failedHere.Where(f => f.FailedTooOften).Select(f => f.Version).ToHashSet();
        var recordedNoPayload = failedHere.Where(f => f.NoPayload).Select(f => f.Version).ToHashSet();
        bool LacksYear(CoreBundleEntry b) => runningRevitYear is { } year && b.RevitYears is { } years && !years.Contains(year);
        bool Recorded(CoreBundleEntry b) => b.RevitYears is null && recordedNoPayload.Contains(b.Version);

        var skippedCores = Versions(bundles.Where(b => failedTooOften.Contains(b.Version)));
        var lacking = Versions(bundles.Where(LacksYear));
        var recorded = Versions(bundles.Where(Recorded));
        bundles.RemoveAll(b => failedTooOften.Contains(b.Version) || LacksYear(b) || Recorded(b));
        // Noted only when no copy of the version is left to offer, and once: the zip's evidence before the record's.
        var left = bundles.Select(b => b.Version).ToHashSet();
        var unsupportedCores = lacking.Where(v => !left.Contains(v)).ToList();
        var recordedCores = recorded.Where(v => !left.Contains(v)).Except(unsupportedCores).ToList();
        var failedOnce = failedHere.Where(f => f.Failures > 0 && !f.FailedTooOften).Select(f => f.Version).ToList();

        var futureCore = FutureCore(bundles, runningRevitYear, installedCoreVersion, stagedCore);
        var reduced = CatalogueFilter.Partition(modules, runningRevitYear, installedCoreVersion, futureCore, installed, refused);
        foreach (var warning in reduced.Warnings)
            log.Warning("Update catalogue: {Warning}", warning);

        return new SourceCheck(reduced.Now, bundles, answered, failed)
        {
            AllModules = modules,
            ModulesAwaitingCore = reduced.AfterCoreRestart,
            FailureReasons = reasons,
            ServedFromCache = fromCache,
            SkippedFailedCores = skippedCores,
            UnsupportedCores = unsupportedCores,
            RecordedUnsupportedCores = recordedCores,
            FailedBeforeCores = failedOnce,
            IdentityConflicts = reduced.IdentityConflicts,
            RefusedEntries = reduced.RefusedEntries,
        };
    }

    /// <summary>
    /// The Core the next restart can bring: the higher of the staged Core and the Core bundle this check offers
    /// (offered only for a known year, as <see cref="UpdatePlanner.Plan"/> does). Null when neither is ahead.
    /// </summary>
    internal static SemVersion? FutureCore(
        IReadOnlyList<CoreBundleEntry> bundles, int? runningRevitYear, SemVersion? installedCore, SemVersion? stagedCore)
    {
        if (installedCore is null)
            return null;
        var (stagedAhead, offered) = UpdateChecker.CoreAhead(bundles, runningRevitYear, installedCore, stagedCore);
        return offered?.Version ?? stagedAhead;
    }

    /// <summary>The distinct versions of <paramref name="bundles"/>.</summary>
    private static List<SemVersion> Versions(IEnumerable<CoreBundleEntry> bundles)
        => bundles.Select(b => b.Version).Distinct().ToList();
}

/// <summary>
/// One check of the configured sources (TASK-156): the reduced module catalogue, every Core bundle offered,
/// and which sources answered or failed, so that no caller reports "up to date" for a source it never heard.
/// </summary>
internal sealed record SourceCheck(
    IReadOnlyList<ModuleCatalogueEntry> Modules,
    IReadOnlyList<CoreBundleEntry> CoreBundles,
    IReadOnlyList<string> Answered,
    IReadOnlyList<string> Failed)
{
    /// <summary>Every module entry the answering sources listed, before the reduction to one per id: the available-modules
    /// list compares the GUIDs two sources declare for one id (TASK-174).</summary>
    public IReadOnlyList<ModuleCatalogueEntry> AllModules { get; init; } = Array.Empty<ModuleCatalogueEntry>();

    /// <summary>Module entries installable only after the Core restart (TASK-159).</summary>
    public IReadOnlyList<ModuleCatalogueEntry> ModulesAwaitingCore { get; init; } = Array.Empty<ModuleCatalogueEntry>();

    /// <summary>Why each source in <see cref="Failed"/> failed, by name: its error, or that it did not answer in time.</summary>
    public IReadOnlyDictionary<string, string> FailureReasons { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// Sources in <see cref="Answered"/> that served their last listing instead of a fresh one, by name, with why
    /// (TASK-167): an update published since may be missing, so the check is not "up to date".
    /// </summary>
    public IReadOnlyDictionary<string, string> ServedFromCache { get; init; } = new Dictionary<string, string>();

    /// <summary>Core versions listed by a source but left out because they failed to install or start here too often
    /// (TASK-255).</summary>
    public IReadOnlyList<SemVersion> SkippedFailedCores { get; init; } = Array.Empty<SemVersion>();

    /// <summary>Core versions listed by a source but left out because the zip shows no payload for the running year
    /// (TASK-245).</summary>
    public IReadOnlyList<SemVersion> UnsupportedCores { get; init; } = Array.Empty<SemVersion>();

    /// <summary>Core versions listed by a source but left out because staging found no payload for the running year
    /// (<see cref="CoreUpdateHistory.UnsupportedFileName"/>, TASK-245).</summary>
    public IReadOnlyList<SemVersion> RecordedUnsupportedCores { get; init; } = Array.Empty<SemVersion>();

    /// <summary>Core versions that failed here once: still offered, with a note (TASK-255).</summary>
    public IReadOnlyList<SemVersion> FailedBeforeCores { get; init; } = Array.Empty<SemVersion>();

    /// <summary>
    /// Entries left out because their sidecar GUID is not the installed module of their id (TASK-173): one sentence per
    /// source and id, which the plan carries as a note.
    /// </summary>
    public IReadOnlyList<string> IdentityConflicts { get; init; } = Array.Empty<string>();

    /// <summary>One note per entry refused here before as another module and so not offered (TASK-289).</summary>
    public IReadOnlyList<string> RefusedEntries { get; init; } = Array.Empty<string>();

    /// <summary>True when at least one source answered: only then has anything been checked.</summary>
    public bool AnyAnswered => Answered.Count > 0;
}
