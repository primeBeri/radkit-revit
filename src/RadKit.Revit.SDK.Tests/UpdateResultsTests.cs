using System;
using System.Linq;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Updates;
using RadKit.Revit.Core.Versioning;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-160 AC#4: one result per item the user selected, worded once for the window's result row and the Output
/// line alike.
/// </summary>
public sealed class UpdateResultsTests
{
    [Theory]
    [InlineData("Updated", "Updated")]
    [InlineData("StagedForRestart", "Staged for restart")]
    [InlineData("RolledBack", "Rolled back")]
    [InlineData("NotApplied", "Not applied")]
    public void AModuleOutcome_MapsToItsResult_WithTheLoadersSentenceAsTheDetail(string outcome, string label)
    {
        // The two enums share their member names; the types are internal, so the theory passes the name.
        var result = UpdateResults.Module("alpha", Enum.Parse<ModuleLoader.ModuleUpdateOutcome>(outcome), "'alpha' updated to 1.1.0.");

        Assert.Equal(Enum.Parse<UpdateItemOutcome>(outcome), result.Outcome);
        Assert.Equal(label, result.Label);
        Assert.Equal($"alpha: {label} — 'alpha' updated to 1.1.0.", result.Line);
    }

    [Fact]
    public void EveryLoaderOutcome_MapsToTheResultOfTheSameName()
    {
        // A fifth loader outcome without its own result fails here instead of reading as Not applied.
        foreach (var outcome in Enum.GetValues<ModuleLoader.ModuleUpdateOutcome>())
        {
            Assert.True(Enum.TryParse<UpdateItemOutcome>(outcome.ToString(), out var expected), $"no result named {outcome}");
            Assert.Equal(expected, UpdateResults.Module("alpha", outcome, "x").Outcome);
        }
    }

    [Fact]
    public void AFailure_CarriesItsReason_AndSaysTheInstalledVersionIsUntouched()
    {
        var result = UpdateResults.Failed("alpha", "The network path was not found.");

        Assert.Equal(UpdateItemOutcome.Failed, result.Outcome);
        Assert.Equal("alpha: Failed — The network path was not found. The installed version is untouched.", result.Line);
    }

    [Fact]
    public void AnIdentityConflictAfterDownload_IsFailed_NamingTheSource()
    {
        // TASK-173 AC#2: a GitHub entry carries no GUID, so a different module under the id is found only once its
        // zip is read. The result names the source, so the user knows which one to fix.
        var declared = Guid.Parse("BBBBBBBB-BBBB-BBBB-BBBB-BBBBBBBBBBBB");

        var result = UpdateResults.IdentityConflict("alpha", "github", declared);

        Assert.Equal(UpdateItemOutcome.Failed, result.Outcome);
        Assert.Equal("alpha: Failed — github offers a different module under the id 'alpha' (its module.huml declares " +
                     "GUID bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb). Rename one of the two modules, or remove that " +
                     "module from github. The installed version is untouched.", result.Line);
    }

    [Fact]
    public void ARecordedIdentityConflict_SaysTheDownloadIsNotOfferedAgain()
    {
        // TASK-289: once recorded, later checks drop that download while this module is installed.
        var result = UpdateResults.IdentityConflict("alpha", "github", Guid.Empty, recorded: true);

        Assert.EndsWith("remove that module from github. That download is not offered again here while this module is " +
                        "installed. The installed version is untouched.", result.Line);
    }

    [Fact]
    public void AStagedCore_IsStagedForRestart_NamingItsVersion()
    {
        var result = UpdateResults.CoreStaged(SemVersion.Parse("1.1.0"));

        Assert.Equal(UpdateItemOutcome.StagedForRestart, result.Outcome);
        Assert.Equal(UpdatePlanner.CoreName, result.Name);
        Assert.Contains("1.1.0", result.Detail);
        Assert.Contains("next Revit start", result.Detail);
    }

    [Fact]
    public void ItemsNotReached_AreEachNotApplied_WithTheReason()
    {
        // Another Revit of this year took the staging root: every item from there on is left as it is.
        var results = UpdateResults.NotReached(new[] { "beta", "gamma" }, "another Revit 2026 is updating");

        Assert.Equal(new[] { "beta", "gamma" }, results.Select(r => r.Name));
        Assert.All(results, r =>
        {
            Assert.Equal(UpdateItemOutcome.NotApplied, r.Outcome);
            Assert.Equal("left as it is: another Revit 2026 is updating", r.Detail);
        });
    }

    [Fact]
    public void TheSummary_CountsEachOutcome_InAFixedOrder_LeavingOutNone()
    {
        var results = new[]
        {
            UpdateResults.Failed("gamma", "boom"),
            UpdateResults.Module("alpha", ModuleLoader.ModuleUpdateOutcome.Updated, "x"),
            UpdateResults.CoreStaged(SemVersion.Parse("1.1.0")),
            UpdateResults.Module("beta", ModuleLoader.ModuleUpdateOutcome.Updated, "x"),
        };

        Assert.Equal("2 updated, 1 staged for restart, 1 failed", UpdateResults.Summary(results));
        Assert.Equal("Nothing was applied", UpdateResults.Summary(Array.Empty<UpdateItemResult>()));
    }
}
