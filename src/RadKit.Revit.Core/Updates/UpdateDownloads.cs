using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace RadKit.Revit.Core.Updates;

/// <summary>One offered module or Core bundle to download: its display name and how to open it.</summary>
internal sealed record UpdateDownloadItem(string Name, Func<CancellationToken, Task<Stream>> Open);

/// <summary>Progress of one item of a batch: item <see cref="Index"/> of <see cref="Count"/>.</summary>
/// <param name="TotalBytes">The item's size, when the source knows it (a file, an HTTP Content-Length).</param>
internal readonly record struct DownloadProgress(int Index, int Count, string Name, long BytesRead, long? TotalBytes)
{
    /// <summary>The window's status line, e.g. "acme.foo 1.2.0 (2 of 3): 1.4 of 3.0 MB (47%)".</summary>
    public string Text
    {
        get
        {
            var which = Count > 1 ? string.Create(CultureInfo.InvariantCulture, $" ({Index + 1} of {Count})") : "";
            var amount = TotalBytes is long total
                ? string.Create(CultureInfo.InvariantCulture,
                    $"{Megabytes(BytesRead):0.0} of {Megabytes(total):0.0} MB ({(int)(ItemFraction * 100)}%)")
                : string.Create(CultureInfo.InvariantCulture, $"{Megabytes(BytesRead):0.0} MB");
            return $"{Name}{which}: {amount}";
        }
    }

    /// <summary>
    /// How full the bar is across the whole batch: finished items, plus this one's share when its size is known. Null
    /// for a lone item of unknown size, which would otherwise sit at 0 until it ends: the bar runs indeterminate.
    /// </summary>
    public double? Fraction => (Count, TotalBytes) switch
    {
        (0, _) => 0,
        (1, null) => null, // a lone item of unknown size: the bar runs indeterminate
        _ => (Index + ItemFraction) / Count,
    };

    private double ItemFraction => TotalBytes is long total and > 0 ? Math.Min(1, (double)BytesRead / total) : 0;

    private static double Megabytes(long bytes) => bytes / (1024.0 * 1024.0);
}

/// <summary>One item's download: its content, buffered and positioned at 0, or why it failed.</summary>
internal sealed record DownloadResult(UpdateDownloadItem Item, MemoryStream? Content, Exception? Error);

/// <summary>
/// Downloads offered modules and Core bundles from the source instance that listed each (TASK-237), never from a source
/// looked up by display name: two configured sources may share a name. Runs off the UI thread with per-item progress, a
/// cancel and a stall bound (TASK-116): a transfer that brings no data for <see cref="DefaultStallBound"/> fails, but
/// there is no total-time limit, so a large bundle over a slow link completes. Every await uses
/// <c>ConfigureAwait(false)</c> and nothing here needs the UI thread.
/// </summary>
internal static class UpdateDownloads
{
    /// <summary>How long a download may bring no data (opening it included) before it fails as stalled.</summary>
    public static readonly TimeSpan DefaultStallBound = TimeSpan.FromSeconds(30);

    /// <summary>The largest download an update may be: a Core bundle is tens of MB. Larger fails, unread (TASK-116).</summary>
    public const long DefaultMaxBytes = 512L * 1024 * 1024;

    private const int ChunkSize = 81920;

    /// <summary>The most memory reserved up front from a declared size; the buffer grows past it as data arrives.</summary>
    private const int PresizeLimit = 64 * 1024 * 1024;

    public static UpdateDownloadItem Item(ModuleCatalogueEntry entry)
    {
        var name = $"{entry.Id} {entry.Version}";
        return new(name, cancellationToken =>
            (entry.Source ?? throw NotListed($"'{entry.Id}' {entry.Version}")).DownloadAsync(entry, cancellationToken));
    }

    public static UpdateDownloadItem Item(CoreBundleEntry entry)
    {
        var name = $"RAD·kit Core {entry.Version}";
        return new(name, cancellationToken =>
            (entry.Source ?? throw NotListed(name)).DownloadCoreBundleAsync(entry, cancellationToken));
    }

    /// <summary>
    /// Downloads every item in turn into memory, reporting progress after each chunk. An item that fails (its source
    /// throws, or it stalls) has its <see cref="DownloadResult.Error"/> set and the batch goes on.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled; whatever had
    /// been downloaded is discarded.</exception>
    public static async Task<IReadOnlyList<DownloadResult>> DownloadAllAsync(IReadOnlyList<UpdateDownloadItem> items,
        IProgress<DownloadProgress>? progress, CancellationToken cancellationToken, TimeSpan? stallBound = null,
        long? maxBytes = null)
    {
        var bound = stallBound ?? DefaultStallBound;
        var max = maxBytes ?? DefaultMaxBytes;
        var results = new List<DownloadResult>(items.Count);
        try
        {
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                try
                {
                    var content = await DownloadAsync(item, i, items.Count, progress, bound, max, cancellationToken)
                        .ConfigureAwait(false);
                    results.Add(new DownloadResult(item, content, null));
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    results.Add(new DownloadResult(item, null, ex));
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Whatever a source throws once the user has cancelled, it is the cancel.
                    throw new OperationCanceledException("The download was cancelled.", ex, cancellationToken);
                }
            }
            // A cancel as the last chunk arrived still cancels: nothing may be installed after it.
            cancellationToken.ThrowIfCancellationRequested();
            return results;
        }
        catch
        {
            foreach (var result in results)
                result.Content?.Dispose();
            throw;
        }
    }

    private static async Task<MemoryStream> DownloadAsync(UpdateDownloadItem item, int index, int count,
        IProgress<DownloadProgress>? progress, TimeSpan bound, long max, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // On the thread pool: a path source opens its file synchronously, and on a share that has gone away that blocks
        // the calling thread, out of reach of the bound and the cancel.
        var opening = Task.Run(() => item.Open(cancellationToken), CancellationToken.None);
        using var source = await WithinBound(opening, bound, cancellationToken, dispose: true).ConfigureAwait(false);
        // The size of a file on a share is a round trip too.
        var total = await WithinBound(Task.Run(() => DeclaredLength(source), CancellationToken.None), bound,
            cancellationToken, dispose: false).ConfigureAwait(false);
        if (total > max)
            throw TooLarge(max);
        var buffer = new MemoryStream((int)Math.Min(total ?? 0, PresizeLimit));
        try
        {
            var chunk = new byte[ChunkSize];
            long read = 0;
            progress?.Report(new DownloadProgress(index, count, item.Name, 0, total));
            while (true)
            {
                var n = await WithinBound(source.ReadAsync(chunk, 0, chunk.Length, cancellationToken), bound,
                    cancellationToken, dispose: false).ConfigureAwait(false);
                if (n == 0)
                    break;
                if (read + n > max)
                    throw TooLarge(max);
                if (read + n > total)
                    throw new InvalidDataException("the download is longer than the size its source declared.");
                buffer.Write(chunk, 0, n);
                read += n;
                progress?.Report(new DownloadProgress(index, count, item.Name, read, total));
            }
            buffer.Position = 0;
            return buffer;
        }
        catch
        {
            buffer.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Waits for <paramref name="task"/> for at most <paramref name="bound"/>, whether or not it honours the token (a
    /// FileStream read on a dead share does not). A task left behind is observed; with <paramref name="dispose"/>, a
    /// stream it opens late is closed.
    /// </summary>
    private static async Task<T> WithinBound<T>(Task<T> task, TimeSpan bound, CancellationToken cancellationToken, bool dispose)
    {
        using var delayCancel = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var delay = Task.Delay(bound, delayCancel.Token);
        if (await Task.WhenAny(task, delay).ConfigureAwait(false) == task)
        {
            delayCancel.Cancel();
            return await task.ConfigureAwait(false);
        }

        task.ObserveFaults();
        if (dispose)
            _ = task.ContinueWith(static t => (t.Result as IDisposable)?.Dispose(), CancellationToken.None,
                TaskContinuationOptions.OnlyOnRanToCompletion, TaskScheduler.Default);
        cancellationToken.ThrowIfCancellationRequested();
        throw new TimeoutException(string.Create(CultureInfo.InvariantCulture,
            $"the download stalled: no data for {bound.TotalSeconds:0.#} s."));
    }

    private static long? DeclaredLength(Stream source) => source switch
    {
        { CanSeek: true } => source.Length,
        HttpDownloadStream http => http.ExpectedLength,
        _ => null,
    };

    private static InvalidDataException TooLarge(long max) => new(string.Create(CultureInfo.InvariantCulture,
        $"the download is larger than {max / (1024.0 * 1024.0):0.#} MB, the most an update may be."));

    private static InvalidOperationException NotListed(string what)
        => new($"{what} has no source to download from: only an entry an update check listed can be downloaded.");
}
