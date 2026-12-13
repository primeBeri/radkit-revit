using System.Linq;
using RadKit.Revit.Core.Config;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>TASK-177 (N-21): path locations must be fully qualified, and duplicate display names are flagged.</summary>
public class UpdateSourceHardeningTests
{
    private static UpdateSourceConfig PathSource(string location, string name = "") =>
        new() { Type = UpdateSourceConfig.PathType, Location = location, Name = name };

    [Theory]
    [InlineData(@"RadKitStore")]
    [InlineData(@"modules\store")]
    [InlineData(@"\RadKitStore")]      // rooted, but relative to the current drive
    [InlineData(@"C:RadKitStore")]     // drive-relative
    [InlineData(@"%RADKIT_UNSET_177%\store")]
    public void Validate_PathLocationNotFullyQualified_IsAProblemNamingTheEntry(string location)
    {
        var problem = PathSource(location, name: "Office share").Validate();

        Assert.NotNull(problem);
        Assert.Contains("'Office share'", problem);
        Assert.Contains("fully qualified", problem);
    }

    [Theory]
    [InlineData(@"C:\RadKit\Store")]
    [InlineData(@"\\server\share\RadKit Modules")]
    [InlineData(@"%TEMP%\RadKitStore")]
    public void Validate_FullyQualifiedPathLocation_IsValid(string location)
    {
        Assert.Null(PathSource(location).Validate());
    }

    [Fact]
    public void ApplyFallbacks_RelativePathSource_IsSkippedWithOneWarning()
    {
        var config = CoreConfig.CreateDefault();
        config.Sources.Add(PathSource(@"C:\Store", "good"));
        config.Sources.Add(PathSource(@"relative\store", "bad"));

        var problems = config.ApplyFallbacks();

        Assert.Equal("good", Assert.Single(config.Sources).Name);
        Assert.Single(problems, p => p.Contains("'bad'"));
    }

    [Fact]
    public void ApplyFallbacks_DuplicateDisplayNames_GiveOneWarningNamingEach()
    {
        var config = CoreConfig.CreateDefault();
        config.Sources.Add(new UpdateSourceConfig { Type = UpdateSourceConfig.GitHubRepoType, Repo = "owner/one", Name = "Office" });
        config.Sources.Add(PathSource(@"C:\Store", "office"));
        config.Sources.Add(PathSource(@"\\server\a", "Team"));
        config.Sources.Add(PathSource(@"\\server\b", "Team"));
        config.Sources.Add(PathSource(@"\\server\c", "Unique"));

        var problems = config.ApplyFallbacks();

        var warning = Assert.Single(problems, p => p.Contains("display name"));
        Assert.Contains("'Office'", warning);
        Assert.Contains("'Team'", warning);
        Assert.DoesNotContain("Unique", warning);
        Assert.Equal(5, config.Sources.Count);   // a warning, not a skip
    }

    [Fact]
    public void ApplyFallbacks_DistinctDisplayNames_GiveNoDuplicateWarning()
    {
        var config = CoreConfig.CreateDefault();
        config.Sources.Add(PathSource(@"\\server\a"));
        config.Sources.Add(PathSource(@"\\server\b"));

        Assert.DoesNotContain(config.ApplyFallbacks(), p => p.Contains("display name"));
    }

    [Fact]
    public void TheCoreConfigDocExample_LoadsWithNoProblems_AndKeepsBothSources()
    {
        // TASK-177 AC#4: the documented example is copied by users, so it must parse exactly as shown.
        var doc = System.IO.File.ReadAllText(System.IO.Path.Combine(TestAssets.RepoRoot, "docs", "conventions", "core-config.md"));
        var start = doc.IndexOf("```huml", doc.IndexOf("## Example", System.StringComparison.Ordinal), System.StringComparison.Ordinal) + "```huml".Length;
        var example = doc[start..doc.IndexOf("```", start, System.StringComparison.Ordinal)];
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"radkit-doc-example-{System.Guid.NewGuid():N}.huml");
        System.IO.File.WriteAllText(path, example.TrimStart());
        try
        {
            var config = ConfigLoader.Load(path, out var problems);

            Assert.Empty(problems);
            Assert.Equal(2, config.Sources.Count);
            Assert.Equal(@"\\server\share\RadKit Modules", config.Sources[1].Location);
        }
        finally
        {
            System.IO.File.Delete(path);
        }
    }

    [Fact]
    public void ApplyFallbacks_ASkippedEntry_DoesNotCountTowardsDuplicates()
    {
        var config = CoreConfig.CreateDefault();
        config.Sources.Add(PathSource(@"\\server\a", "Team"));
        config.Sources.Add(PathSource(@"relative", "Team"));

        Assert.DoesNotContain(config.ApplyFallbacks(), p => p.Contains("display name"));
    }
}
