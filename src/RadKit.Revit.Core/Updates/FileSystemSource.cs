using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Versioning;
using Serilog;
using HumlApi = Huml.Net.HumlSerializer;

namespace RadKit.Revit.Core.Updates;

/// <summary>
/// HUML sidecar for a file-server update asset (design-spec §Module Store & Updater schema):
/// same fields as module.huml plus <c>release-notes</c>. The sidecar is OPTIONAL — an asset
/// without one is still a valid catalogue entry, derived from its name alone
/// (docs/decisions/2026-07-05-update-sources-model.md §3). All properties <c>{ get; set; }</c>
/// for Huml.Net; field types mirror <c>ModuleManifest</c> (Guid.Empty / 0 / null = absent).
/// </summary>
public class UpdateSidecar
{
    public Guid Guid { get; set; }
    public string Id { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string ReleaseNotes { get; set; } = string.Empty;
    public string MinCoreVersion { get; set; } = string.Empty;
    public int MinRevitVersion { get; set; }
    public int? MaxRevitVersion { get; set; }
}

/// <summary>
/// <see cref="IModuleSource"/> over a local/UNC directory of
/// <c>{id}-{version}-revit{year}.zip</c> assets with optional same-basename <c>.huml</c>
/// sidecars (UP-02, TASK-091). The enterprise file-server case. A check lists the folder once
/// (<see cref="ListAsync"/>) for both module entries and Core bundles (TASK-157). The I/O is synchronous
/// inside the async surface and can block for as long as Windows waits on an unreachable share: the check
/// runs it on the thread pool and abandons it at its overall bound (<see cref="UpdateCatalogue.CheckAsync"/>). A listing
/// still running from an earlier check is joined, not started again (TASK-252), so a dead share holds one worker however
/// often the user checks.
/// </summary>
internal sealed class FileSystemSource : IModuleSource
{
    private readonly string _directory;
    private readonly Func<string, IEnumerable<string>> _listZips;
    private readonly SemVersion? _runningCore;

    // TASK-252: each folder's listing in flight, across instances (every check builds its sources afresh). Removed when
    // the listing ends, so a finished one is never served again.
    private static readonly ConcurrentDictionary<string, Task<IReadOnlyList<string>>> _listingsInFlight =
        new(StringComparer.OrdinalIgnoreCase);

    /// <param name="listZips">The folder listing; a test seam that counts listings. Default: the folder's *.zip files.</param>
    /// <param name="runningCore">Only a Core bundle above it is opened for its years (TASK-245): one at or below it is
    /// never offered. Null: every bundle is opened.</param>
    public FileSystemSource(string name, string directory, Func<string, IEnumerable<string>>? listZips = null,
        SemVersion? runningCore = null)
    {
        Name = name;
        _directory = directory;
        _runningCore = runningCore;
        _listZips = listZips ?? (static folder => Directory.EnumerateFiles(folder, "*.zip"));
    }

    public string Name { get; }

    /// <summary>One listing of the folder serves both module entries and Core bundles.</summary>
    public async Task<SourceListing> ListAsync(CancellationToken cancellationToken = default)
    {
        var zips = await ListZipsAsync(cancellationToken).ConfigureAwait(false);
        return new SourceListing(Modules(zips, cancellationToken), Bundles(zips, cancellationToken));
    }

    public async Task<IReadOnlyList<ModuleCatalogueEntry>> ListAvailableAsync(CancellationToken cancellationToken = default)
        => Modules(await ListZipsAsync(cancellationToken).ConfigureAwait(false), cancellationToken);

    public async Task<IReadOnlyList<CoreBundleEntry>> ListCoreBundlesAsync(CancellationToken cancellationToken = default)
        => Bundles(await ListZipsAsync(cancellationToken).ConfigureAwait(false), cancellationToken);

    /// <summary>
    /// The folder's *.zip files. Listed here, synchronously, unless a listing of the folder is still running (an earlier
    /// check abandoned it at its bound: TASK-252); then that one is awaited under this caller's token, and its answer, or
    /// its failure, is this caller's too. A missing or unreachable folder throws: the check names the source and logs it.
    /// </summary>
    private Task<IReadOnlyList<string>> ListZipsAsync(CancellationToken cancellationToken)
    {
        var key = _directory.TrimEnd('\\', '/');
        var mine = new TaskCompletionSource<IReadOnlyList<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var running = _listingsInFlight.GetOrAdd(key, mine.Task);
        if (running != mine.Task)
        {
            Log.Information("Update source {Source}: {Folder} is still being listed for an earlier check; waiting for that " +
                "listing rather than starting another", Name, _directory);
            return running.WaitAsync(cancellationToken);
        }

        try
        {
            mine.SetResult(_listZips(_directory).ToList());
        }
        catch (Exception ex)
        {
            mine.SetException(ex);
        }
        finally
        {
            _listingsInFlight.TryRemove(new KeyValuePair<string, Task<IReadOnlyList<string>>>(key, mine.Task));
        }
        return mine.Task;
    }

    private IReadOnlyList<ModuleCatalogueEntry> Modules(IReadOnlyList<string> zips, CancellationToken cancellationToken)
    {
        var entries = new List<ModuleCatalogueEntry>();
        foreach (var zipPath in zips)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var fileName = Path.GetFileName(zipPath);
            if (!UpdateAssetName.TryParse(fileName, out var id, out var version, out var year))
            {
                // Core bundles share the directory (Bundles lists them); anything else is misnamed.
                if (UpdateAssetName.IsUnrecognisedZip(fileName))
                    Log.Information(UpdateAssetName.UnrecognisedZipMessage, Name, fileName);
                continue;
            }

            var sidecar = TryReadSidecar(Path.ChangeExtension(zipPath, ".huml"));
            entries.Add(new ModuleCatalogueEntry
            {
                Id = id,
                Guid = sidecar?.Guid is { } guid && guid != System.Guid.Empty ? guid : null,
                Version = version!,
                RevitYear = year,
                Notes = string.IsNullOrWhiteSpace(sidecar?.ReleaseNotes) ? null : sidecar!.ReleaseNotes,
                AssetRef = zipPath,
                SourceName = Name,
                MinCoreVersion = sidecar?.MinCoreVersion ?? string.Empty,
                MinRevitVersion = sidecar?.MinRevitVersion ?? 0,
                MaxRevitVersion = sidecar?.MaxRevitVersion,
            });
        }
        return entries;
    }

    private IReadOnlyList<CoreBundleEntry> Bundles(IReadOnlyList<string> zips, CancellationToken cancellationToken)
    {
        var bundles = new List<CoreBundleEntry>();
        foreach (var zipPath in zips)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!CoreBundleAssetName.TryParse(Path.GetFileName(zipPath), out var version))
                continue;
            // One at or below the running Core is never offered, so neither its zip nor its sidecar is opened (TASK-245).
            var offered = _runningCore is null || version! > _runningCore;
            var years = offered ? CoreBundleAssetName.ReadYears(zipPath) : null;
            // A path source has no release body: an optional RADkit.bundle-{version}.huml carries the notes (TASK-170).
            // Only release-notes is read; the bundle's own name and payload say the rest.
            var notes = offered ? TryReadSidecar(Path.ChangeExtension(zipPath, ".huml"))?.ReleaseNotes : null;
            bundles.Add(new CoreBundleEntry
            {
                Version = version!,
                AssetRef = zipPath,
                SourceName = Name,
                RevitYears = years,
                Notes = string.IsNullOrWhiteSpace(notes) ? null : notes,
            });
        }
        return bundles;
    }

    public Task<Stream> DownloadAsync(ModuleCatalogueEntry entry, CancellationToken cancellationToken = default)
        => Task.FromResult<Stream>(File.OpenRead(entry.AssetRef));

    public Task<Stream> DownloadCoreBundleAsync(CoreBundleEntry entry, CancellationToken cancellationToken = default)
        => Task.FromResult<Stream>(File.OpenRead(entry.AssetRef));

    private UpdateSidecar? TryReadSidecar(string sidecarPath)
    {
        if (!File.Exists(sidecarPath))
            return null;
        try
        {
            // Same options as every manifest parse (GuidConverter for the guid field).
            return HumlApi.Deserialize<UpdateSidecar>(File.ReadAllText(sidecarPath), ManifestHuml.Options);
        }
        catch (Exception ex)
        {
            // A broken sidecar downgrades the entry to asset-name-derived — never drops the asset.
            Log.Warning(ex, "Update source {Source}: sidecar {Sidecar} could not be parsed — using asset name only",
                Name, Path.GetFileName(sidecarPath));
            return null;
        }
    }
}
