using System;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Ribbon;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-309: a module's ribbon state (its panels and what they were built from) is keyed by its GUID, which its live items
/// are named after, not by its folder, so a folder renamed or reinstalled under another name shows and diffs its panels.
/// </summary>
public class RibbonStateKeyTests
{
    private static readonly Guid G1 = Guid.Parse("cccccccc-0000-0000-0000-000000000309");

    private static ModuleRecordState Record(string folder, Guid? guid) => new()
    {
        DirectoryPath = $@"X:\Modules\{folder}",
        Manifest = guid is { } g ? new ModuleManifest { Guid = g, Id = "rad.alpha", Name = "Alpha", Version = "1.0.0" } : null,
    };

    [Fact]
    public void TheSameModuleInAnotherFolder_HasTheSameKey()
        => Assert.Equal(RibbonStateKey.Of(Record("Alpha", G1)), RibbonStateKey.Of(Record("Alpha-renamed", G1)));

    [Fact]
    public void AnotherModule_HasAnotherKey()
        => Assert.NotEqual(RibbonStateKey.Of(Record("Alpha", G1)), RibbonStateKey.Of(Record("Alpha", Guid.NewGuid())));

    [Fact]
    public void AModuleWithNoManifestOrNoGuid_IsKeyedByItsFolder_ApartFromAnyGuid()
    {
        Assert.NotEqual(RibbonStateKey.Of(Record("Alpha", null)), RibbonStateKey.Of(Record("Beta", null)));
        Assert.Equal(RibbonStateKey.Of(Record("Alpha", null)), RibbonStateKey.Of(Record("Alpha", Guid.Empty)));
        Assert.NotEqual(RibbonStateKey.Of(Record(G1.ToString("D"), null)), RibbonStateKey.Of(Record("Alpha", G1)));
    }
}
