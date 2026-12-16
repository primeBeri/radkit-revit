using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Updates;
using RadKit.Revit.Core.Versioning;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Headless coverage for the update-staging mechanism (UP-03, TASK-092): stage validation,
/// startup apply (install + update), quarantine, journal-driven interrupted-apply recovery
/// (retry, complete, rollback) and crash-leftover sweeping. Everything is plain file I/O —
/// no Revit types anywhere near this path (.claude/rules/testing.md).
/// </summary>
public sealed class UpdateStagingTests : IDisposable
{
    private static readonly Guid ModuleGuid = Guid.Parse("AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA");

    private readonly string _tempRoot;
    private readonly string _stagingRoot;
    private readonly string _modulesDir;
    private readonly UpdateStaging _staging;

    public UpdateStagingTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "RadKitTests", "staging-" + Guid.NewGuid().ToString("N"));
        _stagingRoot = Path.Combine(_tempRoot, "Staging");
        _modulesDir = Path.Combine(_tempRoot, "Modules");
        Directory.CreateDirectory(_modulesDir);
        _staging = new UpdateStaging(_stagingRoot, RunningYear, InstalledCore);
    }

    /// <summary>The year this run was built for: the staged fixture dll references that year's RevitAPI, and staging
    /// refuses a module built for another year (TASK-168 AC#2). Year gates below are relative to it.</summary>
    private static readonly int RunningYear = TestAssets.RevitYear;
    private static readonly RadKit.Revit.Core.Versioning.SemVersion InstalledCore =
        RadKit.Revit.Core.Versioning.SemVersion.Parse("0.9.0");

    public void Dispose()
    {
        try { Directory.Delete(_tempRoot, recursive: true); } catch { /* best effort */ }
    }

    // ---------------------------------------------------------------- helpers

    /// <summary>A real type in the real fixture assembly — staging checks entry-type via metadata (TASK-124).</summary>
    private const string FixtureEntryType = "RadKit.Fixtures.HappyFixtureModule.HappyEntry";

    /// <summary>
    /// The real compiled HappyFixtureModule.dll (staged into the unit-test output, TASK-122), used as the
    /// staged module's "Test.dll". Versions are told apart by <c>marker.txt</c>, not the DLL bytes.
    /// </summary>
    private static readonly byte[] FixtureDll =
        File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "HappyFixtureModule", "HappyFixtureModule.dll"));

    private static string ManifestText(Guid guid, string id, string version, string extra = "", string entryType = FixtureEntryType) =>
        "%HUML v0.2.0\n" +
        $"guid: \"{guid:D}\"\n" +
        $"id: \"{id}\"\n" +
        "name: \"Staging Test Module\"\n" +
        $"version: \"{version}\"\n" +
        extra +
        "assembly: \"Test.dll\"\n" +
        $"entry-type: \"{entryType}\"\n";

    private static void WriteModuleContent(string dir, Guid guid, string id, string version, string marker, string extra = "")
    {
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "module.huml"), ManifestText(guid, id, version, extra));
        File.WriteAllBytes(Path.Combine(dir, "Test.dll"), FixtureDll);
        File.WriteAllText(Path.Combine(dir, "marker.txt"), marker);
    }

    /// <summary>Entry content is a <see cref="string"/> (UTF-8 text) or a <see cref="byte"/>[] (binary).</summary>
    private static MemoryStream BuildZip(params (string EntryName, object Content)[] entries)
    {
        var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in entries)
            {
                using var entryStream = archive.CreateEntry(name).Open();
                var bytes = content as byte[] ?? System.Text.Encoding.UTF8.GetBytes((string)content);
                entryStream.Write(bytes, 0, bytes.Length);
            }
        }
        stream.Position = 0;
        return stream;
    }

    private static MemoryStream BuildValidModuleZip(Guid guid, string id, string version, string marker = "new", string extra = "")
        => BuildZip(("module.huml", ManifestText(guid, id, version, extra)), ("Test.dll", FixtureDll), ("marker.txt", marker));

    private string StagedDir => Path.Combine(_stagingRoot, ModuleGuid.ToString("D"));

    private string JournalPath => Path.Combine(_stagingRoot, ModuleGuid.ToString("D") + ".journal");

    private void WriteJournal(string target, string backup, string staged, params string[] steps)
        => WriteJournal(target, backup, staged, hadPrevious: null, steps);

    /// <param name="hadPrevious">The <c>had-previous=</c> header; null = omitted, as in a journal written before TASK-162.</param>
    private void WriteJournal(string target, string backup, string staged, bool? hadPrevious, params string[] steps)
    {
        Directory.CreateDirectory(_stagingRoot);
        var header = new[]
        {
            "guid=" + ModuleGuid.ToString("D"),
            "id=rad.test.staged",
            "target=" + target,
            "backup=" + backup,
            "staged=" + staged,
        };
        if (hadPrevious is bool had)
            header = header.Append("had-previous=" + (had ? "true" : "false")).ToArray();
        File.WriteAllLines(JournalPath, header.Concat(steps.Select(s => "step=" + s)));
    }

    private string QuarantineRoot => Path.Combine(_stagingRoot, "quarantine");

    private string BackupPath => Path.Combine(_stagingRoot, ModuleGuid.ToString("N") + ".backup-1");

    /// <summary>The marker of the single quarantined directory (asserts there is exactly one).</summary>
    private string QuarantinedMarker()
        => File.ReadAllText(Path.Combine(Assert.Single(Directory.EnumerateDirectories(QuarantineRoot)), "marker.txt"));

    // ---------------------------------------------------------------- staging

    [Fact]
    public void StageFromZip_WhileAnotherSameYearRevitHoldsTheLock_ThrowsAndStagesNothing()
    {
        // TASK-172 AC#1: another instance may be reconciling this root; staging waits its bounded time, then refuses.
        var staging = new UpdateStaging(_stagingRoot, RunningYear, InstalledCore) { LockWait = TimeSpan.FromMilliseconds(100) };
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0");

        using (new OtherInstanceLock(_stagingRoot))
        {
            var ex = Assert.Throws<StagingBusyException>(() => staging.StageFromZip(ModuleGuid, zip));
            Assert.Contains($"another Revit {RunningYear} is applying or settling updates", ex.Message);
        }

        Assert.False(staging.HasStaged(ModuleGuid));
        zip.Position = 0;
        staging.StageFromZip(ModuleGuid, zip); // free again once the other instance lets go
        Assert.True(staging.HasStaged(ModuleGuid));
    }

    [Fact]
    public void StageFromZip_ValidContent_StagesUnderGuidDirectory()
    {
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0");

        var manifest = _staging.StageFromZip(ModuleGuid, zip);

        Assert.True(_staging.HasStaged(ModuleGuid));
        Assert.Equal("rad.test.staged", manifest.Id);
        Assert.True(File.Exists(Path.Combine(StagedDir, "module.huml")));
        Assert.True(File.Exists(Path.Combine(StagedDir, "Test.dll")));
        // No .tmp-* extraction dir left behind.
        Assert.Empty(Directory.EnumerateDirectories(_stagingRoot, ".tmp-*"));
    }

    [Fact]
    public void StageFromZip_SingleRootFolder_StagesTheFolderContents()
    {
        // Zipping the module FOLDER (Explorer "Send to > Compressed folder", Compress-Archive on a
        // directory) yields "AlphaModule/module.huml" entries — RV1-F retest R1, 2026-11-08.
        using var zip = BuildZip(
            ("AlphaModule/module.huml", ManifestText(ModuleGuid, "rad.test.staged", "1.1.0")),
            ("AlphaModule/Test.dll", FixtureDll), ("AlphaModule/marker.txt", "new"),
            ("AlphaModule/icons/a_16_D.png", "png"));

        var manifest = _staging.StageFromZip(ModuleGuid, zip);

        Assert.Equal("1.1.0", manifest.Version);
        Assert.True(File.Exists(Path.Combine(StagedDir, "module.huml")));
        Assert.True(File.Exists(Path.Combine(StagedDir, "Test.dll")));
        Assert.True(File.Exists(Path.Combine(StagedDir, "icons", "a_16_D.png")));
        Assert.False(Directory.Exists(Path.Combine(StagedDir, "AlphaModule")));
        Assert.Empty(Directory.EnumerateDirectories(_stagingRoot, ".tmp-*"));
    }

    [Fact]
    public void StageFromDirectory_SingleRootFolder_StagesTheFolderContents()
    {
        var source = Path.Combine(_tempRoot, "source");
        WriteModuleContent(Path.Combine(source, "AlphaModule"), ModuleGuid, "rad.test.staged", "1.1.0", "new");

        _staging.StageFromDirectory(ModuleGuid, source);

        Assert.True(File.Exists(Path.Combine(StagedDir, "module.huml")));
        Assert.Equal("new", File.ReadAllText(Path.Combine(StagedDir, "marker.txt")));
    }

    [Fact]
    public void StageFromZip_TwoRootFolders_IsNotGuessedAndThrows()
    {
        using var zip = BuildZip(
            ("A/module.huml", ManifestText(ModuleGuid, "rad.test.staged", "1.1.0")),
            ("A/Test.dll", FixtureDll), ("A/marker.txt", "new"),
            ("B/readme.txt", "other"));

        var ex = Assert.Throws<InvalidOperationException>(() => _staging.StageFromZip(ModuleGuid, zip));

        Assert.Contains("module.huml is missing", ex.Message);
        Assert.False(_staging.HasStaged(ModuleGuid));
    }

    [Fact]
    public void StageFromZip_ReplacesPreviouslyStagedContent()
    {
        using (var first = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0", marker: "first"))
            _staging.StageFromZip(ModuleGuid, first);
        using (var second = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.2.0", marker: "second"))
            _staging.StageFromZip(ModuleGuid, second);

        Assert.Equal("second", File.ReadAllText(Path.Combine(StagedDir, "marker.txt")));
    }

    [Fact]
    public void StageFromZip_GuidMismatch_ThrowsAndStagesNothing()
    {
        var otherGuid = Guid.Parse("BBBBBBBB-BBBB-BBBB-BBBB-BBBBBBBBBBBB");
        using var zip = BuildValidModuleZip(otherGuid, "rad.test.staged", "1.1.0");

        // Its own type, so Update Modules can name the source that offered another module under the id (TASK-173).
        var ex = Assert.Throws<ModuleIdentityMismatchException>(() => _staging.StageFromZip(ModuleGuid, zip));

        Assert.Contains("guid mismatch", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(otherGuid, ex.Declared);
        Assert.False(_staging.HasStaged(ModuleGuid));
        Assert.Empty(Directory.EnumerateDirectories(_stagingRoot));
    }

    [Theory] // TASK-157 AC#6: a download cut short, or not a zip at all
    [InlineData("truncated")]
    [InlineData("not-a-zip")]
    public void StageFromZip_UnreadableZip_Throws_AndTheInstalledModuleAndTheStagingRootAreUntouched(string damage)
    {
        var installed = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(installed, ModuleGuid, "rad.test.staged", "1.0.0", marker: "installed");
        using (var earlier = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0", marker: "staged-earlier"))
            _staging.StageFromZip(ModuleGuid, earlier);
        var installedBefore = Snapshot(installed);
        var stagingBefore = Snapshot(_stagingRoot);

        byte[] bytes;
        using (var valid = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.2.0"))
            bytes = valid.ToArray();
        bytes = damage == "truncated" ? bytes[..(bytes.Length / 2)] : System.Text.Encoding.UTF8.GetBytes("<html>404</html>");
        using var content = new MemoryStream(bytes);

        Assert.ThrowsAny<Exception>(() => _staging.StageFromZip(ModuleGuid, content));

        Assert.Equal(installedBefore, Snapshot(installed));
        Assert.Equal(stagingBefore, Snapshot(_stagingRoot));
    }

    [Theory] // TASK-166: the payload is the version it was offered as, and newer than the installed one
    [InlineData("1.3.0", "1.0.0", "offered as 1.2.0")]  // AC#1: a mislabelled zip
    [InlineData("1.2.0", "1.2.0", "not newer than")]    // AC#2: the installed version again
    [InlineData("1.2.0", "1.5.0", "not newer than")]    // AC#2: older than the installed version
    public void StageFromZip_APayloadNotTheOfferedNewerVersion_IsRejected_AndNothingIsTouched(
        string payloadVersion, string installedVersion, string expected)
    {
        var installed = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(installed, ModuleGuid, "rad.test.staged", installedVersion, marker: "installed");
        using (var earlier = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0", marker: "staged-earlier"))
            _staging.StageFromZip(ModuleGuid, earlier);
        var installedBefore = Snapshot(installed);
        var stagingBefore = Snapshot(_stagingRoot);
        var offered = payloadVersion == "1.3.0" ? "1.2.0" : payloadVersion;
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", payloadVersion);

        var ex = Assert.Throws<InvalidOperationException>(() =>
            _staging.StageFromZip(ModuleGuid, zip, SemVersion.Parse(offered), installedVersion));

        Assert.Contains(expected, ex.Message);
        Assert.Contains(payloadVersion, ex.Message);
        Assert.Contains(payloadVersion == "1.3.0" ? offered : installedVersion, ex.Message);
        Assert.Equal(installedBefore, Snapshot(installed));
        Assert.Equal(stagingBefore, Snapshot(_stagingRoot));
    }

    [Theory]
    [InlineData("1.0.0")]
    [InlineData("not-a-version")] // never offered by the check, so not compared here either
    public void StageFromZip_TheOfferedNewerVersion_Stages(string installedVersion)
    {
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.2.0");

        var manifest = _staging.StageFromZip(ModuleGuid, zip, SemVersion.Parse("1.2.0"), installedVersion);

        Assert.Equal("1.2.0", manifest.Version);
        Assert.True(_staging.HasStaged(ModuleGuid));
    }

    /// <summary>Every file under <paramref name="dir"/>, relative path → content, sorted: two equal snapshots, equal folders.</summary>
    private static string[] Snapshot(string dir) => Directory.EnumerateFileSystemEntries(dir, "*", SearchOption.AllDirectories)
        .Select(path => Path.GetRelativePath(dir, path) + " = " +
            (File.Exists(path) ? Convert.ToBase64String(File.ReadAllBytes(path)) : "<dir>"))
        .OrderBy(line => line, StringComparer.Ordinal)
        .ToArray();

    [Fact]
    public void StageFromZip_ZipSlipEntry_ThrowsAndStagesNothing()
    {
        using var zip = BuildZip(
            ("module.huml", ManifestText(ModuleGuid, "rad.test.staged", "1.1.0")),
            ("Test.dll", FixtureDll), ("marker.txt", "new"),
            ("../evil.txt", "escape"));

        Assert.Throws<InvalidOperationException>(() => _staging.StageFromZip(ModuleGuid, zip));

        Assert.False(_staging.HasStaged(ModuleGuid));
        Assert.False(File.Exists(Path.Combine(_tempRoot, "evil.txt")));
    }

    // ---------------------------------------------------------------- TASK-264: bounded extraction

    private UpdateStaging StagingLimitedTo(int maxEntries, long maxBytes)
        => new(_stagingRoot, RunningYear, InstalledCore) { ExtractionLimits = new ZipExtractionLimits(maxEntries, maxBytes) };

    /// <summary>Nothing staged, under any GUID, and no partial extraction left in the staging root.</summary>
    private void AssertNothingExtracted()
    {
        var left = Directory.Exists(_stagingRoot) ? Directory.GetDirectories(_stagingRoot).Select(Path.GetFileName).ToArray() : [];
        Assert.True(left.All(name => name == "quarantine"), $"left in the staging root: {string.Join(", ", left)}");
    }

    [Fact]
    public void StageFromZip_MoreEntriesThanTheLimit_IsRefusedWithTheReason_AndNothingIsLeft()
    {
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0"); // three entries

        var ex = Assert.Throws<InvalidDataException>(() => StagingLimitedTo(maxEntries: 2, maxBytes: 1L << 30).StageFromZip(ModuleGuid, zip));

        Assert.Equal("the zip holds 3 entries; RAD·kit extracts at most 2 from one zip.", ex.Message);
        AssertNothingExtracted();
    }

    [Fact]
    public void StageFromZip_ContentLargerThanTheLimit_IsRefusedWithTheReason_AndNothingIsLeft()
    {
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0");

        var ex = Assert.Throws<InvalidDataException>(() => StagingLimitedTo(maxEntries: 10, maxBytes: 100).StageFromZip(ModuleGuid, zip));

        Assert.Equal("the zip's content is larger than 100 bytes uncompressed, the most RAD·kit extracts from one zip.", ex.Message);
        AssertNothingExtracted();
    }

    [Fact]
    public void StageFromZipForInstall_AZipOverTheLimits_IsRefused_AndNothingIsLeft()
    {
        // Install from file (TASK-168) lets a user-picked zip reach the extraction, besides configured sources.
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0");

        Assert.Throws<InvalidDataException>(() =>
            StagingLimitedTo(maxEntries: 2, maxBytes: 1L << 30).StageFromZipForInstall(zip, Array.Empty<ModuleRecordState>(), _modulesDir));

        AssertNothingExtracted();
    }

    [Fact]
    public void StageFromZip_ContentExactlyAtTheLimits_IsStaged()
    {
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0");
        long bytes;
        using (var archive = new ZipArchive(zip, ZipArchiveMode.Read, leaveOpen: true))
            bytes = archive.Entries.Sum(entry => entry.Length);
        zip.Position = 0;

        StagingLimitedTo(maxEntries: 3, maxBytes: bytes).StageFromZip(ModuleGuid, zip);

        Assert.True(_staging.HasStaged(ModuleGuid));
    }

    [Fact]
    public void CopyBounded_AStreamLongerThanItsHeaderSaid_StopsBeforeThePassingChunk()
    {
        // The headers are the zip author's word: the count is of the bytes decompressed.
        using var source = new MemoryStream(new byte[200_000]);
        using var output = new MemoryStream();

        Assert.Throws<InvalidDataException>(() => BoundedZipExtraction.CopyBounded(source, output, extractedSoFar: 0, maxBytes: 100_000));

        Assert.True(output.Length <= 100_000, $"{output.Length} bytes written");
    }

    [Fact]
    public void StageFromZip_DeclaredAssemblyMissing_Throws()
    {
        using var zip = BuildZip(("module.huml", ManifestText(ModuleGuid, "rad.test.staged", "1.1.0")));

        var ex = Assert.Throws<InvalidOperationException>(() => _staging.StageFromZip(ModuleGuid, zip));

        Assert.Contains("assembly", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(_staging.HasStaged(ModuleGuid));
    }

    // ---------------------------------------------------------------- TASK-124: predictable rejections before any unload

    [Theory]
    [InlineData("min-core-version: \"9.0.0\"\n", "requires RAD·kit Core 9.0.0")]
    [InlineData("min-core-version: \"not-a-version\"\n", "'min-core-version' is not a valid semantic version")]
    [InlineData("min-revit-version: {next}\n", "requires Revit {next}")]
    [InlineData("max-revit-version: {previous}\n", "supports Revit up to {previous}")]
    public void StageFromZip_IncompatibleWithThisInstallation_IsRejected_NothingStaged(string gateLine, string expected)
    {
        gateLine = RelativeYears(gateLine);
        expected = RelativeYears(expected);
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0", extra: gateLine);

        var ex = Assert.Throws<InvalidOperationException>(() => _staging.StageFromZip(ModuleGuid, zip));

        Assert.Contains(expected, ex.Message);
        Assert.Contains("rad.test.staged", ex.Message);
        Assert.False(_staging.HasStaged(ModuleGuid));
    }

    private static string RelativeYears(string text) =>
        text.Replace("{next}", (RunningYear + 1).ToString()).Replace("{previous}", (RunningYear - 1).ToString());

    [Fact]
    public void StageFromZip_BuiltForAnotherRevitYear_IsRejected_NamingBothVersions_NothingStaged()
    {
        // TASK-168 AC#2: the RevitAPI major (TASK-127) is checked before staging, not only when the module loads.
        var otherYear = new UpdateStaging(_stagingRoot, RunningYear + 1, InstalledCore);
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0");

        var ex = Assert.Throws<InvalidOperationException>(() => otherYear.StageFromZip(ModuleGuid, zip));

        Assert.Contains($"RevitAPI {RunningYear - 2000}", ex.Message);
        Assert.Contains((RunningYear + 1).ToString(), ex.Message);
        Assert.False(otherYear.HasStaged(ModuleGuid));
    }

    // ---------------------------------------------------------------- the assembly-reference gates (TASK-125, TASK-142)

    /// <summary>A module the assembly gates refuse, and the staging that refuses it: "sdk" is built on an SDK minor
    /// above Core's (TASK-125); "year" is the fixture, built for this run's year, staged on another year (TASK-142).</summary>
    private (UpdateStaging Staging, byte[] Dll, string Expected) RefusedBy(string gate)
    {
        if (gate == "year")
            return (new UpdateStaging(_stagingRoot, RunningYear + 1, InstalledCore), FixtureDll, $"RevitAPI {RunningYear - 2000}");

        var core = RadKit.Revit.Core.Loader.ModuleCompatibilityGate.LoadedSdkVersion;
        var path = Path.Combine(_tempRoot, "newer-sdk", "Test.dll");
        FakeCoreAssembly.Write(path, null, revitYear: RunningYear, assemblyName: "Test",
            references: ("RadKit.Revit.SDK", new Version(core.Major, core.Minor + 1, 0, 0)));
        return (_staging, File.ReadAllBytes(path), $"RadKit.Revit.SDK {core.Major}.{core.Minor + 1}");
    }

    private static void WriteModuleContent(string dir, string version, string marker, byte[] dll, string entryType = FixtureEntryType)
    {
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "module.huml"), ManifestText(ModuleGuid, "rad.test.staged", version, entryType: entryType));
        File.WriteAllBytes(Path.Combine(dir, "Test.dll"), dll);
        File.WriteAllText(Path.Combine(dir, "marker.txt"), marker);
    }

    [Theory]
    [InlineData("sdk")]
    [InlineData("year")]
    public void StageFromZip_RefusedByAnAssemblyGate_NamesTheReason_AndStagesNothing(string gate)
    {
        var (staging, dll, expected) = RefusedBy(gate);
        using var zip = BuildZip(("module.huml", ManifestText(ModuleGuid, "rad.test.staged", "1.1.0")), ("Test.dll", dll));

        var ex = Assert.Throws<InvalidOperationException>(() => staging.StageFromZip(ModuleGuid, zip));

        Assert.Contains(expected, ex.Message);
        Assert.False(staging.HasStaged(ModuleGuid));
    }

    [Theory]
    [InlineData("sdk")]
    [InlineData("year")]
    public void BeginApplyStagedNow_RefusedByAnAssemblyGate_IsQuarantined_TargetUntouched(string gate)
    {
        var (staging, dll, expected) = RefusedBy(gate);
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, "1.0.0", "old", FixtureDll);
        WriteModuleContent(StagedDir, "1.1.0", "new", dll); // written past the stage-time gate

        var apply = staging.BeginApplyStagedNow(ModuleGuid, target, out var failure);

        Assert.Null(apply);
        Assert.Contains(expected, failure);
        Assert.Equal("old", File.ReadAllText(Path.Combine(target, "marker.txt")));
        Assert.Equal(FixtureDll, File.ReadAllBytes(Path.Combine(target, "Test.dll")));
    }

    [Theory]
    [InlineData("sdk")]
    [InlineData("year")]
    public void Reconcile_RefusedByAnAssemblyGate_IsQuarantined_InstalledVersionUntouched(string gate)
    {
        var (staging, dll, expected) = RefusedBy(gate);
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, "1.0.0", "old", FixtureDll);
        WriteModuleContent(StagedDir, "1.1.0", "new", dll);

        var result = Assert.Single(staging.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.Quarantined, result.Outcome);
        Assert.Contains(expected, result.Message);
        Assert.Equal("old", File.ReadAllText(Path.Combine(target, "marker.txt")));
        Assert.Equal(FixtureDll, File.ReadAllBytes(Path.Combine(target, "Test.dll")));
    }

    [Fact]
    public void StageFromZip_ARevitFreeModule_IsAccepted()
    {
        // TASK-142 AC#3: an assembly with no RevitAPI reference is year-agnostic. Huml.Net is a real Revit-free
        // assembly with a real type for the entry-type check.
        var revitFree = File.ReadAllBytes(typeof(Huml.Net.HumlSerializer).Assembly.Location);
        using var zip = BuildZip(("module.huml", ManifestText(ModuleGuid, "rad.test.staged", "1.1.0", entryType: "Huml.Net.HumlSerializer")),
            ("Test.dll", revitFree));

        _staging.StageFromZip(ModuleGuid, zip);

        Assert.True(_staging.HasStaged(ModuleGuid));
    }

    [Fact]
    public void StageFromZip_UnknownRunningYear_SkipsRevitYearGates_LikeTheLoader()
    {
        var staging = new UpdateStaging(_stagingRoot, runningRevitYear: null, InstalledCore);
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0", extra: "min-revit-version: 2099\n");

        staging.StageFromZip(ModuleGuid, zip);

        Assert.True(staging.HasStaged(ModuleGuid));
    }

    [Fact]
    public void StageFromZip_CompatibleGates_Stage()
    {
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0",
            extra: $"min-core-version: \"0.9.0\"\nmin-revit-version: {RunningYear - 1}\nmax-revit-version: {RunningYear}\n");

        _staging.StageFromZip(ModuleGuid, zip);

        Assert.True(_staging.HasStaged(ModuleGuid));
    }

    [Fact]
    public void StageFromZip_EntryTypeNotDefinedInAssembly_IsRejected()
    {
        using var zip = BuildZip(
            ("module.huml", ManifestText(ModuleGuid, "rad.test.staged", "1.1.0", entryType: "No.Such.Entry")),
            ("Test.dll", FixtureDll));

        var ex = Assert.Throws<InvalidOperationException>(() => _staging.StageFromZip(ModuleGuid, zip));

        Assert.Contains("No.Such.Entry", ex.Message);
        Assert.False(_staging.HasStaged(ModuleGuid));
    }

    [Fact]
    public void StageFromZip_AssemblyIsNotAManagedPe_IsRejected()
    {
        using var zip = BuildZip(
            ("module.huml", ManifestText(ModuleGuid, "rad.test.staged", "1.1.0")),
            ("Test.dll", "this is not a .NET assembly"));

        var ex = Assert.Throws<InvalidOperationException>(() => _staging.StageFromZip(ModuleGuid, zip));

        Assert.Contains("Test.dll", ex.Message);
        Assert.False(_staging.HasStaged(ModuleGuid));
    }

    [Fact]
    public void Reconcile_IncompatibleStagedUpdate_IsQuarantined_InstalledVersionUntouched()
    {
        // Bypasses stage-time validation (written straight into the staging area) — as if staged by an
        // older Core, or the Core was downgraded since. Must never replace a working module.
        var installedDir = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(installedDir, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new",
            extra: "min-core-version: \"9.0.0\"\n");

        var result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.Quarantined, result.Outcome);
        Assert.Contains("requires RAD·kit Core 9.0.0", result.Message);
        Assert.Contains("'rad.test.staged' 1.1.0", result.Message);
        Assert.Equal("old", File.ReadAllText(Path.Combine(installedDir, "marker.txt")));
        Assert.False(_staging.HasStaged(ModuleGuid));
    }

    // ---------------------------------------------------------------- TASK-215: a manifest that used to throw

    private const string NullPanels = "ribbon::\n  - ::\n    tab: \"Probe\"\n    panels: null\n";

    [Fact]
    public void Reconcile_OneStagedUpdateWithANullPanelsList_IsQuarantined_TheOtherIsAppliedAndConfirmed()
    {
        // Written straight into staging, as an older Core would have staged it. Before TASK-215 Validate() threw out
        // of Reconcile: updates applied earlier in the pass were never confirmed (rolled back next start), later ones
        // never applied, and the bad one stayed staged to throw again at every start.
        var goodGuid = Guid.Parse("BBBBBBBB-BBBB-BBBB-BBBB-BBBBBBBBBBBB");
        var installedBad = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(installedBad, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new", extra: NullPanels);
        WriteModuleContent(Path.Combine(_stagingRoot, goodGuid.ToString("D")), goodGuid, "rad.test.good", "2.0.0", marker: "good");

        var results = _staging.Reconcile(_modulesDir);

        Assert.Equal(2, results.Count);
        var bad = Assert.Single(results, r => r.Outcome == StagedUpdateOutcome.Quarantined);
        Assert.Contains("ribbon entry 1 (tab 'Probe'): 'panels' is null", bad.Message);
        Assert.False(_staging.HasStaged(ModuleGuid)); // not left to fail again at the next start
        Assert.Equal("old", File.ReadAllText(Path.Combine(installedBad, "marker.txt")));
        var good = Assert.Single(results, r => r.Outcome == StagedUpdateOutcome.Applied);
        good.Pending!.Commit();
        Assert.Equal("good", File.ReadAllText(Path.Combine(_modulesDir, "rad.test.good", "marker.txt")));
        Assert.False(File.Exists(Path.Combine(_stagingRoot, goodGuid.ToString("D") + ".journal")));
    }

    [Fact]
    public void CheckStaged_NullPanelsList_ReturnsTheReason_InsteadOfThrowing()
    {
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new", extra: NullPanels);

        var ok = _staging.CheckStaged(ModuleGuid, out var problem);

        Assert.False(ok);
        Assert.Contains("'panels' is null", problem);
        Assert.True(_staging.HasStaged(ModuleGuid));
    }

    [Fact]
    public void BeginApplyStagedNow_NullPanelsList_IsQuarantined_InsteadOfThrowing_TargetUntouched()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new", extra: NullPanels);

        var apply = _staging.BeginApplyStagedNow(ModuleGuid, target, out var failure);

        Assert.Null(apply);
        Assert.Contains("'panels' is null", failure);
        Assert.Equal("old", File.ReadAllText(Path.Combine(target, "marker.txt")));
    }

    [Fact]
    public void BeginApplyStagedNow_IncompatibleStagedUpdate_IsQuarantined_TargetUntouched()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new",
            extra: $"min-revit-version: {RunningYear + 1}\n");

        var apply = _staging.BeginApplyStagedNow(ModuleGuid, target, out var failure);

        Assert.Null(apply);
        Assert.Contains($"requires Revit {RunningYear + 1}", failure);
        Assert.Equal("old", File.ReadAllText(Path.Combine(target, "marker.txt")));
    }

    [Fact]
    public void CheckStaged_IncompatibleStagedUpdate_ReturnsTheReason_WithoutTouchingAnything()
    {
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new",
            extra: "min-core-version: \"9.0.0\"\n");

        var ok = _staging.CheckStaged(ModuleGuid, out var problem);

        Assert.False(ok);
        Assert.Contains("requires RAD·kit Core 9.0.0", problem);
        Assert.True(_staging.HasStaged(ModuleGuid)); // non-mutating: the reconciler owns quarantine
    }

    [Fact]
    public void CheckStaged_CompatibleStagedUpdate_ReturnsTrue()
    {
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");

        Assert.True(_staging.CheckStaged(ModuleGuid, out var problem), problem);
    }

    [Fact]
    public void CheckStaged_NothingStaged_ReturnsFalse()
    {
        Assert.False(_staging.CheckStaged(ModuleGuid, out var problem));
        Assert.Contains("no staged update", problem);
    }

    // ---------------------------------------------------------------- reconcile: apply

    [Fact]
    public void Reconcile_FreshInstall_MovesStagedIntoModulesDirectory()
    {
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0");
        _staging.StageFromZip(ModuleGuid, zip);

        var results = _staging.Reconcile(_modulesDir);

        var result = Assert.Single(results);
        Assert.Equal(StagedUpdateOutcome.Applied, result.Outcome);
        var installed = Path.Combine(_modulesDir, "rad.test.staged");
        Assert.True(File.Exists(Path.Combine(installed, "module.huml")));
        Assert.False(_staging.HasStaged(ModuleGuid));

        result.Pending!.Commit();
        Assert.False(File.Exists(JournalPath));
    }

    // ---------------------------------------------------------------- TASK-168: Install from file (no expected GUID)

    private static readonly Guid OtherGuid = Guid.Parse("BBBBBBBB-BBBB-BBBB-BBBB-BBBBBBBBBBBB");

    private ModuleRecordState InstalledRecord(string folder, Guid guid, string id)
    {
        var dir = Path.Combine(_modulesDir, folder);
        WriteModuleContent(dir, guid, id, "1.0.0", marker: "installed");
        return new ModuleRecordState
        {
            DirectoryPath = dir,
            Manifest = new ModuleManifest { Guid = guid, Id = id, Version = "1.0.0" },
        };
    }

    // ---------------------------------------------------------------- Install from file: the Revit-free stage step

    private string ZipOnDisk(MemoryStream zip, string name = "module.zip")
    {
        var path = Path.Combine(_tempRoot, name);
        File.WriteAllBytes(path, zip.ToArray());
        return path;
    }

    /// <summary>A module whose module.huml no longer parses, as start-up left it: a folder and a record with no manifest.</summary>
    private ModuleRecordState BrokenRecord(string folder)
    {
        var dir = Path.Combine(_modulesDir, folder);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "module.huml"), "not huml at all {{{");
        return new ModuleRecordState { DirectoryPath = dir, State = ModuleState.Error, ManifestParseFailed = true };
    }

    [Fact]
    public void Stage_ARepairTheUserDeclines_DiscardsTheStagedCopy_AndInstallsNothing()
    {
        // TASK-105 AC#7: a zip whose folder holds a module that did not read replaces it only after an explicit yes.
        var broken = BrokenRecord("rad.test.staged");
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.0.0");
        string? asked = null;

        var staged = RadKit.Revit.Core.Commands.InstallFromFileStage.Stage(_staging, ZipOnDisk(zip), new[] { broken },
            _modulesDir, RunningYear, confirmRepair: question => { asked = question; return false; });

        var done = Assert.IsType<UpdateItemResult>(staged.Finished);
        Assert.Equal(UpdateItemOutcome.NotApplied, done.Outcome);
        Assert.False(_staging.HasStaged(ModuleGuid));
        Assert.Contains(broken.DirectoryPath, asked);
        Assert.Contains("does not parse", asked);
        Assert.Contains("'rad.test.staged' 1.0.0", asked);
        Assert.Contains("left as it is (replacement not confirmed)", done.Detail);
        Assert.Equal("not huml at all {{{", File.ReadAllText(Path.Combine(broken.DirectoryPath, "module.huml")));
    }

    [Fact]
    public void Stage_ARepairTheUserDeclines_WhoseStagedCopyCannotBeWithdrawn_FailsAndNamesIt()
    {
        // Review M1: the next start would install a staged copy left behind, so "left as it is" must be true.
        var broken = BrokenRecord("rad.test.staged");
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.0.0");
        var stagedDir = _staging.StagedPathFor(ModuleGuid);
        FileStream? held = null;
        try
        {
            var staged = RadKit.Revit.Core.Commands.InstallFromFileStage.Stage(_staging, ZipOnDisk(zip), new[] { broken },
                _modulesDir, RunningYear, confirmRepair: _ =>
                {
                    held = new FileStream(Path.Combine(stagedDir, "module.huml"), FileMode.Open, FileAccess.Read, FileShare.None);
                    return false;
                });

            var done = Assert.IsType<UpdateItemResult>(staged.Finished);
            Assert.Equal(UpdateItemOutcome.Failed, done.Outcome);
            Assert.Contains(stagedDir, done.Detail);
            Assert.Contains("before Revit next starts", done.Detail);
        }
        finally
        {
            held?.Dispose();
        }
    }

    [Fact]
    public void Stage_ARepairTheUserConfirms_IsStagedForTheNextStart()
    {
        var broken = BrokenRecord("rad.test.staged");
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.0.0");

        var staged = RadKit.Revit.Core.Commands.InstallFromFileStage.Stage(_staging, ZipOnDisk(zip), new[] { broken },
            _modulesDir, RunningYear, confirmRepair: _ => true);

        Assert.Equal(UpdateItemOutcome.StagedForRestart, Assert.IsType<UpdateItemResult>(staged.Finished).Outcome);
        Assert.True(_staging.HasStaged(ModuleGuid));
    }

    [Fact]
    public void Stage_ARepairWithNoOneToAsk_IsNotInstalled()
    {
        var broken = BrokenRecord("rad.test.staged");
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.0.0");

        var staged = RadKit.Revit.Core.Commands.InstallFromFileStage.Stage(
            _staging, ZipOnDisk(zip), new[] { broken }, _modulesDir, RunningYear);

        Assert.Equal(UpdateItemOutcome.NotApplied, Assert.IsType<UpdateItemResult>(staged.Finished).Outcome);
        Assert.False(_staging.HasStaged(ModuleGuid));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)] // the running year is unknown
    public void InstallStage_ANewModule_IsStagedForTheNextStart(bool yearKnown)
    {
        int? year = yearKnown ? RunningYear : null;
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.0.0");

        var staged = RadKit.Revit.Core.Commands.InstallFromFileStage.Stage(
            _staging, ZipOnDisk(zip), Array.Empty<ModuleRecordState>(), _modulesDir, year);

        var done = Assert.IsType<UpdateItemResult>(staged.Finished);
        Assert.Equal("rad.test.staged", done.Name);
        Assert.Equal(UpdateItemOutcome.StagedForRestart, done.Outcome);
        Assert.Equal(yearKnown ? $"1.0.0 is installed when Revit {RunningYear} next starts." : "1.0.0 is installed when Revit next starts.",
            done.Detail);
        Assert.Null(staged.Update);
        Assert.True(_staging.HasStaged(ModuleGuid));
    }

    [Fact]
    public void InstallStage_AnInstalledModule_IsReturnedForTheUpdate()
    {
        var installed = InstalledRecord("AnyFolder", ModuleGuid, "rad.test.staged");
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0");

        var staged = RadKit.Revit.Core.Commands.InstallFromFileStage.Stage(
            _staging, ZipOnDisk(zip), new[] { installed }, _modulesDir, RunningYear);

        Assert.Null(staged.Finished);
        Assert.Same(installed, staged.Update);
        Assert.Equal("rad.test.staged", staged.Name);
    }

    [Fact]
    public void InstallStage_ANewerVersion_IsAnUpdate_AndAsksNothing()
    {
        var installed = InstalledRecord("AnyFolder", ModuleGuid, "rad.test.staged"); // 1.0.0
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0");
        var asked = false;

        var staged = RadKit.Revit.Core.Commands.InstallFromFileStage.Stage(_staging, ZipOnDisk(zip), new[] { installed },
            _modulesDir, RunningYear, confirmReplace: (_, _) => asked = true);

        Assert.False(asked);
        Assert.Same(installed, staged.Update);
        Assert.Equal(RadKit.Revit.Core.Commands.ReplaceKind.Update, staged.Kind);
    }

    /// <summary>TASK-278: a zip of the installed version, or an older one, replaces it only after the user says yes,
    /// with a question naming what it does; no means nothing staged and nothing changed.</summary>
    [Theory]
    [InlineData("1.0.0", "Reinstall rad.test.staged 1.0.0?", "1.0.0 is already installed")]
    [InlineData("0.9.0", "Install an older version of rad.test.staged?", "0.9.0, older than the installed 1.0.0")]
    public void InstallStage_TheSameOrAnOlderVersion_TheUserDeclines_ChangesNothing(string zipVersion, string instruction, string inQuestion)
    {
        var installed = InstalledRecord("AnyFolder", ModuleGuid, "rad.test.staged"); // 1.0.0
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", zipVersion);
        (string Instruction, string Question)? asked = null;

        var staged = RadKit.Revit.Core.Commands.InstallFromFileStage.Stage(_staging, ZipOnDisk(zip), new[] { installed },
            _modulesDir, RunningYear, confirmReplace: (i, q) => { asked = (i, q); return false; });

        Assert.NotNull(asked);
        Assert.Equal(instruction, asked.Value.Instruction);
        Assert.Contains(inQuestion, asked.Value.Question);
        var done = Assert.IsType<UpdateItemResult>(staged.Finished);
        Assert.Equal(UpdateItemOutcome.NotApplied, done.Outcome);
        Assert.Null(staged.Update);
        Assert.False(_staging.HasStaged(ModuleGuid));
        Assert.Equal("installed", File.ReadAllText(Path.Combine(installed.DirectoryPath, "marker.txt")));
    }

    [Theory]
    [InlineData("1.0.0", "Reinstall")]
    [InlineData("0.9.0", "Downgrade")]
    public void InstallStage_TheSameOrAnOlderVersion_TheUserConfirms_IsAppliedAsThatKind(string zipVersion, string kindName)
    {
        var kind = Enum.Parse<RadKit.Revit.Core.Commands.ReplaceKind>(kindName);
        var installed = InstalledRecord("AnyFolder", ModuleGuid, "rad.test.staged");
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", zipVersion);

        var staged = RadKit.Revit.Core.Commands.InstallFromFileStage.Stage(_staging, ZipOnDisk(zip), new[] { installed },
            _modulesDir, RunningYear, confirmReplace: (_, _) => true);

        Assert.Null(staged.Finished);
        Assert.Same(installed, staged.Update);
        Assert.Equal(kind, staged.Kind);
        Assert.True(_staging.HasStaged(ModuleGuid));
    }

    [Fact]
    public void InstallStage_AReinstallWithNoOneToAsk_IsNotInstalled()
    {
        var installed = InstalledRecord("AnyFolder", ModuleGuid, "rad.test.staged");
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.0.0");

        var staged = RadKit.Revit.Core.Commands.InstallFromFileStage.Stage(
            _staging, ZipOnDisk(zip), new[] { installed }, _modulesDir, RunningYear);

        Assert.Equal(UpdateItemOutcome.NotApplied, Assert.IsType<UpdateItemResult>(staged.Finished).Outcome);
        Assert.False(_staging.HasStaged(ModuleGuid));
    }

    [Theory]
    [InlineData("Reinstall", "Reinstalled", "'m' reinstalled, version 1.0.0.")]
    [InlineData("Downgrade", "Downgraded", "'m' downgraded to 1.0.0.")]
    [InlineData("Update", "Updated", "'m' updated to 1.0.0.")]
    public void TheAppliedResult_SaysWhatTheInstallDid(string kindName, string label, string detail)
    {
        var kind = Enum.Parse<RadKit.Revit.Core.Commands.ReplaceKind>(kindName);
        var applied = new UpdateItemResult("m", UpdateItemOutcome.Updated, "'m' updated to 1.0.0.");

        var result = RadKit.Revit.Core.Commands.InstallFromFileStage.Relabel(applied, kind);

        Assert.Equal(label, result.Label);
        Assert.Equal(detail, result.Detail);
        Assert.Equal($"1 {label.ToLowerInvariant()}", UpdateResults.Summary(new[] { result }));
    }

    [Fact]
    public void AReinstallThatDidNotApply_KeepsItsOutcome()
    {
        var applied = new UpdateItemResult("m", UpdateItemOutcome.RolledBack, "rolled back to 1.0.0.");

        Assert.Same(applied, RadKit.Revit.Core.Commands.InstallFromFileStage.Relabel(applied, RadKit.Revit.Core.Commands.ReplaceKind.Reinstall));
    }

    [Fact]
    public void InstallStage_ARefusedZip_FailsUnderItsFileName_AndNothingWasInstalled()
    {
        var owner = InstalledRecord("Owner", OtherGuid, "rad.test.staged"); // the id belongs to another GUID
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.0.0");

        var staged = RadKit.Revit.Core.Commands.InstallFromFileStage.Stage(
            _staging, ZipOnDisk(zip, "clash.zip"), new[] { owner }, _modulesDir, RunningYear);

        var done = Assert.IsType<UpdateItemResult>(staged.Finished);
        Assert.Equal("clash.zip", done.Name);
        Assert.Equal(UpdateItemOutcome.Failed, done.Outcome);
        Assert.EndsWith("Nothing was installed.", done.Detail);
        Assert.Contains(OtherGuid.ToString("D"), done.Detail, StringComparison.OrdinalIgnoreCase);
        Assert.False(_staging.HasStaged(ModuleGuid));
    }

    [Fact]
    public void InstallStage_AMissingFile_Fails_AndNothingWasInstalled()
    {
        var staged = RadKit.Revit.Core.Commands.InstallFromFileStage.Stage(
            _staging, Path.Combine(_tempRoot, "gone.zip"), Array.Empty<ModuleRecordState>(), _modulesDir, RunningYear);

        var done = Assert.IsType<UpdateItemResult>(staged.Finished);
        Assert.Equal(UpdateItemOutcome.Failed, done.Outcome);
        Assert.EndsWith("Nothing was installed.", done.Detail);
    }

    [Theory]
    [InlineData(false)] // module.huml at the zip's root
    [InlineData(true)]  // one leading folder, as a zipped folder has
    public void StageFromZipForInstall_ANewModule_IsStagedUnderItsGuid_AndReconcileInstallsIt(bool leadingFolder)
    {
        var prefix = leadingFolder ? "rad.test.staged/" : string.Empty;
        using var zip = BuildZip((prefix + "module.huml", ManifestText(ModuleGuid, "rad.test.staged", "1.0.0")),
            (prefix + "Test.dll", FixtureDll), (prefix + "marker.txt", "new"));

        var (manifest, verdict) = _staging.StageFromZipForInstall(zip, Array.Empty<ModuleRecordState>(), _modulesDir);

        Assert.Equal(ModuleGuid, manifest.Guid);
        Assert.Equal(InstallKind.New, verdict.Kind);
        Assert.True(_staging.HasStaged(ModuleGuid));

        var result = Assert.Single(_staging.Reconcile(_modulesDir));
        Assert.Equal(StagedUpdateOutcome.Applied, result.Outcome);
        Assert.Equal("new", File.ReadAllText(Path.Combine(_modulesDir, "rad.test.staged", "marker.txt")));
        Assert.Contains("install of 'rad.test.staged'", result.Message);
    }

    [Fact]
    public void StageFromZipForInstall_TheSameModule_IsAnUpdate_StagedUnderItsGuid()
    {
        var installed = InstalledRecord("AnyFolder", ModuleGuid, "rad.test.staged");
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0");

        var (_, verdict) = _staging.StageFromZipForInstall(zip, new[] { installed }, _modulesDir);

        Assert.Equal(InstallKind.Update, verdict.Kind);
        Assert.Same(installed, verdict.Installed);
        Assert.True(_staging.HasStaged(ModuleGuid));

        _staging.Reconcile(_modulesDir).Single().Pending!.Commit();
        Assert.Equal(new[] { "AnyFolder" }, Directory.GetDirectories(_modulesDir).Select(Path.GetFileName)); // no duplicate
    }

    [Theory]
    [InlineData("guid")]   // its GUID is installed under another id
    [InlineData("id")]     // its id is installed with another GUID
    [InlineData("folder")] // its folder holds another module
    public void StageFromZipForInstall_AnIdentityClash_IsRefused_NamingBoth_AndStagesNothing(string clash)
    {
        var installed = clash switch
        {
            "guid" => InstalledRecord("Other", ModuleGuid, "rad.other"),
            "id" => InstalledRecord("Other", OtherGuid, "rad.test.staged"),
            _ => InstalledRecord("rad.test.staged", OtherGuid, "rad.other"),
        };
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.0.0");

        var ex = Assert.Throws<InvalidOperationException>(() =>
            _staging.StageFromZipForInstall(zip, new[] { installed }, _modulesDir));

        Assert.Contains("'rad.test.staged'", ex.Message);
        Assert.Contains(clash == "id" ? OtherGuid.ToString() : "'rad.other'", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(_staging.HasStaged(ModuleGuid));
        Assert.DoesNotContain(Directory.EnumerateDirectories(_stagingRoot), d => Path.GetFileName(d).StartsWith(".tmp-"));
    }

    [Fact]
    public void StageFromZipForInstall_ARefusalOfTheValidatedManifest_IsThrown_AndStagesNothing()
    {
        // TASK-174: a module downloaded from a source is checked against what the source listed, on the manifest
        // staging has validated, before anything is staged.
        using var zip = BuildZip(("module.huml", ManifestText(ModuleGuid, "rad.test.staged", "1.0.0")), ("Test.dll", FixtureDll));
        ModuleManifest? seen = null;

        var ex = Assert.Throws<InvalidOperationException>(() => _staging.StageFromZipForInstall(zip,
            Array.Empty<ModuleRecordState>(), _modulesDir, refuse: manifest => { seen = manifest; return "listed as another"; }));

        Assert.Equal("listed as another", ex.Message);
        Assert.Equal("rad.test.staged", seen?.Id);
        Assert.Empty(Directory.EnumerateDirectories(_stagingRoot));
    }

    [Fact]
    public void StageFromZipForInstall_NotAModule_IsRefused_AndStagesNothing()
    {
        using var zip = BuildZip(("readme.txt", "no module here"));

        var ex = Assert.Throws<InvalidOperationException>(() =>
            _staging.StageFromZipForInstall(zip, Array.Empty<ModuleRecordState>(), _modulesDir));

        Assert.Contains("module.huml is missing", ex.Message);
        Assert.Empty(Directory.EnumerateDirectories(_stagingRoot));
    }

    [Fact]
    public void Reconcile_AFreshInstallWhoseFolderHoldsAnotherModule_IsQuarantined_AndThatModuleIsUntouched()
    {
        // The folder appeared after the install was staged (TASK-168): the staged module must not replace it.
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.0.0");
        _staging.StageFromZipForInstall(zip, Array.Empty<ModuleRecordState>(), _modulesDir);
        WriteModuleContent(Path.Combine(_modulesDir, "rad.test.staged"), OtherGuid, "rad.other", "2.0.0", marker: "other");

        var result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.Quarantined, result.Outcome);
        Assert.Contains("'rad.other'", result.Message);
        Assert.Equal("other", File.ReadAllText(Path.Combine(_modulesDir, "rad.test.staged", "marker.txt")));
    }

    [Fact]
    public void Reconcile_AFreshInstallWhoseFolderIsNotAModule_IsQuarantined_AndTheFolderIsUntouched()
    {
        // A folder with no module.huml appeared since staging: it is not a module to repair, so it is never the backup
        // that the commit deletes.
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.0.0");
        _staging.StageFromZipForInstall(zip, Array.Empty<ModuleRecordState>(), _modulesDir);
        var folder = Path.Combine(_modulesDir, "rad.test.staged");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "notes.txt"), "mine");

        var result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.Quarantined, result.Outcome);
        Assert.Equal("mine", File.ReadAllText(Path.Combine(folder, "notes.txt")));
    }

    [Fact]
    public void StageFromZipForInstall_TheSameIdStagedUnderAnotherGuid_IsRefused_AndStagesNothing()
    {
        using (var first = BuildValidModuleZip(OtherGuid, "rad.test.staged", "1.0.0"))
            _staging.StageFromZipForInstall(first, Array.Empty<ModuleRecordState>(), _modulesDir);
        using var second = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.0.0");

        var ex = Assert.Throws<InvalidOperationException>(() =>
            _staging.StageFromZipForInstall(second, Array.Empty<ModuleRecordState>(), _modulesDir));

        Assert.Contains(OtherGuid.ToString("D"), ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(_staging.HasStaged(ModuleGuid));
        Assert.True(_staging.HasStaged(OtherGuid));
    }

    [Fact]
    public void StageFromZipForInstall_WhileAnotherSameYearRevitHoldsTheLock_ThrowsAndStagesNothing()
    {
        var staging = new UpdateStaging(_stagingRoot, RunningYear, InstalledCore) { LockWait = TimeSpan.FromMilliseconds(100) };
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.0.0");

        using (new OtherInstanceLock(_stagingRoot))
            Assert.Throws<StagingBusyException>(() =>
                staging.StageFromZipForInstall(zip, Array.Empty<ModuleRecordState>(), _modulesDir));

        Assert.False(staging.HasStaged(ModuleGuid));
    }

    [Fact]
    public void Reconcile_AFreshInstallWhoseFolderHasNoReadableManifest_ReplacesIt()
    {
        // A module whose module.huml broke can be reinstalled (TASK-159's note points at Install from file).
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.0.0", marker: "repaired");
        _staging.StageFromZip(ModuleGuid, zip);
        var broken = Path.Combine(_modulesDir, "rad.test.staged");
        Directory.CreateDirectory(broken);
        File.WriteAllText(Path.Combine(broken, "module.huml"), "not huml at all {{{");

        var result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.Applied, result.Outcome);
        Assert.Equal("repaired", File.ReadAllText(Path.Combine(broken, "marker.txt")));
    }

    // TASK-265: the folder an in-session update meant (RememberInstalledFolder) is used when no folder shows the GUID,
    // but only for a folder of the modules directory whose module.huml does not read: the module it was, broken since.
    [Fact]
    public void Reconcile_TheRememberedFolder_OfAModuleWhoseManifestBroke_IsWhereTheUpdateLands()
    {
        var handCopied = Path.Combine(_modulesDir, "HandCopied");
        Directory.CreateDirectory(handCopied);
        File.WriteAllText(Path.Combine(handCopied, "module.huml"), "not huml at all {{{");
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0", marker: "repaired");
        _staging.StageFromZip(ModuleGuid, zip);
        _staging.RememberInstalledFolder(ModuleGuid, handCopied);

        var result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.Applied, result.Outcome);
        Assert.Equal("repaired", File.ReadAllText(Path.Combine(handCopied, "marker.txt")));
        Assert.False(Directory.Exists(Path.Combine(_modulesDir, "rad.test.staged")));
        Assert.Empty(Directory.EnumerateFiles(_stagingRoot, "*.target"));
    }

    [Theory]
    [InlineData("another module")]
    [InlineData("no manifest")]
    [InlineData("outside")]
    [InlineData("nested")]
    [InlineData("missing")]
    [InlineData("transient")]
    public void Reconcile_ARememberedFolderThatIsNotTheBrokenModule_IsNotUsed(string what)
    {
        var remembered = what switch
        {
            "outside" => Path.Combine(_tempRoot, "Elsewhere"),
            "nested" => Path.Combine(_modulesDir, "Outer", "Inner"),
            "transient" => Path.Combine(_modulesDir, ".radkit-incoming-1"),
            _ => Path.Combine(_modulesDir, "Remembered"),
        };
        if (what != "missing")
            Directory.CreateDirectory(remembered);
        if (what == "another module")
            WriteModuleContent(remembered, OtherGuid, "rad.test.other", "1.0.0", marker: "other");
        else if (what is "outside" or "nested" or "transient")
            File.WriteAllText(Path.Combine(remembered, "module.huml"), "not huml at all {{{");
        // A transient folder is the reconcile's own to sweep (TASK-284): only the install's place is asserted for it.
        var before = Directory.Exists(remembered) && what != "transient" ? Snapshot(remembered) : null;
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        _staging.StageFromZip(ModuleGuid, zip);
        _staging.RememberInstalledFolder(ModuleGuid, remembered);

        var result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.Applied, result.Outcome);
        Assert.Equal("new", File.ReadAllText(Path.Combine(_modulesDir, "rad.test.staged", "marker.txt")));
        if (before is not null)
            Assert.Equal(before, Snapshot(remembered));
        Assert.Empty(Directory.EnumerateFiles(_stagingRoot, "*.target"));
    }

    // Review I1: an apply skipped because the folder is in use keeps its staged copy for the next start, and so its
    // remembered folder: else the retry finds no GUID and installs beside the broken module after all.
    [Fact]
    public void Reconcile_AnApplySkippedForAFolderInUse_KeepsTheRememberedFolder_ForTheRetry()
    {
        var handCopied = Path.Combine(_modulesDir, "HandCopied");
        Directory.CreateDirectory(handCopied);
        File.WriteAllText(Path.Combine(handCopied, "module.huml"), "not huml at all {{{");
        var held = Path.Combine(handCopied, "held.txt");
        File.WriteAllText(held, "open in another program");
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0", marker: "repaired");
        _staging.StageFromZip(ModuleGuid, zip);
        _staging.RememberInstalledFolder(ModuleGuid, handCopied);

        using (new FileStream(held, FileMode.Open, FileAccess.Read, FileShare.None))
            Assert.Equal(StagedUpdateOutcome.Skipped, Assert.Single(_staging.Reconcile(_modulesDir)).Outcome);
        Assert.Single(Directory.EnumerateFiles(_stagingRoot, "*.target"));

        Assert.Equal(StagedUpdateOutcome.Applied, Assert.Single(_staging.Reconcile(_modulesDir)).Outcome);
        Assert.Equal("repaired", File.ReadAllText(Path.Combine(handCopied, "marker.txt")));
        Assert.Equal(new[] { handCopied }, Directory.EnumerateDirectories(_modulesDir));
    }

    [Fact]
    public void ARememberedFolder_GoesWithItsStagedUpdate_WhenItIsDiscarded_OrOutlivesIt()
    {
        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0");
        _staging.StageFromZip(ModuleGuid, zip);
        _staging.RememberInstalledFolder(ModuleGuid, Path.Combine(_modulesDir, "Somewhere"));
        _staging.DiscardStaged(ModuleGuid);
        Assert.Empty(Directory.EnumerateFiles(_stagingRoot, "*.target"));

        // One that outlived its update (no staged copy left): the next start removes it.
        _staging.RememberInstalledFolder(OtherGuid, Path.Combine(_modulesDir, "Elsewhere"));
        _staging.Reconcile(_modulesDir);
        Assert.Empty(Directory.EnumerateFiles(_stagingRoot, "*.target"));
    }

    // TASK-370: an update applied in session leaves nothing staged, so its record goes when it commits, not at the next
    // start (an in-session smoke leg counted the file the run left behind).
    [Fact]
    public void ARememberedFolder_GoesWhenItsInSessionApplyCommits()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        using (var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0", marker: "new"))
            _staging.StageFromZip(ModuleGuid, zip);
        _staging.RememberInstalledFolder(ModuleGuid, target);
        _staging.RememberInstalledFolder(OtherGuid, Path.Combine(_modulesDir, "Elsewhere")); // another update's: kept

        _staging.BeginApplyStagedNow(ModuleGuid, target, out _)!.Commit();

        Assert.Equal([OtherGuid.ToString("D") + ".target"],
            Directory.EnumerateFiles(_stagingRoot, "*.target").Select(Path.GetFileName));
    }

    [Fact]
    public void Reconcile_ExistingModule_ReplacesContentInPlace()
    {
        // The installed directory name deliberately differs from the id — matching is by GUID.
        var installedDir = Path.Combine(_modulesDir, "SomeFolderName");
        WriteModuleContent(installedDir, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        File.WriteAllText(Path.Combine(installedDir, "old-only.txt"), "stale");

        using var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        _staging.StageFromZip(ModuleGuid, zip);

        var results = _staging.Reconcile(_modulesDir);

        var result = Assert.Single(results);
        Assert.Equal(StagedUpdateOutcome.Applied, result.Outcome);
        Assert.Equal("new", File.ReadAllText(Path.Combine(installedDir, "marker.txt")));
        Assert.False(File.Exists(Path.Combine(installedDir, "old-only.txt"))); // full replace, not overlay
        Assert.False(_staging.HasStaged(ModuleGuid));
    }

    [Fact]
    public void Reconcile_AppliedUpdate_IsPending_BackupAndJournalKeptUntilCommitted()
    {
        // TASK-162 AC#2: the reconciler no longer commits at swap-done. Core commits once the module is
        // Active and OnRevitStartup has returned, or rolls back.
        var installedDir = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(installedDir, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");

        var result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.Applied, result.Outcome);
        var pending = Assert.IsType<UpdateStaging.ApplyTransaction>(result.Pending);
        Assert.Equal("1.0.0", pending.FromVersion);
        Assert.Equal("1.1.0", pending.ToVersion);
        Assert.True(File.Exists(JournalPath));
        Assert.Single(Directory.EnumerateDirectories(_stagingRoot, "*.backup-*"));

        pending.Commit();

        Assert.False(File.Exists(JournalPath));
        Assert.Empty(Directory.EnumerateDirectories(_stagingRoot, "*.backup-*"));
        Assert.Equal("new", File.ReadAllText(Path.Combine(installedDir, "marker.txt")));
    }

    [Fact]
    public void Reconcile_QuarantinedOrRecovered_ResultsCarryNoPendingTransaction()
    {
        Directory.CreateDirectory(StagedDir);
        File.WriteAllText(Path.Combine(StagedDir, "module.huml"), "not huml at all {{{");

        var result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.Null(result.Pending);
    }

    [Fact]
    public void Reconcile_NothingStaged_ReturnsEmpty()
    {
        Assert.Empty(_staging.Reconcile(_modulesDir));
    }

    // ---------------------------------------------------------------- reconcile: quarantine

    [Fact]
    public void Reconcile_InvalidStagedManifest_QuarantinesWithoutTouchingInstalled()
    {
        var installedDir = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(installedDir, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");

        // Hand-craft a staged dir that bypasses StageFromZip validation (simulates corruption).
        Directory.CreateDirectory(StagedDir);
        File.WriteAllText(Path.Combine(StagedDir, "module.huml"), "not huml at all {{{");

        var results = _staging.Reconcile(_modulesDir);

        var result = Assert.Single(results);
        Assert.Equal(StagedUpdateOutcome.Quarantined, result.Outcome);
        Assert.False(_staging.HasStaged(ModuleGuid));
        Assert.Single(Directory.EnumerateDirectories(Path.Combine(_stagingRoot, "quarantine")));
        Assert.Equal("old", File.ReadAllText(Path.Combine(installedDir, "marker.txt"))); // untouched
    }

    [Fact]
    public void Reconcile_StagedDirNameMismatchesManifestGuid_Quarantines()
    {
        var otherGuid = Guid.Parse("BBBBBBBB-BBBB-BBBB-BBBB-BBBBBBBBBBBB");
        WriteModuleContent(StagedDir, otherGuid, "rad.test.staged", "1.1.0", marker: "new");

        var results = _staging.Reconcile(_modulesDir);

        var result = Assert.Single(results);
        Assert.Equal(StagedUpdateOutcome.Quarantined, result.Outcome);
        Assert.False(Directory.Exists(Path.Combine(_modulesDir, "rad.test.staged")));
    }

    // ---------------------------------------------------------------- reconcile: journal recovery

    [Fact]
    public void Reconcile_JournalSwapDone_LegacyJournal_KeepsTheNewVersion()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        var backup = Path.Combine(_stagingRoot, ModuleGuid.ToString("N") + ".backup-1");
        WriteModuleContent(backup, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteJournal(target, backup, StagedDir, "begin", "backup-done", "swap-done");

        var results = _staging.Reconcile(_modulesDir);

        var result = Assert.Single(results);
        Assert.Equal(StagedUpdateOutcome.Applied, result.Outcome);
        Assert.Contains("'rad.test.staged'", result.Message);
        Assert.Equal("new", File.ReadAllText(Path.Combine(target, "marker.txt")));
        Assert.False(Directory.Exists(backup));
        Assert.False(File.Exists(JournalPath));
    }

    [Fact]
    public void Reconcile_JournalSwapDone_NeverConfirmed_RollsBackToThePreviousVersion_NoDataLoss()
    {
        // TASK-162 AC#5: Revit stopped between the swap and the module's confirmation. The new version
        // may be what stopped it, so the previous version is restored and the new one kept in quarantine.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        WriteModuleContent(BackupPath, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteJournal(target, BackupPath, StagedDir, hadPrevious: true, "begin", "backup-done", "swap-done");

        var result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.RolledBack, result.Outcome);
        Assert.Null(result.Pending);
        Assert.Equal("old", File.ReadAllText(Path.Combine(target, "marker.txt")));
        Assert.Equal("new", QuarantinedMarker());
        Assert.False(Directory.Exists(BackupPath));
        Assert.False(File.Exists(JournalPath));
    }

    [Fact]
    public void Reconcile_TornStepLine_IsIgnored_RecoveryUsesTheLastWholeStep()
    {
        // A crash while appending "step=rolling-back" leaves a partial line. Read as "begin", it kept the
        // unconfirmed new version and deleted the only copy of the previous one.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        WriteModuleContent(BackupPath, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteJournal(target, BackupPath, StagedDir, hadPrevious: true, "begin", "backup-done", "swap-done", "rolling-b");

        var result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.RolledBack, result.Outcome);
        Assert.Equal("old", File.ReadAllText(Path.Combine(target, "marker.txt")));
        Assert.Equal("new", QuarantinedMarker());
    }

    [Fact]
    public void Reconcile_JournalBegin_StagedConsumed_TheSwapHappened_RollsBack()
    {
        // The renames reached the disk but the step lines did not (a power cut): the staged content is gone,
        // so the swap ran. The target is the unconfirmed new version; the backup is the only previous one.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        WriteModuleContent(BackupPath, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteJournal(target, BackupPath, StagedDir, hadPrevious: true, "begin");

        var result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.RolledBack, result.Outcome);
        Assert.Equal("old", File.ReadAllText(Path.Combine(target, "marker.txt")));
        Assert.Equal("new", QuarantinedMarker());
    }

    [Fact]
    public void Reconcile_InstalledFileLocked_TheApplyFails_TheInstalledModuleIsWhole()
    {
        // A sharing lock is not a volume boundary: falling back to copy + delete removed the installed
        // module's files up to the locked one before failing.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        var locked = Path.Combine(target, "zz-locked.txt");
        File.WriteAllText(locked, "open in another program");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");

        StagedUpdateResult result;
        using (new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read))
            result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.NotEqual(StagedUpdateOutcome.Applied, result.Outcome);
        Assert.Equal("old", File.ReadAllText(Path.Combine(target, "marker.txt")));
        Assert.True(File.Exists(Path.Combine(target, "module.huml")));
        Assert.True(File.Exists(Path.Combine(target, "Test.dll")));
        Assert.True(Directory.Exists(StagedDir)); // still staged: the next start tries again
    }

    [Fact]
    public void CheckStaged_AnEarlierApplyIsNotFinished_RejectsBeforeTheUnload()
    {
        // Predictable, so it belongs in the pre-check that runs before the installed module is unloaded.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        WriteJournal(target, BackupPath, StagedDir, hadPrevious: true, "begin", "backup-done", "swap-done");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.2.0", marker: "newer");

        Assert.False(_staging.CheckStaged(ModuleGuid, out var problem));
        Assert.Contains("restart Revit", problem);
    }

    [Fact]
    public void BeginApplyStagedNow_AnEarlierApplyIsNotFinished_Refuses_TouchesNothing()
    {
        // Begin would overwrite the journal that records where the earlier backup is.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        WriteModuleContent(BackupPath, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteJournal(target, BackupPath, StagedDir, hadPrevious: true, "begin", "backup-done", "swap-done");
        var journalBefore = File.ReadAllText(JournalPath);
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.2.0", marker: "newer");

        var transaction = _staging.BeginApplyStagedNow(ModuleGuid, target, out var failure);

        Assert.Null(transaction);
        Assert.Contains("restart Revit", failure);
        Assert.Equal(journalBefore, File.ReadAllText(JournalPath));
        Assert.True(Directory.Exists(StagedDir));
        Assert.Equal("new", File.ReadAllText(Path.Combine(target, "marker.txt")));
    }

    [Fact]
    public void Reconcile_JournalSwapDone_NeverConfirmed_FreshInstall_QuarantinesTheNewModule()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        WriteJournal(target, BackupPath, StagedDir, hadPrevious: false, "begin", "backup-done", "swap-done");

        var result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.RolledBack, result.Outcome);
        Assert.False(Directory.Exists(target));
        Assert.Equal("new", QuarantinedMarker());
    }

    [Fact]
    public void Reconcile_JournalBackupDone_StagedPresent_RestoresThenReappliesAsPending()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        var backup = Path.Combine(_stagingRoot, ModuleGuid.ToString("N") + ".backup-1");
        WriteModuleContent(backup, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        WriteJournal(target, backup, StagedDir, "begin", "backup-done");

        var results = _staging.Reconcile(_modulesDir);

        // The interrupted swap is undone (previous version back in place), then the still-staged update
        // is applied again through a fresh transaction, pending like any other: one result, not two.
        var result = Assert.Single(results);
        Assert.Equal(StagedUpdateOutcome.Applied, result.Outcome);
        Assert.Equal("new", File.ReadAllText(Path.Combine(target, "marker.txt")));
        Assert.False(Directory.Exists(backup));
        Assert.False(_staging.HasStaged(ModuleGuid));
        Assert.Equal("1.0.0", result.Pending!.FromVersion);
        Assert.True(File.Exists(JournalPath)); // the re-apply's journal, kept until Core commits

        result.Pending.Rollback("test");
        Assert.Equal("old", File.ReadAllText(Path.Combine(target, "marker.txt")));
    }

    [Fact]
    public void Reconcile_RecoveryCannotFinish_TheStagedUpdateWaits_AndTheBackupRecordSurvives()
    {
        // A new apply would overwrite the journal that says where the previous version's backup is.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        Directory.CreateDirectory(target);
        var locked = Path.Combine(target, "half-written.txt");
        File.WriteAllText(locked, "partial");
        WriteModuleContent(BackupPath, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        WriteJournal(target, BackupPath, StagedDir, hadPrevious: true, "begin", "backup-done");

        using (new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.None)) // the undo cannot delete it
        {
            var result = Assert.Single(_staging.Reconcile(_modulesDir));
            Assert.Equal(StagedUpdateOutcome.Skipped, result.Outcome);
        }

        Assert.True(File.Exists(JournalPath));
        Assert.Contains("backup=" + BackupPath, File.ReadAllText(JournalPath));
        Assert.Equal("old", File.ReadAllText(Path.Combine(BackupPath, "marker.txt")));
        Assert.True(_staging.HasStaged(ModuleGuid));
    }

    [Fact]
    public void Reconcile_JournalBackupDone_PartialTargetIsReplacedNotMerged()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        Directory.CreateDirectory(target);
        File.WriteAllText(Path.Combine(target, "half-written.txt"), "partial"); // crashed mid-copy
        var backup = Path.Combine(_stagingRoot, ModuleGuid.ToString("N") + ".backup-1");
        WriteModuleContent(backup, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        WriteJournal(target, backup, StagedDir, "begin", "backup-done");

        _staging.Reconcile(_modulesDir);

        Assert.Equal("new", File.ReadAllText(Path.Combine(target, "marker.txt")));
        Assert.False(File.Exists(Path.Combine(target, "half-written.txt"))); // never half-written
    }

    [Fact]
    public void Reconcile_JournalBackupDone_StagedAndTargetGone_RollsBackFromBackup()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        var backup = Path.Combine(_stagingRoot, ModuleGuid.ToString("N") + ".backup-1");
        WriteModuleContent(backup, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteJournal(target, backup, StagedDir, "begin", "backup-done");

        var results = _staging.Reconcile(_modulesDir);

        var result = Assert.Single(results);
        Assert.Equal(StagedUpdateOutcome.RolledBack, result.Outcome);
        Assert.Equal("old", File.ReadAllText(Path.Combine(target, "marker.txt"))); // previous version restored
        Assert.False(Directory.Exists(backup));
        Assert.False(File.Exists(JournalPath));
    }

    [Fact]
    public void Reconcile_JournalBegin_TargetIntact_RetriesApplyFromStaged()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        var backup = Path.Combine(_stagingRoot, ModuleGuid.ToString("N") + ".backup-1");
        Directory.CreateDirectory(backup); // partial backup copy from the crash
        File.WriteAllText(Path.Combine(backup, "half.txt"), "partial");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        WriteJournal(target, backup, StagedDir, "begin");

        var results = _staging.Reconcile(_modulesDir);

        // The begin-state journal is discarded (partial backup deleted) and the still-staged
        // update re-enters the normal apply loop in the same pass.
        var result = Assert.Single(results);
        Assert.Equal(StagedUpdateOutcome.Applied, result.Outcome);
        Assert.Equal("new", File.ReadAllText(Path.Combine(target, "marker.txt")));
        Assert.False(_staging.HasStaged(ModuleGuid));
        Assert.NotNull(result.Pending);
    }

    [Fact]
    public void Reconcile_JournalBegin_TargetGoneButBackupComplete_RestoresThenReapplies()
    {
        // Rename-to-backup completed but the step line never got written.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        var backup = Path.Combine(_stagingRoot, ModuleGuid.ToString("N") + ".backup-1");
        WriteModuleContent(backup, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        WriteJournal(target, backup, StagedDir, "begin");

        var results = _staging.Reconcile(_modulesDir);

        var result = Assert.Single(results);
        Assert.Equal(StagedUpdateOutcome.Applied, result.Outcome);
        Assert.Equal("new", File.ReadAllText(Path.Combine(target, "marker.txt")));
        Assert.Equal("1.0.0", result.Pending!.FromVersion);
        Assert.True(File.Exists(JournalPath));
    }

    [Fact]
    public void Reconcile_JournalBackupDone_UndoAlreadyRestoredThePrevious_KeepsIt()
    {
        // An earlier start's undo moved the backup back, then Revit stopped before the journal was
        // deleted. The target IS the previous version and the only copy of it: it must never be deleted.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        WriteJournal(target, BackupPath, StagedDir, hadPrevious: true, "begin", "backup-done");

        var result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.Applied, result.Outcome); // the re-apply, over the kept previous version
        Assert.Equal("1.0.0", result.Pending!.FromVersion);
        Assert.False(Directory.Exists(QuarantineRoot));
        result.Pending.Rollback("test");
        Assert.Equal("old", File.ReadAllText(Path.Combine(target, "marker.txt")));
    }

    [Fact]
    public void Reconcile_JournalBackupDone_HalfWrittenTarget_IsQuarantinedNotDeleted()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        Directory.CreateDirectory(target);
        File.WriteAllText(Path.Combine(target, "marker.txt"), "half");
        WriteModuleContent(BackupPath, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        WriteJournal(target, BackupPath, StagedDir, hadPrevious: true, "begin", "backup-done");

        var result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.Applied, result.Outcome);
        Assert.Equal("half", QuarantinedMarker());
    }

    [Fact]
    public void Reconcile_MalformedJournal_IsDeletedWithoutThrowing()
    {
        Directory.CreateDirectory(_stagingRoot);
        File.WriteAllText(JournalPath, "garbage");

        var results = _staging.Reconcile(_modulesDir);

        Assert.Empty(results);
        Assert.False(File.Exists(JournalPath));
    }

    // ---------------------------------------------------------------- in-session apply (TASK-094)

    [Fact]
    public void BeginApplyStagedNow_SwapsAndCommitDropsBackup()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        using (var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0", marker: "new"))
            _staging.StageFromZip(ModuleGuid, zip);

        var apply = _staging.BeginApplyStagedNow(ModuleGuid, target, out var failure);

        Assert.NotNull(apply);
        Assert.Equal(string.Empty, failure);
        Assert.Equal("new", File.ReadAllText(Path.Combine(target, "marker.txt"))); // swapped in
        Assert.Single(Directory.EnumerateDirectories(_stagingRoot, "*.backup-*")); // previous version kept

        apply!.Commit();

        Assert.Empty(Directory.EnumerateDirectories(_stagingRoot, "*.backup-*"));
        Assert.False(File.Exists(JournalPath));
        Assert.False(_staging.HasStaged(ModuleGuid));
    }

    [Fact]
    public void BeginApplyStagedNow_RevitStopsBeforeCommit_TheNextStartRestoresThePreviousVersion()
    {
        // TASK-178 AC#3: a crash between the in-session swap and Commit (the new version's OnLoad or OnRevitStartup,
        // say) leaves the journal at swap-done; the next start's reconcile restores the previous version, never keeps
        // the unconfirmed one.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        using (var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0", marker: "new"))
            _staging.StageFromZip(ModuleGuid, zip);
        Assert.NotNull(_staging.BeginApplyStagedNow(ModuleGuid, target, out _)); // ...and Revit stops: no Commit

        var nextStart = new UpdateStaging(_stagingRoot, RunningYear, InstalledCore);
        var result = Assert.Single(nextStart.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.RolledBack, result.Outcome);
        Assert.Contains("before the update was confirmed", result.Message);
        Assert.Equal("old", File.ReadAllText(Path.Combine(target, "marker.txt")));
        Assert.False(File.Exists(JournalPath));
        Assert.Empty(Directory.EnumerateDirectories(_stagingRoot, "*.backup-*"));
    }

    [Fact]
    public void BeginApplyStagedNow_RollbackRestoresPreviousVersion()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        using (var zip = BuildValidModuleZip(ModuleGuid, "rad.test.staged", "1.1.0", marker: "new"))
            _staging.StageFromZip(ModuleGuid, zip);

        var apply = _staging.BeginApplyStagedNow(ModuleGuid, target, out _);
        var result = apply!.Rollback("OnLoad threw"); // simulates: the updated module failed to load

        Assert.Equal(StagedUpdateOutcome.RolledBack, result.Outcome);
        Assert.Contains("OnLoad threw", result.Message);
        Assert.Equal("old", File.ReadAllText(Path.Combine(target, "marker.txt"))); // previous version back
        Assert.Empty(Directory.EnumerateDirectories(_stagingRoot, "*.backup-*"));
        Assert.False(File.Exists(JournalPath));
    }

    [Fact]
    public void BeginApplyStagedNow_Rollback_WithAFileOfTheNewVersionLocked_OnTheSameVolume_NeverCopiesAndDeletes()
    {
        // TASK-163 AC#3: a locked file is not a cross-volume move. Copy-then-delete would empty the new version's
        // folder up to the locked file and then fail; the rename fails whole instead, and the next start retries.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        var apply = _staging.BeginApplyStagedNow(ModuleGuid, target, out _)!;
        var filesBefore = Directory.GetFiles(target).Length;

        StagedUpdateResult result;
        using (new FileStream(Path.Combine(target, "marker.txt"), FileMode.Open, FileAccess.Read, FileShare.None))
            result = apply.Rollback("OnLoad threw");

        Assert.Equal(StagedUpdateOutcome.Skipped, result.Outcome); // not finished: the journal stays
        Assert.True(File.Exists(JournalPath));
        Assert.Equal(filesBefore, Directory.GetFiles(target).Length); // nothing deleted from the source
        Assert.False(Directory.Exists(QuarantineRoot) && Directory.EnumerateFiles(QuarantineRoot, "*", SearchOption.AllDirectories).Any());
    }

    // ---------------------------------------------------------------- TASK-163: an in-session swap that threw

    [Fact]
    public void RecoverInterruptedApply_NoJournal_NothingMoved()
    {
        Assert.Equal(InterruptedApplyRecovery.NothingMoved, _staging.RecoverInterruptedApply(ModuleGuid, out var message));
        Assert.Equal(string.Empty, message);
    }

    [Fact]
    public void RecoverInterruptedApply_StagedContentKept_RestoresThePrevious_AndTheUpdateStaysStaged()
    {
        // The move into place failed: the installed version is in the backup, the staged copy untouched.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(BackupPath, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        WriteJournal(target, BackupPath, StagedDir, hadPrevious: true, "begin", "backup-done");

        Assert.Equal(InterruptedApplyRecovery.Restored, _staging.RecoverInterruptedApply(ModuleGuid, out _));
        Assert.Equal("old", File.ReadAllText(Path.Combine(target, "marker.txt")));
        Assert.True(_staging.HasStaged(ModuleGuid));
        Assert.False(File.Exists(JournalPath));
    }

    [Fact]
    public void RecoverInterruptedApply_StagedContentConsumed_RollsBack_AndQuarantinesTheNewContent()
    {
        // The swap moved the staged copy into place, then its swap-done line could not be written (TASK-163 I1): there
        // is no staged update left to promise for the next start.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(BackupPath, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        WriteJournal(target, BackupPath, StagedDir, hadPrevious: true,
            "begin", "backup-done");

        Assert.Equal(InterruptedApplyRecovery.RolledBack, _staging.RecoverInterruptedApply(ModuleGuid, out var message));
        Assert.Contains("rolled back", message);
        Assert.Equal("old", File.ReadAllText(Path.Combine(target, "marker.txt")));
        Assert.Equal("new", QuarantinedMarker());
        Assert.False(_staging.HasStaged(ModuleGuid));
    }

    [Fact]
    public void RecoverInterruptedApply_BackupMissing_IsNotRolledBack_NeverRestored()
    {
        // The backup vanished outside RAD·kit: recovery keeps what is installed and drops the journal. That is no
        // restore, so the loader must not report one, nor run what may be the unconfirmed version.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        WriteJournal(target, BackupPath, StagedDir, hadPrevious: true, "begin", "backup-done");

        Assert.Equal(InterruptedApplyRecovery.NotRolledBack, _staging.RecoverInterruptedApply(ModuleGuid, out var message));
        Assert.Contains("backup", message);
        Assert.False(File.Exists(JournalPath));
    }

    [Fact]
    public void RecoverInterruptedApply_CannotFinish_KeepsTheJournal_AndSaysWhy()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(BackupPath, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        WriteJournal(target, BackupPath, StagedDir, hadPrevious: true,
            "begin", "backup-done");

        InterruptedApplyRecovery recovery;
        string message;
        using (new FileStream(Path.Combine(target, "marker.txt"), FileMode.Open, FileAccess.Read, FileShare.None))
            recovery = _staging.RecoverInterruptedApply(ModuleGuid, out message);

        Assert.Equal(InterruptedApplyRecovery.NotFinished, recovery);
        Assert.NotEmpty(message);
        Assert.True(File.Exists(JournalPath));
    }

    // ---------------------------------------------------------------- TASK-162: one apply transaction

    [Fact]
    public void BeginApplyStagedNow_Rollback_QuarantinesTheFailedVersion_NeverDeletesIt()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");

        _staging.BeginApplyStagedNow(ModuleGuid, target, out _)!.Rollback("OnLoad threw");

        Assert.Equal("new", QuarantinedMarker()); // the evidence is kept for inspection
    }

    [Fact]
    public void BeginApplyStagedNow_CarriesTheModuleAndBothVersions()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");

        var apply = _staging.BeginApplyStagedNow(ModuleGuid, target, out _)!;

        Assert.Equal("rad.test.staged", apply.ModuleId);
        Assert.Equal("1.0.0", apply.FromVersion);
        Assert.Equal("1.1.0", apply.ToVersion);
    }

    [Fact]
    public void BeginApplyStagedNow_FreshInstall_RollbackQuarantinesTheNewModule_AndLeavesNoTarget()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");

        var apply = _staging.BeginApplyStagedNow(ModuleGuid, target, out _)!;
        Assert.Null(apply.FromVersion);
        var result = apply.Rollback("OnLoad threw");

        Assert.Equal(StagedUpdateOutcome.RolledBack, result.Outcome);
        Assert.False(Directory.Exists(target));
        Assert.Equal("new", QuarantinedMarker());
        Assert.False(File.Exists(JournalPath));
    }

    [Fact]
    public void BeginApplyStagedNow_Commit_ReportsApplied()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");

        var result = _staging.BeginApplyStagedNow(ModuleGuid, target, out _)!.Commit();

        Assert.Equal(StagedUpdateOutcome.Applied, result.Outcome);
        Assert.Equal("new", File.ReadAllText(Path.Combine(target, "marker.txt")));
    }

    [Fact]
    public void Reconcile_JournalCommitted_PartialBackup_FinishesTheCommit_KeepsTheNewVersion()
    {
        // Crashed while deleting the backup: "committed" is written first, so a half-deleted backup is
        // never mistaken for a restorable previous version.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        Directory.CreateDirectory(BackupPath);
        File.WriteAllText(Path.Combine(BackupPath, "half-deleted.txt"), "partial");
        WriteJournal(target, BackupPath, StagedDir, hadPrevious: true, "begin", "backup-done", "swap-done", "committed");

        var result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.Applied, result.Outcome);
        Assert.Contains("'rad.test.staged'", result.Message);
        Assert.Equal("new", File.ReadAllText(Path.Combine(target, "marker.txt")));
        Assert.False(Directory.Exists(BackupPath));
        Assert.False(File.Exists(JournalPath));
    }

    [Fact]
    public void Reconcile_JournalRollingBack_NewStillInPlace_QuarantinesItAndRestoresThePrevious()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        WriteModuleContent(BackupPath, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteJournal(target, BackupPath, StagedDir, hadPrevious: true, "begin", "backup-done", "swap-done", "rolling-back");

        var result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.RolledBack, result.Outcome);
        Assert.Equal("old", File.ReadAllText(Path.Combine(target, "marker.txt")));
        Assert.Equal("new", QuarantinedMarker());
        Assert.False(Directory.Exists(BackupPath));
        Assert.False(File.Exists(JournalPath));
    }

    [Fact]
    public void Reconcile_JournalNewQuarantined_TargetGone_RestoresThePrevious()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(BackupPath, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteJournal(target, BackupPath, StagedDir, hadPrevious: true,
            "begin", "backup-done", "swap-done", "rolling-back", "new-quarantined");

        var result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.RolledBack, result.Outcome);
        Assert.Equal("old", File.ReadAllText(Path.Combine(target, "marker.txt")));
        Assert.False(Directory.Exists(BackupPath));
        Assert.False(File.Exists(JournalPath));
    }

    [Fact]
    public void Reconcile_JournalNewQuarantined_TargetAlreadyRestored_KeepsIt_AndDropsTheLeftoverBackup()
    {
        // Crashed after the restore's atomic rename, while a cross-volume move was deleting the backup:
        // the target IS the previous version; the half-deleted backup must never be moved over it.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        Directory.CreateDirectory(BackupPath);
        File.WriteAllText(Path.Combine(BackupPath, "half-deleted.txt"), "partial");
        WriteJournal(target, BackupPath, StagedDir, hadPrevious: true,
            "begin", "backup-done", "swap-done", "rolling-back", "new-quarantined");

        var result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.RolledBack, result.Outcome);
        Assert.Equal("old", File.ReadAllText(Path.Combine(target, "marker.txt")));
        Assert.False(Directory.Exists(BackupPath));
        Assert.False(File.Exists(JournalPath));
    }

    [Fact]
    public void Reconcile_JournalRollingBack_BackupMissing_KeepsTheOnlyCopy()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        WriteJournal(target, BackupPath, StagedDir, hadPrevious: true, "begin", "backup-done", "swap-done", "rolling-back");

        var result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.Skipped, result.Outcome);
        Assert.Contains("backup is missing", result.Message);
        Assert.Equal("new", File.ReadAllText(Path.Combine(target, "marker.txt"))); // never quarantine the only copy
        Assert.False(Directory.Exists(QuarantineRoot));
        Assert.False(File.Exists(JournalPath));
    }

    [Fact]
    public void Reconcile_JournalRollingBack_FreshInstall_QuarantinesTheNewModule()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        WriteJournal(target, BackupPath, StagedDir, hadPrevious: false, "begin", "backup-done", "swap-done", "rolling-back");

        var result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.RolledBack, result.Outcome);
        Assert.False(Directory.Exists(target));
        Assert.Equal("new", QuarantinedMarker());
        Assert.False(File.Exists(JournalPath));
    }

    [Fact]
    public void BeginApplyStagedNow_NothingStaged_ReturnsNullWithMessage()
    {
        var apply = _staging.BeginApplyStagedNow(ModuleGuid, Path.Combine(_modulesDir, "x"), out var failure);

        Assert.Null(apply);
        Assert.Contains("no staged update", failure);
    }

    [Fact]
    public void BeginApplyStagedNow_InvalidStagedContent_QuarantinesAndLeavesTargetUntouched()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        Directory.CreateDirectory(StagedDir);
        File.WriteAllText(Path.Combine(StagedDir, "module.huml"), "corrupted {{{");

        var apply = _staging.BeginApplyStagedNow(ModuleGuid, target, out var failure);

        Assert.Null(apply);
        Assert.Contains("quarantined", failure);
        Assert.False(_staging.HasStaged(ModuleGuid));
        Assert.Equal("old", File.ReadAllText(Path.Combine(target, "marker.txt")));
    }

    // ---------------------------------------------------------------- reconcile: sweeping

    [Fact]
    public void Reconcile_SweepsTmpAndIncomingLeftovers()
    {
        var tmpLeftover = Path.Combine(_stagingRoot, ".tmp-deadbeef-123");
        Directory.CreateDirectory(tmpLeftover);
        var incomingLeftover = Path.Combine(_modulesDir, ".radkit-incoming-deadbeef");
        WriteModuleContent(incomingLeftover, ModuleGuid, "rad.test.staged", "1.1.0", marker: "half");

        _staging.Reconcile(_modulesDir);

        Assert.False(Directory.Exists(tmpLeftover));
        Assert.False(Directory.Exists(incomingLeftover));
    }

    // ---------------------------------------------------------------- TASK-211: a consumed cross-volume source

    // CopyIntoModulesDirectory is the cross-volume branch of the swap and the restore, called directly: the test
    // machine has one volume. A read-only file stands in for Revit dying part-way through the delete.

    [Fact]
    public void ACrossVolumeMove_WhoseDeleteStopsPartway_LeavesNoFolderUnderTheStagedName()
    {
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        var stuck = Path.Combine(StagedDir, "zz-dependency.dll");
        File.WriteAllText(stuck, "dependency");
        File.SetAttributes(stuck, FileAttributes.ReadOnly);
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        try
        {
            UpdateStaging.CopyIntoModulesDirectory(StagedDir, target, ModuleGuid);

            Assert.Equal("new", File.ReadAllText(Path.Combine(target, "marker.txt")));
            Assert.True(File.Exists(Path.Combine(target, "zz-dependency.dll")));
            Assert.False(Directory.Exists(StagedDir)); // a half-deleted folder never keeps a staged name
            Assert.False(_staging.HasStaged(ModuleGuid));
            var leftover = Assert.Single(Directory.GetDirectories(_stagingRoot, ".tmp-consumed-*"));
            Assert.True(File.Exists(Path.Combine(leftover, "zz-dependency.dll")));
        }
        finally
        {
            ClearReadOnly(_tempRoot);
        }
    }

    [Fact]
    public void ACrossVolumeMove_WhoseSourceCannotBeRenamed_Throws_AndDeletesNothingFromIt()
    {
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        var held = Path.Combine(StagedDir, "marker.txt");
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        var before = Directory.GetFiles(StagedDir, "*", SearchOption.AllDirectories).Length;

        using (new FileStream(held, FileMode.Open, FileAccess.Read, FileShare.Read)) // no delete sharing: no rename
        {
            var ex = Record.Exception(() => UpdateStaging.CopyIntoModulesDirectory(StagedDir, target, ModuleGuid));
            Assert.True(ex is IOException or UnauthorizedAccessException, ex?.ToString() ?? "no exception");
        }

        Assert.Equal(before, Directory.GetFiles(StagedDir, "*", SearchOption.AllDirectories).Length);
        Assert.Equal("new", File.ReadAllText(held));
    }

    [Fact]
    public void Reconcile_JournalBackupDone_OnlyAConsumedLeftover_RestoresThePrevious_AppliesNothing_AndSweepsIt()
    {
        // The state a crash in the consumed delete now leaves: the swap's target is the new version, the staged
        // folder is gone, and what was left of it sits under .tmp-consumed-*, never under the staged name.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(BackupPath, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        var leftover = Path.Combine(_stagingRoot, ".tmp-consumed-" + Guid.NewGuid().ToString("N"));
        WriteModuleContent(leftover, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        WriteJournal(target, BackupPath, StagedDir, hadPrevious: true, "begin", "backup-done");

        var result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.RolledBack, result.Outcome);
        Assert.Equal("old", File.ReadAllText(Path.Combine(target, "marker.txt")));
        Assert.False(Directory.Exists(leftover));
        Assert.False(_staging.HasStaged(ModuleGuid));
        Assert.False(File.Exists(JournalPath));
    }

    [Fact]
    public void ACrossVolumeRestore_ConsumesTheBackupTheSameWay()
    {
        // RollBackApply restores the backup through the same branch: its leftover must be swept, never kept as a backup.
        WriteModuleContent(BackupPath, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        var stuck = Path.Combine(BackupPath, "zz-dependency.dll");
        File.WriteAllText(stuck, "dependency");
        File.SetAttributes(stuck, FileAttributes.ReadOnly);
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        try
        {
            UpdateStaging.CopyIntoModulesDirectory(BackupPath, target, ModuleGuid);

            Assert.Equal("old", File.ReadAllText(Path.Combine(target, "marker.txt")));
            Assert.False(Directory.Exists(BackupPath));
            Assert.Single(Directory.GetDirectories(_stagingRoot, ".tmp-consumed-*"));
        }
        finally
        {
            ClearReadOnly(_tempRoot);
        }
    }

    [Fact]
    public void Reconcile_SweepsAConsumedLeftover_EvenWithReadOnlyFiles()
    {
        // A read-only file stopped the best-effort delete once; the sweep must not leave it there for ever (review M1).
        var leftover = Path.Combine(_stagingRoot, ".tmp-consumed-" + Guid.NewGuid().ToString("N"));
        WriteModuleContent(leftover, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        var stuck = Path.Combine(leftover, "zz-dependency.dll");
        File.WriteAllText(stuck, "dependency");
        File.SetAttributes(stuck, FileAttributes.ReadOnly);
        try
        {
            _staging.Reconcile(_modulesDir);

            Assert.False(Directory.Exists(leftover));
        }
        finally
        {
            if (Directory.Exists(leftover))
                ClearReadOnly(leftover);
        }
    }

    // TASK-284: the modules-folder side. A module folder copied out across volumes (Begin's backup, a quarantine) is
    // renamed to .radkit-consumed-* before it is deleted, so a partial delete never sits under a name the scan loads.

    [Fact]
    public void ConsumingAModuleFolder_WhoseDeleteStopsPartway_LeavesNothingUnderItsName_AndTheSweepRemovesIt()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        var stuck = Path.Combine(target, "zz-dependency.dll");
        File.WriteAllText(stuck, "dependency");
        File.SetAttributes(stuck, FileAttributes.ReadOnly); // the delete stops here, as a crash would
        try
        {
            UpdateStaging.ConsumeModuleFolder(target);

            Assert.False(Directory.Exists(target));
            Assert.Single(Directory.GetDirectories(_modulesDir, ".radkit-consumed-*"));

            _staging.Reconcile(_modulesDir);

            Assert.Empty(Directory.GetDirectories(_modulesDir, ".radkit-consumed-*"));
        }
        finally
        {
            ClearReadOnly(_tempRoot);
        }
    }

    [Fact]
    public void ConsumingAModuleFolder_WhoseRenameFails_Throws_AndDeletesNothing()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        var before = Directory.GetFiles(target, "*", SearchOption.AllDirectories).Length;

        using (new FileStream(Path.Combine(target, "marker.txt"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            var ex = Record.Exception(() => UpdateStaging.ConsumeModuleFolder(target));
            Assert.True(ex is IOException or UnauthorizedAccessException, ex?.ToString() ?? "no exception");
        }

        Assert.Equal(before, Directory.GetFiles(target, "*", SearchOption.AllDirectories).Length);
    }

    [Fact]
    public void ACrossVolumeQuarantine_WhoseDeleteStopsPartway_LeavesNothingUnderTheModuleName()
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        var stuck = Path.Combine(target, "zz-dependency.dll");
        File.WriteAllText(stuck, "dependency");
        File.SetAttributes(stuck, FileAttributes.ReadOnly);
        var quarantined = Path.Combine(_stagingRoot, "quarantine", ModuleGuid.ToString("N") + "-1");
        try
        {
            UpdateStaging.CopyOutOfModulesDirectory(target, quarantined);

            Assert.Equal("new", File.ReadAllText(Path.Combine(quarantined, "marker.txt")));
            Assert.False(Directory.Exists(target));
            Assert.Single(Directory.GetDirectories(_modulesDir, ".radkit-consumed-*"));
        }
        finally
        {
            ClearReadOnly(_tempRoot);
        }
    }

    [Fact]
    public void ACrossVolumeQuarantine_WhoseSourceCannotBeRenamed_Throws_KeepsTheModuleWhole_AndNoSecondCopy()
    {
        // Thrown from RollBackApply, the journal is kept for the next start's retry: a copy left in quarantine
        // each time would pile up a full module per start for as long as the file is held.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        var before = Directory.GetFiles(target, "*", SearchOption.AllDirectories).Length;
        var quarantined = Path.Combine(_stagingRoot, "quarantine", ModuleGuid.ToString("N") + "-1");

        using (new FileStream(Path.Combine(target, "marker.txt"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            var ex = Record.Exception(() => UpdateStaging.CopyOutOfModulesDirectory(target, quarantined));
            Assert.True(ex is IOException or UnauthorizedAccessException, ex?.ToString() ?? "no exception");
        }

        Assert.Equal(before, Directory.GetFiles(target, "*", SearchOption.AllDirectories).Length);
        Assert.False(Directory.Exists(quarantined));
    }

    [Fact]
    public void Reconcile_ACrossVolumeApply_WhoseInstalledFolderIsHeld_FailsAsInUse_AndChangesNothing()
    {
        // A \\?\ path has another path root, so AcrossVolumes takes the copy route on one volume: this runs
        // Begin's real cross-volume branch. The held file stops the rename after the backup copy, before anything
        // is deleted, so Begin undoes its copy as the same-volume rename's failure would.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        var held = Path.Combine(target, "zz-held.txt");
        File.WriteAllText(held, "open in another program");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        var before = Directory.GetFiles(target, "*", SearchOption.AllDirectories).Length;
        Assert.NotEqual(Path.GetPathRoot(@"\\?\" + _modulesDir), Path.GetPathRoot(_stagingRoot)); // else no branch

        StagedUpdateResult result;
        using (new FileStream(held, FileMode.Open, FileAccess.Read, FileShare.Read))
            result = Assert.Single(_staging.Reconcile(@"\\?\" + _modulesDir));

        Assert.NotEqual(StagedUpdateOutcome.Applied, result.Outcome);
        Assert.DoesNotContain("identical roots", result.Message); // the copy ran: the failure is the consume's rename
        Assert.Equal(before, Directory.GetFiles(target, "*", SearchOption.AllDirectories).Length);
        Assert.Equal("old", File.ReadAllText(Path.Combine(target, "marker.txt")));
        Assert.True(Directory.Exists(StagedDir)); // still staged: the next start tries again
        Assert.Empty(Directory.GetFiles(_stagingRoot, "*.journal"));
        Assert.Empty(Directory.GetDirectories(_stagingRoot, "*.backup-*"));
        Assert.Empty(Directory.GetDirectories(_modulesDir, ".radkit-*"));
    }

    [Fact]
    public void Reconcile_ACrossVolumeApply_WhoseInstalledFolderStopsDeletingPartway_AppliesAndLeavesOnlyAConsumedLeftover()
    {
        // Begin's real cross-volume branch (a \\?\ path, as above): the old version's delete stops at a read-only file.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        var stuck = Path.Combine(target, "zz-dependency.dll");
        File.WriteAllText(stuck, "dependency");
        File.SetAttributes(stuck, FileAttributes.ReadOnly);
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        try
        {
            var result = Assert.Single(_staging.Reconcile(@"\\?\" + _modulesDir));

            Assert.Equal(StagedUpdateOutcome.Applied, result.Outcome);
            Assert.Equal("new", File.ReadAllText(Path.Combine(target, "marker.txt")));
            Assert.Single(Directory.GetDirectories(_modulesDir, ".radkit-consumed-*"));
        }
        finally
        {
            ClearReadOnly(_tempRoot);
        }
    }

    [Fact]
    public void Reconcile_ACrossVolumeRollback_WhoseQuarantineStopsDeletingPartway_RestoresAndLeavesOnlyAConsumedLeftover()
    {
        // The first start applies across volumes and leaves the apply pending; the next start rolls it back, and the
        // quarantine of the new version (MoveDirectory's cross-volume branch) stops at a read-only file.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        var modules = @"\\?\" + _modulesDir;
        try
        {
            Assert.Equal(StagedUpdateOutcome.Applied, Assert.Single(_staging.Reconcile(modules)).Outcome);
            var stuck = Path.Combine(target, "zz-dependency.dll");
            File.WriteAllText(stuck, "dependency");
            File.SetAttributes(stuck, FileAttributes.ReadOnly);

            var result = Assert.Single(_staging.Reconcile(modules));

            Assert.Equal(StagedUpdateOutcome.RolledBack, result.Outcome);
            Assert.Equal("old", File.ReadAllText(Path.Combine(target, "marker.txt")));
            Assert.Single(Directory.GetDirectories(_modulesDir, ".radkit-consumed-*"));
            Assert.Single(Directory.GetDirectories(Path.Combine(_stagingRoot, "quarantine")));
        }
        finally
        {
            ClearReadOnly(_tempRoot);
        }
    }

    [Fact]
    public void ACrossVolumeBegin_WhoseJournalCannotBeDeleted_KeepsTheWholeBackup_AndTheNextStartRecoversWithoutLoss()
    {
        // Begin's undo after a failed rename: a journal that survives needs the whole backup, or its recovery would
        // quarantine the intact installed version and restore a partial copy (review I1). Begin is called directly:
        // Reconcile refuses a GUID whose journal already exists.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        var held = Path.Combine(target, "zz-held.txt");
        File.WriteAllText(held, "open in another program");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        var before = Directory.GetFiles(target, "*", SearchOption.AllDirectories).Length;
        File.WriteAllText(JournalPath, string.Empty);
        var manifest = new ModuleManifest { Guid = ModuleGuid, Id = "rad.test.staged", Version = "1.1.0" };

        using (new FileStream(JournalPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) // Begin writes, cannot delete
        using (new FileStream(held, FileMode.Open, FileAccess.Read, FileShare.Read))              // fails the consume's rename
        {
            Assert.Throws<ModuleFolderInUseException>(() =>
                UpdateStaging.ApplyTransaction.Begin(_stagingRoot, ModuleGuid, manifest, @"\\?\" + target, StagedDir));
        }

        Assert.True(File.Exists(JournalPath));
        var backup = Assert.Single(Directory.GetDirectories(_stagingRoot, "*.backup-*"));
        Assert.Equal(before, Directory.GetFiles(backup, "*", SearchOption.AllDirectories).Length);

        // The next start: the journal's recovery restores an identical copy, then the staged update applies.
        var result = Assert.Single(_staging.Reconcile(@"\\?\" + _modulesDir));

        Assert.Equal(StagedUpdateOutcome.Applied, result.Outcome);
        Assert.Equal("new", File.ReadAllText(Path.Combine(target, "marker.txt")));
        Assert.Equal("old", File.ReadAllText(Path.Combine(
            Assert.Single(Directory.GetDirectories(Path.Combine(_stagingRoot, "quarantine"))), "marker.txt")));
    }

    [Fact]
    public void Reconcile_ALeftoverTheSweepCannotRemove_IsNeverTheUpdatesTarget()
    {
        // It sorts before the module's folder and carries its GUID: matched by GUID, the update went into it. Its
        // manifest is the held file, as a recursive delete removes every other file it can before it throws.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        var leftover = Path.Combine(_modulesDir, ".radkit-consumed-" + Guid.NewGuid().ToString("N"));
        WriteModuleContent(leftover, ModuleGuid, "rad.test.staged", "1.0.0", marker: "leftover");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");

        StagedUpdateResult result;
        using (new FileStream(Path.Combine(leftover, "module.huml"), FileMode.Open, FileAccess.Read, FileShare.Read))
            result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.Applied, result.Outcome);
        Assert.Equal("new", File.ReadAllText(Path.Combine(target, "marker.txt")));
    }

    // TASK-212: Reconcile sweeps module backups no journal names and keeps the quarantine to the newest entries per key.

    [Fact]
    public void Reconcile_SweepsABackupNoJournalNames()
    {
        WriteModuleContent(BackupPath, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");

        _staging.Reconcile(_modulesDir);

        Assert.False(Directory.Exists(BackupPath));
    }

    [Fact]
    public void Reconcile_KeepsThePendingApplysBackup_AndSweepsAnotherModulesOrphan()
    {
        // A start-up apply stays pending (journal at swap-done) until the module starts: its backup is the rollback.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        var orphan = Path.Combine(_stagingRoot, Guid.NewGuid().ToString("N") + ".backup-1");
        WriteModuleContent(orphan, ModuleGuid, "rad.test.staged", "0.9.0", marker: "older");

        Assert.Equal(StagedUpdateOutcome.Applied, Assert.Single(_staging.Reconcile(_modulesDir)).Outcome);

        Assert.True(File.Exists(JournalPath));
        var kept = Assert.Single(Directory.GetDirectories(_stagingRoot, "*.backup-*"));
        Assert.Equal("old", File.ReadAllText(Path.Combine(kept, "marker.txt")));
    }

    [Theory]
    [InlineData("not-a-guid.backup-1")]
    [InlineData("0123456789abcdef0123456789abcdef.backup-x")]
    [InlineData("0123456789abcdef0123456789abcdef.backup-1.old")]
    public void Reconcile_LeavesAFolderThatOnlyLooksLikeABackup(string name)
    {
        var folder = Path.Combine(_stagingRoot, name);
        Directory.CreateDirectory(folder);

        _staging.Reconcile(_modulesDir);

        Assert.True(Directory.Exists(folder));
    }

    [Fact]
    public void Reconcile_KeepsTheThreeNewestQuarantineEntriesPerKey_ByTheirNumber()
    {
        var quarantine = Path.Combine(_stagingRoot, "quarantine");
        var n = ModuleGuid.ToString("N");
        foreach (var ms in new[] { 8, 9, 10, 11, 12 }) // 9 sorts after 12 as text: the prune must compare numbers
        {
            Directory.CreateDirectory(Path.Combine(quarantine, $"{n}-{ms}"));
            Directory.CreateDirectory(Path.Combine(quarantine, $"core-{ms}"));
        }
        Directory.CreateDirectory(Path.Combine(quarantine, $"{n}-later"));
        Directory.CreateDirectory(Path.Combine(quarantine, "kept by hand"));

        _staging.Reconcile(_modulesDir);

        var left = Directory.GetDirectories(quarantine).Select(Path.GetFileName).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(
            new[] { $"{n}-10", $"{n}-11", $"{n}-12", $"{n}-later", "core-10", "core-11", "core-12", "kept by hand" }
                .Order(StringComparer.Ordinal),
            left);
    }

    [Fact]
    public void Reconcile_AQuarantineEntryThatCannotBeDeleted_IsSkipped_AndTheRestArePruned()
    {
        var quarantine = Path.Combine(_stagingRoot, "quarantine");
        var n = ModuleGuid.ToString("N");
        foreach (var ms in new[] { 1, 2, 3, 4, 5 })
            WriteModuleContent(Path.Combine(quarantine, $"{n}-{ms}"), ModuleGuid, "rad.test.staged", "1.0.0", marker: "q");
        var held = Path.Combine(quarantine, $"{n}-1", "marker.txt");

        using (new FileStream(held, FileMode.Open, FileAccess.Read, FileShare.Read))
            _staging.Reconcile(_modulesDir);

        Assert.False(Directory.Exists(Path.Combine(quarantine, $"{n}-2")));
        Assert.True(File.Exists(held));
        Assert.Equal(4, Directory.GetDirectories(quarantine).Length); // the held one, and the newest three
    }

    [Fact]
    public void Reconcile_KeepsAnOlderBackupOfAModuleWhoseApplyIsPending()
    {
        // The check is per GUID: an older orphan beside a pending journal waits until that journal closes.
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteModuleContent(target, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new");
        var older = Path.Combine(_stagingRoot, ModuleGuid.ToString("N") + ".backup-1");
        WriteModuleContent(older, ModuleGuid, "rad.test.staged", "0.9.0", marker: "older");

        Assert.Equal(StagedUpdateOutcome.Applied, Assert.Single(_staging.Reconcile(_modulesDir)).Outcome);

        Assert.True(Directory.Exists(older));
        Assert.Equal(2, Directory.GetDirectories(_stagingRoot, "*.backup-*").Length);
    }

    [Fact]
    public void Reconcile_KeepsAnOrphanedBackupYoungerThanADay()
    {
        // A journal recovery could not read is deleted: its backup is the only copy of the previous version.
        var recent = Path.Combine(_stagingRoot,
            $"{ModuleGuid:N}.backup-{DateTimeOffset.UtcNow.AddHours(-1).ToUnixTimeMilliseconds()}");
        WriteModuleContent(recent, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");

        _staging.Reconcile(_modulesDir);

        Assert.True(Directory.Exists(recent));
    }

    [Fact]
    public void Reconcile_AnOrphanedBackupThatCannotBeDeleted_DoesNotFailIt()
    {
        WriteModuleContent(BackupPath, ModuleGuid, "rad.test.staged", "1.0.0", marker: "old");

        using (new FileStream(Path.Combine(BackupPath, "marker.txt"), FileMode.Open, FileAccess.Read, FileShare.Read))
            Assert.Null(Record.Exception(() => _staging.Reconcile(_modulesDir)));

        Assert.True(File.Exists(Path.Combine(BackupPath, "marker.txt")));
    }

    [Fact]
    public void Reconcile_NamesWithNonAsciiDigits_AreLeftAlone_AndDoNotFailIt()
    {
        // \d would match these, and long.Parse would throw out of Reconcile after its applies (review 1).
        var quarantine = Path.Combine(_stagingRoot, "quarantine");
        var arabicIndic = Path.Combine(quarantine, "core-\u0661\u0662\u0663");
        var fullWidthBackup = Path.Combine(_stagingRoot, $"{ModuleGuid:N}.backup-\uFF11");
        Directory.CreateDirectory(arabicIndic);
        Directory.CreateDirectory(fullWidthBackup);

        Assert.Null(Record.Exception(() => _staging.Reconcile(_modulesDir)));

        Assert.True(Directory.Exists(arabicIndic));
        Assert.True(Directory.Exists(fullWidthBackup));
    }

    [Fact]
    public void Reconcile_AnEntryItQuarantines_IsKept_AndCounts_EvenWhenTheClockIsBehindTheOldOnes()
    {
        // Older entries numbered ahead of now (a VM snapshot restored before time sync): the new one sorts last by
        // number but is this start's evidence, so it stays, and only the oldest of the earlier three goes.
        var quarantine = Path.Combine(_stagingRoot, "quarantine");
        var n = ModuleGuid.ToString("N");
        var ahead = DateTimeOffset.UtcNow.AddDays(30).ToUnixTimeMilliseconds();
        foreach (var i in new[] { 1, 2, 3 })
            Directory.CreateDirectory(Path.Combine(quarantine, $"{n}-{ahead + i}"));
        WriteModuleContent(StagedDir, ModuleGuid, "rad.test.staged", "1.1.0", marker: "new",
            extra: $"min-revit-version: {RunningYear + 1}\n");

        var result = Assert.Single(_staging.Reconcile(_modulesDir));

        Assert.Equal(StagedUpdateOutcome.Quarantined, result.Outcome);
        var left = Directory.GetDirectories(quarantine).Select(Path.GetFileName).ToArray();
        Assert.Equal(3, left.Length);
        Assert.DoesNotContain($"{n}-{ahead + 1}", left);
        Assert.Contains(left, name => name!.StartsWith(n + "-", StringComparison.Ordinal)
            && long.Parse(name[(n.Length + 1)..], System.Globalization.CultureInfo.InvariantCulture) < ahead);
    }

    private static void ClearReadOnly(string directory)
    {
        foreach (var file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
            File.SetAttributes(file, FileAttributes.Normal);
    }

    // ---------------------------------------------------------------- TASK-287: an unsettled rollback

    [Theory]
    [InlineData(new string[0], false)]
    [InlineData(new[] { "begin", "backup-done", "swap-done" }, false)] // an apply being confirmed loads the new version
    [InlineData(new[] { "begin", "backup-done", "swap-done", "committed" }, false)]
    [InlineData(new[] { "begin", "backup-done", "swap-done", "rolling-back" }, true)]
    [InlineData(new[] { "begin", "backup-done", "swap-done", "rolling-back", "new-quarantined" }, true)]
    [InlineData(new[] { "begin", "backup-done", "swap-done", "rolling-back", "new-quar" }, true)] // a torn line is no step
    public void UnsettledRollback_IsTrueOnlyForARollbackThatHasNotFinished(string[] steps, bool expected)
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteJournal(target, BackupPath, StagedDir, hadPrevious: true, steps);

        Assert.Equal(expected, UpdateStaging.UnsettledRollback(_stagingRoot, ModuleGuid));
    }

    [Fact]
    public void UnsettledRollback_NoJournal_OrNoStagingRoot_IsFalse()
    {
        Assert.False(UpdateStaging.UnsettledRollback(_stagingRoot, ModuleGuid));
        Directory.CreateDirectory(_stagingRoot);
        Assert.False(UpdateStaging.UnsettledRollback(_stagingRoot, ModuleGuid));
    }

    // ---------------------------------------------------------------- TASK-303: an apply not finished

    [Theory]
    [InlineData(new string[0], true)] // a journal is written before anything moves: no step yet is "begin"
    [InlineData(new[] { "begin" }, true)]
    [InlineData(new[] { "begin", "backup-done" }, true)]
    [InlineData(new[] { "begin", "backup-done", "swap-done" }, true)]
    [InlineData(new[] { "begin", "backup-done", "swap-done", "rolling-back" }, true)]
    [InlineData(new[] { "begin", "backup-done", "swap-done", "committed" }, false)] // only its clean-up remained
    public void PendingApply_IsTrueForEveryStepButCommitted(string[] steps, bool expected)
    {
        var target = Path.Combine(_modulesDir, "rad.test.staged");
        WriteJournal(target, BackupPath, StagedDir, hadPrevious: true, steps);

        Assert.Equal(expected, UpdateStaging.PendingApply(_stagingRoot, ModuleGuid));
    }

    [Fact]
    public void PendingApply_NoJournal_IsFalse()
    {
        Assert.False(UpdateStaging.PendingApply(_stagingRoot, ModuleGuid));
        Directory.CreateDirectory(_stagingRoot);
        Assert.False(UpdateStaging.PendingApply(_stagingRoot, ModuleGuid));
    }

    [Fact]
    public void UnsettledRollback_LeavesAMalformedJournalOnDisk()
    {
        // Recovery deletes a journal it cannot use; a module scan only reads.
        Directory.CreateDirectory(_stagingRoot);
        File.WriteAllText(JournalPath, "step=rolling-back\n");

        Assert.True(UpdateStaging.UnsettledRollback(_stagingRoot, ModuleGuid));
        Assert.True(File.Exists(JournalPath));
    }
}
