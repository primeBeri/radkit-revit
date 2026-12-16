using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RadKit.Revit.Core.Config;
using RadKit.Revit.Core.Updates;
using RadKit.Revit.Core.Versioning;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-157: the source check has one overall bound, abandons a source that blocks (a dead UNC share lists
/// synchronously), gives one log warning per source that failed, and lists a path source's folder once.
/// </summary>
public sealed class UpdateCatalogueTests : IDisposable
{
    private const int Year = 2026;
    private static readonly SemVersion RunningCore = SemVersion.Parse("1.0.0");
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Released at Dispose, so an abandoned listing's thread-pool thread ends with the test.
    private readonly ManualResetEventSlim _release = new(false);
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "RadKitTests", "catalogue-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        _release.Set();
        try { Directory.Delete(_dir, recursive: true); } catch { /* best effort */ }
    }

    // ------------------------------------------------------------------ every entry, before reduction (TASK-174)

    [Fact]
    public async Task CheckAsync_KeepsEveryListedEntry_BeforeTheReductionToOnePerId()
    {
        // The available-modules list needs every source's copy of an id to see two that disagree on the GUID.
        var share = new ListingSource("share", Entry("rad.a", "1.0.0", "share"));
        var github = new ListingSource("github", Entry("rad.a", "2.0.0", "github"));

        var check = await UpdateCatalogue.CheckAsync(new IModuleSource[] { share, github }, Year, RunningCore,
            cancellationToken: Ct);

        Assert.Equal("2.0.0", Assert.Single(check.Modules).Version.ToString());
        Assert.Equal(new[] { "github", "share" }, check.AllModules.Select(e => e.SourceName).Order());
        Assert.All(check.AllModules, e => Assert.NotNull(e.Source)); // each still knows where to download from
    }

    // ------------------------------------------------------------------ bound and abandonment

    // TASK-252: a check abandons a dead share's listing at the bound, but Windows holds that worker for ~60 s. Each check
    // builds its sources afresh, so a second check must join the listing still running for the folder, not start another.
    [Fact]
    public async Task CheckAsync_AFolderStillBeingListedFromAnEarlierCheck_IsNotListedAgain()
    {
        var (listings, sources, _) = DeadShare();

        var first = await UpdateCatalogue.CheckAsync(sources(false), Year, RunningCore, cancellationToken: Ct,
            bound: TimeSpan.FromMilliseconds(200));
        AwaitTheListing(listings);
        var second = await UpdateCatalogue.CheckAsync(sources(true), Year, RunningCore, cancellationToken: Ct,
            bound: TimeSpan.FromMilliseconds(200));

        Assert.Equal(new[] { "dead-share" }, first.Failed);
        Assert.Equal(new[] { "dead-share" }, second.Failed);
        Assert.Equal(1, listings());
    }

    [Fact]
    public async Task CheckAsync_ALaterCheckThatJoinsTheListing_GetsItsAnswer_WhenTheShareComesBack()
    {
        LogCapture.Install();
        var (listings, sources, joined) = DeadShare();
        await UpdateCatalogue.CheckAsync(sources(false), Year, RunningCore, cancellationToken: Ct,
            bound: TimeSpan.FromMilliseconds(200));
        AwaitTheListing(listings);

        var second = UpdateCatalogue.CheckAsync(sources(false), Year, RunningCore, cancellationToken: Ct,
            bound: TimeSpan.FromSeconds(30));
        // Released only once it has joined: released earlier, the listing may end before its pool thread looks, and it
        // then lists afresh, as it should.
        Assert.True(SpinWait.SpinUntil(joined, TimeSpan.FromSeconds(30)), "the later check never joined the listing");
        _release.Set();
        var check = await second;

        Assert.Equal(new[] { "dead-share" }, check.Answered);
        Assert.Empty(check.Failed);
        Assert.Equal(1, listings());
    }

    [Fact]
    public async Task CheckAsync_AfterTheListingEnds_TheNextCheckListsTheFolderAfresh()
    {
        var (listings, sources, _) = DeadShare();
        _release.Set();
        await UpdateCatalogue.CheckAsync(sources(false), Year, RunningCore, cancellationToken: Ct, bound: TimeSpan.FromSeconds(30));

        var check = await UpdateCatalogue.CheckAsync(sources(false), Year, RunningCore, cancellationToken: Ct,
            bound: TimeSpan.FromSeconds(30));

        Assert.Equal(new[] { "dead-share" }, check.Answered);
        Assert.Equal(2, listings());
    }

    /// <summary>The first check's listing is running: on a busy machine its pool thread may start after that check's bound,
    /// and one that starts after a later check's listing ended lists afresh, as it should.</summary>
    private static void AwaitTheListing(Func<int> listings)
        => Assert.True(SpinWait.SpinUntil(() => listings() == 1, TimeSpan.FromSeconds(30)), "the listing never started");

    /// <summary>A path source over a folder of its own whose listing blocks, ignoring its token, until
    /// <see cref="_release"/> is set; <c>sources</c> builds a new source over it per check, as the commands do.</summary>
    private (Func<int> Listings, Func<bool, IModuleSource[]> Sources, Func<bool> Joined) DeadShare()
    {
        var folder = @"\\dead-server\share-" + Guid.NewGuid().ToString("N");
        var count = 0;
        IEnumerable<string> List(string _)
        {
            Interlocked.Increment(ref count);
            _release.Wait(TimeSpan.FromMinutes(2));
            return Array.Empty<string>();
        }
        return (() => Volatile.Read(ref count),
            upper => new IModuleSource[] { new FileSystemSource("dead-share", upper ? folder.ToUpperInvariant() : folder, List) },
            () => LogCapture.Matching("Folder", folder).Count > 0); // the join's log line (LogCapture installed)
    }

    [Fact]
    public async Task CheckAsync_ASourceThatBlocks_IsAbandonedAtTheBound_AndTheOthersStillContribute()
    {
        var blocked = new BlockingSource("dead-share", _release);
        var good = new ListingSource("good", Entry("rad.a", "2.0.0", "good"));
        var clock = Stopwatch.StartNew();

        var check = await UpdateCatalogue.CheckAsync(new IModuleSource[] { blocked, good }, Year, RunningCore,
            cancellationToken: Ct, bound: TimeSpan.FromMilliseconds(300));

        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(5), $"the check took {clock.Elapsed}");
        Assert.Equal(new[] { "good" }, check.Answered);
        Assert.Equal(new[] { "dead-share" }, check.Failed);
        Assert.Contains("did not answer within", check.FailureReasons["dead-share"]);
        Assert.Single(check.Modules);
    }

    [Fact]
    public async Task CheckAsync_AtTheBound_TheAbandonedListingsTokenIsAlreadyCancelled()
    {
        // The contract a source relies on (IModuleSource): its token is cancelled at the bound, so work that honours it
        // stops then, not at its own timeout.
        // It starts after the bound, as a busy pool starts it under full-suite load (TASK-316): the check returns first,
        // so the test waits, bounded, for the source to have run before reading its token.
        var waiting = new TokenRecordingSource("slow", startsLate: TimeSpan.FromMilliseconds(200));

        var check = await UpdateCatalogue.CheckAsync(new IModuleSource[] { waiting }, Year, RunningCore,
            cancellationToken: Ct, bound: TimeSpan.FromMilliseconds(50));
        var token = await waiting.Started.Task.WaitAsync(TimeSpan.FromSeconds(10), Ct);

        Assert.True(token.IsCancellationRequested, "the source's token was not cancelled at the bound");
        Assert.StartsWith("did not answer within", check.FailureReasons["slow"]);
    }

    [Fact]
    public async Task CheckAsync_CancelledWhileASourceBlocks_ThrowsPromptly()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var blocked = new BlockingSource("dead-share", _release);
        var clock = Stopwatch.StartNew();

        var run = UpdateCatalogue.CheckAsync(new IModuleSource[] { blocked }, Year, RunningCore,
            cancellationToken: cts.Token, bound: TimeSpan.FromMinutes(5));
        await Task.Delay(100, Ct);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(5), $"cancelling took {clock.Elapsed}");
    }

    [Fact]
    public async Task CheckAsync_ASourceThatThrows_IsNamedWithItsReason_AndCountsAsNotAnswered()
    {
        var sources = new IModuleSource[]
        {
            new ListingSource("one", Entry("rad.a", "2.0.0", "one")),
            new ThrowingSource("broken"),
            new ListingSource("two", Entry("rad.b", "2.0.0", "two")),
        };

        var check = await UpdateCatalogue.CheckAsync(sources, Year, RunningCore, cancellationToken: Ct);

        Assert.Equal(2, check.Answered.Count);
        Assert.Equal(new[] { "broken" }, check.Failed);
        Assert.Contains("broken is unreachable", check.FailureReasons["broken"]);
        Assert.Equal(2, check.Modules.Count);
    }

    [Fact]
    public async Task CheckAsync_ASourceThatCancelsItselfBeforeTheBound_IsNamedAsCancelled_NotAsSlow()
    {
        var sources = new IModuleSource[] { new CancellingSource("self-cancelled"), new ListingSource("good", Entry("rad.a", "2.0.0", "good")) };

        var check = await UpdateCatalogue.CheckAsync(sources, Year, RunningCore, cancellationToken: Ct, bound: TimeSpan.FromSeconds(30));

        Assert.Equal(new[] { "good" }, check.Answered);
        Assert.Equal("was cancelled", check.FailureReasons["self-cancelled"]);
    }

    [Fact]
    public async Task CheckAsync_GivesOneLogWarningPerFailedSource_AndNoneForTheSourcesThatAnswered()
    {
        var sink = new CollectingSink();
        using var log = new LoggerConfiguration().MinimumLevel.Verbose().WriteTo.Sink(sink).CreateLogger();
        var sources = new IModuleSource[]
        {
            new ThrowingSource("broken"),
            new BlockingSource("dead-share", _release),
            new ListingSource("good", Entry("rad.a", "2.0.0", "good")),
        };

        await UpdateCatalogue.CheckAsync(sources, Year, RunningCore,
            cancellationToken: Ct, bound: TimeSpan.FromMilliseconds(300), log: log);

        var warnings = sink.Events.Where(e => e.Level == LogEventLevel.Warning).Select(e => e.RenderMessage()).ToList();
        Assert.Equal(2, warnings.Count);
        Assert.Single(warnings, w => w.Contains("broken"));
        Assert.Single(warnings, w => w.Contains("dead-share"));
        Assert.DoesNotContain(warnings, w => w.Contains("good"));
    }

    // ------------------------------------------------------------------ one listing per path source

    [Fact]
    public async Task CheckAsync_APathSourceListsItsFolderOnce_AndServesModulesAndCoreBundles()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllBytes(Path.Combine(_dir, "rad.a-2.0.0-revit2026.zip"), EmptyZip());
        File.WriteAllBytes(Path.Combine(_dir, "RADkit.bundle-2.0.0.zip"), ZipWith($"RADkit.bundle/Contents/{Year}/RadKit.Revit.Core.dll"));
        var listings = 0;
        var share = new FileSystemSource("share", _dir, directory =>
        {
            Interlocked.Increment(ref listings);
            return Directory.EnumerateFiles(directory, "*.zip");
        });

        var check = await UpdateCatalogue.CheckAsync(new IModuleSource[] { share }, Year, RunningCore, cancellationToken: Ct);

        Assert.Equal(1, listings);
        Assert.Single(check.Modules);
        Assert.Single(check.CoreBundles);
    }

    // ------------------------------------------------------------------ CreateSources

    [Fact]
    public void CreateSources_MapsGitHubAndPathEntries_AndSkipsAnInvalidOne()
    {
        var sources = UpdateCatalogue.CreateSources(new[]
        {
            new UpdateSourceConfig { Type = UpdateSourceConfig.GitHubRepoType, Repo = "owner/modules", Name = "gh" },
            new UpdateSourceConfig { Type = UpdateSourceConfig.PathType, Location = @"C:\Updates", Name = "share" },
            new UpdateSourceConfig { Type = UpdateSourceConfig.PathType, Location = string.Empty, Name = "no-location" },
        }, cacheDirectory: null);

        Assert.Collection(sources,
            s => { Assert.IsType<GitHubReleasesSource>(s); Assert.Equal("gh", s.Name); },
            s => { Assert.IsType<FileSystemSource>(s); Assert.Equal("share", s.Name); });
    }

    // ------------------------------------------------------------------ fakes

    private static ModuleCatalogueEntry Entry(string id, string version, string source) => new()
    {
        Id = id,
        Version = SemVersion.Parse(version),
        RevitYear = Year,
        AssetRef = $"{id}-{version}-revit{Year}.zip",
        SourceName = source,
    };

    private static byte[] ZipWith(string entryName)
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
            zip.CreateEntry(entryName);
        return stream.ToArray();
    }

    private static byte[] EmptyZip()
    {
        using var stream = new MemoryStream();
        using (new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true)) { }
        return stream.ToArray();
    }

    private abstract class FakeSource : IModuleSource
    {
        protected FakeSource(string name) => Name = name;
        public string Name { get; }
        public abstract Task<IReadOnlyList<ModuleCatalogueEntry>> ListAvailableAsync(CancellationToken cancellationToken = default);

        public virtual Task<IReadOnlyList<CoreBundleEntry>> ListCoreBundlesAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<CoreBundleEntry>>(Array.Empty<CoreBundleEntry>());

        public Task<Stream> DownloadAsync(ModuleCatalogueEntry entry, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<Stream> DownloadCoreBundleAsync(CoreBundleEntry entry, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class ListingSource(string name, params ModuleCatalogueEntry[] modules) : FakeSource(name)
    {
        public override Task<IReadOnlyList<ModuleCatalogueEntry>> ListAvailableAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<ModuleCatalogueEntry>>(modules);
    }

    private sealed class ThrowingSource(string name) : FakeSource(name)
    {
        public override Task<IReadOnlyList<ModuleCatalogueEntry>> ListAvailableAsync(CancellationToken cancellationToken = default)
            => throw new IOException($"{Name} is unreachable");
    }

    /// <summary>Waits for its token, as an HTTP request does, and keeps the token for the test to inspect.</summary>
    /// <summary>Records the token it is given, <paramref name="startsLate"/> after it is started, and says when.</summary>
    private sealed class TokenRecordingSource(string name, TimeSpan startsLate) : FakeSource(name)
    {
        public TaskCompletionSource<CancellationToken> Started { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override async Task<IReadOnlyList<ModuleCatalogueEntry>> ListAvailableAsync(CancellationToken cancellationToken = default)
        {
            Thread.Sleep(startsLate); // blocks the pool thread, as a source that has not yet been scheduled holds none
            Started.TrySetResult(cancellationToken);
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return Array.Empty<ModuleCatalogueEntry>();
        }
    }

    /// <summary>Cancels on its own (an HTTP client's own timeout does this), well before the check's bound.</summary>
    private sealed class CancellingSource(string name) : FakeSource(name)
    {
        public override Task<IReadOnlyList<ModuleCatalogueEntry>> ListAvailableAsync(CancellationToken cancellationToken = default)
            => throw new OperationCanceledException("the source gave up");
    }

    /// <summary>Blocks synchronously and ignores cancellation, as a listing of a dead UNC share does.</summary>
    private sealed class BlockingSource(string name, ManualResetEventSlim release) : FakeSource(name)
    {
        public override Task<IReadOnlyList<ModuleCatalogueEntry>> ListAvailableAsync(CancellationToken cancellationToken = default)
        {
            release.Wait(TimeSpan.FromMinutes(2));
            return Task.FromResult<IReadOnlyList<ModuleCatalogueEntry>>(Array.Empty<ModuleCatalogueEntry>());
        }
    }

    private sealed class CollectingSink : ILogEventSink
    {
        private readonly List<LogEvent> _events = new();
        public IReadOnlyList<LogEvent> Events { get { lock (_events) return _events.ToList(); } }
        public void Emit(LogEvent logEvent) { lock (_events) _events.Add(logEvent); }
    }
}
