using System.Globalization;
using System.IO;
using System.IO.Compression;

namespace RadKit.Revit.Core.Updates;

/// <summary>
/// What one zip may extract to (TASK-264): its entries, and the bytes they decompress to. A zip bomb, or an archive of a
/// million entries, then fails with a reason before it fills the disk. The default bytes are above the download cap
/// (<see cref="UpdateDownloads.DefaultMaxBytes"/>), so any zip that may be downloaded can decompress to more than it weighs.
/// </summary>
internal sealed record ZipExtractionLimits(int MaxEntries, long MaxBytes)
{
    public static ZipExtractionLimits Default { get; } = new(10_000, 1024L * 1024 * 1024);
}

/// <summary>
/// Extraction within <see cref="ZipExtractionLimits"/>, shared by the module and Core stagers (TASK-264). The bytes are
/// counted as they are written, not taken from the entries' headers, which the zip's author wrote.
/// </summary>
internal static class BoundedZipExtraction
{
    /// <summary>Throws when the archive holds more entries than <paramref name="limits"/> allows, before anything is written.</summary>
    public static void CheckEntryCount(ZipArchive archive, ZipExtractionLimits limits)
    {
        var count = archive.Entries.Count;
        if (count > limits.MaxEntries)
            throw new InvalidDataException(string.Create(CultureInfo.InvariantCulture,
                $"the zip holds {count:N0} entries; RAD·kit extracts at most {limits.MaxEntries:N0} from one zip."));
    }

    /// <summary>Extracts <paramref name="entry"/> to <paramref name="target"/>, counting its bytes on top of
    /// <paramref name="extractedSoFar"/>, and returns the new total. Throws once the total would pass the limit.</summary>
    public static long ExtractEntry(ZipArchiveEntry entry, string target, long extractedSoFar, ZipExtractionLimits limits)
    {
        if (entry.Length > limits.MaxBytes - extractedSoFar)
            throw TooLarge(limits.MaxBytes); // what the header declares is already too much: nothing of it is written
        using (var source = entry.Open())
        using (var output = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None))
            extractedSoFar = CopyBounded(source, output, extractedSoFar, limits.MaxBytes);
        File.SetLastWriteTime(target, entry.LastWriteTime.DateTime); // as ZipFileExtensions.ExtractToFile does
        return extractedSoFar;
    }

    /// <summary>Copies <paramref name="source"/> to <paramref name="output"/> and returns the total with
    /// <paramref name="extractedSoFar"/>; throws, without writing the chunk, once that would pass <paramref name="maxBytes"/>.</summary>
    internal static long CopyBounded(Stream source, Stream output, long extractedSoFar, long maxBytes)
    {
        var buffer = new byte[81920];
        int read;
        while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
        {
            if (read > maxBytes - extractedSoFar)
                throw TooLarge(maxBytes);
            output.Write(buffer, 0, read);
            extractedSoFar += read;
        }
        return extractedSoFar;
    }

    private static InvalidDataException TooLarge(long max) => new(string.Create(CultureInfo.InvariantCulture,
        $"the zip's content is larger than {Describe(max)} uncompressed, the most RAD·kit extracts from one zip."));

    private static string Describe(long bytes) => bytes >= 1024 * 1024
        ? string.Create(CultureInfo.InvariantCulture, $"{bytes / (1024.0 * 1024.0):0.#} MB")
        : string.Create(CultureInfo.InvariantCulture, $"{bytes:N0} bytes");
}
