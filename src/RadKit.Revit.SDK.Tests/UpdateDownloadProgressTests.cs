using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using RadKit.Revit.Core.Updates;
using RadKit.Revit.Core.Versioning;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-116: Update Modules downloads off the UI thread with per-item progress, a cancel, and a stall bound (a transfer
/// that brings no data for the bound fails) but no total-time limit (a large bundle over a slow link completes).
/// </summary>
public sealed class UpdateDownloadProgressTests
{
    private static readonly TimeSpan TestBound = TimeSpan.FromMilliseconds(300);

    // ------------------------------------------------------------------ doubles

    /// <summary>Reports synchronously, in order (Progress&lt;T&gt; would post to the thread pool).</summary>
    private sealed class Recorder : IProgress<DownloadProgress>
    {
        public List<DownloadProgress> Reports { get; } = new();
        public Action<DownloadProgress>? OnReport { get; init; }

        public void Report(DownloadProgress value)
        {
            lock (Reports) Reports.Add(value);
            OnReport?.Invoke(value);
        }
    }

    /// <summary>A source whose module download is whatever the test supplies.</summary>
    private sealed class FakeSource(Func<CancellationToken, Task<Stream>> download) : IModuleSource
    {
        public string Name => "Fake";
        public Task<IReadOnlyList<ModuleCatalogueEntry>> ListAvailableAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<ModuleCatalogueEntry>>([]);
        public Task<IReadOnlyList<CoreBundleEntry>> ListCoreBundlesAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<CoreBundleEntry>>([]);
        public Task<Stream> DownloadAsync(ModuleCatalogueEntry entry, CancellationToken cancellationToken = default)
            => download(cancellationToken);
        public Task<Stream> DownloadCoreBundleAsync(CoreBundleEntry entry, CancellationToken cancellationToken = default)
            => download(cancellationToken);
    }

    /// <summary>
    /// A non-seekable stream: <paramref name="chunk"/> bytes per read, each after <paramref name="delay"/>, up to
    /// <paramref name="length"/>; after <paramref name="stallAfter"/> bytes every read hangs, ignoring the token (as a
    /// FileStream read on a dead share does).
    /// </summary>
    private sealed class TrickleStream(long length, int chunk, TimeSpan delay, long stallAfter = long.MaxValue) : Stream
    {
        private long _position;
        public bool Disposed { get; private set; }

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => _position; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override int Read(byte[] buffer, int offset, int count)
            => ReadAsync(buffer, offset, count, CancellationToken.None).GetAwaiter().GetResult();

        public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            if (_position >= stallAfter)
                await new TaskCompletionSource<int>().Task; // never completes, and ignores the token
            await Task.Delay(delay, CancellationToken.None);
            var n = (int)Math.Min(Math.Min(count, chunk), length - _position);
            for (var i = 0; i < n; i++)
                buffer[offset + i] = (byte)((_position + i) % 251);
            _position += n;
            return n;
        }

        protected override void Dispose(bool disposing)
        {
            Disposed = true;
            base.Dispose(disposing);
        }
    }

    /// <summary>Answers every request with <paramref name="body"/>, declaring <paramref name="length"/>.</summary>
    private sealed class StreamHandler(Func<Stream> body, long? length) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var content = new StreamContent(body());
            content.Headers.ContentLength = length;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        }
    }

    private static ModuleCatalogueEntry Entry(string id, IModuleSource source) => new()
    {
        Id = id,
        Version = SemVersion.Parse("1.0.0"),
        RevitYear = 2026,
        AssetRef = "https://example.test/" + id + ".zip",
        SourceName = source.Name,
        Source = source,
    };

    private static byte[] Pattern(int length) => Enumerable.Range(0, length).Select(i => (byte)(i % 251)).ToArray();

    // ------------------------------------------------------------------ tests

    [Fact]
    public async Task Progress_IsReportedPerItem_WithTheTotalWhenItIsKnown()
    {
        var known = Pattern(200_000);
        var items = new[]
        {
            UpdateDownloads.Item(Entry("acme.known", new FakeSource(_ => Task.FromResult<Stream>(new MemoryStream(known))))),
            UpdateDownloads.Item(Entry("acme.unknown", new FakeSource(_ =>
                Task.FromResult<Stream>(new TrickleStream(50_000, 10_000, TimeSpan.Zero))))),
        };
        var recorder = new Recorder();

        var results = await UpdateDownloads.DownloadAllAsync(items, recorder, TestContext.Current.CancellationToken, TestBound);

        Assert.Equal(known, Assert.IsType<MemoryStream>(results[0].Content).ToArray());
        Assert.Equal(Pattern(50_000), Assert.IsType<MemoryStream>(results[1].Content).ToArray());
        Assert.All(results, r => Assert.Equal(0, r.Content!.Position)); // ready to read
        var first = recorder.Reports.Where(r => r.Index == 0).ToList();
        var second = recorder.Reports.Where(r => r.Index == 1).ToList();
        Assert.All(recorder.Reports, r => Assert.Equal(2, r.Count));
        Assert.Equal(200_000, first[^1].BytesRead);
        Assert.All(first, r => Assert.Equal(200_000, r.TotalBytes));
        Assert.Equal(50_000, second[^1].BytesRead);
        Assert.All(second, r => Assert.Null(r.TotalBytes));
        Assert.True(second.Count >= 5, "a report per chunk read, not one at the end");
        Assert.Equal("acme.unknown 1.0.0", second[0].Name);
    }

    [Fact]
    public async Task Cancel_EndsTheDownloadPromptly_WithOperationCanceled()
    {
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var hanging = new TrickleStream(1_000_000, 1_000, TimeSpan.Zero, stallAfter: 1_000);
        var items = new[]
        {
            UpdateDownloads.Item(Entry("acme.first", new FakeSource(_ => Task.FromResult<Stream>(new MemoryStream(Pattern(1_000)))))),
            UpdateDownloads.Item(Entry("acme.hangs", new FakeSource(_ => Task.FromResult<Stream>(hanging)))),
        };
        var recorder = new Recorder { OnReport = r => { if (r.Index == 1 && r.BytesRead > 0) cancel.Cancel(); } };
        var clock = Stopwatch.StartNew();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => UpdateDownloads.DownloadAllAsync(items, recorder, cancel.Token, TimeSpan.FromSeconds(30)));

        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(5), $"cancel took {clock.Elapsed}");
        Assert.True(hanging.Disposed, "the abandoned source stream is closed");
    }

    [Fact]
    public async Task ASourceThatThrows_FailsOnlyItsOwnItem()
    {
        var items = new[]
        {
            UpdateDownloads.Item(Entry("acme.broken", new FakeSource(_ => throw new IOException("the share is gone")))),
            UpdateDownloads.Item(Entry("acme.fine", new FakeSource(_ => Task.FromResult<Stream>(new MemoryStream(Pattern(10)))))),
        };

        var results = await UpdateDownloads.DownloadAllAsync(items, null, TestContext.Current.CancellationToken, TestBound);

        Assert.Null(results[0].Content);
        Assert.Equal("the share is gone", Assert.IsType<IOException>(results[0].Error).Message);
        Assert.Null(results[1].Error);
        Assert.Equal(Pattern(10), results[1].Content!.ToArray());
    }

    [Fact]
    public async Task AStalledTransfer_FailsWithinTheBound_EvenWhenItsReadIgnoresTheToken()
    {
        var stalled = new TrickleStream(1_000_000, 1_000, TimeSpan.Zero, stallAfter: 3_000);
        var items = new[] { UpdateDownloads.Item(Entry("acme.stalls", new FakeSource(_ => Task.FromResult<Stream>(stalled)))) };
        var clock = Stopwatch.StartNew();

        var results = await UpdateDownloads.DownloadAllAsync(items, null, TestContext.Current.CancellationToken, TestBound);

        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(5), $"the stall was noticed after {clock.Elapsed}");
        Assert.Contains("stalled", Assert.IsType<TimeoutException>(results[0].Error).Message);
        Assert.Null(results[0].Content);
        Assert.True(stalled.Disposed);
    }

    [Fact]
    public async Task AnOpenThatNeverAnswers_FailsWithinTheBound()
    {
        var items = new[] { UpdateDownloads.Item(Entry("acme.silent", new FakeSource(_ => new TaskCompletionSource<Stream>().Task))) };

        var results = await UpdateDownloads.DownloadAllAsync(items, null, TestContext.Current.CancellationToken, TestBound);

        Assert.IsType<TimeoutException>(results[0].Error);
    }

    [Fact]
    public async Task ASlowGitHubDownloadThatNeverStalls_Completes_StreamedWithItsLength()
    {
        // 40 reads of 25 KB, one every 100 ms: about 4 s in all, more than the 3 s bound, never 3 s without data. It
        // completes only because the bound is per read, not in total, and only if the GitHub source streams the body:
        // buffered inside the source, the whole transfer would happen before the first byte reached the loop, and that
        // wait would trip the bound. The 2.9 s slack per read is for a full suite on a two-core CI runner, where a
        // 100 ms delay's continuation waited past a 1 s bound twice (TASK-377).
        const int length = 1_000_000;
        var source = new GitHubReleasesSource("GitHub", "owner/repo", cacheFilePath: null,
            new StreamHandler(() => new TrickleStream(length, 25_000, TimeSpan.FromMilliseconds(100)), length));
        var items = new[] { UpdateDownloads.Item(Entry("acme.large", source)) };
        var recorder = new Recorder();

        var results = await UpdateDownloads.DownloadAllAsync(items, recorder, TestContext.Current.CancellationToken,
            TimeSpan.FromSeconds(3));

        Assert.Null(results[0].Error);
        Assert.Equal(Pattern(length), results[0].Content!.ToArray());
        Assert.All(recorder.Reports, r => Assert.Equal(length, r.TotalBytes)); // Content-Length
        Assert.True(recorder.Reports.Count(r => r.BytesRead > 0 && r.BytesRead < length) >= 10, "progress while it streams");
    }

    [Fact]
    public async Task AStalledGitHubBody_FailsWithinTheBound()
    {
        var source = new GitHubReleasesSource("GitHub", "owner/repo", cacheFilePath: null,
            new StreamHandler(() => new TrickleStream(1_000_000, 10_000, TimeSpan.Zero, stallAfter: 20_000), 1_000_000));
        var items = new[] { UpdateDownloads.Item(Entry("acme.stalls", source)) };

        var results = await UpdateDownloads.DownloadAllAsync(items, null, TestContext.Current.CancellationToken, TestBound);

        Assert.IsType<TimeoutException>(results[0].Error);
    }

    [Theory]
    [InlineData(1, 3, 1_478_493L, 3_145_728L, "acme.foo 1.2.0 (2 of 3): 1.4 of 3.0 MB (47%)", 0.49)]
    [InlineData(0, 1, 512_000L, null, "acme.foo 1.2.0: 0.5 MB", null)]
    [InlineData(1, 2, 512_000L, null, "acme.foo 1.2.0 (2 of 2): 0.5 MB", 0.5)]
    [InlineData(2, 3, 0L, 0L, "acme.foo 1.2.0 (3 of 3): 0.0 of 0.0 MB (0%)", 0.6667)]
    [InlineData(0, 0, 0L, null, "acme.foo 1.2.0: 0.0 MB", 0.0)]
    public void Status_SaysWhichItem_HowMuch_AndFillsTheBarAcrossTheBatch(
        int index, int count, long read, long? total, string text, double? fraction)
    {
        var progress = new DownloadProgress(index, count, "acme.foo 1.2.0", read, total);

        Assert.Equal(text, progress.Text);
        if (fraction is null)
            Assert.Null(progress.Fraction); // one item of unknown size: the bar runs indeterminate
        else
            Assert.Equal(fraction.Value, progress.Fraction!.Value, 3);
    }

    // ------------------------------------------------------------------ review: TASK-116 Pass 1

    [Fact]
    public async Task AnOpenThatBlocksItsThread_FailsWithinTheBound()
    {
        // A path source on a share that has gone away: File.OpenRead blocks the calling thread, so the open never even
        // returns a task to race (I1).
        using var gate = new ManualResetEventSlim();
        var items = new[] { UpdateDownloads.Item(Entry("acme.blocks", new FakeSource(_ =>
        {
            gate.Wait(TimeSpan.FromSeconds(10));
            return Task.FromResult<Stream>(new MemoryStream());
        }))) };
        var clock = Stopwatch.StartNew();
        try
        {
            var results = await UpdateDownloads.DownloadAllAsync(items, null, TestContext.Current.CancellationToken, TestBound);

            Assert.IsType<TimeoutException>(results[0].Error);
            Assert.True(clock.Elapsed < TimeSpan.FromSeconds(5), $"the blocked open was noticed after {clock.Elapsed}");
        }
        finally { gate.Set(); }
    }

    [Fact]
    public async Task AnOpenThatBlocksItsThread_StillEndsPromptlyOnCancel()
    {
        using var gate = new ManualResetEventSlim();
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var items = new[] { UpdateDownloads.Item(Entry("acme.blocks", new FakeSource(_ =>
        {
            gate.Wait(TimeSpan.FromSeconds(10));
            return Task.FromResult<Stream>(new MemoryStream());
        }))) };
        cancel.CancelAfter(200);
        var clock = Stopwatch.StartNew();
        try
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => UpdateDownloads.DownloadAllAsync(items, null, cancel.Token, TimeSpan.FromSeconds(30)));
            Assert.True(clock.Elapsed < TimeSpan.FromSeconds(5), $"cancel took {clock.Elapsed}");
        }
        finally { gate.Set(); }
    }

    [Fact]
    public async Task AStreamThatOpensAfterTheCancel_IsClosed()
    {
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var opening = new TaskCompletionSource<Stream>(TaskCreationOptions.RunContinuationsAsynchronously);
        var late = new TrickleStream(10, 10, TimeSpan.Zero);
        var items = new[] { UpdateDownloads.Item(Entry("acme.late", new FakeSource(_ => opening.Task))) };
        cancel.CancelAfter(100);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => UpdateDownloads.DownloadAllAsync(items, null, cancel.Token, TimeSpan.FromSeconds(30)));
        opening.SetResult(late);

        var clock = Stopwatch.StartNew();
        while (!late.Disposed && clock.Elapsed < TimeSpan.FromSeconds(5))
            await Task.Delay(20, TestContext.Current.CancellationToken);
        Assert.True(late.Disposed, "a stream opened after the cancel must not be left open");
    }

    [Fact]
    public async Task ACancelAsTheLastChunkArrives_StillCancels()
    {
        // The loop may already have read the last byte when the user clicks Cancel: the batch must not then install (M1).
        // The source's final, empty read ignores the token (a MemoryStream's would throw, hiding a missing check).
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var items = new[] { UpdateDownloads.Item(Entry("acme.last", new FakeSource(_ =>
            Task.FromResult<Stream>(new TrickleStream(1_000, 1_000, TimeSpan.Zero))))) };
        var recorder = new Recorder { OnReport = r => { if (r.BytesRead == 1_000) cancel.Cancel(); } };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => UpdateDownloads.DownloadAllAsync(items, recorder, cancel.Token, TestBound));
    }

    [Fact]
    public async Task AnItemDeclaredLargerThanTheCap_FailsBeforeAnythingIsRead()
    {
        var source = new TrickleStream(10_000, 1_000, TimeSpan.Zero);
        var items = new[] { UpdateDownloads.Item(Entry("acme.huge", new GitHubReleasesSource("GitHub", "owner/repo",
            cacheFilePath: null, new StreamHandler(() => source, 10_000)))) };
        var recorder = new Recorder();

        var results = await UpdateDownloads.DownloadAllAsync(items, recorder, TestContext.Current.CancellationToken, TestBound,
            maxBytes: 5_000);

        Assert.Contains("larger than", Assert.IsType<InvalidDataException>(results[0].Error).Message);
        Assert.Equal(0, source.Position);
    }

    [Fact]
    public async Task AnItemOfUnknownSizeThatOutgrowsTheCap_Fails()
    {
        var items = new[] { UpdateDownloads.Item(Entry("acme.endless", new FakeSource(_ =>
            Task.FromResult<Stream>(new TrickleStream(10_000, 1_000, TimeSpan.Zero))))) };

        var results = await UpdateDownloads.DownloadAllAsync(items, null, TestContext.Current.CancellationToken, TestBound,
            maxBytes: 5_000);

        Assert.Contains("larger than", Assert.IsType<InvalidDataException>(results[0].Error).Message);
        Assert.Null(results[0].Content);
    }

    [Fact]
    public async Task ABodyLongerThanItsDeclaredLength_Fails()
    {
        var items = new[] { UpdateDownloads.Item(Entry("acme.liar", new GitHubReleasesSource("GitHub", "owner/repo",
            cacheFilePath: null, new StreamHandler(() => new TrickleStream(10_000, 1_000, TimeSpan.Zero), 2_000)))) };

        var results = await UpdateDownloads.DownloadAllAsync(items, null, TestContext.Current.CancellationToken, TestBound);

        Assert.Contains("longer than", Assert.IsType<InvalidDataException>(results[0].Error).Message);
    }
}
