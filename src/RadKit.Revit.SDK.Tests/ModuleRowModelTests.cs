using System;
using System.IO;
using Material.Icons;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.UI;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-168 AC#7: the Module Management row as a WPF-free model: what it says and which actions it offers, per state.
/// </summary>
public class ModuleRowModelTests
{
    private static readonly Guid G1 = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000001");

    private static ModuleRecordState Record(ModuleState state, string? error = null, bool parseFailed = false) => new()
    {
        DirectoryPath = Path.Combine(Path.GetTempPath(), "radkit-row-tests", "Alpha"),
        Manifest = new ModuleManifest { Guid = G1, Id = "rad.alpha", Name = "Alpha", Version = "1.2.0" },
        State = state,
        ErrorMessage = error,
        ManifestParseFailed = parseFailed,
    };

    [Fact]
    public void Active_CanReloadAndDisable_AndOpen()
    {
        var row = ModuleRowModel.From(Record(ModuleState.Active), offeredVersion: null, ownsGuid: true);

        Assert.Equal(G1, row.Guid);
        Assert.Equal("Alpha 1.2.0", row.Title);
        Assert.Equal("Active", row.StateText);
        Assert.True(row.CanReload);
        Assert.True(row.CanToggle);
        Assert.Equal("Disable", row.ToggleLabel);
        Assert.Equal("Disable: keep this module unloaded, across restarts, until you enable it", row.ToggleTooltip);
        Assert.True(row.CanOpen);
        Assert.Null(row.FailureReason);
        Assert.False(row.CanUpdate);
        Assert.Null(row.UpdateText);
    }

    [Fact]
    public void Active_WithRibbonNotes_ShowsThem_AndStaysActive()
    {
        // TASK-214: a module whose tab or panel Revit refused is still Active; the row says what is missing.
        var record = Record(ModuleState.Active);
        record.AddNote("Panel 'Tools' on tab 'Alpha' was not added to the ribbon: Revit allows at most 20 custom tabs");
        record.AddNote("Panel 'More' on tab 'Alpha' was not added to the ribbon: Revit allows at most 20 custom tabs");

        var row = ModuleRowModel.From(record, offeredVersion: null, ownsGuid: true);

        Assert.Equal("Active", row.StateText);
        Assert.True(row.CanReload);
        Assert.Null(row.FailureReason);
        Assert.Equal(
            "Panel 'Tools' on tab 'Alpha' was not added to the ribbon: Revit allows at most 20 custom tabs\n" +
            "Panel 'More' on tab 'Alpha' was not added to the ribbon: Revit allows at most 20 custom tabs",
            row.Notes);
    }

    [Fact]
    public void NoNotes_NoRibbonNotesLine_AndANoteIsNotAddedTwice()
    {
        var record = Record(ModuleState.Active);
        Assert.Null(ModuleRowModel.From(record, offeredVersion: null, ownsGuid: true).Notes);

        record.AddNote("same");
        record.AddNote("same");
        Assert.Equal(new[] { "same" }, record.Notes);
    }

    [Fact]
    public void Disabled_OffersEnable_AndNoReload()
    {
        var row = ModuleRowModel.From(Record(ModuleState.Disabled), offeredVersion: null, ownsGuid: true);

        Assert.False(row.CanReload);
        Assert.True(row.CanToggle);
        Assert.Equal("Enable", row.ToggleLabel);
        Assert.Equal("Enable: load this module again, now and at each start", row.ToggleTooltip);
    }

    [Fact]
    public void Error_OffersRetry_ByTheSameRuleAsTheReload()
    {
        // TASK-105 AC#3, AC#9: Retry runs the Error reload; the reason stays on the row.
        var row = ModuleRowModel.From(Record(ModuleState.Error, error: "OnLoad threw"), offeredVersion: null, ownsGuid: true);

        Assert.True(row.CanReload);
        Assert.Equal("Retry", row.ReloadLabel);
        Assert.Equal("OnLoad threw", row.FailureReason);
        Assert.Equal("Reload", ModuleRowModel.From(Record(ModuleState.Active), offeredVersion: null, ownsGuid: true).ReloadLabel);
    }

    [Fact]
    public void Error_ThatNeedsARestart_SaysWhy_BesideItsError_AndOffersNoRetry()
    {
        // Re-check residual 1: an unfinished rollback keeps the failed version's error, which alone reads "fix and retry".
        var record = Record(ModuleState.Error, error: "Module threw during OnRevitStartup().");
        record.RestartRequiredReason = "Its update's rollback could not finish. Restart Revit to finish restoring it.";

        var row = ModuleRowModel.From(record, offeredVersion: null, ownsGuid: true);

        Assert.Equal("Module threw during OnRevitStartup(). Its update's rollback could not finish. Restart Revit to " +
                     "finish restoring it.", row.FailureReason);
        Assert.False(row.CanReload);
    }

    [Fact]
    public void Error_ThatDidNotUnload_OrIsADuplicate_OffersNoRetry()
    {
        var leaked = Record(ModuleState.Error, error: "ALC did not unload");
        leaked.UnloadTimedOut = true;
        Assert.False(ModuleRowModel.From(leaked, offeredVersion: null, ownsGuid: true).CanReload);

        Assert.False(ModuleRowModel.From(Record(ModuleState.Error), offeredVersion: null, ownsGuid: false).CanReload);
    }

    [Fact]
    public void NeverParsed_OffersRetry_ByItsFolder_AndSaysToFixItFirst()
    {
        // TASK-304: no GUID, so no other record can share one; the retry finds it by its folder. The dialog passes
        // OwnsGuid, which is false for a record with no manifest.
        var neverParsed = Record(ModuleState.Error, error: "Failed to parse module.huml: …");
        neverParsed.Manifest = null;
        neverParsed.ManifestParseFailed = true;

        var row = ModuleRowModel.From(neverParsed, offeredVersion: null, ownsGuid: false);

        Assert.True(row.CanReload);
        Assert.Equal("Retry", row.ReloadLabel);
        Assert.Equal("Its module.huml no longer parses. Fix it, then press Retry.", row.RepairHint);
        Assert.False(row.CanToggle); // Disable and Enable act by GUID
    }

    [Fact]
    public void NeverParsed_WaitingForARestart_OffersNoRetry()
    {
        var neverParsed = Record(ModuleState.Error);
        neverParsed.Manifest = null;
        neverParsed.UnloadTimedOut = true;

        Assert.False(ModuleRowModel.From(neverParsed, offeredVersion: null, ownsGuid: false).CanReload);
    }

    [Fact]
    public void Error_ShowsTheReason_AndCanBeDisabled()
    {
        // TASK-290: a module that keeps failing (or was kept out after a crash) can be disabled for good from its row;
        // DisableModule handles a module in Error.
        var row = ModuleRowModel.From(Record(ModuleState.Error, error: "entry-type not found"), offeredVersion: null, ownsGuid: true);

        Assert.Equal("Error", row.StateText);
        Assert.Equal("entry-type not found", row.FailureReason);
        Assert.True(row.CanToggle);
        Assert.Equal("Disable", row.ToggleLabel);
        Assert.True(row.CanOpen);
    }

    [Fact]
    public void ADuplicateCopyInError_CannotBeDisabledFromItsRow()
    {
        // DisableModule finds its module by GUID: from a copy that does not own the GUID it would disable the owner.
        var row = ModuleRowModel.From(Record(ModuleState.Error, error: "Duplicate module"), offeredVersion: null, ownsGuid: false);

        Assert.False(row.CanToggle);
    }

    [Fact]
    public void ADuplicateCopyInError_OffersNoUpdate()
    {
        // TASK-300: Update opens Updates for the GUID, which updates the owner's folder, not this copy.
        var row = ModuleRowModel.From(Record(ModuleState.Error, error: "Duplicate module"), offeredVersion: "2.0.0", ownsGuid: false);

        Assert.False(row.CanUpdate);
        Assert.Null(row.UpdateText);
    }

    [Fact]
    public void AnActiveModule_WhoseGuidACopyShares_StillOffersItsUpdate()
    {
        var row = ModuleRowModel.From(Record(ModuleState.Active), offeredVersion: "2.0.0", ownsGuid: false);

        Assert.True(row.CanUpdate);
    }

    [Fact]
    public void RowsShowing_AreEveryRowWhoseOwnRecordHasTheGuid()
    {
        // TASK-300: RefreshRow took the first row with the GUID and, apart, the first record with it, so with a duplicate
        // folder (sorted by state) a row could be redrawn from the other folder's record, and the other row not at all.
        var copy = Record(ModuleState.Error, error: "Duplicate module");
        var owner = Record(ModuleState.Active);
        var other = Record(ModuleState.Active);
        other.Manifest = new ModuleManifest { Guid = Guid.NewGuid(), Id = "rad.beta", Name = "Beta", Version = "1.0.0" };
        var unparsed = Record(ModuleState.Error, parseFailed: true);
        unparsed.Manifest = null;

        Assert.Equal([1, 2], ModuleRowModel.RowsShowing([other, owner, copy, unparsed], G1));
        Assert.Empty(ModuleRowModel.RowsShowing([unparsed], Guid.Empty));
    }

    [Fact]
    public void Discovered_OffersNoLifecycleAction()
    {
        var row = ModuleRowModel.From(Record(ModuleState.Discovered), offeredVersion: null, ownsGuid: true);

        Assert.False(row.CanReload);
        Assert.True(row.CanToggle); // as before
    }

    [Fact]
    public void AnUnparsedManifest_ShowsTheLastNameWithAParseNote()
    {
        var record = Record(ModuleState.Error, error: "module.huml could not be parsed", parseFailed: true);

        var row = ModuleRowModel.From(record, offeredVersion: null, ownsGuid: true);

        Assert.Equal("module.huml could not be parsed", row.FailureReason);
        Assert.Contains("press Retry", row.RepairHint); // its last manifest names it, so a fix can be retried
        Assert.Contains("Add › Add from zip file…",
            ModuleRowModel.From(record, offeredVersion: null, ownsGuid: false).RepairHint); // a copy cannot be
    }

    [Fact]
    public void NoManifest_IsAParseError_WithNoGuid_OfferingRetryOpenAndRemove()
    {
        var record = new ModuleRecordState
        {
            DirectoryPath = Path.Combine(Path.GetTempPath(), "radkit-row-tests", "Broken"),
            State = ModuleState.Error,
            ErrorMessage = "Failed to parse module.huml: …",
            ManifestParseFailed = true,
        };

        var row = ModuleRowModel.From(record, offeredVersion: null, ownsGuid: false);

        Assert.Equal(Guid.Empty, row.Guid);
        Assert.Equal("(parse error)", row.Title);
        Assert.True(row.CanReload); // by its folder (TASK-304)
        Assert.False(row.CanToggle);
        Assert.False(row.CanUpdate);
        Assert.True(row.CanRemove); // removed by its folder (TASK-171 AC#1)
        Assert.True(row.CanOpen);
    }

    [Theory]
    [InlineData(ModuleState.Active)]
    [InlineData(ModuleState.Disabled)]
    [InlineData(ModuleState.Error)]
    public void EveryKnownModule_CanBeRemoved_WhateverItsState(ModuleState state)
    {
        Assert.True(ModuleRowModel.From(Record(state), offeredVersion: null, ownsGuid: true).CanRemove);
    }

    [Theory]
    [InlineData("1.2.0")]   // the installed version: the update was installed since the check
    [InlineData("1.1.0")]   // older
    [InlineData("garbage")] // unreadable
    public void AnOfferNotAboveTheInstalledVersion_IsNotShown(string offered)
    {
        var row = ModuleRowModel.From(Record(ModuleState.Active), offeredVersion: offered, ownsGuid: true);

        Assert.Null(row.UpdateText);
        Assert.False(row.CanUpdate);
    }

    [Theory]
    [InlineData(ModuleState.Active)]
    [InlineData(ModuleState.Disabled)]
    [InlineData(ModuleState.Error)]
    public void AnOfferedUpdate_IsShownAndOffered_InEveryState(ModuleState state)
    {
        var row = ModuleRowModel.From(Record(state, error: state == ModuleState.Error ? "failed" : null), offeredVersion: "1.3.0", ownsGuid: true);

        Assert.Equal("Update available 1.3.0", row.UpdateText);
        Assert.True(row.CanUpdate);
    }

    // TASK-347: the row's buttons are icons, so each tooltip names the action and its state, and each state has its own icon.

    [Theory]
    [InlineData(ModuleState.Active, "Reload: unload this module and load it again")]
    [InlineData(ModuleState.Error, "Retry: load this module again, after fixing what its error names")]
    public void ReloadTooltip_StartsWithTheAction(ModuleState state, string expected)
    {
        var row = ModuleRowModel.From(Record(state, error: "boom"), offeredVersion: null, ownsGuid: true);

        Assert.Equal(expected, row.ReloadTooltip);
        Assert.StartsWith(row.ReloadLabel + ":", row.ReloadTooltip);
    }

    [Fact]
    public void UpdateTooltip_NamesTheOfferedVersion()
    {
        var row = ModuleRowModel.From(Record(ModuleState.Active), offeredVersion: "1.3.0", ownsGuid: true);

        Assert.Equal("Update to 1.3.0: open Updates with only this module checked", row.UpdateTooltip);
        Assert.Null(ModuleRowModel.From(Record(ModuleState.Active), offeredVersion: null, ownsGuid: true).UpdateTooltip);
    }

    [Theory]
    [InlineData(ModuleState.Active)]
    [InlineData(ModuleState.Disabled)]
    public void ToggleTooltip_StartsWithTheAction(ModuleState state)
    {
        var row = ModuleRowModel.From(Record(state), offeredVersion: null, ownsGuid: true);

        Assert.StartsWith(row.ToggleLabel + ":", row.ToggleTooltip);
    }

    [Fact]
    public void EachStateOfAButton_HasItsOwnIcon()
    {
        var active = ModuleRowModel.From(Record(ModuleState.Active), offeredVersion: null, ownsGuid: true);
        var error = ModuleRowModel.From(Record(ModuleState.Error, error: "boom"), offeredVersion: null, ownsGuid: true);
        var disabled = ModuleRowModel.From(Record(ModuleState.Disabled), offeredVersion: null, ownsGuid: true);

        Assert.Equal(MaterialIconKind.Refresh, active.ReloadIcon);
        Assert.Equal(MaterialIconKind.Restart, error.ReloadIcon);
        // Enable plays the module; Disable is the same glyph struck through, as the owner asked (TASK-366).
        Assert.Equal(MaterialIconKind.Play, active.ToggleIcon);
        Assert.True(active.ToggleIconStruck, "Disable's play glyph is not struck through.");
        Assert.Equal(MaterialIconKind.Play, disabled.ToggleIcon);
        Assert.False(disabled.ToggleIconStruck, "Enable's play glyph is struck through.");
    }
}
