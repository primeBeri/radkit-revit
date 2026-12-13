using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using RadKit.Revit.Core.Updates;
using RadKit.Revit.Core.Versioning;
using Xunit;
using BootstrapReader = RadKit.Revit.Bootstrap.AssemblyMetadataText;
using BootstrapWriter = RadKit.Revit.Bootstrap.BootstrapStatus;
using CoreReader = RadKit.Revit.Core.Updates.BootstrapStatus;

namespace RadKit.Revit.SDK.Tests;

/// <summary>TASK-164: the version guards of Core self-update, on both sides of the Bootstrap-to-Core contract.</summary>
public sealed class CoreSelfUpdateTests : IDisposable
{
    private static readonly string RealCoreDllPath = typeof(RadKit.Revit.Core.Loader.ModuleLoader).Assembly.Location;
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), "RadKitTests", "core-self-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_tempRoot, recursive: true); } catch { /* best effort */ }
    }

    [Fact]
    public void ReadInformationalVersion_TheRealCore_IsTheVersionCoreReportsForItself()
    {
        var read = BootstrapReader.ReadInformationalVersion(RealCoreDllPath);

        Assert.True(SemVersion.TryParse(read, out var version), $"unreadable: '{read}'");
        Assert.Equal(CoreVersionInfo.Current, version);
    }

    [Theory]
    [InlineData("1.0.0-rc.2+abc123", "1.0.0-rc.2+abc123")]
    [InlineData(null, null)]
    public void ReadInformationalVersion_AFakeCore_ReturnsItsAttributeOrNull(string? declared, string? expected)
    {
        var path = Path.Combine(_tempRoot, "RadKit.Revit.Core.dll");
        FakeCoreAssembly.Write(path, declared, revitYear: TestAssets.RevitYear, minBootstrap: "0.9.1");

        Assert.Equal(expected, BootstrapReader.ReadInformationalVersion(path));
        Assert.Equal("0.9.1", RadKit.Revit.Bootstrap.BootstrapFloor.ReadDeclared(path));
    }

    // ------------------------------------------------------------------ AC#1, AC#7: what Core refuses to stage

    private string StagingRoot => Path.Combine(_tempRoot, "Staging");
    private static readonly int Year = TestAssets.RevitYear;
    private static readonly Version ThisBootstrap = new(0, 9, 1, 0);

    /// <summary>A bundle zip whose running-year payload is a fake Core at <paramref name="version"/>.</summary>
    private MemoryStream BundleWithCore(string version, string minBootstrap = "0.9.1")
    {
        var dll = Path.Combine(_tempRoot, "build-" + Guid.NewGuid().ToString("N"), "RadKit.Revit.Core.dll");
        FakeCoreAssembly.Write(dll, version + "+0123abc", revitYear: Year, minBootstrap: minBootstrap);
        var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var entry = archive.CreateEntry($"RADkit.bundle/Contents/{Year}/RadKit.Revit.Core.dll").Open();
            entry.Write(File.ReadAllBytes(dll));
        }
        stream.Position = 0;
        return stream;
    }

    private void Stage(Stream zip, string named, string running, Version? bootstrap = null)
        => CoreUpdateStager.StageFromBundleZip(zip, StagingRoot, Year, SemVersion.Parse(named), SemVersion.Parse(running),
            bootstrap ?? ThisBootstrap);

    [Theory]
    [InlineData(0, 1L << 30, "the zip holds 1 entries; RAD·kit extracts at most 0 from one zip.")]
    [InlineData(10, 100, "the zip's content is larger than 100 bytes uncompressed, the most RAD·kit extracts from one zip.")]
    public void StageFromBundleZip_ABundleOverTheLimits_IsRefusedWithTheReason_AndNothingIsStaged(int maxEntries, long maxBytes, string reason)
    {
        // TASK-264: a bundle comes from a configured source, and extracts through the same bounds as a module zip.
        using var zip = BundleWithCore("1.0.0-rc.2");

        var ex = Assert.Throws<InvalidDataException>(() => CoreUpdateStager.StageFromBundleZip(zip, StagingRoot, Year,
            SemVersion.Parse("1.0.0-rc.2"), SemVersion.Parse("1.0.0-rc.1"), ThisBootstrap, UpdateStaging.DefaultLockWait,
            new ZipExtractionLimits(maxEntries, maxBytes)));

        Assert.Equal(reason, ex.Message);
        Assert.False(CoreUpdateStager.HasStagedCore(StagingRoot));
        Assert.Empty(Directory.GetDirectories(StagingRoot, ".tmp-*"));
    }

    [Fact]
    public void StageFromBundleZip_ANewerCoreNamedForItsVersion_IsStaged_AndReadBackWithoutTheBuildSuffix()
    {
        using var zip = BundleWithCore("1.0.0-rc.2");

        Stage(zip, named: "1.0.0-rc.2", running: "1.0.0-rc.1");

        Assert.Equal(SemVersion.Parse("1.0.0-rc.2"), CoreUpdateStager.ReadStagedVersion(StagingRoot));
    }

    [Theory]
    [InlineData("1.0.0-rc.2", "1.0.0-rc.2", "is not newer than the running Core 1.0.0-rc.2")] // the same
    [InlineData("1.0.0-rc.1", "1.0.0-rc.2", "is not newer than the running Core 1.0.0-rc.2")] // a downgrade
    [InlineData("1.0.0-rc.2", "1.0.0", "is not newer than the running Core 1.0.0")]           // rc below its release
    public void StageFromBundleZip_ACoreNotNewerThanTheRunningOne_IsRefused(string bundle, string running, string reason)
    {
        using var zip = BundleWithCore(bundle);

        var ex = Assert.Throws<InvalidOperationException>(() => Stage(zip, named: bundle, running: running));

        Assert.Contains(reason, ex.Message);
        Assert.False(CoreUpdateStager.HasStagedCore(StagingRoot));
    }

    [Fact]
    public void StageFromBundleZip_ACoreWhoseVersionIsNotTheBundlesName_IsRefused()
    {
        using var zip = BundleWithCore("1.0.0-rc.3");

        var ex = Assert.Throws<InvalidOperationException>(() => Stage(zip, named: "1.0.0-rc.2", running: "1.0.0-rc.1"));

        Assert.Contains("the bundle's Core is 1.0.0-rc.3, but the bundle is named for 1.0.0-rc.2", ex.Message);
        Assert.False(CoreUpdateStager.HasStagedCore(StagingRoot));
    }

    [Fact]
    public void StageFromBundleZip_ACoreNeedingANewerBootstrapThanTheRunningOne_IsRefused_TellingTheUserToInstall()
    {
        // TASK-165's review, I-1: staged anyway, it would be quarantined at every start and offered again each time.
        using var zip = BundleWithCore("1.1.0", minBootstrap: "1.1.0");

        var ex = Assert.Throws<InvalidOperationException>(
            () => Stage(zip, named: "1.1.0", running: "1.0.0", bootstrap: new Version(1, 0, 0, 0)));

        Assert.Contains("needs Bootstrap 1.1.0 or later", ex.Message);
        Assert.Contains("Install the new RAD·kit release", ex.Message);
        Assert.False(CoreUpdateStager.HasStagedCore(StagingRoot));
    }

    [Fact]
    public void RunningBootstrapVersion_IsTheLoadedBootstrapsVersion_FoundByName()
        => Assert.Equal(typeof(RadKit.Revit.Bootstrap.CoreStagedUpdate).Assembly.GetName().Version, CoreUpdateStager.RunningBootstrapVersion());

    // ------------------------------------------------------------------ AC#4: the Bootstrap's outcomes, shown once

    [Fact]
    public void BootstrapStatus_WhatTheBootstrapAppends_CoreClaimsOnce_InOrder()
    {
        BootstrapWriter.Append(StagingRoot, warning: false, "RAD·kit Core 1.0.1 was installed.");
        BootstrapWriter.Append(StagingRoot, warning: true, "line one\twith a tab\r\nand a new line");

        var claimed = CoreReader.Claim(StagingRoot);

        Assert.Collection(claimed,
            o => { Assert.False(o.IsWarning); Assert.Equal("RAD·kit Core 1.0.1 was installed.", o.Text); },
            o => { Assert.True(o.IsWarning); Assert.Equal("line one with a tab and a new line", o.Text); });
        Assert.Empty(CoreReader.Claim(StagingRoot)); // once
        Assert.Empty(Directory.EnumerateFiles(StagingRoot)); // nothing left behind
    }

    [Fact]
    public void BootstrapStatus_AClaimLeftByAProcessThatEndedBeforeReadingIt_IsClaimedByTheNext()
    {
        // A Core that ended between its claim's rename and its read: the outcomes are shown at the next start, not lost.
        Directory.CreateDirectory(StagingRoot);
        var leftover = Path.Combine(StagingRoot, "bootstrap.status.2147483647.claimed"); // no such process
        File.WriteAllLines(leftover, new[] { "2026-12-09T10:00:00.0000000+00:00\twarning\tfrom the crashed start" });
        BootstrapWriter.Append(StagingRoot, warning: false, "from this start");

        var claimed = CoreReader.Claim(StagingRoot);

        Assert.Equal(new[] { "from the crashed start", "from this start" }, claimed.Select(o => o.Text));
        Assert.Empty(Directory.EnumerateFiles(StagingRoot));
    }

    [Fact]
    public void BootstrapStatus_NoFile_ClaimsNothing_WithoutError()
        => Assert.Empty(CoreReader.Claim(Path.Combine(_tempRoot, "never-created")));

    [Fact]
    public void BootstrapStatus_ALineItCannotRead_IsShownWhole_AsAWarning()
    {
        var parsed = CoreReader.Parse(new[] { "not a status line", "", "2026-12-09T10:00:00.0000000+00:00\tinfo\tfine" });

        Assert.Collection(parsed,
            o => { Assert.True(o.IsWarning); Assert.Equal("not a status line", o.Text); },
            o => { Assert.False(o.IsWarning); Assert.Equal("fine", o.Text); });
    }
}
