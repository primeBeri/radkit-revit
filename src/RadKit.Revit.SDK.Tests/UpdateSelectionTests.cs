using System;
using System.Linq;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Updates;
using RadKit.Revit.Core.Versioning;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-160 AC#3: the Updates window's selection, WPF-free. Every row Update applies is a checked, checkable row; a
/// module waiting for the Core restart is listed but never checked.
/// </summary>
public sealed class UpdateSelectionTests
{
    private static readonly Guid AlphaGuid = Guid.NewGuid();
    private static readonly Guid BetaGuid = Guid.NewGuid();
    private static readonly Guid BrokenGuid = Guid.NewGuid();
    private static readonly Guid WaitingGuid = Guid.NewGuid();

    private static UpdateRow CoreRow() => new()
    {
        Name = UpdatePlanner.CoreName,
        InstalledVersion = "1.0.0",
        OfferedVersion = "1.1.0",
        SourceName = "share",
        Core = new CoreBundleEntry { Version = SemVersion.Parse("1.1.0"), AssetRef = "RADkit.bundle-1.1.0.zip", SourceName = "share" },
    };

    private static UpdateRow ModuleRow(string id, Guid guid, ModuleState state, bool afterCoreRestart = false) => new()
    {
        Name = id,
        InstalledVersion = "1.0.0",
        OfferedVersion = "1.1.0",
        SourceName = "share",
        Module = new AvailableUpdate(id, "1.0.0", new ModuleCatalogueEntry
        {
            Id = id,
            Version = SemVersion.Parse("1.1.0"),
            RevitYear = 2026,
            AssetRef = $"{id}-1.1.0-revit2026.zip",
            SourceName = "share",
            MinCoreVersion = afterCoreRestart ? "0.9.50" : string.Empty,
        }, guid, state),
        AfterCoreRestart = afterCoreRestart,
        SelectedByDefault = !afterCoreRestart,
    };

    /// <summary>Core, two Active modules, one in Error, and one waiting for the Core restart.</summary>
    private static UpdatePlan Plan() => new(new[]
    {
        CoreRow(),
        ModuleRow("alpha", AlphaGuid, ModuleState.Active),
        ModuleRow("beta", BetaGuid, ModuleState.Active),
        ModuleRow("broken", BrokenGuid, ModuleState.Error),
        ModuleRow("waiting", WaitingGuid, ModuleState.Active, afterCoreRestart: true),
    }, Array.Empty<string>(), ModulesCompared: true);

    private static UpdateSelection.Item Item(UpdateSelection s, string name) => s.Items.Single(i => i.Row.Name == name);

    [Fact]
    public void ByDefault_EveryRowThatCanBeInstalledNowIsChecked_AndTheWaitingRowIsListedButNot()
    {
        var selection = new UpdateSelection(Plan());

        Assert.Equal(new[] { UpdatePlanner.CoreName, "alpha", "beta", "broken", "waiting" }, selection.Items.Select(i => i.Row.Name));
        Assert.Equal(new[] { UpdatePlanner.CoreName, "alpha", "beta", "broken" }, selection.Selected.Select(r => r.Name));
        Assert.False(Item(selection, "waiting").Checkable);
        Assert.True(selection.UnloadsActiveModules);
    }

    // TASK-346: Module Management's Update all opens the Updates window for no one module, as the ribbon's Update Modules
    // does. Every offer the check found that can be installed now is ticked, Core included; the rows are the plan's own,
    // in its order, and a row waiting for the Core restart stays unticked.
    [Fact]
    public void UpdateAll_TicksEveryInstallableOffer_CoreIncluded_AndChangesNothingElse()
    {
        var plan = Plan();

        var selection = new UpdateSelection(plan, onlyModule: null);

        Assert.Equal(plan.Rows, selection.Items.Select(i => i.Row));
        Assert.Equal(plan.DefaultSelection, selection.Selected);
        Assert.Contains(selection.Selected, row => row.IsCore);
        Assert.Equal(plan.Rows.Where(r => !r.AfterCoreRestart), selection.Selected);
    }

    [Fact]
    public void None_SelectsNothing_AndAllAgainSelectsEveryCheckableRow()
    {
        var selection = new UpdateSelection(Plan());

        selection.SetAll(false);
        Assert.Empty(selection.Selected);
        Assert.False(selection.UnloadsActiveModules);

        selection.SetAll(true);
        Assert.Equal(4, selection.Selected.Count);
        Assert.DoesNotContain(selection.Selected, r => r.AfterCoreRestart);
    }

    [Fact]
    public void CoreOnly_SelectsTheCoreRow_AndUnloadsNoModule()
    {
        var selection = new UpdateSelection(Plan());

        selection.SetAll(false);
        selection.Set(Item(selection, UpdatePlanner.CoreName), true);

        Assert.True(Assert.Single(selection.Selected).IsCore);
        Assert.False(selection.UnloadsActiveModules);
    }

    [Fact]
    public void OneModule_LeavesTheOtherModulesAndTheCoreUnselected()
    {
        var selection = new UpdateSelection(Plan());

        selection.SetAll(false);
        selection.Set(Item(selection, "beta"), true);

        Assert.Equal("beta", Assert.Single(selection.Selected).Name);
        Assert.True(selection.UnloadsActiveModules);
    }

    [Fact]
    public void TheErrorModuleAlone_IsSelectable_AndUnloadsNothing()
    {
        // An Error module has nothing loaded to unload: no "save your model" warning for it alone.
        var selection = new UpdateSelection(Plan());

        selection.SetAll(false);
        selection.Set(Item(selection, "broken"), true);

        Assert.Equal(ModuleState.Error, Assert.Single(selection.Selected).State);
        Assert.False(selection.UnloadsActiveModules);
    }

    [Fact]
    public void AWaitingRow_CannotBeChecked()
    {
        var selection = new UpdateSelection(Plan());

        selection.Set(Item(selection, "waiting"), true);

        Assert.False(Item(selection, "waiting").Checked);
        Assert.DoesNotContain(selection.Selected, r => r.Name == "waiting");
    }

    [Fact]
    public void EachRowSaysWhenItApplies_AndAWaitingRowSaysWhichCoreItNeeds()
    {
        // The window's When column; the startup notice's Describe() says the same.
        var rows = new UpdateSelection(Plan()).Items.ToDictionary(i => i.Row.Name, i => i.Row.Timing);

        Assert.Equal("applies at the next Revit start", rows[UpdatePlanner.CoreName]);
        Assert.Equal(string.Empty, rows["alpha"]);
        Assert.Equal("installs without loading it", rows["broken"]);
        Assert.Equal($"after the Core restart (needs {UpdatePlanner.CoreName} 0.9.50)", rows["waiting"]);
    }

    [Fact]
    public void OpenedForOneModule_ChecksOnlyThatModule()
    {
        // TASK-168's row action opens the window this way.
        var selection = new UpdateSelection(Plan(), onlyModule: BrokenGuid);

        Assert.Equal("broken", Assert.Single(selection.Selected).Name);
    }

    [Fact]
    public void OpenedForAModuleWithNoInstallableUpdate_ChecksNothing()
    {
        Assert.Empty(new UpdateSelection(Plan(), onlyModule: WaitingGuid).Selected);
        Assert.Empty(new UpdateSelection(Plan(), onlyModule: Guid.NewGuid()).Selected);
    }

    // TASK-291: a version that stopped Revit here starts unchecked, even when the window opens for its module alone.
    private static UpdateRow CrashedRow() => ModuleRow("alpha", AlphaGuid, ModuleState.Active) with
    {
        SelectedByDefault = false,
        StoppedRevitHere = new ModuleLoadMarker(AlphaGuid, ModuleLoadPhase.OnLoad, "alpha", "1.1.0", @"C:\markers\m"),
    };

    [Fact]
    public void AVersionThatStoppedRevitHere_StartsUnchecked_EvenOpenedForItsModule_AndCanBeChecked()
    {
        var plan = new UpdatePlan(new[] { CrashedRow(), ModuleRow("beta", BetaGuid, ModuleState.Active) },
            Array.Empty<string>(), ModulesCompared: true);

        Assert.Equal("beta", Assert.Single(new UpdateSelection(plan).Selected).Name);
        var forAlpha = new UpdateSelection(plan, onlyModule: AlphaGuid);
        Assert.Empty(forAlpha.Selected);

        forAlpha.Set(Item(forAlpha, "alpha"), true);
        Assert.Equal("alpha", Assert.Single(forAlpha.Selected).Name);
    }
}
