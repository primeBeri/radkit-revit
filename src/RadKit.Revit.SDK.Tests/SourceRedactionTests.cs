using System;
using RadKit.Revit.Core.Config;
using RadKit.Revit.Core.Diagnostics;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-328: Copy Diagnostics leaves the machine, so the warnings it quotes never carry a configured source's share path
/// or repository; the log and the Updates window keep them for the admin here.
/// </summary>
public sealed class SourceRedactionTests
{
    private static UpdateSourceConfig PathSource(string location, string name = "") =>
        new() { Type = UpdateSourceConfig.PathType, Location = location, Name = name };

    private static UpdateSourceConfig GitHubSource(string repo, string name = "") =>
        new() { Type = UpdateSourceConfig.GitHubRepoType, Repo = repo, Name = name };

    [Fact]
    public void APathSourcesLocation_ReadsAsItsLabel()
    {
        var redaction = SourceRedaction.For([PathSource(@"\\nas\radkit", "nas")]);

        Assert.Equal("Access to the path '[path source 'nas']' is denied.",
            redaction.Apply(@"Access to the path '\\nas\radkit' is denied."));
    }

    [Fact]
    public void APathUnderTheLocation_KeepsOnlyItsTail()
    {
        var redaction = SourceRedaction.For([PathSource(@"\\nas\radkit\", "nas")]); // a trailing separator as configured

        Assert.Equal(@"Could not find '[path source 'nas']\rooms-1.2.0.zip'.",
            redaction.Apply(@"Could not find '\\NAS\RadKit\rooms-1.2.0.zip'.")); // Windows paths ignore case
    }

    [Fact]
    public void ALocationWithAVariable_IsHiddenInItsExpandedFormToo()
    {
        var expanded = Environment.ExpandEnvironmentVariables(@"%TEMP%\radkit-share");
        var redaction = SourceRedaction.For([PathSource(@"%TEMP%\radkit-share", "local")]);

        Assert.Equal("[path source 'local'] / [path source 'local']",
            redaction.Apply($@"%TEMP%\radkit-share / {expanded}"));
    }

    [Fact]
    public void AnUnnamedSource_WhoseLogNameIsItsLocation_ReadsAsUnnamed()
    {
        // An unnamed source is named by its location in the log (DisplayName), so the label cannot be its name.
        var redaction = SourceRedaction.For([PathSource(@"\\nas\radkit")]);

        Assert.Equal(@"Update source [path source (unnamed)] could not be checked",
            redaction.Apply(@"Update source \\nas\radkit could not be checked"));
    }

    [Fact]
    public void AGitHubSourcesRepo_ReadsAsItsLabel()
    {
        var redaction = SourceRedaction.For([GitHubSource("acme/private-tools")]);

        Assert.Equal("Update source [github-repo source (unnamed)] could not be checked: 404 for repos/[github-repo source (unnamed)]/releases",
            redaction.Apply("Update source acme/private-tools could not be checked: 404 for repos/acme/private-tools/releases"));
    }

    [Fact]
    public void ALabelHoldingAnotherSourcesLocation_IsNotRedactedAgain()
    {
        // One pass: a label is never searched for another source's location.
        var redaction = SourceRedaction.For([PathSource(@"\\nas\a", "x"), PathSource("x", "inner")]);

        Assert.Equal("[path source 'x']", redaction.Apply(@"\\nas\a"));
    }

    [Fact]
    public void TheLongestLocationWins_WhenOneHoldsAnother()
    {
        var redaction = SourceRedaction.For([PathSource(@"\\nas\radkit", "outer"), PathSource(@"\\nas\radkit\beta", "beta")]);

        Assert.Equal("[path source 'beta'] and [path source 'outer']", redaction.Apply(@"\\nas\radkit\beta and \\nas\radkit"));
    }

    [Fact]
    public void NoSources_OrEmptyValues_LeaveTheTextAlone()
    {
        Assert.Equal("anything", SourceRedaction.For(null).Apply("anything"));
        Assert.Equal("anything", SourceRedaction.For([PathSource("  "), GitHubSource("")]).Apply("anything"));
    }
}
