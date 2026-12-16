using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using RadKit.Revit.Core.Updates;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Headless coverage for the GitHub releases source (UP-02, TASK-091) via a canned
/// <see cref="HttpMessageHandler"/> — no network. Pins: asset selection by name, prerelease/draft
/// exclusion, notes from the release body, one request per check, paging, and the cache: an ETag saves
/// bandwidth (an unauthenticated 304 still counts against the rate limit), and the cached body is the fallback
/// when GitHub refuses or cannot be reached (TASK-167).
/// </summary>
public sealed class GitHubReleasesSourceTests : IDisposable
{
    private const string ReleasesJson = """
    [
      {
        "tag_name": "v1.2.0",
        "draft": false,
        "prerelease": false,
        "body": "Release notes here",
        "assets": [
          { "name": "rad.test.mod-1.2.0-revit2026.zip", "browser_download_url": "https://example.test/dl/mod-2026.zip" },
          { "name": "rad.test.mod-1.2.0-revit2025.zip", "browser_download_url": "https://example.test/dl/mod-2025.zip" },
          { "name": "checksums.txt", "browser_download_url": "https://example.test/dl/checksums.txt" }
        ]
      },
      {
        "tag_name": "v2.0.0-rc.1",
        "draft": false,
        "prerelease": true,
        "body": "RC notes",
        "assets": [
          { "name": "rad.test.mod-2.0.0-rc.1-revit2026.zip", "browser_download_url": "https://example.test/dl/rc.zip" }
        ]
      },
      {
        "tag_name": "draft",
        "draft": true,
        "prerelease": false,
        "body": "",
        "assets": [
          { "name": "rad.test.mod-9.9.9-revit2026.zip", "browser_download_url": "https://example.test/dl/draft.zip" }
        ]
      }
    ]
    """;

    private sealed class FakeHandler : HttpMessageHandler
    {
        public Func<HttpRequestMessage, HttpResponseMessage> Respond { get; set; } =
            _ => new HttpResponseMessage(HttpStatusCode.NotFound);

        /// <summary>When set, answers in place of <see cref="Respond"/>, honouring the request's token.</summary>
        public Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>? RespondAsync { get; set; }

        public List<HttpRequestMessage> Requests { get; } = new();

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return RespondAsync is { } respond ? respond(request, cancellationToken) : Task.FromResult(Respond(request));
        }
    }

    private readonly string _cacheDir;
    private readonly FakeHandler _handler = new();

    public GitHubReleasesSourceTests()
    {
        _cacheDir = Path.Combine(Path.GetTempPath(), "RadKitTests", "gh-source-" + Guid.NewGuid().ToString("N"));
    }

    public void Dispose()
    {
        try { Directory.Delete(_cacheDir, recursive: true); } catch { /* best effort */ }
    }

    private GitHubReleasesSource CreateSource(bool withCache = false)
        => new("test-repo", "owner/repo",
            withCache ? Path.Combine(_cacheDir, "owner_repo.releases.cache") : null, _handler);

    private static HttpResponseMessage JsonResponse(string body, string? etag = null)
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        if (etag is not null)
            response.Headers.TryAddWithoutValidation("ETag", etag);
        return response;
    }

    [Fact]
    public async Task ListAvailable_ParsesAssets_ExcludingPrereleaseDraftAndNonModuleAssets()
    {
        _handler.Respond = _ => JsonResponse(ReleasesJson);

        var entries = await CreateSource().ListAvailableAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, entries.Count); // both years of 1.2.0; RC + draft + checksums excluded
        Assert.All(entries, e => Assert.Equal("rad.test.mod", e.Id));
        Assert.All(entries, e => Assert.Equal("1.2.0", e.Version.ToString()));
        Assert.All(entries, e => Assert.Equal("Release notes here", e.Notes));
        Assert.All(entries, e => Assert.Null(e.Guid)); // GitHub assets cannot carry the GUID
        Assert.Contains(entries, e => e.RevitYear == 2026 && e.AssetRef == "https://example.test/dl/mod-2026.zip");

        var request = Assert.Single(_handler.Requests);
        Assert.Equal("https://api.github.com/repos/owner/repo/releases?per_page=100", request.RequestUri!.ToString());
        Assert.NotEmpty(request.Headers.UserAgent); // required by the GitHub API
    }

    [Fact]
    public async Task Check_MisnamedZip_LogsOneInformationNamingIt()
    {
        LogCapture.Install();
        var name = "gh-misnamed-" + Guid.NewGuid().ToString("N");
        _handler.Respond = _ => JsonResponse("""
        [
          {
            "tag_name": "v1.2.0", "draft": false, "prerelease": false, "body": "",
            "assets": [
              { "name": "rad.test.mod-1.2.0-revit2026.zip", "browser_download_url": "https://example.test/dl/a.zip" },
              { "name": "RADkit.bundle-0.9.1.zip", "browser_download_url": "https://example.test/dl/b.zip" },
              { "name": "rad.test.mod-1.2.0.zip", "browser_download_url": "https://example.test/dl/c.zip" },
              { "name": "checksums.txt", "browser_download_url": "https://example.test/dl/checksums.txt" }
            ]
          }
        ]
        """);
        var source = new GitHubReleasesSource(name, "owner/repo", cacheFilePath: null, _handler);

        // One check lists both modules and bundles (UpdateCatalogue.CheckAsync).
        await source.ListAvailableAsync(TestContext.Current.CancellationToken);
        await source.ListCoreBundlesAsync(TestContext.Current.CancellationToken);

        var logged = Assert.Single(LogCapture.ForSource(name));
        Assert.Equal(Serilog.Events.LogEventLevel.Information, logged.Level);
        Assert.Contains("rad.test.mod-1.2.0.zip", logged.RenderMessage());
        Assert.Contains("{id}-{version}-revit{year}.zip", logged.RenderMessage());
    }

    [Fact]
    public async Task ListAvailable_SecondCallSendsETag_And304ServesCache()
    {
        _handler.Respond = request =>
            request.Headers.Contains("If-None-Match")
                ? new HttpResponseMessage(HttpStatusCode.NotModified)
                : JsonResponse(ReleasesJson, etag: "\"abc123\"");

        var source = CreateSource(withCache: true);
        var first = await source.ListAvailableAsync(TestContext.Current.CancellationToken);
        var second = await source.ListAvailableAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, _handler.Requests.Count);
        Assert.False(_handler.Requests[0].Headers.Contains("If-None-Match"));
        var etag = Assert.Single(_handler.Requests[1].Headers.GetValues("If-None-Match"));
        Assert.Equal("\"abc123\"", etag);
        Assert.Equal(first.Count, second.Count); // 304 served the cached catalogue
        Assert.Single(Directory.EnumerateFiles(_cacheDir)); // cache file written
    }

    [Fact]
    public async Task ListAvailable_HttpError_Throws()
    {
        _handler.Respond = _ => new HttpResponseMessage(HttpStatusCode.Forbidden); // rate-limited

        // No cache to fall back on: the aggregation layer (UpdateCatalogue.CheckAsync) degrades this to a warning.
        var ex = await Assert.ThrowsAnyAsync<HttpRequestException>(() => CreateSource().ListAvailableAsync(TestContext.Current.CancellationToken));
        Assert.Contains("403", ex.Message);
    }

    // ---------------------------------------------------------------- TASK-167

    private static string Release(string version, bool withBundle = false) => $$"""
      {
        "tag_name": "v{{version}}", "draft": false, "prerelease": false, "body": "",
        "assets": [
          { "name": "rad.test.mod-{{version}}-revit2026.zip", "browser_download_url": "https://example.test/dl/{{version}}.zip" }{{(withBundle
              ? $$""", { "name": "RADkit.bundle-{{version}}.zip", "browser_download_url": "https://example.test/dl/core-{{version}}.zip" }"""
              : "")}}
        ]
      }
    """;

    // ---------------------------------------------------------------- TASK-321

    private static string BundleRelease(string version, params string[] markers) => $$"""
      {
        "tag_name": "v{{version}}", "draft": false, "prerelease": false, "body": "",
        "assets": [
          { "name": "RADkit.bundle-{{version}}.zip", "browser_download_url": "https://example.test/dl/core-{{version}}.zip" }{{string.Concat(markers.Select(m =>
              $$""", { "name": "{{m}}", "browser_download_url": "https://example.test/dl/{{m}}" }"""))}}
        ]
      }
    """;

    [Fact]
    public async Task ListCoreBundles_AYearsMarkerInItsRelease_GivesTheBundlesYears()
    {
        _handler.Respond = _ => JsonResponse($"[{BundleRelease("1.3.0", "RADkit.bundle-1.3.0-revit2026-2027.years")}]");

        var bundle = Assert.Single(await CreateSource().ListCoreBundlesAsync(TestContext.Current.CancellationToken));

        Assert.Equal([2026, 2027], bundle.RevitYears);
    }

    [Fact]
    public async Task ListCoreBundles_NoMarker_OrAnotherVersionsMarker_LeavesTheYearsUnknown()
    {
        _handler.Respond = _ => JsonResponse(
            $"[{BundleRelease("1.3.0", "RADkit.bundle-1.2.0-revit2026.years")},{BundleRelease("1.2.0")}]");

        var bundles = await CreateSource().ListCoreBundlesAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, bundles.Count);
        Assert.All(bundles, b => Assert.Null(b.RevitYears)); // a marker counts only beside its own bundle
    }

    [Fact]
    public async Task Check_ABundleWhoseMarkerLacksTheRunningYear_IsNotOffered()
    {
        // Without the marker a 2025 user downloaded it to find out, and saw one Failed Core row (TASK-245).
        _handler.Respond = _ => JsonResponse($"[{BundleRelease("1.3.0", "RADkit.bundle-1.3.0-revit2026-2027.years")}]");

        var check = await UpdateCatalogue.CheckAsync([CreateSource()], runningRevitYear: 2025, installedCoreVersion: null,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Empty(check.CoreBundles);
        Assert.Single(_handler.Requests);
    }

    private static HttpResponseMessage WithNextPage(HttpResponseMessage response, int page)
    {
        response.Headers.TryAddWithoutValidation("Link",
            $"<https://api.github.com/repositories/1/releases?per_page=100&page={page}>; rel=\"next\", " +
            "<https://api.github.com/repositories/1/releases?per_page=100&page=9>; rel=\"last\"");
        return response;
    }

    [Fact]
    public async Task Check_SendsOneReleasesRequest_ForModulesAndCoreTogether()
    {
        _handler.Respond = _ => JsonResponse($"[{Release("1.2.0", withBundle: true)}]");

        var check = await UpdateCatalogue.CheckAsync([CreateSource()], runningRevitYear: 2026, installedCoreVersion: null,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Single(_handler.Requests);
        Assert.Single(check.Modules);
        Assert.Single(check.CoreBundles);
    }

    [Fact]
    public async Task Fetch_RateLimitedWithACache_ServesTheCache_WithOneWarningNamingTheSourceAndTheReset()
    {
        LogCapture.Install();
        var name = "gh-limited-" + Guid.NewGuid().ToString("N");
        var source = new GitHubReleasesSource(name, "owner/repo", Path.Combine(_cacheDir, "c.cache"), _handler);
        _handler.Respond = _ => JsonResponse(ReleasesJson, etag: "\"abc\"");
        var cached = await source.ListAvailableAsync(TestContext.Current.CancellationToken);
        const long reset = 1_800_000_000;
        _handler.Respond = _ =>
        {
            var refused = new HttpResponseMessage(HttpStatusCode.Forbidden);
            refused.Headers.TryAddWithoutValidation("X-RateLimit-Remaining", "0");
            refused.Headers.TryAddWithoutValidation("X-RateLimit-Reset", reset.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return refused;
        };

        var served = await source.ListAvailableAsync(TestContext.Current.CancellationToken);

        Assert.Equal(cached.Count, served.Count);
        var warning = Assert.Single(LogCapture.ForSource(name), e => e.Level == Serilog.Events.LogEventLevel.Warning);
        Assert.Contains(DateTimeOffset.FromUnixTimeSeconds(reset).ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture),
            warning.RenderMessage());
    }

    [Fact]
    public async Task Fetch_TooManyRequests_WithACacheWrittenWithoutAnETag_ServesTheCache()
    {
        var source = CreateSource(withCache: true);
        _handler.Respond = _ => JsonResponse(ReleasesJson); // no ETag: the body is still kept for the fallback
        await source.ListAvailableAsync(TestContext.Current.CancellationToken);
        _handler.Respond = _ => new HttpResponseMessage(HttpStatusCode.TooManyRequests);

        Assert.Equal(2, (await source.ListAvailableAsync(TestContext.Current.CancellationToken)).Count);
        Assert.False(_handler.Requests[1].Headers.Contains("If-None-Match")); // nothing to send without an ETag
    }

    [Fact]
    public async Task Fetch_NetworkFailureWithACache_ServesTheCache_AndWithoutOneThrows()
    {
        var source = CreateSource(withCache: true);
        _handler.Respond = _ => JsonResponse(ReleasesJson, etag: "\"abc\"");
        await source.ListAvailableAsync(TestContext.Current.CancellationToken);
        _handler.Respond = _ => throw new HttpRequestException("No such host is known.");

        Assert.Equal(2, (await source.ListAvailableAsync(TestContext.Current.CancellationToken)).Count);
        await Assert.ThrowsAsync<HttpRequestException>(() => CreateSource().ListAvailableAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Fetch_TwoPages_OffersTheNewestAssetFromThePageAfterTheFirst()
    {
        _handler.Respond = request => request.RequestUri!.Query.Contains("page=2")
            ? JsonResponse($"[{Release("1.3.0")}]")
            : WithNextPage(JsonResponse($"[{Release("1.0.0")}]"), page: 2);

        var entries = await CreateSource().ListAvailableAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, _handler.Requests.Count);
        Assert.Contains("per_page=100", _handler.Requests[0].RequestUri!.Query);
        Assert.Contains(entries, e => e.Version.ToString() == "1.3.0");
        Assert.Contains(entries, e => e.Version.ToString() == "1.0.0");
    }

    [Fact]
    public async Task Fetch_ALinkChainThatNeverEnds_StopsAtTheBound()
    {
        var page = 1;
        _handler.Respond = _ => WithNextPage(JsonResponse($"[{Release($"1.0.{page}")}]"), page: ++page);

        var entries = await CreateSource().ListAvailableAsync(TestContext.Current.CancellationToken);

        Assert.Equal(GitHubReleasesSource.MaxPages, _handler.Requests.Count);
        Assert.Equal(GitHubReleasesSource.MaxPages, entries.Count);
    }

    [Fact]
    public async Task Fetch_ANextLinkOffGitHub_IsNotFollowed()
    {
        _handler.Respond = _ =>
        {
            var response = JsonResponse($"[{Release("1.0.0")}]");
            response.Headers.TryAddWithoutValidation("Link", "<https://elsewhere.test/releases?page=2>; rel=\"next\"");
            return response;
        };

        await CreateSource().ListAvailableAsync(TestContext.Current.CancellationToken);

        Assert.Single(_handler.Requests);
    }

    private async Task<GitHubReleasesSource> PrimedSource(string? name = null, TimeSpan? deadline = null)
    {
        var source = new GitHubReleasesSource(name ?? "test-repo", "owner/repo", CacheFile, _handler, deadline);
        _handler.Respond = _ => JsonResponse(ReleasesJson, etag: "\"abc\"");
        await source.ListAvailableAsync(TestContext.Current.CancellationToken);
        _handler.Requests.Clear();
        return source;
    }

    private string CacheFile => Path.Combine(_cacheDir, "owner_repo.releases.cache");

    [Fact]
    public async Task Fetch_ANonJson200WithACache_ServesTheCache_AndNeverCachesThePage()
    {
        // A proxy's block page or a captive portal answers 200 with HTML: it must not replace the fallback.
        var source = await PrimedSource();
        var before = File.ReadAllText(CacheFile);
        _handler.Respond = _ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("<html>Access denied</html>", Encoding.UTF8, "text/html"),
        };

        Assert.Equal(2, (await source.ListAvailableAsync(TestContext.Current.CancellationToken)).Count);
        Assert.Equal(before, File.ReadAllText(CacheFile));
    }

    [Fact]
    public async Task Fetch_NotFoundWithACache_Throws_ARepositoryGoneNeverFallsBack()
    {
        var source = await PrimedSource();
        _handler.Respond = _ => new HttpResponseMessage(HttpStatusCode.NotFound);

        await Assert.ThrowsAnyAsync<HttpRequestException>(() => source.ListAvailableAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Fetch_ServerErrorWithACache_ServesTheCache()
    {
        var source = await PrimedSource();
        _handler.Respond = _ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);

        Assert.Equal(2, (await source.ListAvailableAsync(TestContext.Current.CancellationToken)).Count);
    }

    [Fact]
    public async Task Fetch_ASecondPageRefusedWithACache_ServesTheWholeCachedListing_AndKeepsIt()
    {
        var source = await PrimedSource();
        var before = File.ReadAllText(CacheFile);
        _handler.Respond = request => request.RequestUri!.Query.Contains("page=2")
            ? new HttpResponseMessage(HttpStatusCode.Forbidden)
            : WithNextPage(JsonResponse($"[{Release("1.0.0")}]", etag: "\"new\""), page: 2);

        var entries = await source.ListAvailableAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, entries.Count); // the cached 1.2.0 pair, not the half-read 1.0.0
        Assert.Equal(before, File.ReadAllText(CacheFile));
    }

    [Fact]
    public async Task Fetch_304_ServesTheMergedListingOfEveryPage()
    {
        var source = CreateSource(withCache: true);
        _handler.Respond = request => request.Headers.Contains("If-None-Match")
            ? new HttpResponseMessage(HttpStatusCode.NotModified)
            : request.RequestUri!.Query.Contains("page=2")
                ? JsonResponse($"[{Release("1.3.0")}]")
                : WithNextPage(JsonResponse($"[{Release("1.0.0")}]", etag: "\"p1\""), page: 2);
        await source.ListAvailableAsync(TestContext.Current.CancellationToken);
        _handler.Requests.Clear();

        var entries = await source.ListAvailableAsync(TestContext.Current.CancellationToken);

        Assert.Single(_handler.Requests); // page 1's 304 stands for the listing
        Assert.Contains(entries, e => e.Version.ToString() == "1.3.0");
        Assert.Contains(entries, e => e.Version.ToString() == "1.0.0");
    }

    [Fact]
    public async Task Fetch_CallerCancelled_WithACache_ThrowsAndNeverServesTheCache()
    {
        // The check's bound cancels the same way: a source it abandoned must not look as if it answered.
        var source = await PrimedSource();
        using (var during = new CancellationTokenSource())
        {
            _handler.Respond = _ =>
            {
                during.Cancel(); // cancelled while the request is out, then refused
                return new HttpResponseMessage(HttpStatusCode.Forbidden);
            };
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => source.ListAvailableAsync(during.Token));
        }
        using (var before = new CancellationTokenSource())
        {
            before.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => source.ListAvailableAsync(before.Token));
        }
    }

    [Fact]
    public async Task Fetch_NoAnswerWithinTheListingDeadline_ServesTheCache_AndWithoutOneIsATimeout()
    {
        var source = await PrimedSource(deadline: TimeSpan.FromMilliseconds(200));
        _handler.RespondAsync = async (_, token) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            throw new InvalidOperationException("unreachable");
        };

        Assert.Equal(2, (await source.ListAvailableAsync(TestContext.Current.CancellationToken)).Count);
        var uncached = new GitHubReleasesSource("test-repo", "owner/repo", null, _handler, TimeSpan.FromMilliseconds(200));
        var ex = await Assert.ThrowsAsync<TimeoutException>(() => uncached.ListAvailableAsync(TestContext.Current.CancellationToken));
        Assert.Contains("did not answer", ex.Message);
        Assert.True(GitHubReleasesSource.DefaultListingDeadline < UpdateCatalogue.DefaultBound);
    }

    [Fact]
    public async Task Check_ASourceServedFromItsCache_IsNamed_AndTheCheckIsNeverUpToDate()
    {
        var name = "gh-cached-" + Guid.NewGuid().ToString("N");
        var source = await PrimedSource(name);
        _handler.Respond = _ => new HttpResponseMessage(HttpStatusCode.TooManyRequests);

        var check = await UpdateCatalogue.CheckAsync([source], runningRevitYear: 2026, installedCoreVersion: null,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Contains(name, check.Answered);
        Assert.Contains("429", check.ServedFromCache[name]);
        var problems = UpdateCheckText.SourceProblems(check);
        Assert.Contains($"Listed from the last answer of {name}", problems);
        var summary = UpdateCheckText.Summary(new UpdatePlan([], [], ModulesCompared: true), check, installedCount: 1);
        Assert.DoesNotContain("up to date", summary);
    }

    [Fact] // TASK-251 AC#1: the cache is replaced, never rewritten in place
    public async Task Cache_IsReplacedNotRewritten_SoAReaderMidWriteKeepsTheWholeOldListing()
    {
        // Another source for the same repo, or another same-year Revit, may be reading the file as this one writes. A
        // handle opened before the write stands for that reader: rewritten in place (truncate, then write), it sees the
        // file emptied and refilled; replaced (temp file, then move), it keeps the old listing whole.
        _handler.Respond = _ => JsonResponse($"[{Release("1.0.0")}]");
        var source = new GitHubReleasesSource("first", "owner/repo", CacheFile, _handler);
        var ct = TestContext.Current.CancellationToken;
        await source.ListAvailableAsync(ct);
        var before = File.ReadAllText(CacheFile);

        string seenByTheReader;
        _handler.Respond = _ => JsonResponse($"[{Release("1.1.0")},{Release("1.0.0")}]");
        var second = new GitHubReleasesSource("second", "owner/repo", CacheFile, _handler);
        using (var reader = new FileStream(CacheFile, FileMode.Open, FileAccess.Read,
                   FileShare.ReadWrite | FileShare.Delete))
        {
            // Windows refuses to replace a file someone holds open, so this write is skipped (logged at Debug): the
            // listing itself is still returned, and the cache stays whole for the next check.
            Assert.Contains(await second.ListAvailableAsync(ct), e => e.Version.ToString() == "1.1.0");
            using var text = new StreamReader(reader);
            seenByTheReader = await text.ReadToEndAsync(ct);
        }

        Assert.True(seenByTheReader == before,
            "a reader holding the cache file saw it change under it: write the cache to a temp file and move it into " +
            "place (File.Move, overwrite), so a reader sees the old listing or the new one, never half of one.");
        Assert.Equal(new[] { CacheFile }, Directory.GetFiles(_cacheDir)); // AC#2: the skipped write left no temp file

        await second.ListAvailableAsync(ct); // the reader has let go: this write lands
        Assert.Contains("1.1.0", File.ReadAllText(CacheFile));
        Assert.Equal(new[] { CacheFile }, Directory.GetFiles(_cacheDir));
    }

    [Fact] // TASK-251 AC#2: a failed write leaves no temp file either
    public async Task Cache_AWriteThatFails_LeavesNoTempFile_AndTheListingIsStillServed()
    {
        Directory.CreateDirectory(CacheFile); // a directory where the cache file should go: the move cannot succeed
        _handler.Respond = _ => JsonResponse(ReleasesJson, etag: "\"abc\"");
        var source = new GitHubReleasesSource("test-repo", "owner/repo", CacheFile, _handler);

        Assert.Equal(2, (await source.ListAvailableAsync(TestContext.Current.CancellationToken)).Count);
        Assert.Empty(Directory.GetFiles(_cacheDir));
    }

    [Fact] // TASK-251 AC#3: a torn cache with a valid ETag is neither revalidated nor served
    public async Task Cache_ATornBodyWithAValidEtag_IsNeitherRevalidatedNorServed()
    {
        Directory.CreateDirectory(_cacheDir);
        File.WriteAllText(CacheFile, "\"abc\"\n[{\"tag_name\":\"v1.2.0\",\"draft\":fal");
        _handler.Respond = request => request.Headers.Contains("If-None-Match")
            ? new HttpResponseMessage(HttpStatusCode.NotModified)
            : new HttpResponseMessage(HttpStatusCode.Forbidden);
        var source = new GitHubReleasesSource("test-repo", "owner/repo", CacheFile, _handler);

        await Assert.ThrowsAnyAsync<HttpRequestException>(() => source.ListAvailableAsync(TestContext.Current.CancellationToken));
        Assert.False(Assert.Single(_handler.Requests).Headers.Contains("If-None-Match"));
    }

    [Fact]
    public async Task Download_StreamsTheAsset_WithItsLength()
    {
        // TASK-116: the source hands over the body as it arrives; UpdateDownloads buffers it (seekable, for staging)
        // while reporting progress and watching for a stall.
        _handler.Respond = request => request.RequestUri!.ToString() == "https://example.test/dl/mod-2026.zip"
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(new byte[] { 1, 2, 3 }) }
            : JsonResponse(ReleasesJson);

        var source = CreateSource();
        var entry = (await source.ListAvailableAsync(TestContext.Current.CancellationToken)).Single(e => e.RevitYear == 2026);

        await using var stream = await source.DownloadAsync(entry, TestContext.Current.CancellationToken);

        Assert.False(stream.CanSeek);
        Assert.Equal(3, Assert.IsType<HttpDownloadStream>(stream).ExpectedLength);
        var buffer = new byte[3];
        Assert.Equal(3, await stream.ReadAsync(buffer, TestContext.Current.CancellationToken));
        Assert.Equal(new byte[] { 1, 2, 3 }, buffer);
    }
}
