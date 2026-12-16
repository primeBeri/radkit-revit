using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using RadKit.Revit.Core.Versioning;
using Serilog;

namespace RadKit.Revit.Core.Updates;

/// <summary>
/// <see cref="IModuleSource"/> over a GitHub repository's releases (UP-02, TASK-091).
/// Metadata is GitHub-native (docs/decisions/2026-07-05-update-sources-model.md §3): the asset
/// FILENAME is the version authority (one release may carry several modules/years, so the tag is
/// not), the release body supplies the notes, drafts are invisible unauthenticated and
/// <c>prerelease</c> releases are excluded (prerelease channels are post-V1).
/// <para>
/// Requests (TASK-167): one check sends one releases request (<see cref="ListAsync"/>), 100 releases a page,
/// following the <c>Link</c> header up to <see cref="MaxPages"/>. Rate limits (60 requests an hour unauthenticated):
/// when a cache file path is supplied, the last listing is cached with its ETag and re-requested with
/// <c>If-None-Match</c>. A 304 saves the download, not the rate limit: GitHub exempts it only for authenticated
/// requests, and this source is unauthenticated. The cached listing is also the fallback when GitHub refuses (403,
/// 429) or cannot be reached, with one warning naming the source and when its limit resets. Auth (private repos) is
/// deliberately deferred post-V1.
/// </para>
/// The optional <see cref="HttpMessageHandler"/> is the headless-test seam (canned responses,
/// no network). A failure with no cache to fall back on throws — <see cref="UpdateCatalogue"/> degrades it to one
/// logged warning per source.
/// </summary>
internal sealed class GitHubReleasesSource : IModuleSource
{
    private const string UserAgent = "RADkit-Updater";

    /// <summary>The most release pages one check reads (100 releases each, TASK-167).</summary>
    internal const int MaxPages = 5;

    /// <summary>
    /// How long one listing may take before the cached one is served: inside the check's own bound
    /// (<see cref="UpdateCatalogue.DefaultBound"/>), so a slow or silent GitHub falls back rather than being abandoned.
    /// </summary>
    internal static readonly TimeSpan DefaultListingDeadline = UpdateCatalogue.DefaultBound - TimeSpan.FromSeconds(2);

    private readonly string _repo;
    private readonly string? _cacheFilePath;
    private readonly HttpMessageHandler? _handler;
    private readonly TimeSpan _listingDeadline;

    /// <param name="listingDeadline">The test seam for <see cref="DefaultListingDeadline"/>.</param>
    public GitHubReleasesSource(
        string name, string repo, string? cacheFilePath = null, HttpMessageHandler? handler = null,
        TimeSpan? listingDeadline = null)
    {
        Name = name;
        _repo = repo;
        _cacheFilePath = cacheFilePath;
        _handler = handler;
        _listingDeadline = listingDeadline ?? DefaultListingDeadline;
    }

    public string Name { get; }

    /// <summary>A check's listing: modules and Core bundles from one releases request (TASK-167).</summary>
    public async Task<SourceListing> ListAsync(CancellationToken cancellationToken = default)
    {
        var (json, fromCache) = await FetchReleasesJsonAsync(cancellationToken).ConfigureAwait(false);
        return new SourceListing(ParseReleases(json), ParseCoreBundles(json)) { FromCache = fromCache };
    }

    public async Task<IReadOnlyList<ModuleCatalogueEntry>> ListAvailableAsync(CancellationToken cancellationToken = default)
    {
        var (json, _) = await FetchReleasesJsonAsync(cancellationToken).ConfigureAwait(false);
        return ParseReleases(json);
    }

    public async Task<IReadOnlyList<CoreBundleEntry>> ListCoreBundlesAsync(CancellationToken cancellationToken = default)
    {
        var (json, _) = await FetchReleasesJsonAsync(cancellationToken).ConfigureAwait(false);
        return ParseCoreBundles(json);
    }

    public Task<Stream> DownloadAsync(ModuleCatalogueEntry entry, CancellationToken cancellationToken = default)
        => DownloadRefAsync(entry.AssetRef, cancellationToken);

    public Task<Stream> DownloadCoreBundleAsync(CoreBundleEntry entry, CancellationToken cancellationToken = default)
        => DownloadRefAsync(entry.AssetRef, cancellationToken);

    /// <summary>
    /// The asset's body as it arrives, never buffered here: <see cref="UpdateDownloads"/> reads it in chunks, reporting
    /// progress and failing a stalled transfer (TASK-116). The client's 30 s timeout covers only the wait for headers.
    /// </summary>
    private async Task<Stream> DownloadRefAsync(string url, CancellationToken cancellationToken)
    {
        var client = CreateClient();
        HttpResponseMessage? response = null;
        try
        {
            response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            var body = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            return new HttpDownloadStream(body, response, client);
        }
        catch
        {
            response?.Dispose();
            client.Dispose();
            throw;
        }
    }

    private HttpClient CreateClient()
    {
        var client = _handler is null ? new HttpClient() : new HttpClient(_handler, disposeHandler: false);
        client.Timeout = TimeSpan.FromSeconds(30);
        client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent); // required by the GitHub API
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    /// <summary>The listing, and why it came from the cache when it did (null: GitHub answered).</summary>
    private async Task<(string Json, string? FromCache)> FetchReleasesJsonAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var (cachedEtag, cachedBody) = ReadCache();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(_listingDeadline);
        try
        {
            return (await FetchFromGitHubAsync(cachedEtag, cachedBody, deadline.Token).ConfigureAwait(false), null);
        }
        catch (Exception ex) when (cachedBody is not null && !cancellationToken.IsCancellationRequested
                                   && Describe(ex) is { } problem)
        {
            var resetAt = (ex as RefusedException)?.ResetAt;
            if (resetAt is { } at)
                Log.Warning("Update source {Source}: GitHub {Problem:l}; using the releases it listed last time. " +
                            "Its rate limit resets at {ResetAt:yyyy-MM-dd HH':'mm} UTC.", Name, problem, at);
            else
                Log.Warning("Update source {Source}: GitHub {Problem:l}; using the releases it listed last time.", Name, problem);
            Log.Debug(ex, "Update source {Source}: the request that fell back to the cache", Name);
            return (cachedBody, WithReset($"GitHub {problem}", resetAt));
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            // Our own deadline with no cache to serve: a timeout, which the check names, not a cancellation.
            throw new TimeoutException(string.Create(CultureInfo.InvariantCulture,
                $"GitHub did not answer within {_listingDeadline.TotalSeconds:0.#} s"), ex);
        }
    }

    /// <summary>
    /// What went wrong, for a failure worth the cached listing; null for one that is not, such as a 404 (the repository
    /// is gone, renamed or private). The caller cancelling (the check's bound or the user) never falls back: the caller
    /// checks that first, so a cancellation seen here is the listing deadline.
    /// </summary>
    private static string? Describe(Exception ex) => ex switch
    {
        RefusedException refused => refused.Problem,
        InvalidListingException => "answered with something other than a release list",
        OperationCanceledException => "did not answer in time",
        HttpRequestException { StatusCode: null } => $"could not be reached ({ex.Message.TrimEnd('.')})",
        HttpRequestException { StatusCode: { } status } when (int)status >= 500 =>
            $"answered with a server error ({(int)status})",
        _ => null,
    };

    private async Task<string> FetchFromGitHubAsync(string? cachedEtag, string? cachedBody, CancellationToken cancellationToken)
    {
        using var client = CreateClient();
        Uri? url = new($"https://api.github.com/repos/{_repo}/releases?per_page=100");
        var pages = new List<string>();
        string? etag = null;
        for (var page = 1; url is not null && page <= MaxPages; page++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            // The ETag stands for the first page; an unchanged first page means an unchanged listing.
            if (page == 1 && cachedEtag is not null && cachedBody is not null)
                request.Headers.TryAddWithoutValidation("If-None-Match", cachedEtag);

            using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (page == 1 && response.StatusCode == HttpStatusCode.NotModified && cachedBody is not null)
            {
                Log.Debug("Update source {Source}: releases unchanged (304, served from cache)", Name);
                return cachedBody;
            }
            if (response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests)
                throw new RefusedException(response);
            response.EnsureSuccessStatusCode();

            if (page == 1)
                etag = response.Headers.ETag?.Tag;
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (!IsReleaseList(body))
                throw new InvalidListingException(); // a proxy's or captive portal's page: never cached
            pages.Add(body);
            url = NextPage(response);
        }
        if (url is not null)
            Log.Information("Update source {Source}: only the newest {Count} releases were read", Name, MaxPages * 100);

        var listing = MergePages(pages);
        WriteCache(etag, listing);
        return listing;
    }

    private static bool IsReleaseList(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.ValueKind == JsonValueKind.Array;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>The <c>Link</c> header's next page (RFC 8288), followed only on the GitHub API itself.</summary>
    private Uri? NextPage(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Link", out var values))
            return null;
        foreach (var link in string.Join(",", values).Split(','))
        {
            var parts = link.Split(';');
            if (!IsNext(parts.Skip(1)))
                continue;
            var target = parts[0].Trim().TrimStart('<').TrimEnd('>');
            if (Uri.TryCreate(target, UriKind.Absolute, out var uri)
                && uri.Scheme == Uri.UriSchemeHttps
                && string.Equals(uri.Host, "api.github.com", StringComparison.OrdinalIgnoreCase))
                return uri;
            Log.Information("Update source {Source}: a next-page link off the GitHub API was not followed: {Link}",
                Name, target);
            return null;
        }
        return null;

        // rel="next", rel=next or rel="next last", in any case.
        static bool IsNext(IEnumerable<string> parameters) => parameters
            .Select(p => p.Split('=', 2))
            .Any(kv => kv.Length == 2
                       && kv[0].Trim().Equals("rel", StringComparison.OrdinalIgnoreCase)
                       && kv[1].Trim().Trim('"').Split(' ', StringSplitOptions.RemoveEmptyEntries)
                           .Contains("next", StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>The pages' release arrays as one array: what is parsed and cached.</summary>
    private static string MergePages(List<string> pages)
    {
        if (pages.Count == 1)
            return pages[0];
        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartArray();
            foreach (var page in pages)
            {
                using var document = JsonDocument.Parse(page);
                foreach (var release in document.RootElement.EnumerateArray())
                    release.WriteTo(writer);
            }
            writer.WriteEndArray();
        }
        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    /// <summary><paramref name="text"/>, adding when GitHub's rate limit resets if it said.</summary>
    private static string WithReset(string text, DateTimeOffset? resetAt) => resetAt is { } at
        ? string.Create(CultureInfo.InvariantCulture, $"{text}; its rate limit resets at {at:yyyy-MM-dd HH:mm} UTC")
        : text;

    /// <summary>GitHub refused the request (403, 429): usually the rate limit, whose reset time it may give.</summary>
    private sealed class RefusedException : HttpRequestException
    {
        public RefusedException(HttpResponseMessage response)
            : this(Refusal(response), ResetOf(response), response.StatusCode) { }

        private RefusedException(string problem, DateTimeOffset? resetAt, HttpStatusCode status)
            : base(WithReset(problem, resetAt), null, status)
        {
            Problem = problem;
            ResetAt = resetAt;
        }

        /// <summary>"refused the request (403 Forbidden)", without the reset time.</summary>
        public string Problem { get; }

        public DateTimeOffset? ResetAt { get; }

        private static string Refusal(HttpResponseMessage response) =>
            string.IsNullOrWhiteSpace(response.ReasonPhrase)
                ? $"refused the request ({(int)response.StatusCode})"
                : $"refused the request ({(int)response.StatusCode} {response.ReasonPhrase})";

        private static DateTimeOffset? ResetOf(HttpResponseMessage response) =>
            response.Headers.TryGetValues("X-RateLimit-Reset", out var values)
            && long.TryParse(values.FirstOrDefault(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds)
                ? DateTimeOffset.FromUnixTimeSeconds(seconds)
                : null;
    }

    /// <summary>A 200 whose body is not a JSON array of releases (a proxy's or captive portal's page).</summary>
    private sealed class InvalidListingException() : IOException("the answer was not a release list");

    private (string? Etag, string? Body) ReadCache()
    {
        if (_cacheFilePath is null || !File.Exists(_cacheFilePath))
            return (null, null);
        try
        {
            // Cache file layout: first line = ETag (empty when GitHub sent none), remainder = the listing.
            var text = File.ReadAllText(_cacheFilePath);
            var newline = text.IndexOf('\n');
            if (newline < 0)
                return (null, null);
            var body = text[(newline + 1)..];
            if (!IsReleaseList(body))
            {
                Log.Debug("Update source {Source}: the release cache is not a release list — ignoring it", Name);
                return (null, null);
            }
            var etag = text[..newline].Trim();
            return (etag.Length == 0 ? null : etag, body);
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "Update source {Source}: unreadable release cache — ignoring", Name);
            return (null, null);
        }
    }

    /// <summary>
    /// Kept without an ETag too: it is the fallback when GitHub refuses. Written to a temp file and moved into place
    /// (TASK-251): another source for the same repo, or another same-year Revit, may read it meanwhile, and must see
    /// the old listing or the new one, never a file emptied and half refilled.
    /// </summary>
    private void WriteCache(string? etag, string body)
    {
        if (_cacheFilePath is null)
            return;
        var temp = $"{_cacheFilePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_cacheFilePath)!);
            File.WriteAllText(temp, (etag ?? string.Empty) + "\n" + body);
            File.Move(temp, _cacheFilePath, overwrite: true);
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "Update source {Source}: could not write release cache", Name);
            try
            {
                File.Delete(temp);
            }
            catch (Exception cleanup)
            {
                Log.Debug(cleanup, "Update source {Source}: could not remove {Temp}", Name, temp);
            }
        }
    }

    private IReadOnlyList<CoreBundleEntry> ParseCoreBundles(string json)
    {
        var bundles = new List<CoreBundleEntry>();
        using var document = JsonDocument.Parse(json);

        foreach (var release in document.RootElement.EnumerateArray())
        {
            if (release.TryGetProperty("draft", out var draft) && draft.GetBoolean())
                continue;
            if (release.TryGetProperty("prerelease", out var prerelease) && prerelease.GetBoolean())
                continue;
            if (!release.TryGetProperty("assets", out var assets))
                continue;

            var notes = release.TryGetProperty("body", out var body) && body.ValueKind == JsonValueKind.String
                ? body.GetString()
                : null;

            // The years marker beside a bundle in its own release (TASK-321): its name carries the years, so the check
            // leaves out a bundle without the running year with no download.
            var markers = new List<(SemVersion Version, IReadOnlyCollection<int> Years)>();
            foreach (var asset in assets.EnumerateArray())
                if (asset.TryGetProperty("name", out var markerName) && markerName.GetString() is { } marker &&
                    CoreBundleAssetName.TryParseYearsMarker(marker, out var markerVersion, out var markerYears))
                    markers.Add((markerVersion!, markerYears!));

            foreach (var asset in assets.EnumerateArray())
            {
                var assetName = asset.TryGetProperty("name", out var nameProp) ? nameProp.GetString() : null;
                var downloadUrl = asset.TryGetProperty("browser_download_url", out var urlProp) ? urlProp.GetString() : null;
                if (assetName is null || downloadUrl is null)
                    continue;
                if (!CoreBundleAssetName.TryParse(assetName, out var version))
                    continue;

                bundles.Add(new CoreBundleEntry
                {
                    Version = version!,
                    AssetRef = downloadUrl,
                    SourceName = Name,
                    Notes = string.IsNullOrWhiteSpace(notes) ? null : notes,
                    RevitYears = markers.FirstOrDefault(m => m.Version.CompareTo(version!) == 0).Years,
                });
            }
        }

        return bundles;
    }

    private IReadOnlyList<ModuleCatalogueEntry> ParseReleases(string json)
    {
        var entries = new List<ModuleCatalogueEntry>();
        using var document = JsonDocument.Parse(json);

        foreach (var release in document.RootElement.EnumerateArray())
        {
            if (release.TryGetProperty("draft", out var draft) && draft.GetBoolean())
                continue;
            if (release.TryGetProperty("prerelease", out var prerelease) && prerelease.GetBoolean())
                continue;
            if (!release.TryGetProperty("assets", out var assets))
                continue;

            var notes = release.TryGetProperty("body", out var body) && body.ValueKind == JsonValueKind.String
                ? body.GetString()
                : null;

            foreach (var asset in assets.EnumerateArray())
            {
                var assetName = asset.TryGetProperty("name", out var nameProp) ? nameProp.GetString() : null;
                var downloadUrl = asset.TryGetProperty("browser_download_url", out var urlProp) ? urlProp.GetString() : null;
                if (assetName is null || downloadUrl is null)
                    continue;

                if (!UpdateAssetName.TryParse(assetName, out var id, out var version, out var year))
                {
                    // Bundles and other files (checksums) are expected; a .zip under neither rule is misnamed.
                    if (UpdateAssetName.IsUnrecognisedZip(assetName))
                        Log.Information(UpdateAssetName.UnrecognisedZipMessage, Name, assetName);
                    continue;
                }

                entries.Add(new ModuleCatalogueEntry
                {
                    Id = id,
                    Guid = null, // GitHub assets cannot carry the GUID — verified post-download
                    Version = version!,
                    RevitYear = year,
                    Notes = string.IsNullOrWhiteSpace(notes) ? null : notes,
                    AssetRef = downloadUrl,
                    SourceName = Name,
                });
            }
        }

        return entries;
    }
}
