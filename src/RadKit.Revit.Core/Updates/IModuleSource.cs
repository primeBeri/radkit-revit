using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace RadKit.Revit.Core.Updates;

/// <summary>
/// A configured update source (UP-02, TASK-091): enumerates downloadable module versions and
/// fetches their content. Implementations: <see cref="GitHubReleasesSource"/> and
/// <see cref="FileSystemSource"/>. Contract notes:
/// <list type="bullet">
/// <item>Every method may throw (network/IO): <see cref="UpdateCatalogue.CheckAsync"/> degrades each source's
/// failure to one logged warning and one named failure (never a startup failure or UI block).</item>
/// <item>Entries are surfaced UNFILTERED — year/compatibility reduction is
/// <see cref="CatalogueFilter"/>'s job so it stays uniform across sources and headless-testable.</item>
/// <item>Threading and the bound (TASK-157): <see cref="UpdateCatalogue.CheckAsync"/> runs each source's
/// <see cref="ListAsync"/> on the thread pool, all at once, under one overall bound (10 s by default). A listing may
/// block synchronously (a dead UNC share does): at the bound it is abandoned, its source named as not answering, and
/// a late result ignored. The token is cancelled at the bound or when the user cancels; honour it where you can. A
/// source whose listing can outlive the bound joins one still running rather than starting another, as
/// <see cref="FileSystemSource"/> does (TASK-252).</item>
/// </list>
/// </summary>
internal interface IModuleSource
{
    /// <summary>Attribution label (config <c>name:</c> or a derived default).</summary>
    string Name { get; }

    /// <summary>Enumerates every parseable update asset the source offers.</summary>
    Task<IReadOnlyList<ModuleCatalogueEntry>> ListAvailableAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Enumerates Core release bundles (<c>RADkit.bundle-{version}.zip</c>, UP-06) the source
    /// offers. Any configured source can serve core updates — there is deliberately no separate
    /// core-repo config field.
    /// </summary>
    Task<IReadOnlyList<CoreBundleEntry>> ListCoreBundlesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Both listings at once: what a check asks for (TASK-157). The default makes the two calls; a source that can
    /// answer both from one listing or one request (<see cref="FileSystemSource"/>) overrides it.
    /// </summary>
    async Task<SourceListing> ListAsync(CancellationToken cancellationToken = default)
        => new(await ListAvailableAsync(cancellationToken).ConfigureAwait(false),
            await ListCoreBundlesAsync(cancellationToken).ConfigureAwait(false));

    /// <summary>
    /// Opens one entry's zip content for reading, as it arrives: the stream need not be seekable, and is never buffered
    /// here. <see cref="UpdateDownloads"/> buffers it, reports progress and bounds a stall (TASK-116).
    /// </summary>
    Task<Stream> DownloadAsync(ModuleCatalogueEntry entry, CancellationToken cancellationToken = default);

    /// <summary>Opens a Core bundle's zip content for reading, as <see cref="DownloadAsync"/> does.</summary>
    Task<Stream> DownloadCoreBundleAsync(CoreBundleEntry entry, CancellationToken cancellationToken = default);
}

/// <summary>One source's answer to a check: its module entries and its Core bundles, both unfiltered.</summary>
internal sealed record SourceListing(IReadOnlyList<ModuleCatalogueEntry> Modules, IReadOnlyList<CoreBundleEntry> CoreBundles)
{
    /// <summary>
    /// Set when the source could not list afresh and served its last listing (TASK-167): why, for the check's summary,
    /// which then never says "up to date".
    /// </summary>
    public string? FromCache { get; init; }
}
