using System.Linq;
using RadKit.Revit.Core.Updates;
using RadKit.Revit.Core.Versioning;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Pins the pure catalogue reduction (UP-02, TASK-091): running-year filter, sidecar
/// compatibility fields, malformed min-core handling, and highest-version-per-id collapse
/// with SemVer precedence (prerelease below its release).
/// </summary>
public class CatalogueFilterTests
{
    private static ModuleCatalogueEntry Entry(
        string id, string version, int year,
        string minCore = "", int minRevit = 0, int? maxRevit = null) => new()
        {
            Id = id,
            Version = SemVersion.Parse(version),
            RevitYear = year,
            AssetRef = $"{id}-{version}-revit{year}.zip",
            SourceName = "test-source",
            MinCoreVersion = minCore,
            MinRevitVersion = minRevit,
            MaxRevitVersion = maxRevit,
        };

    [Fact]
    public void Reduce_KeepsOnlyRunningYearEntries()
    {
        var entries = new[] { Entry("a", "1.0.0", 2025), Entry("a", "1.0.0", 2026) };

        var kept = CatalogueFilter.Reduce(entries, 2026, null, out var warnings);

        var entry = Assert.Single(kept);
        Assert.Equal(2026, entry.RevitYear);
        Assert.Empty(warnings);
    }

    [Fact]
    public void Reduce_UnknownYear_SkipsYearChecks()
    {
        // Never drop entries on missing information — compatibility-gate convention.
        var entries = new[] { Entry("a", "1.0.0", 2025), Entry("b", "1.0.0", 2026, minRevit: 2026) };

        var kept = CatalogueFilter.Reduce(entries, null, null, out _);

        Assert.Equal(2, kept.Count);
    }

    [Theory]
    [InlineData(2026, 0, null, true)]     // no sidecar constraints — kept
    [InlineData(2026, 2026, null, true)]  // min met
    [InlineData(2026, 2027, null, false)] // min not met
    [InlineData(2026, 0, 2026, true)]     // max met
    [InlineData(2026, 0, 2025, false)]    // max exceeded
    public void Reduce_AppliesSidecarRevitBounds(int year, int minRevit, int? maxRevit, bool kept)
    {
        var entries = new[] { Entry("a", "1.0.0", year, minRevit: minRevit, maxRevit: maxRevit) };

        var result = CatalogueFilter.Reduce(entries, year, null, out _);

        Assert.Equal(kept ? 1 : 0, result.Count);
    }

    [Fact]
    public void Reduce_MinCoreVersionAboveInstalled_Drops()
    {
        var entries = new[] { Entry("a", "1.0.0", 2026, minCore: "2.0.0") };

        var kept = CatalogueFilter.Reduce(entries, 2026, SemVersion.Parse("0.9.0"), out var warnings);

        Assert.Empty(kept);
        Assert.Empty(warnings); // an incompatible entry is not a warning, just not surfaced
    }

    [Fact]
    public void Reduce_MinCoreVersionSatisfied_Keeps()
    {
        var entries = new[] { Entry("a", "1.0.0", 2026, minCore: "0.5.0") };

        Assert.Single(CatalogueFilter.Reduce(entries, 2026, SemVersion.Parse("0.9.0"), out _));
    }

    // ------------------------------------------------------------------ TASK-159 AC#3: after the Core restart

    [Fact]
    public void Partition_EntryNeedingTheFutureCore_IsKeptForAfterTheRestart_NotDropped()
    {
        var entries = new[] { Entry("rad.a", "2.0.0", 2026, minCore: "1.1.0") };

        var result = CatalogueFilter.Partition(entries, 2026, SemVersion.Parse("1.0.0"), SemVersion.Parse("1.1.0"));

        Assert.Empty(result.Now);
        Assert.Equal("2.0.0", Assert.Single(result.AfterCoreRestart).Version.ToString());
    }

    [Fact]
    public void Partition_EntryNeedingMoreThanTheFutureCore_IsDropped()
    {
        var entries = new[] { Entry("rad.a", "2.0.0", 2026, minCore: "1.2.0") };

        var result = CatalogueFilter.Partition(entries, 2026, SemVersion.Parse("1.0.0"), SemVersion.Parse("1.1.0"));

        Assert.Empty(result.Now);
        Assert.Empty(result.AfterCoreRestart);
    }

    [Fact]
    public void Partition_AHigherVersionNeedingTheFutureCore_IsKeptBesideTheBestOneForNow()
    {
        var entries = new[]
        {
            Entry("rad.a", "1.5.0", 2026),
            Entry("rad.a", "2.0.0", 2026, minCore: "1.1.0"),
            Entry("rad.b", "3.0.0", 2026),
            Entry("rad.b", "2.5.0", 2026, minCore: "1.1.0"), // lower than b's best for now: nothing to wait for
        };

        var result = CatalogueFilter.Partition(entries, 2026, SemVersion.Parse("1.0.0"), SemVersion.Parse("1.1.0"));

        Assert.Equal(new[] { "rad.a 1.5.0", "rad.b 3.0.0" }, result.Now.Select(e => $"{e.Id} {e.Version}").OrderBy(s => s));
        var waiting = Assert.Single(result.AfterCoreRestart);
        Assert.Equal("rad.a 2.0.0", $"{waiting.Id} {waiting.Version}");
    }

    [Fact]
    public void Partition_NoFutureCore_KeepsNothingForAfterTheRestart()
    {
        var entries = new[] { Entry("rad.a", "2.0.0", 2026, minCore: "1.1.0") };

        var result = CatalogueFilter.Partition(entries, 2026, SemVersion.Parse("1.0.0"), futureCore: null);

        Assert.Empty(result.Now);
        Assert.Empty(result.AfterCoreRestart);
    }

    [Fact]
    public void Reduce_MalformedMinCoreVersion_DropsWithWarning()
    {
        var entries = new[] { Entry("a", "1.0.0", 2026, minCore: "not.a.version.at.all") };

        var kept = CatalogueFilter.Reduce(entries, 2026, SemVersion.Parse("0.9.0"), out var warnings);

        Assert.Empty(kept);
        var warning = Assert.Single(warnings);
        Assert.Contains("not.a.version.at.all", warning);
    }

    [Fact]
    public void Reduce_CollapsesToHighestVersionPerId_PrereleaseBelowRelease()
    {
        var entries = new[]
        {
            Entry("a", "1.0.0", 2026),
            Entry("A", "1.2.0-beta.1", 2026), // id matching is case-insensitive; prerelease of a NEWER line…
            Entry("a", "1.1.0", 2026),
            Entry("b", "0.5.0", 2026),
        };

        var kept = CatalogueFilter.Reduce(entries, 2026, null, out _);

        Assert.Equal(2, kept.Count);
        // …so 1.2.0-beta.1 outranks 1.1.0 (SemVer precedence), while 1.0.0-beta would not outrank 1.0.0.
        Assert.Equal("1.2.0-beta.1", kept.Single(e => e.Id.Equals("a", System.StringComparison.OrdinalIgnoreCase)).Version.ToString());
        Assert.Equal("0.5.0", kept.Single(e => e.Id == "b").Version.ToString());
    }
}
