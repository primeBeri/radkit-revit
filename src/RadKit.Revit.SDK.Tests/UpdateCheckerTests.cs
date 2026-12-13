using System;
using System.IO;
using RadKit.Revit.Core.Updates;
using RadKit.Revit.Core.Versioning;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Headless coverage for the notify-only comparison (UP-04, TASK-7) and its 6-hour throttle:
/// newer/equal/older remotes, unparseable installed versions, sidecar-GUID identity conflicts,
/// and the fail-open stamp behaviour.
/// </summary>
public class UpdateCheckerTests
{
    private static readonly Guid InstalledGuid = Guid.Parse("AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA");

    private static ModuleCatalogueEntry Entry(string id, string version, Guid? guid = null) => new()
    {
        Id = id,
        Guid = guid,
        Version = SemVersion.Parse(version),
        RevitYear = 2026,
        AssetRef = $"{id}-{version}-revit2026.zip",
        SourceName = "test-source",
    };

    private static InstalledModuleVersion Installed(string id, string version)
        => new(InstalledGuid, id, version);

    [Theory]
    [InlineData("1.1.0", true)]          // newer → reported
    [InlineData("1.0.0", false)]         // equal → not an update
    [InlineData("0.9.0", false)]         // older → not an update
    [InlineData("1.0.1-beta.1", true)]   // newer prerelease line still outranks 1.0.0
    [InlineData("1.0.0-rc.1", false)]    // prerelease of the SAME version ranks below it
    public void Compare_ReportsOnlyStrictlyNewerRemotes(string remoteVersion, bool expected)
    {
        var report = UpdateChecker.Compare(
            new[] { Entry("rad.test.mod", remoteVersion) },
            new[] { Installed("rad.test.mod", "1.0.0") });

        Assert.Equal(expected ? 1 : 0, report.Updates.Count);
        Assert.Empty(report.Notes);
    }

    [Fact]
    public void Compare_MatchIsCaseInsensitive_AndReportsVersionPair()
    {
        var report = UpdateChecker.Compare(
            new[] { Entry("RAD.Test.Mod", "2.0.0") },
            new[] { Installed("rad.test.mod", "1.0.0") });

        var update = Assert.Single(report.Updates);
        Assert.Equal("1.0.0", update.InstalledVersion);
        Assert.Equal("2.0.0", update.Entry.Version.ToString());
    }

    [Fact]
    public void Compare_UnparseableInstalledVersion_SkippedWithNote()
    {
        var report = UpdateChecker.Compare(
            new[] { Entry("rad.test.mod", "2.0.0") },
            new[] { Installed("rad.test.mod", "not-a-version") });

        Assert.Empty(report.Updates);
        var note = Assert.Single(report.Notes);
        Assert.Contains("not-a-version", note);
    }

    [Fact]
    public void Compare_ModuleWhoseManifestIsUnreadable_IsNotOffered_TheNoteSaysReinstall()
    {
        // TASK-159 AC#1: its folder's module.huml does not parse, so an update cannot be matched to it safely.
        var installed = Installed("rad.test", "1.0.0") with { State = RadKit.Revit.Core.Loader.ModuleState.Error, ManifestUnreadable = true };

        var report = UpdateChecker.Compare(new[] { Entry("rad.test", "2.0.0") }, new[] { installed });

        Assert.Empty(report.Updates);
        var note = Assert.Single(report.Notes);
        Assert.Contains("'rad.test'", note);
        Assert.Contains("module.huml could not be read", note);
        Assert.Contains("reinstall", note);
    }

    [Fact]
    public void Compare_SidecarGuidMismatch_SkippedWithNote()
    {
        var otherGuid = Guid.Parse("BBBBBBBB-BBBB-BBBB-BBBB-BBBBBBBBBBBB");
        var report = UpdateChecker.Compare(
            new[] { Entry("rad.test.mod", "2.0.0", guid: otherGuid) },
            new[] { Installed("rad.test.mod", "1.0.0") });

        Assert.Empty(report.Updates);
        var note = Assert.Single(report.Notes);
        Assert.Contains("identity conflict", note);
    }

    [Fact]
    public void Compare_SidecarGuidMatching_Reported()
    {
        var report = UpdateChecker.Compare(
            new[] { Entry("rad.test.mod", "2.0.0", guid: InstalledGuid) },
            new[] { Installed("rad.test.mod", "1.0.0") });

        Assert.Single(report.Updates);
    }

    [Fact]
    public void Compare_NotInstalledCatalogueModules_Ignored()
    {
        // Surfacing not-installed modules is Module-Store territory (post-V1).
        var report = UpdateChecker.Compare(
            new[] { Entry("rad.other.mod", "2.0.0") },
            new[] { Installed("rad.test.mod", "1.0.0") });

        Assert.Empty(report.Updates);
        Assert.Empty(report.Notes);
    }
}

/// <summary>The throttle fails OPEN — broken state must never suppress update checks.</summary>
public sealed class UpdateCheckThrottleTests : IDisposable
{
    private readonly string _dir;
    private readonly string _stamp;

    public UpdateCheckThrottleTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "RadKitTests", "throttle-" + Guid.NewGuid().ToString("N"));
        _stamp = Path.Combine(_dir, "last-check.stamp");
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { /* best effort */ }
    }

    [Fact]
    public void ShouldCheck_NoStamp_True()
    {
        Assert.True(new UpdateCheckThrottle(_stamp).ShouldCheck(DateTimeOffset.UtcNow));
    }

    [Fact]
    public void ShouldCheck_WithinInterval_False_AfterInterval_True()
    {
        var throttle = new UpdateCheckThrottle(_stamp, TimeSpan.FromHours(6));
        var now = DateTimeOffset.UtcNow;

        throttle.MarkChecked(now);

        Assert.False(throttle.ShouldCheck(now.AddHours(1)));
        Assert.True(throttle.ShouldCheck(now.AddHours(7)));
    }

    [Fact]
    public void RequestCheckAtNextStart_OverridesTheInterval_UntilTheNextCheckIsMarked()
    {
        // TASK-159 AC#3: a module waiting for the Core restart is offered at the next start, whatever the interval.
        var throttle = new UpdateCheckThrottle(_stamp, TimeSpan.FromHours(6));
        var now = DateTimeOffset.UtcNow;
        throttle.MarkChecked(now);

        throttle.RequestCheckAtNextStart();

        Assert.True(throttle.ShouldCheck(now.AddMinutes(1)));
        throttle.MarkChecked(now.AddMinutes(1));
        Assert.False(throttle.ShouldCheck(now.AddMinutes(2)));
    }

    [Fact]
    public void ShouldCheck_GarbageStamp_FailsOpen()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(_stamp, "not a timestamp");

        Assert.True(new UpdateCheckThrottle(_stamp).ShouldCheck(DateTimeOffset.UtcNow));
    }
}
