using RadKit.Revit.Core.Ribbon;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-228: a module never builds into a panel RAD·kit did not make. Revit lists every add-in's panels on a tab, so a
/// panel found under the module's name but never made by RAD·kit this session is another add-in's.
/// </summary>
public sealed class PanelOwnershipTests
{
    [Fact]
    public void APanelRadKitMade_MayBeBuiltIntoAgain()
    {
        var ownership = new PanelOwnership();
        ownership.RecordMade("Add-Ins", "Tools");

        Assert.Null(ownership.ForeignPanelReason("Add-Ins", "Tools", "rad.alpha"));
    }

    [Fact]
    public void APanelRadKitDidNotMake_IsAnotherAddInsPanel_AndTheReasonNamesTheTabPanelAndModule()
    {
        var ownership = new PanelOwnership();

        var reason = ownership.ForeignPanelReason("Add-Ins", "Tools", "rad.alpha");

        Assert.NotNull(reason);
        Assert.Contains("'Add-Ins'", reason);
        Assert.Contains("'Tools'", reason);
        Assert.Contains("'rad.alpha'", reason);
        Assert.Contains("another add-in", reason);
    }

    [Theory]
    [InlineData("Add-Ins", "tools")]   // names compare exactly, as Revit's panel lookup does
    [InlineData("Other", "Tools")]     // the same name on another tab is another panel
    public void OnlyThatExactTabAndPanelCountAsMade(string tab, string panel)
    {
        var ownership = new PanelOwnership();
        ownership.RecordMade("Add-Ins", "Tools");

        Assert.NotNull(ownership.ForeignPanelReason(tab, panel, "rad.alpha"));
    }

    [Fact]
    public void WhatIsMade_IsPerRecord()
    {
        new PanelOwnership().RecordMade("Add-Ins", "Tools");

        Assert.NotNull(new PanelOwnership().ForeignPanelReason("Add-Ins", "Tools", "rad.alpha"));
    }
}
