using System;
using System.IO;
using System.Linq;
using RadKit.Revit.Core.Updates;
using RadKit.Revit.Core.Versioning;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-289: a download refused as another module is recorded in the year's Staging folder, and later checks drop that
/// entry while the installed module is still the one it was refused for, so the next-best entry is offered.
/// </summary>
public sealed class RefusedModuleEntriesTests : IDisposable
{
    private const int Year = 2026;
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly Guid Stranger = Guid.NewGuid();
    private const string GitHubAsset = "https://github.com/someone/repo/releases/download/v2.0.0/rad.a-2.0.0-revit2026.zip";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "RadKit.Tests", "refused-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch { /* best effort */ }
    }

    private static RefusedModuleEntry Refused(string version = "2.0.0", string asset = GitHubAsset, Guid? installed = null)
        => new(installed ?? Owner, Stranger, "rad.a", SemVersion.Parse(version), asset);

    private static ModuleCatalogueEntry Entry(string version, string asset, string source) => new()
    {
        Id = "rad.a",
        Version = SemVersion.Parse(version),
        RevitYear = Year,
        AssetRef = asset,
        SourceName = source,
    };

    private static InstalledModuleVersion Installed(string version = "1.0.0", Guid? guid = null)
        => new(guid ?? Owner, "rad.a", version);

    // ------------------------------------------------------------------ the record

    [Fact]
    public void ARecordedEntry_ReadsBack()
    {
        RefusedModuleEntries.Record(_root, Refused());

        var read = Assert.Single(RefusedModuleEntries.Read(_root));
        Assert.Equal(Refused(), read);
        Assert.True(File.Exists(Path.Combine(_root, RefusedModuleEntries.FileName)));
    }

    [Fact]
    public void NoFile_ReadsAsNothing()
        => Assert.Empty(RefusedModuleEntries.Read(_root));

    [Fact]
    public void TheSameAsset_RefusedTwice_IsOneRecord_TheNewest()
    {
        var other = Guid.NewGuid();
        RefusedModuleEntries.Record(_root, Refused());
        RefusedModuleEntries.Record(_root, Refused() with { Declared = other });

        Assert.Equal(other, Assert.Single(RefusedModuleEntries.Read(_root)).Declared);
    }

    [Fact]
    public void TheRecord_KeepsOnlyTheNewestEntries()
    {
        for (var i = 0; i < RefusedModuleEntries.Kept + 5; i++)
            RefusedModuleEntries.Record(_root, Refused(asset: $"asset-{i}.zip"));

        var read = RefusedModuleEntries.Read(_root);
        Assert.Equal(RefusedModuleEntries.Kept, read.Count);
        Assert.Equal($"asset-{RefusedModuleEntries.Kept + 4}.zip", read[^1].AssetRef);
        Assert.DoesNotContain(read, r => r.AssetRef == "asset-0.zip");
    }

    [Fact]
    public void AnUnreadableLine_IsSkipped_AndTheOthersRead()
    {
        RefusedModuleEntries.Record(_root, Refused());
        File.AppendAllLines(Path.Combine(_root, RefusedModuleEntries.FileName),
            new[] { "not a record", "a\tb\tc\td\te", $"{Owner:D}\t{Stranger:D}\trad.a\tnot-a-version\tx.zip", "" });

        Assert.Equal(Refused(), Assert.Single(RefusedModuleEntries.Read(_root)));
    }

    [Fact]
    public void ARecord_WhenTheFileCannotBeRead_Throws_AndKeepsTheEarlierRecords()
    {
        // Read is lenient for a check, but a record built on an empty read would replace every earlier one.
        RefusedModuleEntries.Record(_root, Refused());
        using (new FileStream(Path.Combine(_root, RefusedModuleEntries.FileName), FileMode.Open, FileAccess.Read, FileShare.None))
            Assert.ThrowsAny<IOException>(() => RefusedModuleEntries.Record(_root, Refused(asset: "another.zip")));

        Assert.Equal(Refused(), Assert.Single(RefusedModuleEntries.Read(_root)));
    }

    [Fact]
    public void AnUnreadableFile_ReadsAsNothing()
    {
        Directory.CreateDirectory(Path.Combine(_root, RefusedModuleEntries.FileName)); // a folder where the file goes

        Assert.Empty(RefusedModuleEntries.Read(_root));
    }

    // ------------------------------------------------------------------ the check

    [Fact]
    public void ARecordedEntry_IsDropped_SoTheNextBestEntryWins_WithANoteSayingHowToTryAgain()
    {
        var entries = new[] { Entry("2.0.0", GitHubAsset, "github"), Entry("1.5.0", @"\\nas\modules\rad.a-1.5.0-revit2026.zip", "share") };

        var result = CatalogueFilter.Partition(entries, Year, null, null, new[] { Installed() }, new[] { Refused() });

        Assert.Equal("1.5.0", Assert.Single(result.Now).Version.ToString());
        var note = Assert.Single(result.RefusedEntries);
        Assert.Contains("'rad.a' 2.0.0 from github is not offered", note);
        Assert.Contains(Stranger.ToString("D"), note);
        Assert.Contains(@"%APPDATA%\RadKit\Revit\2026\Staging\" + RefusedModuleEntries.FileName, note);
    }

    [Fact]
    public void ARecordedEntry_NeedingANewerCore_IsNotKeptForAfterTheRestart()
    {
        var entry = Entry("2.0.0", GitHubAsset, "github") with { MinCoreVersion = "9.0.0" };

        var result = CatalogueFilter.Partition(new[] { entry }, Year, SemVersion.Parse("1.0.0"), SemVersion.Parse("9.0.0"),
            new[] { Installed() }, new[] { Refused() });

        Assert.Empty(result.Now);
        Assert.Empty(result.AfterCoreRestart);
    }

    [Fact]
    public void ARecord_ForAnotherId_WithTheSameAssetAndVersion_DropsNothing()
    {
        var result = CatalogueFilter.Partition(new[] { Entry("2.0.0", GitHubAsset, "github") }, Year, null, null,
            new[] { Installed() }, new[] { Refused() with { Id = "rad.b" } });

        Assert.Single(result.Now);
    }

    [Fact]
    public void AnInstalledVersionThatDoesNotParse_StillGetsTheNote()
    {
        var result = CatalogueFilter.Partition(new[] { Entry("2.0.0", GitHubAsset, "github") }, Year, null, null,
            new[] { Installed("not a version") }, new[] { Refused() });

        Assert.Empty(result.Now);
        Assert.Single(result.RefusedEntries);
    }

    [Fact]
    public void ARecord_ForAnotherInstalledModule_DropsNothing()
    {
        // The user has since replaced rad.a with the module the zip is: the record no longer applies.
        var entries = new[] { Entry("2.0.0", GitHubAsset, "github") };

        var result = CatalogueFilter.Partition(entries, Year, null, null, new[] { Installed(guid: Stranger) }, new[] { Refused() });

        Assert.Equal("2.0.0", Assert.Single(result.Now).Version.ToString());
        Assert.Empty(result.RefusedEntries);
    }

    [Fact]
    public void ARecord_ForAnotherAssetOrVersion_DropsNothing()
    {
        var entries = new[] { Entry("2.0.0", GitHubAsset, "github"), Entry("2.1.0", GitHubAsset.Replace("2.0.0", "2.1.0"), "github") };

        var result = CatalogueFilter.Partition(entries, Year, null, null, new[] { Installed() },
            new[] { Refused(asset: "elsewhere.zip"), Refused(version: "2.1.0") });

        Assert.Equal("2.1.0", Assert.Single(result.Now).Version.ToString());
        Assert.Empty(result.RefusedEntries);
    }

    [Fact]
    public void ADroppedEntry_NoNewerThanTheInstalledVersion_GivesNoNote()
    {
        var result = CatalogueFilter.Partition(new[] { Entry("2.0.0", GitHubAsset, "github") }, Year, null, null,
            new[] { Installed("2.0.0") }, new[] { Refused() });

        Assert.Empty(result.Now);
        Assert.Empty(result.RefusedEntries);
    }

    [Fact]
    public void WithoutAnInstalledSnapshot_NothingIsDropped()
    {
        var result = CatalogueFilter.Partition(new[] { Entry("2.0.0", GitHubAsset, "github") }, Year, null, null,
            installed: null, refused: new[] { Refused() });

        Assert.Single(result.Now);
        Assert.Empty(result.RefusedEntries);
    }
}
