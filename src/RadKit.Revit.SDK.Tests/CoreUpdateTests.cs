using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Xml.Linq;
using RadKit.Revit.Bootstrap;
using RadKit.Revit.Core.Updates;
using RadKit.Revit.Core.Versioning;
using Xunit;
using BootstrapFloor = RadKit.Revit.Bootstrap.BootstrapFloor;
using SemVersion = RadKit.Revit.Core.Versioning.SemVersion;

namespace RadKit.Revit.SDK.Tests;

/// <summary>Pins the Core release-bundle asset naming rule (UP-06) — disjoint from module assets.</summary>
public class CoreBundleAssetNameTests
{
    [Theory]
    [InlineData("RADkit.bundle-0.9.0.zip", "0.9.0")]
    [InlineData("radkit.bundle-1.2.0-beta.1.zip", "1.2.0-beta.1")] // case-insensitive + prerelease
    [InlineData("RADkit.bundle-1.0.0-rc.1.zip", "1.0.0-rc.1")]     // a release candidate (TASK-128)
    public void TryParse_ValidNames_ExtractsVersion(string name, string version)
    {
        var ok = CoreBundleAssetName.TryParse(name, out var parsed);
        Assert.True(ok && parsed!.ToString() == version,
            $"'{name}' parsed as {(ok ? parsed!.ToString() : "nothing")}; expected {version}. " +
            UpdateAssetNameTests.FrozenFor1x);
    }

    [Fact] // TASK-128 AC#8: what release.yml publishes is a bundle every Core recognises
    public void TheReleasedBundleName_ParsesBackToTheVersionInDirectoryBuildProps()
    {
        var props = XDocument.Load(Path.Combine(TestAssets.RepoRoot, "Directory.Build.props"));
        var version = props.Descendants("Version").Select(v => v.Value.Trim()).First(v => v.Length > 0);
        var packBundle = File.ReadAllText(Path.Combine(TestAssets.RepoRoot, "tools", "pack-bundle.ps1"));
        var releaseInfo = File.ReadAllText(Path.Combine(TestAssets.RepoRoot, "tools", "ci", "Get-ReleaseInfo.ps1"));
        const string why = "the release uploads the file the guard names, and CoreBundleAssetName is how every " +
                           "installed Core finds it.";
        Assert.True(packBundle.Contains("RADkit.bundle-$version.zip", StringComparison.Ordinal),
            "tools/pack-bundle.ps1 no longer writes RADkit.bundle-{Version}.zip: " + why);
        Assert.True(releaseInfo.Contains("RADkit.bundle-$version.zip", StringComparison.Ordinal),
            "tools/ci/Get-ReleaseInfo.ps1 no longer names the asset RADkit.bundle-{Version}.zip: " + why);

        var asset = $"RADkit.bundle-{version}.zip";
        Assert.True(CoreBundleAssetName.TryParse(asset, out var parsed) && parsed!.CompareTo(SemVersion.Parse(version)) == 0,
            $"'{asset}' (Version in Directory.Build.props) does not parse back to {version} as a Core bundle.");
        Assert.Equal(version.Contains('-', StringComparison.Ordinal), parsed.IsPrerelease);
    }

    [Theory]
    [InlineData("")]
    [InlineData("RADkit.bundle-.zip")]
    [InlineData("RADkit.bundle-notaversion.zip")]
    [InlineData("RADkit.bundle-0.9.0.7z")]
    [InlineData("alpha-module-1.0.0-revit2026.zip")] // a module asset is never a core bundle
    public void TryParse_InvalidNames_ReturnsFalse(string name)
    {
        Assert.False(CoreBundleAssetName.TryParse(name, out _),
            $"'{name}' parsed as a RAD·kit bundle, but the rule rejects it. {UpdateAssetNameTests.FrozenFor1x}");
    }

    // ---------------------------------------------------------------- TASK-321: the years marker asset

    [Theory]
    [InlineData("RADkit.bundle-1.2.0-revit2025-2026-2027.years", "1.2.0", new[] { 2025, 2026, 2027 })]
    [InlineData("radkit.bundle-1.0.0-rc.1-revit2026.years", "1.0.0-rc.1", new[] { 2026 })] // a prerelease, one year
    public void TryParseYearsMarker_ValidNames_ExtractsVersionAndYears(string name, string version, int[] years)
    {
        Assert.True(CoreBundleAssetName.TryParseYearsMarker(name, out var parsed, out var parsedYears), name);
        Assert.Equal(version, parsed!.ToString());
        Assert.Equal(years, parsedYears);
    }

    [Fact]
    public void YearsMarkerName_ParsesBack()
    {
        var name = CoreBundleAssetName.YearsMarkerName(SemVersion.Parse("2.0.0-beta.2"), [2027, 2025]);

        Assert.Equal("RADkit.bundle-2.0.0-beta.2-revit2025-2027.years", name);
        Assert.True(CoreBundleAssetName.TryParseYearsMarker(name, out var version, out var years));
        Assert.Equal("2.0.0-beta.2", version!.ToString());
        Assert.Equal([2025, 2027], years);
    }

    [Theory]
    [InlineData("RADkit.bundle-1.2.0.zip")]                  // the bundle itself
    [InlineData("RADkit.bundle-1.2.0-revit.years")]          // no year
    [InlineData("RADkit.bundle-1.2.0-revit2025-26.years")]   // a year that is not four digits
    [InlineData("RADkit.bundle-1.2.0-revit2025-.years")]     // an empty year
    [InlineData("RADkit.bundle-notaversion-revit2025.years")]
    [InlineData("RADkit.bundle-1.2.0-revit2025.txt")]
    [InlineData("rad.test.mod-1.2.0-revit2026.zip")]         // a module asset
    public void TryParseYearsMarker_InvalidNames_ReturnsFalse(string name)
    {
        Assert.False(CoreBundleAssetName.TryParseYearsMarker(name, out _, out _), name);
    }

    [Fact] // older Cores must pass over it: it is neither a bundle, a module asset nor a zip they would log
    public void AYearsMarker_IsNoBundle_NoModuleAsset_AndNoUnrecognisedZip()
    {
        const string marker = "RADkit.bundle-1.2.0-revit2025-2026-2027.years";

        Assert.False(CoreBundleAssetName.TryParse(marker, out _));
        Assert.False(UpdateAssetName.TryParse(marker, out _, out _, out _));
        Assert.False(UpdateAssetName.IsUnrecognisedZip(marker));
    }

    [Fact] // the release publishes the marker pack-bundle.ps1 writes
    public void PackBundleWritesTheYearsMarker_AndTheReleaseUploadsIt()
    {
        var packBundle = File.ReadAllText(Path.Combine(TestAssets.RepoRoot, "tools", "pack-bundle.ps1"));
        var release = File.ReadAllText(Path.Combine(TestAssets.RepoRoot, ".github", "workflows", "release.yml"));

        Assert.True(packBundle.Contains("\"RADkit.bundle-$version-revit$(($RevitYears | Sort-Object) -join '-').years\"", StringComparison.Ordinal),
            "tools/pack-bundle.ps1 no longer writes RADkit.bundle-{Version}-revit{years}.years beside the bundle, the name " +
            "CoreBundleAssetName.TryParseYearsMarker reads.");
        Assert.True(release.Contains("RADkit.bundle-*-revit*.years", StringComparison.Ordinal),
            ".github/workflows/release.yml no longer uploads and publishes the years marker beside the bundle.");
    }
}

/// <summary>
/// Headless coverage for the bootstrap-side staged-core apply (UP-06, TASK-095): overlay apply,
/// backup/restore recovery, quarantine, bootstrap self-skip, and the PEReader year check —
/// exercised against the REAL built Core assembly so the RevitAPI-reference discrimination is
/// pinned for whatever year this test run compiles against.
/// </summary>
public sealed class CoreStagedUpdateTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly string _installDir;
    private readonly string _stagingRoot;
    private readonly string _stagedDir;
    private readonly List<string> _log = new();

    /// <summary>The real built Core dll — carries a genuine RevitAPI AssemblyRef.</summary>
    private static readonly string RealCoreDllPath =
        typeof(RadKit.Revit.Core.Loader.ModuleLoader).Assembly.Location;

    /// <summary>The Revit year this run was built for; the real Core dll must target it (DiscriminatesExactlyOneYear).</summary>
    private static readonly int MatchingYear =
        TestAssets.RevitYear;

    public CoreStagedUpdateTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "RadKitTests", "core-upd-" + Guid.NewGuid().ToString("N"));
        _installDir = Path.Combine(_tempRoot, "Install");
        _stagingRoot = Path.Combine(_tempRoot, "Staging");
        _stagedDir = CoreStagedUpdate.StagedCoreDirFor(_stagingRoot);
        Directory.CreateDirectory(_installDir);
    }

    public void Dispose()
    {
        try { Directory.Delete(_tempRoot, recursive: true); } catch { /* best effort */ }
    }

    private void Log(string message) => _log.Add(message);

    /// <summary>No other same-year Revit. Every test passes it (or its own stand-in): the real process scan would see
    /// the test platform's own processes, e.g. the --hangdump controller, which shares the test host's executable.</summary>
    private static int? NoOtherRevit() => null;

    private void StageValidPayload(string marker = "new")
    {
        Directory.CreateDirectory(_stagedDir);
        File.Copy(RealCoreDllPath, Path.Combine(_stagedDir, "RadKit.Revit.Core.dll"));
        File.WriteAllText(Path.Combine(_stagedDir, "Helper.dll"), marker);
    }

    [Fact]
    public void RevitApiReferenceMatchesYear_DiscriminatesExactlyOneYear()
    {
        var matching = Enumerable.Range(2000, 100)
            .Where(year => CoreStagedUpdate.RevitApiReferenceMatchesYear(RealCoreDllPath, year));

        // Exactly one year, and the one this run was built for: a stale obj would hand an R25 run a 2026 Core.
        Assert.Equal(TestAssets.RevitYear, Assert.Single(matching));
    }

    [Fact]
    public void RevitApiReferenceMatchesYear_NonPeFile_False()
    {
        var notPe = Path.Combine(_tempRoot, "junk.dll");
        File.WriteAllText(notPe, "not a PE");

        Assert.False(CoreStagedUpdate.RevitApiReferenceMatchesYear(notPe, MatchingYear));
    }

    [Fact]
    public void Apply_ValidStaged_OverlaysInstallDirAndCleansUp()
    {
        File.WriteAllText(Path.Combine(_installDir, "Helper.dll"), "old");
        File.WriteAllText(Path.Combine(_installDir, "untouched.txt"), "keep"); // overlay, not full sync
        StageValidPayload(marker: "new");

        CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit);

        Assert.Equal("new", File.ReadAllText(Path.Combine(_installDir, "Helper.dll")));
        Assert.Equal("keep", File.ReadAllText(Path.Combine(_installDir, "untouched.txt")));
        Assert.True(File.Exists(Path.Combine(_installDir, "RadKit.Revit.Core.dll")));
        Assert.False(Directory.Exists(_stagedDir));                                  // consumed
        Assert.True(Directory.Exists(Path.Combine(_stagingRoot, "core.apply")));     // kept until the start confirms (TASK-164)
        Assert.Contains(_log, l => l.Contains("applied"));
    }

    [Fact]
    public void Apply_WrongYearPayload_QuarantinesAndLeavesInstallUntouched()
    {
        File.WriteAllText(Path.Combine(_installDir, "Helper.dll"), "old");
        StageValidPayload();
        var wrongYear = MatchingYear == 2025 ? 2026 : 2025;

        CoreStagedUpdate.Apply(_installDir, _stagingRoot, wrongYear, Log, otherSameYearRevit: NoOtherRevit);

        Assert.Equal("old", File.ReadAllText(Path.Combine(_installDir, "Helper.dll")));
        Assert.False(Directory.Exists(_stagedDir));
        Assert.Single(Directory.EnumerateDirectories(Path.Combine(_stagingRoot, "quarantine")));
        Assert.Contains(_log, l => l.Contains("REJECTED") && l.Contains("existing Core"));
    }

    [Fact]
    public void Apply_CoreNeedsANewerBootstrap_QuarantinesWithTheReason()
    {
        // The real Core declares RadKit.MinBootstrapVersion 0.9.1; a 0.9.0 Bootstrap cannot host it (TASK-165 AC#4).
        File.WriteAllText(Path.Combine(_installDir, "Helper.dll"), "old");
        StageValidPayload();

        CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, bootstrapVersion: new Version(0, 9, 0, 0), otherSameYearRevit: NoOtherRevit);

        Assert.Equal("old", File.ReadAllText(Path.Combine(_installDir, "Helper.dll")));
        Assert.False(Directory.Exists(_stagedDir));
        Assert.Single(Directory.EnumerateDirectories(Path.Combine(_stagingRoot, "quarantine")));
        Assert.Contains(_log, l => l.Contains("REJECTED") && l.Contains("needs Bootstrap 0.9.1 or later") && l.Contains("0.9.0"));
    }

    [Fact]
    public void Apply_StagedCoreWithoutAnAssemblyDefinition_QuarantinesAsUnreadable()
    {
        // A module-only PE: metadata with a RevitAPI reference (so it passes the year check) but no assembly
        // row, so the floor's metadata read throws. It must be quarantined, not retried at every start.
        Directory.CreateDirectory(_stagedDir);
        var metadata = new System.Reflection.Metadata.Ecma335.MetadataBuilder();
        metadata.AddModule(0, metadata.GetOrAddString("RadKit.Revit.Core.dll"), metadata.GetOrAddGuid(Guid.NewGuid()), default, default);
        metadata.AddAssemblyReference(metadata.GetOrAddString("RevitAPI"), new Version(MatchingYear - 2000, 0, 0, 0),
            default, default, default, default);
        metadata.AddTypeDefinition(default, default, metadata.GetOrAddString("<Module>"), default,
            System.Reflection.Metadata.Ecma335.MetadataTokens.FieldDefinitionHandle(1),
            System.Reflection.Metadata.Ecma335.MetadataTokens.MethodDefinitionHandle(1));
        var pe = new System.Reflection.PortableExecutable.ManagedPEBuilder(
            new System.Reflection.PortableExecutable.PEHeaderBuilder(
                imageCharacteristics: System.Reflection.PortableExecutable.Characteristics.Dll),
            new System.Reflection.Metadata.Ecma335.MetadataRootBuilder(metadata),
            new System.Reflection.Metadata.BlobBuilder());
        var image = new System.Reflection.Metadata.BlobBuilder();
        pe.Serialize(image);
        var coreDll = Path.Combine(_stagedDir, "RadKit.Revit.Core.dll");
        File.WriteAllBytes(coreDll, image.ToArray());
        Assert.True(CoreStagedUpdate.RevitApiReferenceMatchesYear(coreDll, MatchingYear)); // reaches the floor read

        CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit);

        Assert.False(Directory.Exists(_stagedDir));
        Assert.Single(Directory.EnumerateDirectories(Path.Combine(_stagingRoot, "quarantine")));
        Assert.Contains(_log, l => l.Contains("REJECTED") && l.Contains("not a readable assembly"));
    }

    [Fact]
    public void Apply_CoreFloorMetByThisBootstrap_Applies()
    {
        StageValidPayload(marker: "new");

        CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, bootstrapVersion: new Version(0, 9, 1, 0), otherSameYearRevit: NoOtherRevit);

        Assert.Equal("new", File.ReadAllText(Path.Combine(_installDir, "Helper.dll")));
    }

    [Fact]
    public void Apply_MissingCoreDll_Quarantines()
    {
        Directory.CreateDirectory(_stagedDir);
        File.WriteAllText(Path.Combine(_stagedDir, "Helper.dll"), "new");

        CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit);

        Assert.False(Directory.Exists(_stagedDir));
        Assert.Single(Directory.EnumerateDirectories(Path.Combine(_stagingRoot, "quarantine")));
    }

    [Fact]
    public void Apply_UnknownYear_LeavesStagedForNextSession()
    {
        StageValidPayload();

        CoreStagedUpdate.Apply(_installDir, _stagingRoot, revitYear: null, Log, otherSameYearRevit: NoOtherRevit);

        Assert.True(Directory.Exists(_stagedDir)); // not consumed, not quarantined
        Assert.Contains(_log, l => l.Contains("year is unknown"));
    }

    [Fact]
    public void Apply_StagedBootstrapDll_IsSkipped()
    {
        File.WriteAllText(Path.Combine(_installDir, "RadKit.Revit.Bootstrap.dll"), "loaded-and-locked");
        StageValidPayload();
        File.WriteAllText(Path.Combine(_stagedDir, "RadKit.Revit.Bootstrap.dll"), "newer-bootstrap");

        CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit);

        Assert.Equal("loaded-and-locked", File.ReadAllText(Path.Combine(_installDir, "RadKit.Revit.Bootstrap.dll")));
        Assert.Contains(_log, l => l.Contains("cannot self-update"));
    }

    // ---- TASK-172 AC#3: never apply, recover or quarantine while another same-year Revit runs ----

    [Fact]
    public void Apply_WhileAnotherSameYearRevitRuns_DefersWithoutApplyingOrQuarantining()
    {
        File.WriteAllText(Path.Combine(_installDir, "Helper.dll"), "old");
        StageValidPayload(marker: "new");

        CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: () => 4242);

        AssertDeferred(expectedLogFragment: "pid 4242");
    }

    [Fact]
    public void Apply_WhileAnotherInstanceHoldsTheStagingLock_Defers()
    {
        // Held through Core's copy of StagingLock: the Bootstrap's linked copy must compute the same name.
        File.WriteAllText(Path.Combine(_installDir, "Helper.dll"), "old");
        StageValidPayload(marker: "new");

        using (new OtherInstanceLock(_stagingRoot))
            CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: () => null);

        AssertDeferred(expectedLogFragment: "applying or confirming updates");
    }

    [Fact]
    public void Apply_DeferredByAnotherSameYearRevit_ShowsThatACoreUpdateIsWaiting_AndWhatToClose()
    {
        // TASK-241: a user who keeps two Revits open must be told why the update never arrives, in the Output window.
        StageValidPayload(marker: "new");

        CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: () => 4242);

        var shown = Assert.Single(RadKit.Revit.Core.Updates.BootstrapStatus.Claim(_stagingRoot));
        Assert.False(shown.IsWarning);
        Assert.Equal($"A RAD·kit Core update is waiting: another Revit {MatchingYear} is running (pid 4242). " +
                     $"Close every other Revit {MatchingYear}, then restart Revit to install it.", shown.Text);
    }

    [Fact]
    public void Apply_DeferredByTheStagingLock_ShowsThatACoreUpdateIsWaiting()
    {
        StageValidPayload(marker: "new");

        using (new OtherInstanceLock(_stagingRoot))
            CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: () => null);

        var shown = Assert.Single(RadKit.Revit.Core.Updates.BootstrapStatus.Claim(_stagingRoot));
        Assert.StartsWith($"A RAD·kit Core update is waiting: another Revit {MatchingYear} is applying or confirming updates.",
            shown.Text);
    }

    [Fact]
    public void Apply_WithNothingStaged_ShowsNothing_EvenWhileAnotherSameYearRevitRuns()
    {
        // TASK-241 AC#2: no staged Core and no interrupted apply, so there is nothing to wait for and nothing to say.
        CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: () => 4242);

        Assert.Empty(RadKit.Revit.Core.Updates.BootstrapStatus.Claim(_stagingRoot));
    }

    [Fact]
    public void Apply_WhenAnotherBootstrapFinishesWithinTheWait_AppliesTheStagedCore()
    {
        // Another Bootstrap mid-apply holds the lock for about a second. Deferring at once would let this start load
        // the Core it is half-way through copying (Pass 1, I3): wait it out, then apply.
        File.WriteAllText(Path.Combine(_installDir, "Helper.dll"), "old");
        StageValidPayload(marker: "new");
        var other = new OtherInstanceLock(_stagingRoot);
        using var release = new Timer(_ => other.Dispose(), null, 300, Timeout.Infinite);

        CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: () => null);
        other.Dispose();

        Assert.Equal("new", File.ReadAllText(Path.Combine(_installDir, "Helper.dll")));
    }

    [Fact]
    public void Apply_WhileTheInstalledCoreIsInUse_Defers()
    {
        // The FileShare.None pre-flight: another process has the installed Core open (Revit maps the loaded DLL).
        File.WriteAllText(Path.Combine(_installDir, "Helper.dll"), "old");
        File.Copy(RealCoreDllPath, Path.Combine(_installDir, "RadKit.Revit.Core.dll"));
        StageValidPayload(marker: "new");

        using (File.Open(Path.Combine(_installDir, "RadKit.Revit.Core.dll"), FileMode.Open, FileAccess.Read, FileShare.Read))
            CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: () => null);

        AssertDeferred(expectedLogFragment: "in use");
    }

    [Fact]
    public void Apply_AnInterruptedApply_IsNotRecoveredWhileAnotherSameYearRevitRuns()
    {
        // Restoring the backup now would overwrite the Core the other Revit has loaded.
        File.WriteAllText(Path.Combine(_installDir, "Helper.dll"), "half-new");
        var applyDir = Path.Combine(_stagingRoot, "core.apply");
        Directory.CreateDirectory(Path.Combine(applyDir, "backup"));
        File.WriteAllText(Path.Combine(applyDir, "backup", "Helper.dll"), "old");
        File.WriteAllLines(Path.Combine(applyDir, "journal.txt"), new[] { "step=begin", "step=backup-done" });

        CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: () => 4242);

        Assert.Equal("half-new", File.ReadAllText(Path.Combine(_installDir, "Helper.dll")));
        Assert.True(File.Exists(Path.Combine(applyDir, "journal.txt")));
        Assert.Contains(_log, l => l.Contains("pid 4242"));
        // Nothing is staged, so no update is waiting: the deferral is logged, never shown (Pass 1, I-3).
        Assert.Empty(RadKit.Revit.Core.Updates.BootstrapStatus.Claim(_stagingRoot));
    }

    [Fact]
    public void OtherWithExecutable_FindsAnotherProcessOfTheSameExecutable_SkippingItselfAndUnreadableOnes()
    {
        const string revit = @"C:\Program Files\Autodesk\Revit 2026\Revit.exe";
        (int, Func<string?>) Candidate(int id, string? exe) => (id, () => exe);
        (int, Func<string?>) Unreadable(int id) => (id, () => throw new System.ComponentModel.Win32Exception(5));

        Assert.Null(CoreStagedUpdate.OtherWithExecutable(10, revit, [Candidate(10, revit)]));
        Assert.Null(CoreStagedUpdate.OtherWithExecutable(10, revit,
            [Candidate(10, revit), Candidate(11, @"C:\Program Files\Autodesk\Revit 2025\Revit.exe"), Unreadable(12), Candidate(13, null)]));
        Assert.Equal(14, CoreStagedUpdate.OtherWithExecutable(10, revit,
            [Unreadable(12), Candidate(14, revit.ToUpperInvariant()), Candidate(15, revit)]));
    }

    [Fact]
    public void OtherRevitWithThisExecutable_ScansThisMachine_WithoutThrowing()
    {
        // The test host is not Revit; under --hangdump its controller shares the executable, so either answer is
        // right here. What matters is that the real scan runs to the end.
        var other = CoreStagedUpdate.OtherRevitWithThisExecutable();

        Assert.True(other is null || other != Environment.ProcessId);
    }

    [Fact]
    public void Apply_NothingStaged_DoesNotLookForOtherInstances()
    {
        // The fast path: an ordinary start, with nothing to apply, pays for no lock and no process scan.
        CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log,
            otherSameYearRevit: () => throw new InvalidOperationException("must not be asked"));

        Assert.Empty(_log);
    }

    private void AssertDeferred(string expectedLogFragment)
    {
        Assert.Equal("old", File.ReadAllText(Path.Combine(_installDir, "Helper.dll")));
        Assert.True(File.Exists(Path.Combine(_stagedDir, "RadKit.Revit.Core.dll")), "the staged Core waits for the next start");
        Assert.False(Directory.Exists(Path.Combine(_stagingRoot, "quarantine")), "nothing is quarantined");
        Assert.False(Directory.Exists(Path.Combine(_stagingRoot, "core.apply")));
        Assert.Contains(_log, l => l.Contains(expectedLogFragment));
    }

    [Fact]
    public void Apply_InterruptedAtBackupDone_RestoresPreviousVersion()
    {
        // Simulate a crash mid-overlay: journal says backup-done, install dir holds a MIX.
        File.WriteAllText(Path.Combine(_installDir, "Helper.dll"), "half-new");
        var applyDir = Path.Combine(_stagingRoot, "core.apply");
        Directory.CreateDirectory(Path.Combine(applyDir, "backup"));
        File.WriteAllText(Path.Combine(applyDir, "backup", "Helper.dll"), "old");
        File.WriteAllLines(Path.Combine(applyDir, "journal.txt"), new[] { "step=begin", "step=backup-done" });
        StageValidPayload(); // the payload that was being applied

        CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit);

        Assert.Equal("old", File.ReadAllText(Path.Combine(_installDir, "Helper.dll"))); // previous version back
        Assert.False(Directory.Exists(applyDir));
        Assert.False(Directory.Exists(_stagedDir)); // quarantined for inspection
        Assert.Single(Directory.EnumerateDirectories(Path.Combine(_stagingRoot, "quarantine")));
    }

    // ------------------------------------------------------------------ TASK-117: the owned-file manifest

    private const string Manifest = "RadKit.deployed-files.txt";

    private void InstalledManifest(params string[] names) => File.WriteAllLines(Path.Combine(_installDir, Manifest), names);

    private void StagedManifest(params string[] names) => File.WriteAllLines(Path.Combine(_stagedDir, Manifest), names);

    private void Installed(string name, string content = "old") => File.WriteAllText(Path.Combine(_installDir, name), content);

    private bool InstalledExists(string name) => File.Exists(Path.Combine(_installDir, name));

    private string[] JournalLines() => File.ReadAllLines(Path.Combine(_stagingRoot, "core.apply", "journal.txt"));

    [Fact]
    public void Apply_AFileThePreviousCoreOwnedAndTheNewOneDrops_IsDeleted_BackedUp_AndJournalled()
    {
        Installed("Dropped.dll");
        Installed("Helper.dll");
        InstalledManifest("RadKit.Revit.Core.dll", "Helper.dll", "Dropped.dll");
        StageValidPayload();
        StagedManifest("RadKit.Revit.Core.dll", "Helper.dll");

        Assert.True(CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit));

        Assert.False(InstalledExists("Dropped.dll"));
        Assert.Equal("old", File.ReadAllText(Path.Combine(_stagingRoot, "core.apply", "backup", "Dropped.dll")));
        Assert.Equal(new[] { "step=begin", $"applied={RadKit.Revit.Core.Versioning.CoreVersionInfo.Current}",
            $"bootstrap={CoreStagedUpdate.Identity}", "delete=Dropped.dll", "step=backup-done", "step=copy-done" }, JournalLines());
        Assert.Equal(new[] { "RadKit.Revit.Core.dll", "Helper.dll" }, File.ReadAllLines(Path.Combine(_installDir, Manifest)));
        Assert.Contains(_log, l => l.Contains("Dropped.dll") && l.Contains("removed", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Apply_NeverDeletesAnUnlistedFile_TheBootstrap_TheAddinManifest_OrAFileThePayloadCarries()
    {
        // Addins\{year} is shared with other add-ins: a file RAD·kit never listed is not RAD·kit's to delete.
        Installed("OtherVendor.dll");
        Installed("RadKit.Revit.Bootstrap.dll");
        Installed("RadKit.addin");
        Installed("Helper.dll");
        InstalledManifest("RadKit.Revit.Bootstrap.dll", "RadKit.addin", "Helper.dll", "RadKit.deployed-files.txt");
        StageValidPayload(marker: "new"); // carries Helper.dll, which its manifest forgets to list
        StagedManifest("RadKit.Revit.Core.dll");

        Assert.True(CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit));

        Assert.True(InstalledExists("OtherVendor.dll"));
        Assert.True(InstalledExists("RadKit.Revit.Bootstrap.dll"));
        Assert.True(InstalledExists("RadKit.addin"));
        Assert.Equal("new", File.ReadAllText(Path.Combine(_installDir, "Helper.dll")));
        Assert.True(InstalledExists(Manifest));
        Assert.DoesNotContain(JournalLines(), l => l.StartsWith("delete=", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(false, true)] // a dev deploy from before TASK-112, or a hand install: no previous manifest
    [InlineData(true, false)] // a payload from a Core built before TASK-117: no new manifest, so nothing is known dropped
    public void Apply_WithoutBothManifests_DeletesNothing(bool previous, bool staged)
    {
        Installed("Dropped.dll");
        if (previous)
            InstalledManifest("RadKit.Revit.Core.dll", "Dropped.dll");
        StageValidPayload();
        if (staged)
            StagedManifest("RadKit.Revit.Core.dll", "Helper.dll");

        Assert.True(CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit));

        Assert.True(InstalledExists("Dropped.dll"));
    }

    [Fact]
    public void Apply_IgnoresManifestEntriesThatAreNotBareFileNames()
    {
        // The manifest is data the install directory holds: an entry may only ever name a file directly in it.
        var outside = Path.Combine(_tempRoot, "Outside.dll");
        File.WriteAllText(outside, "not RAD·kit's");
        Directory.CreateDirectory(Path.Combine(_installDir, "sub"));
        Installed(Path.Combine("sub", "Nested.dll"));
        InstalledManifest(@"..\Outside.dll", outside, @"sub\Nested.dll", "sub/Nested.dll", "", "   ", "RadKit.Revit.Core.dll");
        StageValidPayload();
        StagedManifest("RadKit.Revit.Core.dll");

        Assert.True(CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit));

        Assert.True(File.Exists(outside));
        Assert.True(InstalledExists(Path.Combine("sub", "Nested.dll")));
        Assert.DoesNotContain(JournalLines(), l => l.StartsWith("delete=", StringComparison.Ordinal));
    }

    [Fact]
    public void Apply_NeverDeletesThroughAWindowsPathAlias()
    {
        // Pass 1, I-1: Windows resolves "RadKit.addin." and "RadKit.addin ." to RadKit.addin, so a string filter alone
        // let a damaged list delete the file Revit loads RAD·kit by. Only a listed name that is a real entry counts.
        Installed("RadKit.addin");
        Installed("Wpf.Ui.dll");
        Installed("Other.addin");
        InstalledManifest("RadKit.addin.", "RadKit.addin .", "Wpf.Ui.dll.", "Other.addin", "RadKit.Revit.Core.dll");
        StageValidPayload();
        StagedManifest("RadKit.Revit.Core.dll", "Helper.dll");

        Assert.True(CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit));

        Assert.True(InstalledExists("RadKit.addin"));
        Assert.True(InstalledExists("Wpf.Ui.dll"));
        Assert.True(InstalledExists("Other.addin")); // never any .addin: one in a shared Addins folder is another add-in's entry
        Assert.DoesNotContain(JournalLines(), l => l.StartsWith("delete=", StringComparison.Ordinal));
    }

    [Fact]
    public void Apply_MatchesListedNamesWithoutRegardToCase()
    {
        Installed("Dropped.dll");
        Installed("Helper.dll");
        InstalledManifest("dropped.DLL", "HELPER.dll");
        StageValidPayload();
        StagedManifest("RadKit.Revit.Core.dll", "helper.DLL");

        Assert.True(CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit));

        Assert.False(InstalledExists("Dropped.dll"));
        Assert.True(InstalledExists("Helper.dll"));
    }

    [Fact]
    public void Apply_ListsOnlyWhatThePayloadCarried_SoADamagedListCannotLicenseALaterDelete()
    {
        // Pass 1, M-3: the installed list is the next update's "previous" list. A name the payload never placed (here
        // another add-in's file) must not be on it, or the update after would delete that file.
        Installed("OtherVendor.dll");
        InstalledManifest("RadKit.Revit.Core.dll");
        StageValidPayload();
        StagedManifest("RadKit.Revit.Core.dll", "Helper.dll", "OtherVendor.dll", "sub\\Nested.dll");

        Assert.True(CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit));

        Assert.Equal(new[] { "RadKit.Revit.Core.dll", "Helper.dll" }, File.ReadAllLines(Path.Combine(_installDir, Manifest)));
        Assert.True(InstalledExists("OtherVendor.dll"));
    }

    [Fact]
    public void Apply_InterruptedAtBackupDone_RestoresADeletedFile()
    {
        // A crash after the delete, before copy-done: the deleted file is in the backup, as an overwritten one is.
        var applyDir = Path.Combine(_stagingRoot, "core.apply");
        Directory.CreateDirectory(Path.Combine(applyDir, "backup"));
        File.WriteAllText(Path.Combine(applyDir, "backup", "Dropped.dll"), "old");
        File.WriteAllLines(Path.Combine(applyDir, "journal.txt"), new[] { "step=begin", "delete=Dropped.dll", "step=backup-done" });
        StageValidPayload();

        CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit);

        Assert.Equal("old", File.ReadAllText(Path.Combine(_installDir, "Dropped.dll")));
        Assert.False(Directory.Exists(applyDir));
    }

    [Theory]
    [InlineData(false)] // Revit ended before the start was confirmed: the journal ends at copy-done
    [InlineData(true)]  // the new Core failed to start: start-failed
    public void Apply_ANewCoreThatDidNotStart_IsRolledBack_WithItsDeletedFilesRestored(bool startFailed)
    {
        Installed("Dropped.dll");
        InstalledManifest("RadKit.Revit.Core.dll", "Dropped.dll");
        StageValidPayload();
        StagedManifest("RadKit.Revit.Core.dll", "Helper.dll");
        Assert.True(CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit));
        Assert.False(InstalledExists("Dropped.dll"));

        if (startFailed)
            CoreStagedUpdate.ConfirmStart(_stagingRoot, started: false, Log);
        CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit);

        Assert.Equal("old", File.ReadAllText(Path.Combine(_installDir, "Dropped.dll")));
        Assert.Equal(new[] { "RadKit.Revit.Core.dll", "Dropped.dll" }, File.ReadAllLines(Path.Combine(_installDir, Manifest)));
    }

    [Fact]
    public void Apply_AFileThatCannotBeDeletedNow_StaysListed_SoTheNextUpdateRetriesIt()
    {
        // A scanner holding a file the new Core no longer needs is no reason to refuse the update.
        Installed("Held.dll");
        InstalledManifest("RadKit.Revit.Core.dll", "Held.dll");
        StageValidPayload();
        StagedManifest("RadKit.Revit.Core.dll", "Helper.dll");

        bool applied;
        using (File.Open(Path.Combine(_installDir, "Held.dll"), FileMode.Open, FileAccess.Read, FileShare.Read))
            applied = CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit);

        Assert.True(applied);
        Assert.True(InstalledExists("Held.dll"));
        Assert.Equal("new", File.ReadAllText(Path.Combine(_installDir, "Helper.dll")));
        Assert.Equal(new[] { "RadKit.Revit.Core.dll", "Helper.dll", "Held.dll" }, File.ReadAllLines(Path.Combine(_installDir, Manifest)));
        Assert.Contains(_log, l => l.Contains("Held.dll") && l.Contains("next update"));
    }

    // ------------------------------------------------------------------ TASK-255: Core's record around the real Bootstrap

    [Theory]
    [InlineData(false)] // the new Core did not start: the next start restores the previous one, and the version failed
    [InlineData(true)]  // it started: the record clears at the next start
    public void CoreUpdateHistory_AroundTheBootstrapsApplyConfirmAndRestore(bool started)
    {
        var running = SemVersion.Parse("0.0.1");
        StageValidPayload();
        var staged = CoreUpdateStager.ReadStagedVersion(_stagingRoot)!;
        CoreUpdateHistory.RecordStaged(_stagingRoot, staged);

        // The start that applies it: the new Core runs, and settles, before the Bootstrap confirms or journals the failure.
        Assert.True(CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit));
        Assert.Null(CoreUpdateHistory.Settle(_stagingRoot, staged));
        CoreStagedUpdate.ConfirmStart(_stagingRoot, started, Log);

        // The next start: the Bootstrap restores (or keeps) before Core loads, then that Core settles.
        CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit);
        var failed = CoreUpdateHistory.Settle(_stagingRoot, started ? staged : running);

        Assert.Equal(started ? null : staged, failed);
        Assert.False(File.Exists(Path.Combine(_stagingRoot, CoreUpdateHistory.StagedFileName)));
        Assert.Equal(started ? 0 : 1, CoreUpdateHistory.ReadFailed(_stagingRoot, running).Count);
    }

    // ------------------------------------------------------------------ TASK-164 AC#3: the backup outlives the start

    /// <summary>The state a start leaves when the new Core was copied in but its start never confirmed (Revit ended during
    /// it) or was journalled as failed: the install holds the new files, the backup the old ones.</summary>
    private string AppliedButNotConfirmed(params string[] extraSteps)
    {
        File.WriteAllText(Path.Combine(_installDir, "Helper.dll"), "new");
        var applyDir = Path.Combine(_stagingRoot, "core.apply");
        Directory.CreateDirectory(Path.Combine(applyDir, "backup"));
        File.WriteAllText(Path.Combine(applyDir, "backup", "Helper.dll"), "old");
        File.WriteAllLines(Path.Combine(applyDir, "journal.txt"),
            new[] { "step=begin", "step=backup-done", "step=copy-done" }.Concat(extraSteps));
        return applyDir;
    }

    [Theory]
    [InlineData(false)] // Revit ended before Core's OnStartup returned
    [InlineData(true)]  // Core failed to load, or its OnStartup did not succeed
    public void Apply_AfterACoreUpdateWhoseStartWasNotConfirmed_RestoresThePreviousCoreBeforeCoreLoads(bool startFailed)
    {
        // Before TASK-164 a copy-done journal kept the new Core: a Core that could not start stayed installed.
        var applyDir = startFailed ? AppliedButNotConfirmed("step=start-failed") : AppliedButNotConfirmed();

        var applied = CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit);

        Assert.False(applied);
        Assert.Equal("old", File.ReadAllText(Path.Combine(_installDir, "Helper.dll")));
        Assert.False(Directory.Exists(applyDir));
        Assert.Contains(_log, l => l.Contains("did not start") && l.Contains("previous Core restored"));
        var shown = Assert.Single(RadKit.Revit.Core.Updates.BootstrapStatus.Claim(_stagingRoot));
        Assert.True(shown.IsWarning);
        Assert.Equal("The updated RAD·kit Core did not start, so the previous Core was restored.", shown.Text);
    }

    /// <summary>
    /// The state an apply of Core <paramref name="applied"/> over <paramref name="backupCore"/> leaves (TASK-262), its
    /// journal ending at <paramref name="steps"/>, when the install now holds <paramref name="installedCore"/>: the version
    /// the apply left, or a reinstall since. Helper.dll is "installed" in the install folder and "old" in the backup. A null
    /// <paramref name="applied"/> or <paramref name="writer"/> leaves its line out, as a journal written before TASK-262.
    /// </summary>
    private string AppliedAs(string? applied, string? installedCore, string backupCore, string[] steps, string? writer = null)
    {
        var applyDir = Path.Combine(_stagingRoot, "core.apply");
        Directory.CreateDirectory(Path.Combine(applyDir, "backup"));
        FakeCoreAssembly.Write(Path.Combine(_installDir, "RadKit.Revit.Core.dll"), installedCore, MatchingYear);
        FakeCoreAssembly.Write(Path.Combine(applyDir, "backup", "RadKit.Revit.Core.dll"), backupCore, MatchingYear);
        File.WriteAllText(Path.Combine(_installDir, "Helper.dll"), "installed");
        File.WriteAllText(Path.Combine(applyDir, "backup", "Helper.dll"), "old");
        File.WriteAllLines(Path.Combine(applyDir, "journal.txt"), new[] { "step=begin" }
            .Concat(applied is null ? [] : ["applied=" + applied])
            .Concat(writer is null ? [] : ["bootstrap=" + writer])
            .Concat(steps.Select(step => "step=" + step)));
        return applyDir;
    }

    private static readonly string[] Unconfirmed = ["backup-done", "copy-done"];
    private static readonly string[] StartFailed = ["backup-done", "copy-done", "start-failed"];
    private static readonly string[] MidOverlay = ["backup-done"];

    private bool ApplyAtStart() => CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit);

    private void AssertKept(string applyDir, string keptVersion)
    {
        Assert.Equal("installed", File.ReadAllText(Path.Combine(_installDir, "Helper.dll")));
        Assert.False(Directory.Exists(applyDir));
        Assert.Contains(_log, l => l.Contains("reinstalled since"));
        // The status a failed load left unclaimed ("… was installed, replacing …") is followed by the one that is true now.
        var shown = RadKit.Revit.Core.Updates.BootstrapStatus.Claim(_stagingRoot);
        Assert.DoesNotContain(shown, s => s.IsWarning);
        Assert.Contains($"Core {keptVersion} was kept", shown[^1].Text);
    }

    [Theory]
    [InlineData("3.0.0", false)] // a newer Core installed by hand; the update's start was never confirmed
    [InlineData("3.0.0", true)]  // ... or it failed to start
    [InlineData("1.5.0", true)]  // an older one
    [InlineData("1.0.0", true)]  // the version the update replaced
    public void Apply_ACoreReinstalledByHandAfterAnUnconfirmedUpdate_IsKept_AndTheUpdatesBackupDiscarded(string installed, bool startFailed)
    {
        RadKit.Revit.Core.Updates.BootstrapStatus.Append(_stagingRoot, warning: false, "RAD·kit Core 2.0.0 was installed, replacing 1.0.0.");
        var applyDir = AppliedAs("2.0.0", installed, backupCore: "1.0.0", startFailed ? StartFailed : Unconfirmed);

        Assert.False(ApplyAtStart());

        AssertKept(applyDir, installed);
    }

    [Fact]
    public void Apply_TheSameVersionReinstalledByHand_IsKept_BecauseTheBootstrapWasReplaced()
    {
        // The documented repair after a failed update is to reinstall the latest bundle: usually the version that failed.
        var applyDir = AppliedAs("2.0.0", installedCore: "2.0.0", backupCore: "1.0.0", StartFailed, writer: Guid.NewGuid().ToString("N"));

        Assert.False(ApplyAtStart());

        AssertKept(applyDir, "2.0.0");
    }

    [Fact]
    public void Apply_AReinstallSinceAnUnconfirmedUpdate_QuarantinesAPayloadItsDeleteLeft_RatherThanApplyingItAgain()
    {
        // The staged copy of the Core that failed would otherwise be applied over an older Core installed by hand.
        var applyDir = AppliedAs("2.0.0", installedCore: "0.0.2", backupCore: "0.0.1", StartFailed);
        StageValidPayload(marker: "new");

        Assert.False(ApplyAtStart());

        Assert.Equal("installed", File.ReadAllText(Path.Combine(_installDir, "Helper.dll")));
        Assert.False(Directory.Exists(_stagedDir));
        Assert.True(Directory.Exists(Path.Combine(_stagingRoot, "quarantine")));
        Assert.False(Directory.Exists(applyDir));
    }

    [Fact]
    public void Apply_AReinstallAfterACrashMidOverlay_IsKept()
    {
        var applyDir = AppliedAs("2.0.0", installedCore: "3.0.0", backupCore: "1.0.0", MidOverlay);

        Assert.False(ApplyAtStart());

        AssertKept(applyDir, "3.0.0");
    }

    [Theory]
    [InlineData("2.0.0")] // the overlay had copied the new Core
    [InlineData("1.0.0")] // it had not
    public void Apply_ACrashMidOverlay_WithACoreTheApplyCouldHaveLeft_IsRestored(string installed)
    {
        AppliedAs("2.0.0", installed, backupCore: "1.0.0", MidOverlay);

        ApplyAtStart();

        Assert.Equal("old", File.ReadAllText(Path.Combine(_installDir, "Helper.dll")));
    }

    [Theory]
    // The Core the update applied, read by the Bootstrap that wrote the journal (a real apply's journal:
    // Apply_ANewCoreThatDidNotStart_IsRolledBack_WithItsDeletedFilesRestored).
    [InlineData("2.0.0", "2.0.0", true, "RAD·kit Core 2.0.0 did not start, so 1.0.0 was restored.")]
    // Build metadata is no other version.
    [InlineData("2.0.0-rc.1", "2.0.0-rc.1+abc1234", true, "RAD·kit Core 2.0.0-rc.1 did not start, so 1.0.0 was restored.")]
    // A journal from before TASK-262: no proof of a reinstall.
    [InlineData(null, "2.0.0", false, "RAD·kit Core 2.0.0 did not start, so 1.0.0 was restored.")]
    // An installed Core that cannot be read.
    [InlineData("2.0.0", null, true, "The updated RAD·kit Core did not start, so the previous Core was restored.")]
    public void Apply_NoProofOfAReinstall_RestoresTheBackup(string? applied, string? installed, bool thisBootstrapWrote, string expected)
    {
        AppliedAs(applied, installed, backupCore: "1.0.0", StartFailed, writer: thisBootstrapWrote ? CoreStagedUpdate.Identity : null);

        ApplyAtStart();

        Assert.Equal("old", File.ReadAllText(Path.Combine(_installDir, "Helper.dll")));
        var shown = Assert.Single(RadKit.Revit.Core.Updates.BootstrapStatus.Claim(_stagingRoot));
        Assert.True(shown.IsWarning);
        Assert.Equal(expected, shown.Text);
    }

    [Fact]
    public void Apply_TheJournalThisBootstrapWrote_ReadAfterAHandInstall_KeepsIt()
    {
        // Writer to reader: a real apply's journal, then a Core of another version installed over the unconfirmed update.
        FakeCoreAssembly.Write(Path.Combine(_installDir, "RadKit.Revit.Core.dll"), "0.0.1", MatchingYear);
        StageValidPayload();
        Assert.True(ApplyAtStart());
        CoreStagedUpdate.ConfirmStart(_stagingRoot, started: false, Log);
        FakeCoreAssembly.Write(Path.Combine(_installDir, "RadKit.Revit.Core.dll"), "50.0.0", MatchingYear);
        File.WriteAllText(Path.Combine(_installDir, "Helper.dll"), "installed");

        Assert.False(ApplyAtStart());

        AssertKept(Path.Combine(_stagingRoot, "core.apply"), "50.0.0");
    }

    [Fact]
    public void AFailedStartWhosePayloadWasLeftStaged_IsRestored_AndThePayloadQuarantined_NotAppliedAgain()
    {
        // Pass 1, I-1: the staged folder's delete after copy-done failed (antivirus holding a fresh DLL). Applying it
        // again would fail the same way at every start.
        AppliedButNotConfirmed("step=start-failed");
        StageValidPayload(marker: "new");

        var applied = CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit);

        Assert.False(applied);
        Assert.Equal("old", File.ReadAllText(Path.Combine(_installDir, "Helper.dll")));
        Assert.False(Directory.Exists(_stagedDir));
        Assert.True(Directory.Exists(Path.Combine(_stagingRoot, "quarantine")));
        var shown = Assert.Single(RadKit.Revit.Core.Updates.BootstrapStatus.Claim(_stagingRoot)); // one event, one line
        Assert.Contains("did not start", shown.Text);
    }

    [Fact]
    public void AJournalThatCannotBeReadNow_LeavesTheApplyFolderAndItsBackup_ForTheNextStart()
    {
        // Pass 1, I-2: read as "begin", a transient lock (antivirus, the indexer) discarded the only way back.
        var applyDir = AppliedButNotConfirmed("step=start-failed");

        bool applied;
        using (File.Open(Path.Combine(applyDir, "journal.txt"), FileMode.Open, FileAccess.Read, FileShare.None))
            applied = CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit);

        Assert.False(applied);
        Assert.Equal("old", File.ReadAllText(Path.Combine(applyDir, "backup", "Helper.dll")));
        Assert.Equal("new", File.ReadAllText(Path.Combine(_installDir, "Helper.dll")));
        Assert.Contains(_log, l => l.Contains("journal", StringComparison.OrdinalIgnoreCase) && l.Contains("next start"));
    }

    [Fact]
    public void Apply_KeepsTheBackupUntilTheStartIsConfirmed_ThenDropsIt()
    {
        File.WriteAllText(Path.Combine(_installDir, "Helper.dll"), "old");
        StageValidPayload(marker: "new");

        var applied = CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit);

        Assert.True(applied);
        Assert.Equal("new", File.ReadAllText(Path.Combine(_installDir, "Helper.dll")));
        var shown = Assert.Single(RadKit.Revit.Core.Updates.BootstrapStatus.Claim(_stagingRoot));
        Assert.False(shown.IsWarning);
        Assert.Equal($"RAD·kit Core {RadKit.Revit.Core.Versioning.CoreVersionInfo.Current} was installed.", shown.Text);
        var backup = Path.Combine(_stagingRoot, "core.apply", "backup", "Helper.dll");
        Assert.Equal("old", File.ReadAllText(backup));
        Assert.False(Directory.Exists(_stagedDir));

        CoreStagedUpdate.ConfirmStart(_stagingRoot, started: true, Log);

        Assert.False(Directory.Exists(Path.Combine(_stagingRoot, "core.apply")));
        Assert.Equal("new", File.ReadAllText(Path.Combine(_installDir, "Helper.dll")));
    }

    [Fact]
    public void ACoreThatFailsToLoadThroughTheHandOff_IsJournalledAsAFailedStart_WithItsBackupKept()
    {
        // The update installs a Core that passes the metadata checks but that the runtime cannot load (FakeCoreAssembly
        // has metadata and no code), as a damaged download would. Even a failed load keeps the file open for the life of
        // the process, so the restore itself is the next start's (the start-failed case of the theory above).
        var installedCore = Path.Combine(_installDir, "RadKit.Revit.Core.dll");
        FakeCoreAssembly.Write(installedCore, "0.0.1", revitYear: MatchingYear);
        var previous = File.ReadAllBytes(installedCore);
        FakeCoreAssembly.Write(Path.Combine(_stagedDir, "RadKit.Revit.Core.dll"), "99.0.0", revitYear: MatchingYear,
            minBootstrap: "0.9.1", assemblyName: "BrokenCore" + Guid.NewGuid().ToString("N"));
        Assert.True(CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit));

        using (var handOff = new CoreHandOff(_installDir))
        {
            Assert.ThrowsAny<Exception>(() => handOff.Activate(_ => new object()));
            CoreStagedUpdate.ConfirmStart(_stagingRoot, started: false, Log);
        }

        var applyDir = Path.Combine(_stagingRoot, "core.apply");
        Assert.Equal(new[] { "step=begin", "applied=99.0.0", $"bootstrap={CoreStagedUpdate.Identity}", "step=backup-done",
                "step=copy-done", "step=start-failed" },
            File.ReadAllLines(Path.Combine(applyDir, "journal.txt")));
        Assert.Equal(previous, File.ReadAllBytes(Path.Combine(applyDir, "backup", "RadKit.Revit.Core.dll")));
    }

    [Fact]
    public void AConfirmedStartWhoseBackupCouldNotBeDeleted_IsNeverRolledBack()
    {
        // Direction Check, TASK-164: a scanner holding a backup file makes the clean-up fail. The start was confirmed,
        // so the next start must keep the new Core, not read the leftover journal as an unconfirmed start.
        File.WriteAllText(Path.Combine(_installDir, "Helper.dll"), "old");
        StageValidPayload(marker: "new");
        Assert.True(CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit));
        var journal = Path.Combine(_stagingRoot, "core.apply", "journal.txt");

        // Held as a scanner holds it: others may read and write, not delete.
        using (new FileStream(journal, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            CoreStagedUpdate.ConfirmStart(_stagingRoot, started: true, Log);
        Assert.True(File.Exists(journal)); // the clean-up really failed

        var applied = CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit);

        Assert.False(applied);
        Assert.Equal("new", File.ReadAllText(Path.Combine(_installDir, "Helper.dll")));
        Assert.False(Directory.Exists(Path.Combine(_stagingRoot, "core.apply")));
        Assert.DoesNotContain(_log, l => l.Contains("did not start"));
    }

    /// <summary>
    /// What a confirmed apply leaves when its clean-up keeps failing (TASK-263): the installed Helper is the confirmed
    /// "v1", and the backup still holds the version before it, with a file v1 dropped.
    /// </summary>
    private string LeftoverConfirmedApply()
    {
        File.WriteAllText(Path.Combine(_installDir, "Helper.dll"), "v1");
        var applyDir = Path.Combine(_stagingRoot, "core.apply");
        Directory.CreateDirectory(Path.Combine(applyDir, "backup"));
        File.WriteAllText(Path.Combine(applyDir, "backup", "Helper.dll"), "two versions back");
        File.WriteAllText(Path.Combine(applyDir, "backup", "Stale.dll"), "two versions back");
        File.WriteAllLines(Path.Combine(applyDir, "journal.txt"),
            ["step=begin", "step=backup-done", "step=copy-done", "step=confirmed"]);
        return applyDir;
    }

    /// <summary>Applies with a backup file held as a scanner holds it: others may read and write, not delete.</summary>
    private bool ApplyWhileHolding(string applyDir)
    {
        using (new FileStream(Path.Combine(applyDir, "backup", "Stale.dll"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            return CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit);
    }

    [Fact]
    public void Apply_OverALeftoverApplyFolderThatCannotBeCleared_AppliesNothing_AndKeepsTheStagedCoreWaiting()
    {
        var applyDir = LeftoverConfirmedApply();
        StageValidPayload(marker: "new");

        Assert.False(ApplyWhileHolding(applyDir));

        Assert.Equal("v1", File.ReadAllText(Path.Combine(_installDir, "Helper.dll"))); // nothing applied
        Assert.True(Directory.Exists(_stagedDir)); // kept for a later start, not quarantined
        Assert.Contains(_log, l => l.Contains("could not be removed"));
        var shown = Assert.Single(RadKit.Revit.Core.Updates.BootstrapStatus.Claim(_stagingRoot));
        Assert.False(shown.IsWarning);
        Assert.StartsWith("A RAD·kit Core update is waiting:", shown.Text);
    }

    [Fact]
    public void ARollbackAfterALeftoverApplyFolder_NeverRestoresAFileFromTwoVersionsBack()
    {
        // TASK-263: a backup reused without clearing would restore the version before the one being replaced.
        var applyDir = LeftoverConfirmedApply();
        StageValidPayload(marker: "new");
        ApplyWhileHolding(applyDir);

        // The scanner lets go: this start applies, and the new Core then fails to start.
        Assert.True(CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit));
        Assert.Equal("new", File.ReadAllText(Path.Combine(_installDir, "Helper.dll")));
        CoreStagedUpdate.ConfirmStart(_stagingRoot, started: false, Log);
        CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit);

        Assert.Equal("v1", File.ReadAllText(Path.Combine(_installDir, "Helper.dll"))); // the version it replaced
        Assert.False(File.Exists(Path.Combine(_installDir, "Stale.dll")));
    }

    [Fact]
    public void ConfirmStart_WithNothingApplied_DoesNothing()
    {
        CoreStagedUpdate.ConfirmStart(_stagingRoot, started: false, Log);

        Assert.False(Directory.Exists(Path.Combine(_stagingRoot, "core.apply")));
        Assert.Empty(_log);
    }

    // ------------------------------------------------------------------ TASK-164 AC#2: never a downgrade

    [Fact]
    public void Apply_OverAnInstalledCoreWhoseVersionCannotBeRead_Applies_SoARepairStillWorks()
    {
        File.WriteAllText(Path.Combine(_installDir, "RadKit.Revit.Core.dll"), "damaged");
        StageValidPayload();

        Assert.True(CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit));
        Assert.Equal(File.ReadAllBytes(RealCoreDllPath), File.ReadAllBytes(Path.Combine(_installDir, "RadKit.Revit.Core.dll")));
    }

    [Theory]
    [InlineData("99.0.0")] // newer than the staged (real) Core
    [InlineData(null)]     // the staged Core's own version: equal
    public void Apply_AStagedCoreNotNewerThanTheInstalledOne_IsQuarantined_WithoutLoadingIt(string? installedVersion)
    {
        var installedCore = Path.Combine(_installDir, "RadKit.Revit.Core.dll");
        if (installedVersion is null)
            File.Copy(RealCoreDllPath, installedCore);
        else
            FakeCoreAssembly.Write(installedCore, installedVersion, revitYear: MatchingYear);
        var before = File.ReadAllBytes(installedCore);
        StageValidPayload();

        var applied = CoreStagedUpdate.Apply(_installDir, _stagingRoot, MatchingYear, Log, otherSameYearRevit: NoOtherRevit);

        Assert.False(applied);
        Assert.Equal(before, File.ReadAllBytes(installedCore));
        Assert.Single(Directory.EnumerateDirectories(Path.Combine(_stagingRoot, "quarantine")));
        Assert.Contains(_log, l => l.Contains("REJECTED") && l.Contains("is not newer than the installed Core"));
        var shown = Assert.Single(RadKit.Revit.Core.Updates.BootstrapStatus.Claim(_stagingRoot));
        Assert.True(shown.IsWarning);
        Assert.StartsWith("A staged RAD·kit Core update was not installed: the staged Core ", shown.Text);
        Assert.DoesNotContain(AppDomain.CurrentDomain.GetAssemblies(),
            a => !a.IsDynamic && a.Location.StartsWith(_tempRoot, StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>
/// Headless coverage for the Core-side bundle stager (UP-06): year-payload extraction with
/// zip-slip containment and the pre-stage validation.
/// </summary>
public sealed class CoreUpdateStagerTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly string _stagingRoot;

    private static readonly string RealCoreDllPath =
        typeof(RadKit.Revit.Core.Loader.ModuleLoader).Assembly.Location;

    private static readonly int MatchingYear =
        TestAssets.RevitYear;

    /// <summary>A running Core older than the real one the bundles carry, so the version guards (TASK-164) pass.</summary>
    private static readonly SemVersion AnOlderCore = SemVersion.Parse("0.0.1");

    public CoreUpdateStagerTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "RadKitTests", "core-stg-" + Guid.NewGuid().ToString("N"));
        _stagingRoot = Path.Combine(_tempRoot, "Staging");
    }

    public void Dispose()
    {
        try { Directory.Delete(_tempRoot, recursive: true); } catch { /* best effort */ }
    }

    private static MemoryStream BuildBundleZip(params (string EntryName, byte[] Content)[] entries)
    {
        var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in entries)
            {
                var entry = archive.CreateEntry(name);
                using var entryStream = entry.Open();
                entryStream.Write(content);
            }
        }
        stream.Position = 0;
        return stream;
    }

    [Fact]
    public void StageFromBundleZip_WhileAnotherSameYearRevitHoldsTheLock_ThrowsAndStagesNothing()
    {
        // TASK-172 AC#1: the Bootstrap of a starting instance may be reading what this would write.
        using var zip = BuildBundleZip(($"Contents/{MatchingYear}/RadKit.Revit.Core.dll", File.ReadAllBytes(RealCoreDllPath)));

        using (new OtherInstanceLock(_stagingRoot))
        {
            var ex = Assert.Throws<StagingBusyException>(() =>
                CoreUpdateStager.StageFromBundleZip(zip, _stagingRoot, MatchingYear, CoreVersionInfo.Current, AnOlderCore, null, TimeSpan.FromMilliseconds(100)));
            Assert.Contains("the Core update was not staged", ex.Message);
        }

        Assert.False(Directory.Exists(CoreStagedUpdate.StagedCoreDirFor(_stagingRoot)));
        Assert.False(File.Exists(Path.Combine(_stagingRoot, CoreUpdateHistory.StagedFileName)), "nothing staged, nothing recorded");
    }

    // ------------------------------------------------------------------ TASK-159 AC#4: the staged-Core line

    private SemVersion StageRealCore()
    {
        var staged = CoreStagedUpdate.StagedCoreDirFor(_stagingRoot);
        Directory.CreateDirectory(staged);
        File.Copy(RealCoreDllPath, Path.Combine(staged, "RadKit.Revit.Core.dll"));
        return CoreUpdateStager.ReadStagedVersion(_stagingRoot)!;
    }

    [Fact]
    public void StagedCoreLine_NothingStaged_IsNull()
        => Assert.Null(StagedCoreText.Line(_stagingRoot, SemVersion.Parse("0.0.1")));

    [Fact]
    public void StagedCoreLine_ACoreAheadOfTheRunningOneIsStaged_NamesItsVersion()
    {
        var version = StageRealCore();

        Assert.Equal($"RAD·kit Core {version} is staged; restart Revit to apply it.",
            StagedCoreText.Line(_stagingRoot, SemVersion.Parse("0.0.1")));
    }

    [Fact]
    public void StagedCoreLine_TheStagedCoreIsNotAhead_IsNull()
    {
        var version = StageRealCore();

        Assert.Null(StagedCoreText.Line(_stagingRoot, version));
    }

    [Fact]
    public void StagedCoreLine_AStagedFolderWhoseVersionCannotBeRead_StillSaysACoreIsStaged()
    {
        Directory.CreateDirectory(CoreStagedUpdate.StagedCoreDirFor(_stagingRoot));

        Assert.Equal("A RAD·kit Core update is staged; restart Revit to apply it.",
            StagedCoreText.Line(_stagingRoot, SemVersion.Parse("0.0.1")));
    }

    [Fact]
    public void StageFromBundleZip_ExtractsOnlyTheRunningYearsPayload()
    {
        var otherYear = MatchingYear == 2025 ? 2026 : 2025;
        using var zip = BuildBundleZip(
            ("PackageContents.xml", "<xml/>"u8.ToArray()),
            ($"Contents/{MatchingYear}/RadKit.Revit.Core.dll", File.ReadAllBytes(RealCoreDllPath)),
            ($"Contents/{MatchingYear}/Helper.dll", "payload"u8.ToArray()),
            ($"Contents/{otherYear}/RadKit.Revit.Core.dll", "other-year"u8.ToArray()));

        CoreUpdateStager.StageFromBundleZip(zip, _stagingRoot, MatchingYear, CoreVersionInfo.Current, AnOlderCore, null);

        var staged = CoreStagedUpdate.StagedCoreDirFor(_stagingRoot);
        Assert.True(File.Exists(Path.Combine(staged, "RadKit.Revit.Core.dll")));
        Assert.Equal("payload", File.ReadAllText(Path.Combine(staged, "Helper.dll")));
        Assert.False(File.Exists(Path.Combine(staged, "PackageContents.xml"))); // year payload only
        Assert.Empty(Directory.EnumerateDirectories(_stagingRoot, ".tmp-*"));
        Assert.True(CoreUpdateStager.HasStagedCore(_stagingRoot));
        // TASK-255: the next start settles this against the Core that runs.
        Assert.Equal(CoreVersionInfo.Current.ToString(), File.ReadAllText(Path.Combine(_stagingRoot, CoreUpdateHistory.StagedFileName)));
    }

    [Fact]
    public void StageFromBundleZip_RealBundleLayout_WithRootFolder_Extracts()
    {
        // pack-bundle.ps1 zips the .bundle FOLDER itself, so real bundle entries are
        // "RADkit.bundle/Contents/{year}/…" — the S6 smoke found the bare-root assumption
        // staged nothing. Both layouts must work.
        using var zip = BuildBundleZip(
            ("RADkit.bundle/PackageContents.xml", "<xml/>"u8.ToArray()),
            ($"RADkit.bundle/Contents/{MatchingYear}/RadKit.Revit.Core.dll", File.ReadAllBytes(RealCoreDllPath)),
            ($"RADkit.bundle/Contents/{MatchingYear}/Helper.dll", "payload"u8.ToArray()));

        CoreUpdateStager.StageFromBundleZip(zip, _stagingRoot, MatchingYear, CoreVersionInfo.Current, AnOlderCore, null);

        var staged = CoreStagedUpdate.StagedCoreDirFor(_stagingRoot);
        Assert.True(File.Exists(Path.Combine(staged, "RadKit.Revit.Core.dll")));
        Assert.Equal("payload", File.ReadAllText(Path.Combine(staged, "Helper.dll")));
        Assert.False(File.Exists(Path.Combine(staged, "PackageContents.xml")));
    }

    [Fact]
    public void StageFromBundleZip_BackslashEntryNames_Extract()
    {
        // Windows zip tools may write backslash-separated entry names.
        using var zip = BuildBundleZip(
            ($"RADkit.bundle\\Contents\\{MatchingYear}\\RadKit.Revit.Core.dll", File.ReadAllBytes(RealCoreDllPath)));

        CoreUpdateStager.StageFromBundleZip(zip, _stagingRoot, MatchingYear, CoreVersionInfo.Current, AnOlderCore, null);

        Assert.True(File.Exists(Path.Combine(
            CoreStagedUpdate.StagedCoreDirFor(_stagingRoot), "RadKit.Revit.Core.dll")));
    }

    [Fact]
    public void StageFromBundleZip_NoPayloadForYear_Throws()
    {
        using var zip = BuildBundleZip(("Contents/2019/RadKit.Revit.Core.dll", "x"u8.ToArray()));

        var ex = Assert.Throws<InvalidOperationException>(
            () => CoreUpdateStager.StageFromBundleZip(zip, _stagingRoot, MatchingYear, CoreVersionInfo.Current, AnOlderCore, null));

        Assert.Contains("does not support", ex.Message);
        Assert.False(CoreUpdateStager.HasStagedCore(_stagingRoot));
        // TASK-245: remembered for this year, so the next check does not offer it again.
        var recorded = Assert.Single(CoreUpdateHistory.ReadFailed(_stagingRoot, AnOlderCore));
        Assert.Equal(CoreVersionInfo.Current, recorded.Version);
        Assert.True(recorded.NoPayload);
    }

    [Fact]
    public void StageFromBundleZip_NoPayloadForYear_ARecordThatCannotBeWritten_StillRefuses()
    {
        using var zip = BuildBundleZip(("Contents/2019/RadKit.Revit.Core.dll", "x"u8.ToArray()));
        Directory.CreateDirectory(Path.Combine(_stagingRoot, CoreUpdateHistory.UnsupportedFileName)); // a folder: unwritable

        var ex = Assert.Throws<InvalidOperationException>(
            () => CoreUpdateStager.StageFromBundleZip(zip, _stagingRoot, MatchingYear, CoreVersionInfo.Current, AnOlderCore, null));

        Assert.Contains("does not support", ex.Message);
    }

    [Fact]
    public void StageFromBundleZip_PayloadUnderALeadingSlash_IsStaged()
    {
        using var zip = BuildBundleZip(($"/Contents/{MatchingYear}/RadKit.Revit.Core.dll", File.ReadAllBytes(RealCoreDllPath)));

        CoreUpdateStager.StageFromBundleZip(zip, _stagingRoot, MatchingYear, CoreVersionInfo.Current, AnOlderCore, null);

        Assert.True(CoreUpdateStager.HasStagedCore(_stagingRoot));
    }

    [Fact]
    public void StageFromBundleZip_WrongYearCore_Throws()
    {
        // The payload claims the running year but its Core targets the OTHER year's RevitAPI.
        var otherYear = MatchingYear == 2025 ? 2026 : 2025;
        using var zip = BuildBundleZip(
            ($"Contents/{otherYear}/RadKit.Revit.Core.dll", File.ReadAllBytes(RealCoreDllPath)));

        var ex = Assert.Throws<InvalidOperationException>(
            () => CoreUpdateStager.StageFromBundleZip(zip, _stagingRoot, otherYear, CoreVersionInfo.Current, AnOlderCore, null));

        Assert.Contains("RevitAPI reference mismatch", ex.Message);
        Assert.False(CoreUpdateStager.HasStagedCore(_stagingRoot));
    }
}
