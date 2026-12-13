using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using RadKit.Revit.Core.Updates;
using RadKit.Revit.Core.Versioning;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Headless coverage for the file-server source (UP-02, TASK-091): asset-name-driven
/// enumeration, optional HUML sidecar enrichment, broken-sidecar downgrade, and download.
/// </summary>
public sealed class FileSystemSourceTests : IDisposable
{
    private readonly string _dir;
    private readonly FileSystemSource _source;

    public FileSystemSourceTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "RadKitTests", "fs-source-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
        _source = new FileSystemSource("test-share", _dir);
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { /* best effort */ }
    }

    private string WriteZip(string name, string content = "zip-bytes")
    {
        var path = Path.Combine(_dir, name);
        File.WriteAllText(path, content);
        return path;
    }

    [Fact]
    public async Task ListAvailable_ParsesAssetNamesAndSkipsUnparseable()
    {
        WriteZip("rad.test.mod-1.2.0-revit2026.zip");
        WriteZip("rad.test.mod-1.2.0-revit2025.zip");
        WriteZip("random-junk.zip"); // unparseable name — skipped, not an error
        File.WriteAllText(Path.Combine(_dir, "readme.txt"), "not a zip");

        var entries = await _source.ListAvailableAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, entries.Count);
        Assert.All(entries, e => Assert.Equal("rad.test.mod", e.Id));
        Assert.All(entries, e => Assert.Equal("test-share", e.SourceName));
        Assert.All(entries, e => Assert.Null(e.Guid)); // no sidecar → guid unknown
        Assert.Contains(entries, e => e.RevitYear == 2025);
        Assert.Contains(entries, e => e.RevitYear == 2026);
    }

    [Fact]
    public async Task Check_MisnamedZip_LogsOneInformationNamingIt()
    {
        LogCapture.Install();
        var name = "fs-misnamed-" + Guid.NewGuid().ToString("N");
        var source = new FileSystemSource(name, _dir);
        WriteZip("rad.test.mod-1.2.0-revit2026.zip");
        WriteZip("RADkit.bundle-0.9.1.zip"); // the Core bundle rule: recognised, not misnamed
        WriteZip("rad.test.mod-1.2.0.zip");  // no -revit{year}: neither rule
        File.WriteAllText(Path.Combine(_dir, "rad.test.mod-1.2.0-revit2026.huml"), "id: \"rad.test.mod\"");

        // One check lists both modules and bundles (UpdateCatalogue.CheckAsync).
        await source.ListAvailableAsync(TestContext.Current.CancellationToken);
        await source.ListCoreBundlesAsync(TestContext.Current.CancellationToken);

        var logged = Assert.Single(LogCapture.ForSource(name));
        Assert.Equal(Serilog.Events.LogEventLevel.Information, logged.Level);
        Assert.Contains("rad.test.mod-1.2.0.zip", logged.RenderMessage());
        Assert.Contains("{id}-{version}-revit{year}.zip", logged.RenderMessage());
    }

    [Fact]
    public async Task ListAvailable_SidecarEnrichesEntry()
    {
        WriteZip("rad.test.mod-1.2.0-revit2026.zip");
        File.WriteAllText(Path.Combine(_dir, "rad.test.mod-1.2.0-revit2026.huml"),
            "%HUML v0.2.0\n" +
            "guid: \"AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA\"\n" +
            "id: \"rad.test.mod\"\n" +
            "version: \"1.2.0\"\n" +
            "release-notes: \"Fixed sync issue with merged cells\"\n" +
            "min-core-version: \"0.5.0\"\n" +
            "min-revit-version: 2025\n" +
            "max-revit-version: 2026\n");

        var entry = Assert.Single(await _source.ListAvailableAsync(TestContext.Current.CancellationToken));

        Assert.Equal(Guid.Parse("AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA"), entry.Guid);
        Assert.Equal("Fixed sync issue with merged cells", entry.Notes);
        Assert.Equal("0.5.0", entry.MinCoreVersion);
        Assert.Equal(2025, entry.MinRevitVersion);
        Assert.Equal(2026, entry.MaxRevitVersion);
    }

    [Fact]
    public async Task ListAvailable_BrokenSidecar_DowngradesToAssetNameOnly()
    {
        WriteZip("rad.test.mod-1.2.0-revit2026.zip");
        File.WriteAllText(Path.Combine(_dir, "rad.test.mod-1.2.0-revit2026.huml"), "{{{ not huml");

        var entry = Assert.Single(await _source.ListAvailableAsync(TestContext.Current.CancellationToken));

        Assert.Null(entry.Guid);
        Assert.Null(entry.Notes);
        Assert.Equal("1.2.0", entry.Version.ToString()); // the asset is still surfaced
    }

    [Fact]
    public async Task ListAvailable_MissingDirectory_Throws()
    {
        var missing = new FileSystemSource("gone", Path.Combine(_dir, "does-not-exist"));

        // The aggregation layer (UpdateCatalogue.CheckAsync) degrades this to a warning.
        await Assert.ThrowsAsync<DirectoryNotFoundException>(() => missing.ListAvailableAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Download_ReturnsAssetContent()
    {
        WriteZip("rad.test.mod-1.2.0-revit2026.zip", content: "the-zip-content");
        var entry = Assert.Single(await _source.ListAvailableAsync(TestContext.Current.CancellationToken));

        await using var stream = await _source.DownloadAsync(entry, TestContext.Current.CancellationToken);
        using var reader = new StreamReader(stream);

        Assert.Equal("the-zip-content", await reader.ReadToEndAsync(TestContext.Current.CancellationToken));
    }

    // ------------------------------------------------------------------ TASK-245: which years a Core bundle carries

    [Fact]
    public async Task ListCoreBundles_ASidecarBesideTheBundle_GivesItsReleaseNotes()
    {
        // TASK-170 AC#2: a path source has no release body, so an optional RADkit.bundle-{version}.huml carries the notes.
        WriteBundle("RADkit.bundle-2.0.0.zip", "Contents/2026/RadKit.Revit.Core.dll");
        File.WriteAllText(Path.Combine(_dir, "RADkit.bundle-2.0.0.huml"),
            "%HUML v0.2.0\nrelease-notes: \"Quicker start-up\"\n");

        var bundle = Assert.Single(await _source.ListCoreBundlesAsync(TestContext.Current.CancellationToken));

        Assert.Equal("Quicker start-up", bundle.Notes);
    }

    [Fact]
    public async Task ListCoreBundles_WithoutASidecar_OrWithOneThatDoesNotParse_HasNoNotes()
    {
        WriteBundle("RADkit.bundle-2.0.0.zip", "Contents/2026/RadKit.Revit.Core.dll");
        WriteBundle("RADkit.bundle-2.1.0.zip", "Contents/2026/RadKit.Revit.Core.dll");
        File.WriteAllText(Path.Combine(_dir, "RADkit.bundle-2.1.0.huml"), "release-notes: [not, closed");

        var bundles = await _source.ListCoreBundlesAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, bundles.Count); // a broken sidecar never drops the bundle
        Assert.All(bundles, b => Assert.Null(b.Notes));
    }

    private void WriteBundle(string name, params string[] entries)
    {
        using var zip = System.IO.Compression.ZipFile.Open(Path.Combine(_dir, name), System.IO.Compression.ZipArchiveMode.Create);
        foreach (var entry in entries)
        {
            using var writer = new StreamWriter(zip.CreateEntry(entry).Open());
            writer.Write("x");
        }
    }

    [Fact]
    public async Task ListCoreBundles_ReadsTheYearsTheBundleCarries_UnderItsRootFolder()
    {
        WriteBundle("RADkit.bundle-2.0.0.zip", "RADkit.bundle/PackageContents.xml", "RADkit.bundle/Contents/2025/RadKit.Revit.Core.dll",
            "RADkit.bundle/Contents/2026/RadKit.Revit.Core.dll", "RADkit.bundle/Contents/2026/sub/x.dll");

        var bundle = Assert.Single(await _source.ListCoreBundlesAsync(TestContext.Current.CancellationToken));

        Assert.Equal(new[] { 2025, 2026 }, bundle.RevitYears!.Order());
    }

    [Fact]
    public async Task ListCoreBundles_ReadsTheYearsOfABareContentsFolder()
    {
        WriteBundle("RADkit.bundle-2.0.0.zip", "Contents/2027/RadKit.Revit.Core.dll");

        var bundle = Assert.Single(await _source.ListCoreBundlesAsync(TestContext.Current.CancellationToken));

        Assert.Equal(new[] { 2027 }, bundle.RevitYears);
    }

    [Fact]
    public async Task ListCoreBundles_EntriesUnderALeadingSlash_Count_AFolderEntryAlone_DoesNot()
    {
        WriteBundle("RADkit.bundle-2.0.0.zip", "/Contents/2025/RadKit.Revit.Core.dll", "RADkit.bundle/Contents/2026/");

        var bundle = Assert.Single(await _source.ListCoreBundlesAsync(TestContext.Current.CancellationToken));

        Assert.Equal(new[] { 2025 }, bundle.RevitYears); // as the stager would extract them (one shared rule)
    }

    [Fact]
    public async Task Listing_ABundleThatVanishes_KeepsTheSource_AndTheBundle_WithItsYearsUnknown()
    {
        WriteZip("rad.test.mod-1.2.0-revit2026.zip");
        var gone = Path.Combine(_dir, "RADkit.bundle-2.0.0.zip"); // listed, then removed before it is opened
        var source = new FileSystemSource("share", _dir, folder => Directory.EnumerateFiles(folder, "*.zip").Append(gone));

        var listing = await ((IModuleSource)source).ListAsync(TestContext.Current.CancellationToken);

        Assert.Single(listing.Modules);
        Assert.Null(Assert.Single(listing.CoreBundles).RevitYears);
    }

    [Fact]
    public async Task Listing_ABundleStillBeingCopiedIn_KeepsTheSource_AndTheBundle_WithItsYearsUnknown()
    {
        WriteZip("rad.test.mod-1.2.0-revit2026.zip");
        WriteBundle("RADkit.bundle-2.0.0.zip", "Contents/2026/RadKit.Revit.Core.dll");
        // A copy into the share holds the file open for writing, sharing reads only: opening it to read fails.
        using var copying = File.Open(Path.Combine(_dir, "RADkit.bundle-2.0.0.zip"), FileMode.Open, FileAccess.Write, FileShare.Read);

        var listing = await ((IModuleSource)_source).ListAsync(TestContext.Current.CancellationToken);

        Assert.Single(listing.Modules);
        Assert.Null(Assert.Single(listing.CoreBundles).RevitYears);
    }

    [Fact]
    public async Task ListCoreBundles_ABundleAtOrBelowTheRunningCore_IsNotOpened()
    {
        WriteBundle("RADkit.bundle-1.0.0.zip", "Contents/2026/RadKit.Revit.Core.dll");
        WriteBundle("RADkit.bundle-2.0.0.zip", "Contents/2026/RadKit.Revit.Core.dll");
        var source = new FileSystemSource("share", _dir, runningCore: SemVersion.Parse("1.0.0"));

        var bundles = await source.ListCoreBundlesAsync(TestContext.Current.CancellationToken);

        Assert.Null(Assert.Single(bundles, b => b.Version.ToString() == "1.0.0").RevitYears); // never offered: not read
        Assert.Equal(new[] { 2026 }, Assert.Single(bundles, b => b.Version.ToString() == "2.0.0").RevitYears);
    }

    [Fact]
    public async Task ListCoreBundles_AZipThatCannotBeRead_KeepsTheBundle_WithItsYearsUnknown()
    {
        WriteZip("RADkit.bundle-2.0.0.zip"); // not a zip

        var bundle = Assert.Single(await _source.ListCoreBundlesAsync(TestContext.Current.CancellationToken));

        Assert.Null(bundle.RevitYears);
    }
}
