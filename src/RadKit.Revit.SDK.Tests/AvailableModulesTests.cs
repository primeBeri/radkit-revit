using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RadKit.Revit.Core.Updates;
using RadKit.Revit.Core.Versioning;
using RadKit.Revit.SDK;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-174: the modules configured sources offer that are not installed, and the identity rules that keep a source from
/// installing one module as another. GitHub entries carry no GUID until downloaded, so the rules run twice: on what the
/// listing declares, and on the downloaded manifest.
/// </summary>
public sealed class AvailableModulesTests
{
    private static readonly Guid SurveyGuid = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OtherGuid = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid RoomsGuid = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private static ModuleCatalogueEntry E(string id, string version, string source, Guid? guid = null, int year = 2026,
        string? notes = null) => new()
        {
            Id = id,
            Version = SemVersion.Parse(version),
            RevitYear = year,
            AssetRef = $"{id}-{version}-revit{year}.zip",
            SourceName = source,
            Guid = guid,
            Notes = notes,
        };

    /// <summary>A check whose reduced list is the highest version per id, as CheckAsync makes it.</summary>
    private static SourceCheck Check(params ModuleCatalogueEntry[] all) => new(
        all.Where(e => e.RevitYear == 2026).GroupBy(e => e.Id).Select(g => g.MaxBy(e => e.Version)!).ToList(),
        Array.Empty<CoreBundleEntry>(), all.Select(e => e.SourceName).Distinct().ToList(), Array.Empty<string>())
    {
        AllModules = all,
    };

    private static readonly InstalledModuleVersion[] Rooms = { new(RoomsGuid, "rooms", "1.0.0") };

    [Fact]
    public void TheList_HoldsTheOfferedModulesThatAreNotInstalled_WithVersionSourceAndNotes()
    {
        var check = Check(E("survey", "1.2.0", "share", notes: "First release."), E("rooms", "2.0.0", "share"));

        var listed = Assert.Single(AvailableModules.List(check, Rooms));

        Assert.Equal(("survey", "1.2.0", "share", "First release."), (listed.Id, listed.Version, listed.SourceName, listed.Notes));
        Assert.True(listed.CanInstall);
    }

    [Fact]
    public void TheList_MatchesInstalledIds_WhateverTheirCase()
    {
        Assert.Empty(AvailableModules.List(Check(E("Rooms", "2.0.0", "share")), Rooms));
    }

    [Fact]
    public void TheSameIdFromTwoSourcesWithDifferentGuids_IsRefused_NamingBothSources()
    {
        var listed = Assert.Single(AvailableModules.List(
            Check(E("survey", "1.2.0", "share", SurveyGuid), E("survey", "1.0.0", "partner", OtherGuid)), Rooms));

        Assert.False(listed.CanInstall);
        Assert.Contains("share", listed.Refusal);
        Assert.Contains("partner", listed.Refusal);
    }

    [Fact]
    public void TheSameIdFromTwoSources_WhereOnlyOneDeclaresAGuid_IsOffered_TheDownloadDecides()
    {
        var listed = Assert.Single(AvailableModules.List(
            Check(E("survey", "1.2.0", "github"), E("survey", "1.0.0", "share", SurveyGuid)), Rooms));

        Assert.True(listed.CanInstall);
    }

    [Fact]
    public void AnotherYearsEntry_NeverMakesAConflict()
    {
        var listed = Assert.Single(AvailableModules.List(
            Check(E("survey", "1.2.0", "share", SurveyGuid), E("survey", "1.0.0", "partner", OtherGuid, year: 2025)), Rooms));

        Assert.True(listed.CanInstall);
    }

    [Fact]
    public void AGuidThatIsAnInstalledModulesUnderAnotherId_IsRefused_NamingTheSourceAndTheModule()
    {
        var listed = Assert.Single(AvailableModules.List(Check(E("rooms-renamed", "3.0.0", "share", RoomsGuid)), Rooms));

        Assert.False(listed.CanInstall);
        Assert.Contains("share", listed.Refusal);
        Assert.Contains("'rooms'", listed.Refusal);
    }

    [Fact]
    public void OneSourceDeclaringTwoGuidsForAnId_IsRefused_SayingThatSourceDisagreesWithItself()
    {
        var listed = Assert.Single(AvailableModules.List(
            Check(E("survey", "1.2.0", "share", SurveyGuid), E("survey", "1.0.0", "share", OtherGuid)), Rooms));

        Assert.False(listed.CanInstall);
        Assert.Contains("share lists two different modules", listed.Refusal);
    }

    [Fact]
    public void AModuleAlreadyStagedForTheNextStart_IsListed_ButNotOfferedAgain()
    {
        var listed = Assert.Single(AvailableModules.List(Check(E("survey", "1.2.0", "share")), Rooms,
            stagedIds: new[] { "Survey" }));

        Assert.False(listed.CanInstall);
        Assert.Contains("next starts", listed.Refusal);
    }

    [Theory]
    [InlineData("1.0.0")]   // an older zip behind a newer listing
    [InlineData("1.2.0-rc.1")]
    [InlineData("not a version")]
    public void ADownloadThatIsNotTheListedVersion_IsRefused_NamingTheSourceAndBothVersions(string declared)
    {
        var check = Check(E("survey", "1.2.0", "share", SurveyGuid));
        var manifest = new ModuleManifest { Id = "survey", Guid = SurveyGuid, Version = declared };

        var refusal = AvailableModules.Downloaded(check.Modules[0], manifest, check, Rooms);

        Assert.NotNull(refusal);
        Assert.Contains("share", refusal);
        Assert.Contains("1.2.0", refusal);
        Assert.Contains(declared, refusal);
    }

    [Fact]
    public void ADownloadOfTheListedVersion_WrittenDifferently_IsAccepted()
    {
        var check = Check(E("survey", "1.2.0", "share", SurveyGuid));

        Assert.Null(AvailableModules.Downloaded(check.Modules[0],
            new ModuleManifest { Id = "survey", Guid = SurveyGuid, Version = "1.2" }, check, Rooms));
    }

    [Fact]
    public void StagedIds_ReadsEachGuidFolderUnderTheStagingRoot_AndNothingElse()
    {
        var root = Directory.CreateTempSubdirectory("radkit-staged-ids-").FullName;
        try
        {
            void Write(string folder, string id)
            {
                Directory.CreateDirectory(Path.Combine(root, folder));
                File.WriteAllText(Path.Combine(root, folder, "module.huml"),
                    $"%HUML v0.2.0\nguid: \"{Guid.NewGuid()}\"\nid: \"{id}\"\nversion: \"1.0.0\"\n");
            }
            Write(SurveyGuid.ToString(), "survey");
            Write("quarantine", "rooms"); // not a staged module
            Directory.CreateDirectory(Path.Combine(root, OtherGuid.ToString())); // no manifest

            Assert.Equal(new[] { "survey" }, AvailableModules.StagedIds(root));
            Assert.Empty(AvailableModules.StagedIds(Path.Combine(root, "absent")));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void NoRefusal_SaysNothingWasInstalled_ForStagingAddsThat()
    {
        // InstallFromFileStage appends " Nothing was installed." to a refusal; saying it twice reads as a fault.
        var check = Check(E("survey", "1.2.0", "github"), E("survey", "1.0.0", "share", OtherGuid));
        var refusals = new[]
        {
            AvailableModules.Downloaded(check.Modules[0], Manifest("other", SurveyGuid), check, Rooms),
            AvailableModules.Downloaded(check.Modules[0], Manifest("survey", SurveyGuid), check, Rooms),
            AvailableModules.Downloaded(check.Modules[0], Manifest("survey", RoomsGuid), Check(E("survey", "1.2.0", "github")), Rooms),
        };

        Assert.All(refusals, r =>
        {
            Assert.DoesNotContain("nothing was installed", r, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("not installed", r, StringComparison.OrdinalIgnoreCase);
        });
    }

    // ---- after the download (a GitHub entry's GUID is known only now) ----

    private static ModuleManifest Manifest(string id, Guid guid) => new() { Id = id, Guid = guid, Version = "1.2.0" };

    [Fact]
    public void ADownloadHoldingTheModuleItWasListedAs_Passes()
    {
        var check = Check(E("survey", "1.2.0", "github"));

        Assert.Null(AvailableModules.Downloaded(check.Modules[0], Manifest("survey", SurveyGuid), check, Rooms));
    }

    [Fact]
    public void ADownloadHoldingAnotherId_IsRefused_NamingTheSource()
    {
        var check = Check(E("survey", "1.2.0", "github"));

        var refusal = AvailableModules.Downloaded(check.Modules[0], Manifest("something-else", SurveyGuid), check, Rooms);

        Assert.Contains("github", refusal);
        Assert.Contains("'something-else'", refusal);
    }

    [Fact]
    public void ADownloadWhoseGuidAnotherSourceDeclaresDifferently_IsRefused_NamingBothSources()
    {
        var check = Check(E("survey", "1.2.0", "github"), E("survey", "1.0.0", "share", OtherGuid));

        var refusal = AvailableModules.Downloaded(check.Modules[0], Manifest("survey", SurveyGuid), check, Rooms);

        Assert.Contains("github", refusal);
        Assert.Contains("share", refusal);
    }

    [Fact]
    public void ADownloadWithAnInstalledModulesGuid_IsRefused_NamingTheSourceAndTheModule()
    {
        var check = Check(E("survey", "1.2.0", "github"));

        var refusal = AvailableModules.Downloaded(check.Modules[0], Manifest("survey", RoomsGuid), check, Rooms);

        Assert.Contains("github", refusal);
        Assert.Contains("'rooms'", refusal);
    }
}
