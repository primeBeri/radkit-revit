using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Updates;
using RadKit.Revit.Core.Versioning;
using RadKit.Revit.SDK;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-156: the one Revit-free update plan behind the startup notice and Update Modules, the source
/// check that names the sources that failed, and the throttle stamp written only after a real check.
/// </summary>
public sealed class UpdatePlannerTests : IDisposable
{
    private static readonly SemVersion RunningCore = SemVersion.Parse("1.0.0");
    private const int Year = 2026;
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly string _dir =
        Path.Combine(Path.GetTempPath(), "RadKitTests", "planner-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { /* best effort */ }
    }

    // ------------------------------------------------------------------ fakes and builders

    private sealed class FakeSource : IModuleSource
    {
        private readonly ModuleCatalogueEntry[] _modules;
        private readonly CoreBundleEntry[] _bundles;
        private readonly bool _throws;

        public FakeSource(string name, bool throws = false, ModuleCatalogueEntry[]? modules = null,
            CoreBundleEntry[]? bundles = null)
        {
            Name = name;
            _throws = throws;
            _modules = modules ?? Array.Empty<ModuleCatalogueEntry>();
            _bundles = bundles ?? Array.Empty<CoreBundleEntry>();
        }

        public string Name { get; }
        public int Calls { get; private set; }

        public Task<IReadOnlyList<ModuleCatalogueEntry>> ListAvailableAsync(CancellationToken cancellationToken = default)
        {
            Calls++;
            if (_throws) throw new IOException($"{Name} is unreachable");
            return Task.FromResult<IReadOnlyList<ModuleCatalogueEntry>>(_modules);
        }

        public Task<IReadOnlyList<CoreBundleEntry>> ListCoreBundlesAsync(CancellationToken cancellationToken = default)
        {
            Calls++;
            if (_throws) throw new IOException($"{Name} is unreachable");
            return Task.FromResult<IReadOnlyList<CoreBundleEntry>>(_bundles);
        }

        public Task<Stream> DownloadAsync(ModuleCatalogueEntry entry, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<Stream> DownloadCoreBundleAsync(CoreBundleEntry entry, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private static ModuleCatalogueEntry Entry(string id, string version, string source = "share") => new()
    {
        Id = id,
        Version = SemVersion.Parse(version),
        RevitYear = Year,
        AssetRef = $"{id}-{version}-revit{Year}.zip",
        SourceName = source,
    };

    private static CoreBundleEntry Bundle(string version, string source = "share") => new()
    {
        Version = SemVersion.Parse(version),
        AssetRef = $"RADkit.bundle-{version}.zip",
        SourceName = source,
    };

    private static InstalledModuleVersion Installed(string id, string version, ModuleState state = ModuleState.Active)
        => new(Guid.NewGuid(), id, version, state);

    private static ModuleRecordState Record(ModuleState state, ModuleManifest? manifest) => new()
    {
        DirectoryPath = @"C:\modules\x",
        State = state,
        Manifest = manifest,
    };

    private static ModuleManifest ValidManifest(string id, string version = "1.0.0") => new()
    {
        Guid = Guid.NewGuid(),
        Id = id,
        Name = id,
        Version = version,
        Assembly = "X.dll",
        EntryType = "X.Module",
    };

    // ------------------------------------------------------------------ TASK-168 AC#9: what Module Management shows

    private static UpdateRow ModuleRowFor(Guid guid, string id, string offered, bool afterCoreRestart = false) => new()
    {
        Name = id,
        InstalledVersion = "1.0.0",
        OfferedVersion = offered,
        SourceName = "share",
        Module = new AvailableUpdate(id, "1.0.0", Entry(id, offered), guid, ModuleState.Active),
        AfterCoreRestart = afterCoreRestart,
    };

    [Fact]
    public void OfferedModuleVersions_AreTheModuleRowsInstallableNow_ByGuid()
    {
        var now = Guid.NewGuid();
        var later = Guid.NewGuid();
        var plan = new UpdatePlan(new[]
        {
            new UpdateRow { Name = UpdatePlanner.CoreName, InstalledVersion = "1.0.0", OfferedVersion = "2.0.0", SourceName = "share", Core = Bundle("2.0.0") },
            ModuleRowFor(now, "rad.now", "1.1.0"),
            ModuleRowFor(later, "rad.later", "3.0.0", afterCoreRestart: true),
        }, Array.Empty<string>(), ModulesCompared: true);

        var offered = UpdatePlanner.OfferedModuleVersions(plan);

        Assert.Equal("1.1.0", Assert.Single(offered).Value);
        Assert.True(offered.ContainsKey(now));
    }

    // ------------------------------------------------------------------ TASK-173: one id, two modules

    [Fact]
    public async Task CheckAndPlan_APathEntryForADifferentModule_DoesNotShadowAnotherSourcesEntry()
    {
        // The path source's sidecar says its rad.a is another module: higher, it would win the reduction, fail the
        // identity check, and hide GitHub's genuine 1.5 (V1-31).
        var installed = Installed("rad.a", "1.0.0");
        var github = new FakeSource("github", modules: new[] { Entry("rad.a", "1.5.0", "github") });
        var share = new FakeSource("share", modules: new[] { Entry("rad.a", "2.0.0", "share") with { Guid = Guid.NewGuid() } });

        var (check, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { github, share },
            new[] { installed }, Year, RunningCore, stagedCore: null, Ct);

        var row = Assert.Single(plan.Rows);
        Assert.Equal("1.5.0", row.OfferedVersion);
        Assert.Equal("github", row.SourceName);
        Assert.Equal("'rad.a': share offers a different module under this id (its GUID is not the installed module's), " +
                     "so share's 'rad.a' is not offered (identity conflict). Rename one of the two modules, or remove that " +
                     "module from share.", Assert.Single(plan.Notes));
        Assert.Single(check.IdentityConflicts);
    }

    [Fact]
    public async Task CheckAndPlan_APathEntryWithTheInstalledGuid_IsKept_AndTheHigherGitHubEntryStillWins()
    {
        // A GitHub entry carries no GUID, so it cannot be checked before download: the post-download check names it.
        var installed = Installed("rad.a", "1.0.0");
        var github = new FakeSource("github", modules: new[] { Entry("rad.a", "1.3.0", "github") });
        var share = new FakeSource("share", modules: new[] { Entry("rad.a", "1.2.0", "share") with { Guid = installed.Guid } });

        var (check, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { github, share },
            new[] { installed }, Year, RunningCore, stagedCore: null, Ct);

        Assert.Equal("1.3.0", Assert.Single(plan.Rows).OfferedVersion);
        Assert.Empty(plan.Notes);
        Assert.Empty(check.IdentityConflicts);
    }

    [Fact]
    public async Task CheckAndPlan_AConflictingEntryForAfterTheCoreRestart_IsDroppedToo()
    {
        var installed = Installed("rad.a", "1.0.0");
        var share = new FakeSource("share", modules: new[]
        {
            Entry("rad.a", "1.5.0"),
            Entry("rad.a", "3.0.0") with { MinCoreVersion = "1.1.0", Guid = Guid.NewGuid() },
        });

        var (check, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { share },
            new[] { installed }, Year, RunningCore, stagedCore: SemVersion.Parse("1.1.0"), Ct);

        Assert.Equal("1.5.0", Assert.Single(plan.Rows).OfferedVersion);
        Assert.Empty(check.ModulesAwaitingCore);
        Assert.Single(plan.Notes, n => n.Contains("different module"));
    }

    [Fact]
    public async Task CheckAndPlan_TheSameConflictFromTwoEntries_IsOneNote()
    {
        var installed = Installed("rad.a", "1.0.0");
        var other = Guid.NewGuid();
        var share = new FakeSource("share", modules: new[]
        {
            Entry("rad.a", "2.0.0") with { Guid = other },
            Entry("RAD.A", "2.1.0") with { Guid = other },
        });

        var (check, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { share },
            new[] { installed }, Year, RunningCore, stagedCore: null, Ct);

        Assert.Empty(check.Modules); // both dropped here, not left to Compare's backstop
        Assert.Empty(plan.Rows);
        Assert.Single(plan.Notes);
        Assert.Single(check.IdentityConflicts);
    }

    [Fact]
    public async Task CheckAndPlan_TheIdsMatchIgnoringCase_AndTheNoteUsesTheInstalledId()
    {
        var installed = Installed("Rad.A", "1.0.0");
        var github = new FakeSource("github", modules: new[] { Entry("rad.a", "1.5.0", "github") });
        var share = new FakeSource("share", modules: new[] { Entry("RAD.A", "2.0.0", "share") with { Guid = Guid.NewGuid() } });

        var (check, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { github, share },
            new[] { installed }, Year, RunningCore, stagedCore: null, Ct);

        Assert.Equal("1.5.0", Assert.Single(plan.Rows).OfferedVersion);
        Assert.StartsWith("'Rad.A': share offers", Assert.Single(check.IdentityConflicts));
    }

    [Fact]
    public async Task CheckAndPlan_ARefusedDuplicateFolder_GivesTheIdNoSecondGuid()
    {
        // TASK-173 Pass 1 M-1: a second folder with an owned id is refused (in Error) but still in the snapshot. Its
        // GUID must not make a path entry for it look genuine, or that entry hides the owner's GitHub update.
        var owner = Installed("rad.a", "1.0.0");
        var duplicate = Installed("rad.a", "1.0.0", ModuleState.Error);
        var github = new FakeSource("github", modules: new[] { Entry("rad.a", "1.5.0", "github") });
        var share = new FakeSource("share", modules: new[] { Entry("rad.a", "2.0.0", "share") with { Guid = duplicate.Guid } });

        var (_, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { github, share },
            new[] { owner, duplicate }, Year, RunningCore, stagedCore: null, Ct);

        // (InstalledModuleVersion.From leaves such a folder out since TASK-288; this snapshot is built by hand.)
        var row = Assert.Single(plan.Rows, r => r.Module!.Guid == owner.Guid);
        Assert.Equal("1.5.0", row.OfferedVersion);
        Assert.DoesNotContain(plan.Rows, r => r.SourceName == "share");
    }

    [Fact]
    public async Task Check_WithNoInstalledSnapshot_DropsNothing()
    {
        // A scan that did not finish compares the Core only; with nothing to compare against, nothing is dropped.
        var share = new FakeSource("share", modules: new[] { Entry("rad.a", "2.0.0") with { Guid = Guid.NewGuid() } });

        var check = await UpdateCatalogue.CheckAsync(new IModuleSource[] { share }, Year, RunningCore,
            cancellationToken: Ct, installed: null);

        Assert.Single(check.Modules);
        Assert.Empty(check.IdentityConflicts);
    }

    // ------------------------------------------------------------------ TASK-159 AC#3: after the Core restart

    [Fact]
    public async Task CheckAndPlan_ModuleNeedingTheStagedCore_IsListedAfterTheCoreRestart_NotSelected()
    {
        var source = new FakeSource("share", modules: new[] { Entry("rad.a", "2.0.0") with { MinCoreVersion = "1.1.0" } });

        var (_, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { source },
            new[] { Installed("rad.a", "1.0.0") }, Year, RunningCore, stagedCore: SemVersion.Parse("1.1.0"), Ct);

        var row = Assert.Single(plan.Rows, r => !r.IsCore);
        Assert.True(row.AfterCoreRestart);
        Assert.False(row.SelectedByDefault);
        Assert.False(row.AppliesAtNextStart);
        Assert.DoesNotContain(row, plan.DefaultSelection);
        Assert.Contains("after the Core restart", row.Describe());
    }

    [Fact]
    public async Task CheckAndPlan_ModuleNeedingTheCoreThisCheckOffers_IsListedAfterTheCoreRestart()
    {
        var source = new FakeSource("share",
            modules: new[] { Entry("rad.a", "2.0.0") with { MinCoreVersion = "1.2.0" } },
            bundles: new[] { Bundle("1.2.0") });

        var (_, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { source },
            new[] { Installed("rad.a", "1.0.0") }, Year, RunningCore, stagedCore: null, Ct);

        Assert.True(Assert.Single(plan.Rows, r => r.IsCore).SelectedByDefault);
        Assert.True(Assert.Single(plan.Rows, r => !r.IsCore).AfterCoreRestart);
    }

    [Fact]
    public async Task CheckAndPlan_AnUpdateForNow_AndAHigherOneAfterTheRestart_OffersTheOneForNow_AndNotesTheOther()
    {
        var source = new FakeSource("share", modules: new[]
        {
            Entry("rad.a", "1.5.0"),
            Entry("rad.a", "2.0.0") with { MinCoreVersion = "1.1.0" },
        });

        var (_, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { source },
            new[] { Installed("rad.a", "1.0.0") }, Year, RunningCore, stagedCore: SemVersion.Parse("1.1.0"), Ct);

        var row = Assert.Single(plan.Rows, r => !r.IsCore);
        Assert.Equal("1.5.0", row.OfferedVersion);
        Assert.False(row.AfterCoreRestart);
        Assert.Contains(plan.Notes, n => n.Contains("'rad.a' 2.0.0") && n.Contains("after the Core restart"));
    }

    [Fact]
    public async Task StartupCheck_WithARowForAfterTheCoreRestart_ChecksAgainAtTheNextStart_WhateverTheThrottle()
    {
        var throttle = new UpdateCheckThrottle(Path.Combine(_dir, "last-check.stamp"), TimeSpan.FromHours(6));
        var source = new FakeSource("share", modules: new[] { Entry("rad.a", "2.0.0") with { MinCoreVersion = "1.1.0" } });
        var installed = new[] { Installed("rad.a", "1.0.0") };
        var now = DateTimeOffset.UtcNow;

        var first = await StartupUpdateCheck.RunAsync(throttle, new IModuleSource[] { source }, installed, Year, RunningCore,
            SemVersion.Parse("1.1.0"), now, Ct);
        var second = await StartupUpdateCheck.RunAsync(throttle, new IModuleSource[] { source }, installed, Year,
            SemVersion.Parse("1.1.0"), null, now.AddMinutes(5), Ct); // the restart applied the Core

        Assert.True(first.Stamped);
        Assert.False(second.Throttled);
        Assert.False(Assert.Single(second.Plan!.Rows).AfterCoreRestart); // installable now
    }

    [Fact]
    public async Task StartupCheck_AnUpdateForNow_AndAHigherOneNeedingTheStagedCore_ChecksAgainAtTheNextStart()
    {
        // Direction Check (TASK-159 Task 3): the later version is only a note, but it still waits for the restart.
        var throttle = new UpdateCheckThrottle(Path.Combine(_dir, "last-check.stamp"), TimeSpan.FromHours(6));
        var source = new FakeSource("share", modules: new[]
        {
            Entry("rad.a", "1.5.0"),
            Entry("rad.a", "2.0.0") with { MinCoreVersion = "1.1.0" },
        });
        var now = DateTimeOffset.UtcNow;

        var first = await StartupUpdateCheck.RunAsync(throttle, new IModuleSource[] { source },
            new[] { Installed("rad.a", "1.0.0") }, Year, RunningCore, SemVersion.Parse("1.1.0"), now, Ct);

        Assert.Empty(first.Plan!.AwaitingCore);
        Assert.True(throttle.ShouldCheck(now.AddMinutes(5)));
    }

    [Fact]
    public async Task CheckAndPlan_AnUnreadableModuleWhoseOnlyUpdateNeedsTheStagedCore_StillGetsItsNote()
    {
        var source = new FakeSource("share", modules: new[] { Entry("rad.a", "2.0.0") with { MinCoreVersion = "1.1.0" } });
        var unreadable = Installed("rad.a", "1.0.0", ModuleState.Error) with { ManifestUnreadable = true };

        var (_, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { source }, new[] { unreadable }, Year,
            RunningCore, stagedCore: SemVersion.Parse("1.1.0"), Ct);

        Assert.Empty(plan.Rows);
        // The note names where to reinstall it: Module Management's Add menu (TASK-366).
        Assert.Contains(plan.Notes, n => n.Contains("module.huml could not be read") && n.Contains("Add › Add from zip file…"));
    }

    [Fact]
    public void Notes_AreShownToTheUser_ExceptTheOneAlreadyShown()
    {
        // Production Readiness I-2: the notes were logged at Debug only, so no user saw "reinstall the module".
        var plan = new UpdatePlan(Array.Empty<UpdateRow>(),
            new[] { "'rad.a': its module.huml could not be read, so no update is offered. Fix it, or reinstall the module with Add › Add from zip file… in Module Management.",
                    StagedCoreText.ForVersion(SemVersion.Parse("1.1.0")) },
            ModulesCompared: true);

        var shown = UpdateCheckText.NotesBlock(plan, alreadyShown: StagedCoreText.ForVersion(SemVersion.Parse("1.1.0")));

        Assert.Equal("\n\nNotes:\n  • 'rad.a': its module.huml could not be read, so no update is offered. Fix it, or reinstall the module with Add › Add from zip file… in Module Management.", shown);
        Assert.Equal(string.Empty, UpdateCheckText.NotesBlock(plan with { Notes = Array.Empty<string>() }, null));
    }

    [Fact]
    public void FutureCore_UnknownInstalledCore_IsNone()
        => Assert.Null(UpdateCatalogue.FutureCore(new[] { Bundle("2.0.0") }, Year, installedCore: null, SemVersion.Parse("2.0.0")));

    [Fact]
    public async Task StartupCheck_ModuleNeedingACoreThatIsOnlyOffered_LeavesTheThrottleAlone()
    {
        // Nothing is staged, so a restart alone changes nothing: the usual interval applies.
        var throttle = new UpdateCheckThrottle(Path.Combine(_dir, "last-check.stamp"), TimeSpan.FromHours(6));
        var source = new FakeSource("share",
            modules: new[] { Entry("rad.a", "2.0.0") with { MinCoreVersion = "1.1.0" } }, bundles: new[] { Bundle("1.1.0") });
        var installed = new[] { Installed("rad.a", "1.0.0") };
        var now = DateTimeOffset.UtcNow;

        await StartupUpdateCheck.RunAsync(throttle, new IModuleSource[] { source }, installed, Year, RunningCore, null, now, Ct);
        var second = await StartupUpdateCheck.RunAsync(throttle, new IModuleSource[] { source }, installed, Year, RunningCore,
            null, now.AddMinutes(5), Ct);

        Assert.True(second.Throttled);
    }

    [Fact]
    public async Task Summary_OnlyUpdatesWaitingForTheCore_SaysSo_NotUpToDate()
    {
        var source = new FakeSource("share", modules: new[] { Entry("rad.a", "2.0.0") with { MinCoreVersion = "1.1.0" } });

        var (check, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { source },
            new[] { Installed("rad.a", "1.0.0") }, Year, RunningCore, stagedCore: SemVersion.Parse("1.1.0"), Ct);

        Assert.Empty(plan.InstallableNow);
        Assert.Equal("1 module update(s) available after the RAD·kit Core restart.", UpdateCheckText.Summary(plan, check, 1));
    }

    // ------------------------------------------------------------------ installed snapshot (AC#1)

    [Fact]
    public void InstalledSnapshot_KeepsActiveDisabledAndErrorModules_AndExcludesParseErrorsAndInvalidManifests()
    {
        var invalid = ValidManifest("rad.invalid");
        invalid.Guid = Guid.Empty;
        var records = new[]
        {
            Record(ModuleState.Active, ValidManifest("rad.active")),
            Record(ModuleState.Disabled, ValidManifest("rad.disabled")),
            Record(ModuleState.Error, ValidManifest("rad.error")),
            Record(ModuleState.Error, null),                        // module.huml did not parse
            Record(ModuleState.Error, invalid),                      // parsed, but no usable identity
            Record(ModuleState.Unloaded, ValidManifest("rad.gone")), // mid-operation, not installed state
        };

        var installed = InstalledModuleVersion.From(records);

        Assert.Equal(new[] { "rad.active", "rad.disabled", "rad.error" }, installed.Select(m => m.Id));
        Assert.Equal(new[] { ModuleState.Active, ModuleState.Disabled, ModuleState.Error },
            installed.Select(m => m.State));
    }

    [Fact]
    public void InstalledSnapshot_LeavesOutAFolderRefusedForItsIdentity()
    {
        // TASK-288: a later folder whose id or GUID an earlier folder owns is refused at scan (Error, Manifest kept). It
        // has no identity to update: offered one, Update Modules would stage and swap the refused folder.
        var owner = Record(ModuleState.Active, ValidManifest("rad.a"));
        var sameId = Record(ModuleState.Error, ValidManifest("rad.a"));
        var sameGuidManifest = ValidManifest("rad.b");
        sameGuidManifest.Guid = owner.Manifest!.Guid;
        var sameGuid = Record(ModuleState.Error, sameGuidManifest);

        var installed = InstalledModuleVersion.From(new[] { owner, sameId, sameGuid });

        Assert.Equal(owner.Manifest.Guid, Assert.Single(installed).Guid);
    }

    [Fact]
    public void InstalledSnapshot_AnIdsOwnerAfterARefusedFolder_IsKept_AsTheScanDecides()
    {
        // TASK-288 / the TASK-173 residual: folder 2 is refused (folder 1 owns its GUID) and so owns nothing; folder 3
        // owns 'y'. CatalogueFilter takes the snapshot's first module per id as its owner, so folder 2 must not be in it.
        var x = Record(ModuleState.Active, ValidManifest("x"));
        var refusedManifest = ValidManifest("y");
        refusedManifest.Guid = x.Manifest!.Guid;
        var refused = Record(ModuleState.Error, refusedManifest);
        var y = Record(ModuleState.Active, ValidManifest("y"));

        var installed = InstalledModuleVersion.From(new[] { x, refused, y });

        Assert.Equal(new[] { x.Manifest.Guid, y.Manifest!.Guid }, installed.Select(m => m.Guid));
    }

    [Fact]
    public void InstalledSnapshot_AModuleWhoseManifestStoppedParsing_IsKept_MarkedUnreadable()
    {
        // TASK-159 AC#1: a reload that fails to parse keeps the last good Manifest; the flag says so.
        var unreadable = Record(ModuleState.Error, ValidManifest("rad.unreadable"));
        unreadable.ManifestParseFailed = true;

        var installed = InstalledModuleVersion.From(new[] { Record(ModuleState.Active, ValidManifest("rad.fine")), unreadable });

        Assert.Equal(new[] { false, true }, installed.Select(m => m.ManifestUnreadable));
    }

    // ------------------------------------------------------------------ the plan (AC#1)

    [Fact]
    public void Plan_OffersUpdatesForActiveErrorAndDisabledModules_CoreFirst_AllSelectedByDefault()
    {
        var check = new SourceCheck(
            new[] { Entry("rad.a", "2.0.0"), Entry("rad.e", "2.0.0"), Entry("rad.d", "2.0.0"), Entry("rad.same", "1.0.0") },
            new[] { Bundle("1.1.0") },
            Answered: new[] { "share" }, Failed: Array.Empty<string>());
        var installed = new[]
        {
            Installed("rad.a", "1.0.0"),
            Installed("rad.e", "1.0.0", ModuleState.Error),
            Installed("rad.d", "1.0.0", ModuleState.Disabled),
            Installed("rad.same", "1.0.0"),
        };

        var plan = UpdatePlanner.Plan(check, installed, Year, RunningCore, stagedCore: null);

        Assert.Equal(new[] { "RAD·kit Core", "rad.a", "rad.e", "rad.d" }, plan.Rows.Select(r => r.Name));
        Assert.True(plan.Rows[0].IsCore);
        Assert.Equal(new ModuleState?[] { null, ModuleState.Active, ModuleState.Error, ModuleState.Disabled },
            plan.Rows.Select(r => r.State));
        Assert.Equal(plan.Rows, plan.DefaultSelection);
        Assert.True(plan.ModulesCompared);
    }

    [Theory]
    [InlineData(ModuleState.Active, false, false, "")]                         // unloaded, swapped, reloaded now
    [InlineData(ModuleState.Disabled, false, false, "installs without loading it")] // TASK-159 AC#2
    [InlineData(ModuleState.Error, false, false, "installs without loading it")]
    [InlineData(ModuleState.Error, true, true, "next Revit start")]            // its code is still loaded
    public void Row_AppliesAtNextStart_OnlyForTheCoreAndModulesStillHoldingCode_AndSaysSo(
        ModuleState state, bool holdsCode, bool nextStart, string timing)
    {
        var check = new SourceCheck(new[] { Entry("rad.a", "2.0.0") }, new[] { Bundle("2.0.0") },
            new[] { "share" }, Array.Empty<string>());
        var installed = Installed("rad.a", "1.0.0", state) with { HoldsLoadedCode = holdsCode };

        var plan = UpdatePlanner.Plan(check, new[] { installed }, Year, RunningCore, null);

        var core = plan.Rows.Single(r => r.IsCore);
        var module = plan.Rows.Single(r => !r.IsCore);
        Assert.True(core.AppliesAtNextStart);
        Assert.Contains("next Revit start", core.Describe());
        Assert.Equal(nextStart, module.AppliesAtNextStart);
        if (timing.Length > 0)
            Assert.Contains(timing, module.Describe());
        else
            Assert.DoesNotContain(" — ", module.Describe());
    }

    [Fact]
    public void InstalledSnapshot_CarriesWhetherTheModuleStillHoldsCode()
    {
        var leaked = new object(); // stands in for an ALC an unload did not collect
        var held = Record(ModuleState.Error, ValidManifest("rad.held"));
        held.TrackLeakedLoadContext(new WeakReference(leaked));
        var clean = Record(ModuleState.Error, ValidManifest("rad.clean"));

        var installed = InstalledModuleVersion.From(new[] { held, clean });

        Assert.Equal(new[] { true, false }, installed.Select(m => m.HoldsLoadedCode));
        GC.KeepAlive(leaked);
    }

    [Fact]
    public void Plan_ModuleRowCarriesTheInstalledGuidAndBothVersions()
    {
        var installed = Installed("rad.a", "1.0.0", ModuleState.Error);
        var check = new SourceCheck(new[] { Entry("rad.a", "2.0.0") }, Array.Empty<CoreBundleEntry>(),
            new[] { "share" }, Array.Empty<string>());

        var row = Assert.Single(UpdatePlanner.Plan(check, new[] { installed }, Year, RunningCore, null).Rows);

        Assert.Equal(installed.Guid, row.Module!.Guid);
        Assert.Equal("1.0.0", row.InstalledVersion);
        Assert.Equal("2.0.0", row.OfferedVersion);
        Assert.Equal("share", row.SourceName);
    }

    [Theory]
    [InlineData(null, "1.2.0", true)]     // nothing staged: newer than the running Core → offered
    [InlineData("1.2.0", "1.2.0", false)] // already staged: not offered (nor downloaded) again
    [InlineData("1.1.0", "1.2.0", true)]  // a newer bundle than the staged one → offered
    [InlineData(null, "1.0.0", false)]    // same as the running Core → not offered
    public void Plan_CoreRowIsOfferedOnlyAboveBothTheRunningAndTheStagedCore(
        string? staged, string bundle, bool offered)
    {
        var check = new SourceCheck(Array.Empty<ModuleCatalogueEntry>(), new[] { Bundle(bundle) },
            new[] { "share" }, Array.Empty<string>());

        var plan = UpdatePlanner.Plan(check, Array.Empty<InstalledModuleVersion>(), Year, RunningCore,
            staged is null ? null : SemVersion.Parse(staged));

        Assert.Equal(offered, plan.Rows.Any(r => r.IsCore));
    }

    // ------------------------------------------------------------------ TASK-243: a staged module update is not offered again

    [Theory]
    [InlineData("2.0.0", "2.0.0", false)] // already staged: noted, not offered (nor downloaded) again
    [InlineData("2.1.0", "2.0.0", false)] // a later version is staged: the offered one is moot
    [InlineData("1.5.0", "2.0.0", true)]  // a newer version than the staged one: offered
    [InlineData(null, "2.0.0", true)]     // nothing staged: offered
    public void Plan_AModuleWithAStagedUpdate_IsOfferedOnlyAboveTheStagedVersion(string? staged, string offered, bool isOffered)
    {
        var installed = Installed("rad.a", "1.0.0", ModuleState.Error) with { StagedVersion = staged };
        var check = new SourceCheck(new[] { Entry("rad.a", offered) }, Array.Empty<CoreBundleEntry>(),
            new[] { "share" }, Array.Empty<string>());

        var plan = UpdatePlanner.Plan(check, new[] { installed }, Year, RunningCore, null);

        Assert.Equal(isOffered, plan.Rows.Any(r => r.Module?.Guid == installed.Guid));
        Assert.Equal(!isOffered, plan.Notes.Contains($"'rad.a' {staged} is already staged; it applies at the next Revit start."));
    }

    [Fact]
    public void Plan_AnUpdateAwaitingTheCore_AtOrBelowTheStagedVersion_IsNotListed()
    {
        var installed = Installed("rad.a", "1.0.0", ModuleState.Disabled) with { StagedVersion = "3.0.0" };
        var check = new SourceCheck(Array.Empty<ModuleCatalogueEntry>(), Array.Empty<CoreBundleEntry>(),
            new[] { "share" }, Array.Empty<string>())
        { ModulesAwaitingCore = new[] { Entry("rad.a", "3.0.0") } };

        var plan = UpdatePlanner.Plan(check, new[] { installed }, Year, RunningCore, null);

        Assert.Empty(plan.Rows);
        Assert.Single(plan.Notes, n => n == "'rad.a' 3.0.0 is already staged; it applies at the next Revit start.");
    }

    [Fact]
    public void WithStaged_ReadsAMatchingStagedManifest_AndIgnoresAMissingOneOrAnotherGuids()
    {
        var staged = Installed("rad.a", "1.0.0");
        var foreign = Installed("rad.b", "1.0.0");
        var none = Installed("rad.c", "1.0.0");
        WriteStagedManifest(staged.Guid, staged.Guid, "rad.a", "2.0.0");
        WriteStagedManifest(foreign.Guid, Guid.NewGuid(), "rad.b", "2.0.0"); // its folder holds another module

        var result = InstalledModuleVersion.WithStaged(new[] { staged, foreign, none }, _dir);

        Assert.Equal(new string?[] { "2.0.0", null, null }, result.Select(m => m.StagedVersion).ToArray());
    }

    private void WriteStagedManifest(Guid folder, Guid declared, string id, string version)
    {
        var dir = Path.Combine(_dir, folder.ToString("D"));
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "module.huml"),
            "%HUML v0.2.0\n" +
            $"guid: \"{declared:D}\"\n" +
            $"id: \"{id}\"\n" +
            $"name: \"{id}\"\n" +
            $"version: \"{version}\"\n" +
            "assembly: \"X.dll\"\n" +
            "entry-type: \"X.Module\"\n");
    }

    [Fact]
    public void Plan_UnknownRevitYear_OffersNoCoreRow()
    {
        // The bundle's payload is chosen by year at stage time; without the year it cannot be staged.
        var check = new SourceCheck(Array.Empty<ModuleCatalogueEntry>(), new[] { Bundle("2.0.0") },
            new[] { "share" }, Array.Empty<string>());

        var plan = UpdatePlanner.Plan(check, Array.Empty<InstalledModuleVersion>(), null, RunningCore, null);

        Assert.Empty(plan.Rows);
    }

    [Fact]
    public void Plan_ModuleScanDidNotFinish_ComparesTheCoreOnly()
    {
        var check = new SourceCheck(new[] { Entry("rad.a", "2.0.0") }, new[] { Bundle("2.0.0") },
            new[] { "share" }, Array.Empty<string>());

        var plan = UpdatePlanner.Plan(check, installed: null, Year, RunningCore, null);

        Assert.True(Assert.Single(plan.Rows).IsCore);
        Assert.False(plan.ModulesCompared);
    }

    // ------------------------------------------------------------------ the source check (AC#3, AC#4)

    [Fact]
    public async Task CheckAsync_AThrowingSourceIsNamed_AndTheOthersStillContribute()
    {
        var good = new FakeSource("share", modules: new[] { Entry("rad.a", "2.0.0") }, bundles: new[] { Bundle("2.0.0") });
        var bad = new FakeSource("github", throws: true);

        var check = await UpdateCatalogue.CheckAsync(new IModuleSource[] { bad, good }, Year, RunningCore, cancellationToken: Ct);

        Assert.Equal(new[] { "share" }, check.Answered);
        Assert.Equal(new[] { "github" }, check.Failed);
        Assert.Single(check.Modules);
        Assert.Single(check.CoreBundles);
    }

    // ------------------------------------------------------------------ the startup check and its stamp (AC#2, AC#3)

    private UpdateCheckThrottle Throttle() => new(Path.Combine(_dir, "last-check.stamp"));

    [Fact]
    public async Task StartupCheck_NoSourceAnswered_WritesNoStamp_SoTheNextStartChecksAgain()
    {
        var throttle = Throttle();
        var now = DateTimeOffset.UtcNow;
        var sources = new IModuleSource[] { new FakeSource("share", throws: true), new FakeSource("github", throws: true) };

        var result = await StartupUpdateCheck.RunAsync(
            throttle, sources, new[] { Installed("rad.a", "1.0.0") }, Year, RunningCore, null, now, Ct);

        Assert.False(result.Stamped);
        Assert.True(throttle.ShouldCheck(now.AddMinutes(1)));
    }

    [Fact]
    public async Task StartupCheck_ASourceAnswered_Stamps_AndTheNextStartWithinTheIntervalCallsNoSource()
    {
        var throttle = Throttle();
        var now = DateTimeOffset.UtcNow;
        var source = new FakeSource("share", modules: new[] { Entry("rad.a", "2.0.0") });
        var installed = new[] { Installed("rad.a", "1.0.0") };

        var first = await StartupUpdateCheck.RunAsync(throttle, new IModuleSource[] { source }, installed, Year, RunningCore, null, now, Ct);
        var callsAfterFirst = source.Calls;
        var second = await StartupUpdateCheck.RunAsync(throttle, new IModuleSource[] { source }, installed, Year, RunningCore, null, now.AddHours(1), Ct);

        Assert.True(first.Stamped);
        Assert.Equal("rad.a", Assert.Single(first.Plan!.Rows).Name);
        Assert.True(second.Throttled);
        Assert.Null(second.Plan);
        Assert.Equal(callsAfterFirst, source.Calls);
    }

    [Fact]
    public async Task StartupCheck_ModuleScanDidNotFinish_ChecksTheCore_ButWritesNoStamp()
    {
        var throttle = Throttle();
        var now = DateTimeOffset.UtcNow;
        var source = new FakeSource("share", modules: new[] { Entry("rad.a", "2.0.0") }, bundles: new[] { Bundle("2.0.0") });

        var result = await StartupUpdateCheck.RunAsync(
            throttle, new IModuleSource[] { source }, installed: null, Year, RunningCore, null, now, Ct);

        Assert.True(Assert.Single(result.Plan!.Rows).IsCore);
        Assert.False(result.Stamped);
        Assert.True(throttle.ShouldCheck(now.AddMinutes(1)));
    }

    [Fact]
    public async Task StartupNoticeAndUpdateModules_ListTheSameSet_ForTheSameInputs()
    {
        var sources = new IModuleSource[]
        {
            new FakeSource("share", modules: new[] { Entry("rad.a", "2.0.0"), Entry("rad.e", "3.0.0") }, bundles: new[] { Bundle("1.5.0") }),
            new FakeSource("github", modules: new[] { Entry("rad.d", "1.1.0", "github") }),
        };
        var installed = new[]
        {
            Installed("rad.a", "1.0.0"),
            Installed("rad.e", "1.0.0", ModuleState.Error),
            Installed("rad.d", "1.0.0", ModuleState.Disabled),
        };

        var startup = await StartupUpdateCheck.RunAsync(Throttle(), sources, installed, Year, RunningCore, null, DateTimeOffset.UtcNow, Ct);
        var (_, command) = await UpdatePlanner.CheckAndPlanAsync(sources, installed, Year, RunningCore, null, Ct);

        Assert.Equal(command.Rows.Select(r => r.Describe()), startup.Plan!.Rows.Select(r => r.Describe()));
        Assert.Equal(4, command.Rows.Count);
    }

    // ------------------------------------------------------------------ wording (AC#4)

    [Fact]
    public void Summary_NothingNew_AndEverySourceAnswered_SaysUpToDate()
    {
        var check = new SourceCheck(Array.Empty<ModuleCatalogueEntry>(), Array.Empty<CoreBundleEntry>(),
            new[] { "share" }, Array.Empty<string>());
        var plan = UpdatePlanner.Plan(check, new[] { Installed("rad.a", "1.0.0") }, Year, RunningCore, null);

        Assert.Equal("All 1 module(s) and RAD·kit Core are up to date.", UpdateCheckText.Summary(plan, check, 1));
        Assert.Null(UpdateCheckText.SourceProblems(check));
    }

    [Fact]
    public void Summary_ASourceFailed_NamesIt_AndNeverSaysAllUpToDate()
    {
        var check = new SourceCheck(Array.Empty<ModuleCatalogueEntry>(), Array.Empty<CoreBundleEntry>(),
            new[] { "share" }, new[] { "github", "nas" });
        var plan = UpdatePlanner.Plan(check, new[] { Installed("rad.a", "1.0.0") }, Year, RunningCore, null);

        var summary = UpdateCheckText.Summary(plan, check, 1);

        Assert.DoesNotContain("All", summary);
        Assert.Contains("github", summary);
        Assert.Contains("nas", summary);
        Assert.Contains("github, nas", UpdateCheckText.SourceProblems(check));
    }

    [Theory] // TASK-157 AC#4: one result warning per failed source, whatever the others did
    [InlineData(true)]
    [InlineData(false)]
    public void Summary_NamesEachFailedSourceOnce_WithItsReason_AndNeverUpToDate(bool anotherAnswered)
    {
        var check = new SourceCheck(Array.Empty<ModuleCatalogueEntry>(), Array.Empty<CoreBundleEntry>(),
            anotherAnswered ? new[] { "share" } : Array.Empty<string>(), new[] { "github", "nas" })
        {
            FailureReasons = new Dictionary<string, string>
            {
                ["github"] = "did not answer within 10 s",
                ["nas"] = "The network path was not found.",
            },
        };
        var plan = UpdatePlanner.Plan(check, new[] { Installed("rad.a", "1.0.0") }, Year, RunningCore, null);

        var summary = UpdateCheckText.Summary(plan, check, 1);

        Assert.DoesNotContain("up to date", summary);
        Assert.Equal(1, Occurrences(summary, "github"));
        Assert.Equal(1, Occurrences(summary, "nas"));
        Assert.Contains("github (did not answer within 10 s)", summary);
        Assert.Contains("nas (The network path was not found.)", summary);
    }

    private static int Occurrences(string text, string word)
        => text.Split(word, StringSplitOptions.None).Length - 1;

    [Fact]
    public void Summary_NoSourceAnswered_SaysNothingWasChecked()
    {
        var check = new SourceCheck(Array.Empty<ModuleCatalogueEntry>(), Array.Empty<CoreBundleEntry>(),
            Array.Empty<string>(), new[] { "github" });
        var plan = UpdatePlanner.Plan(check, Array.Empty<InstalledModuleVersion>(), Year, RunningCore, null);

        var summary = UpdateCheckText.Summary(plan, check, 0);

        Assert.StartsWith("No update source could be checked", summary);
        Assert.Contains("github", summary);
    }

    [Fact]
    public void Summary_ModuleScanDidNotFinish_SaysModulesWereNotCompared()
    {
        var check = new SourceCheck(Array.Empty<ModuleCatalogueEntry>(), Array.Empty<CoreBundleEntry>(),
            new[] { "share" }, Array.Empty<string>());
        var plan = UpdatePlanner.Plan(check, installed: null, Year, RunningCore, null);

        Assert.Contains("modules were not compared", UpdateCheckText.Summary(plan, check, 0));
    }

    // ------------------------------------------------------------------ the staged Core's version (AC#1)

    [Fact]
    public void ReadStagedVersion_NothingStaged_IsNull()
    {
        Assert.Null(CoreUpdateStager.ReadStagedVersion(_dir));
    }

    [Fact]
    public void ReadStagedVersion_ReadsTheStagedCoresProductVersion()
    {
        var stagedDir = Path.Combine(_dir, "core");
        Directory.CreateDirectory(stagedDir);
        var realCore = typeof(UpdatePlanner).Assembly.Location;
        File.Copy(realCore, Path.Combine(stagedDir, "RadKit.Revit.Core.dll"));

        Assert.Equal(CoreVersionInfo.Current, CoreUpdateStager.ReadStagedVersion(_dir));
    }

    // ------------------------------------------------------------------ TASK-255: a Core that did not install or start

    private static readonly FailedCore[] FailedTwo = { new(SemVersion.Parse("2.0.0"), 2) };

    [Fact]
    public async Task CheckAndPlan_AFailedCoreIsNotOffered_ButANewerOneStillIs_WithoutANote()
    {
        var source = new FakeSource("share", bundles: new[] { Bundle("2.0.0"), Bundle("3.0.0") });

        var (_, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { source },
            Array.Empty<InstalledModuleVersion>(), Year, RunningCore, stagedCore: null, Ct, failedCores: FailedTwo);

        Assert.Equal("3.0.0", Assert.Single(plan.Rows, r => r.IsCore).OfferedVersion);
        Assert.DoesNotContain(plan.Notes, n => n.Contains("2.0.0"));
    }

    [Fact]
    public async Task CheckAndPlan_OnlyAFailedCoreIsListed_NoCoreRow_AndANoteSaysWhy()
    {
        var source = new FakeSource("share", bundles: new[] { Bundle("2.0.0") });

        var (check, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { source },
            Array.Empty<InstalledModuleVersion>(), Year, RunningCore, stagedCore: null, Ct, failedCores: FailedTwo);

        Assert.DoesNotContain(plan.Rows, r => r.IsCore);
        Assert.Empty(check.CoreBundles);
        var note = Assert.Single(plan.Notes, n => n.Contains("2.0.0"));
        Assert.Contains("did not install or start", note);
        Assert.Contains(CoreUpdateHistory.FailedFileName, note); // how to try it again
    }

    [Fact]
    public async Task CheckAndPlan_ACoreThatFailedOnce_IsStillOffered_WithANote()
    {
        var source = new FakeSource("share", bundles: new[] { Bundle("2.0.0") });

        var (_, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { source },
            Array.Empty<InstalledModuleVersion>(), Year, RunningCore, stagedCore: null, Ct,
            failedCores: new[] { new FailedCore(SemVersion.Parse("2.0.0"), 1) });

        Assert.Equal("2.0.0", Assert.Single(plan.Rows, r => r.IsCore).OfferedVersion);
        Assert.Contains(plan.Notes, n => n.Contains("2.0.0") && n.Contains("offered once more"));
    }

    [Fact]
    public async Task CheckAndPlan_ASkippedCoreBelowTheStagedOne_GetsNoNote()
    {
        var source = new FakeSource("share", bundles: new[] { Bundle("2.0.0") });

        var (_, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { source },
            Array.Empty<InstalledModuleVersion>(), Year, RunningCore, stagedCore: SemVersion.Parse("3.0.0"), Ct,
            failedCores: FailedTwo);

        Assert.DoesNotContain(plan.Notes, n => n.Contains("2.0.0"));
    }

    [Fact]
    public async Task CheckAndPlan_AModuleNeedingOnlyTheFailedCore_IsNotListedForAfterTheCoreRestart()
    {
        var source = new FakeSource("share", modules: new[] { Entry("rad.a", "2.0.0") with { MinCoreVersion = "2.0.0" } },
            bundles: new[] { Bundle("2.0.0") });

        var (_, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { source },
            new[] { Installed("rad.a", "1.0.0") }, Year, RunningCore, stagedCore: null, Ct, failedCores: FailedTwo);

        Assert.Empty(plan.Rows);
    }

    // ------------------------------------------------------------------ TASK-245: a bundle without this year's payload

    [Fact]
    public async Task CheckAndPlan_ABundleForAnotherYearOnly_IsNotOffered_NorTheFutureCore_AndANoteSaysWhy()
    {
        var source = new FakeSource("share", modules: new[] { Entry("rad.a", "2.0.0") with { MinCoreVersion = "2.0.0" } },
            bundles: new[] { Bundle("2.0.0") with { RevitYears = new[] { Year + 1 } } });

        var (check, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { source },
            new[] { Installed("rad.a", "1.0.0") }, Year, RunningCore, stagedCore: null, Ct);

        Assert.Empty(check.CoreBundles);
        Assert.Empty(plan.Rows); // no Core row, and rad.a is not listed "after the Core restart"
        var note = Assert.Single(plan.Notes, n => n.Contains("2.0.0"));
        Assert.Contains($"Revit {Year}", note);
    }

    [Fact]
    public async Task CheckAndPlan_ABundleCarryingThisYear_OrWithYearsUnknown_IsOffered()
    {
        var source = new FakeSource("share", bundles: new[]
        {
            Bundle("2.0.0") with { RevitYears = new[] { Year, Year + 1 } },
            Bundle("3.0.0"),
        });

        var (_, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { source },
            Array.Empty<InstalledModuleVersion>(), Year, RunningCore, stagedCore: null, Ct);

        Assert.Equal("3.0.0", Assert.Single(plan.Rows, r => r.IsCore).OfferedVersion);
    }

    [Fact]
    public async Task CheckAndPlan_ACoreRecordedAsHavingNoPayload_IsNotOffered_AndANoteSaysHowToTryAgain()
    {
        var source = new FakeSource("share", bundles: new[] { Bundle("2.0.0") });

        var (_, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { source },
            Array.Empty<InstalledModuleVersion>(), Year, RunningCore, stagedCore: null, Ct,
            failedCores: new[] { new FailedCore(SemVersion.Parse("2.0.0"), 0) { NoPayload = true } });

        Assert.DoesNotContain(plan.Rows, r => r.IsCore);
        var note = Assert.Single(plan.Notes, n => n.Contains("2.0.0"));
        Assert.Contains($"Revit {Year}", note);
        Assert.Contains(CoreUpdateHistory.UnsupportedFileName, note);
        Assert.DoesNotContain("did not install or start", note);
    }

    [Fact]
    public async Task CheckAndPlan_ANoteFromTheZip_DoesNotSuggestDeletingTheRecord()
    {
        var source = new FakeSource("share", bundles: new[] { Bundle("2.0.0") with { RevitYears = new[] { Year + 1 } } });

        var (_, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { source },
            Array.Empty<InstalledModuleVersion>(), Year, RunningCore, stagedCore: null, Ct);

        Assert.DoesNotContain(CoreUpdateHistory.UnsupportedFileName, Assert.Single(plan.Notes, n => n.Contains("2.0.0")));
    }

    [Fact]
    public async Task CheckAndPlan_ARecordedVersion_ThatAnotherSourcesZipShowsCarryingTheYear_IsOffered()
    {
        var github = new FakeSource("github", bundles: new[] { Bundle("2.0.0", "github") });
        var share = new FakeSource("share", bundles: new[] { Bundle("2.0.0") with { RevitYears = new[] { Year } } });

        var (_, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { github, share },
            Array.Empty<InstalledModuleVersion>(), Year, RunningCore, stagedCore: null, Ct,
            failedCores: new[] { new FailedCore(SemVersion.Parse("2.0.0"), 0) { NoPayload = true } });

        var core = Assert.Single(plan.Rows, r => r.IsCore);
        Assert.Equal("2.0.0", core.OfferedVersion);
        Assert.Equal("share", core.SourceName); // the evidence of the zip, not the record
        Assert.DoesNotContain(plan.Notes, n => n.Contains("2.0.0"));
    }

    [Fact]
    public async Task CheckAndPlan_ABundleWithoutTheYear_ElsewhereFromAnotherSource_LeavesThatOtherBundleOffered()
    {
        var github = new FakeSource("github", bundles: new[] { Bundle("2.0.0", "github") });
        var share = new FakeSource("share", bundles: new[] { Bundle("2.0.0") with { RevitYears = new[] { Year + 1 } } });

        var (_, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { github, share },
            Array.Empty<InstalledModuleVersion>(), Year, RunningCore, stagedCore: null, Ct);

        Assert.Equal("github", Assert.Single(plan.Rows, r => r.IsCore).SourceName);
        Assert.DoesNotContain(plan.Notes, n => n.Contains("2.0.0"));
    }

    [Fact]
    public async Task CheckAndPlan_AnUnsupportedCoreBelowTheOfferedOne_GetsNoNote()
    {
        var source = new FakeSource("share", bundles: new[]
        {
            Bundle("2.0.0") with { RevitYears = new[] { Year + 1 } },
            Bundle("3.0.0") with { RevitYears = new[] { Year } },
        });

        var (_, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { source },
            Array.Empty<InstalledModuleVersion>(), Year, RunningCore, stagedCore: null, Ct);

        Assert.Equal("3.0.0", Assert.Single(plan.Rows, r => r.IsCore).OfferedVersion);
        Assert.DoesNotContain(plan.Notes, n => n.Contains("2.0.0"));
    }

    [Fact]
    public async Task StartupCheck_LeavesOutAFailedCore()
    {
        var source = new FakeSource("share", bundles: new[] { Bundle("2.0.0") });

        var result = await StartupUpdateCheck.RunAsync(Throttle(), new IModuleSource[] { source },
            Array.Empty<InstalledModuleVersion>(), Year, RunningCore, stagedCore: null, DateTimeOffset.UtcNow, Ct,
            failedCores: FailedTwo);

        Assert.DoesNotContain(result.Plan!.Rows, r => r.IsCore);
    }

    // ------------------------------------------------------------------ TASK-291: a version that stopped Revit here

    private static ModuleLoadMarker Marker(Guid guid, string? version, ModuleLoadPhase? phase = ModuleLoadPhase.OnLoad) =>
        new(guid, phase, "rad.a", version, @"C:\markers\" + guid.ToString("N") + "-4242");

    private static UpdatePlan PlanWithMarkers(InstalledModuleVersion installed, string offered, params ModuleLoadMarker[] markers)
    {
        var check = new SourceCheck(new[] { Entry("rad.a", offered) }, Array.Empty<CoreBundleEntry>(),
            new[] { "share" }, Array.Empty<string>());
        return UpdatePlanner.Plan(check, new[] { installed }, Year, RunningCore, null, markers);
    }

    [Fact]
    public void Plan_AnOfferedVersionThatStoppedRevitHere_IsNotSelected_AndANoteAndItsRowSaySo()
    {
        // A start-up rollback restored 1.0.0, whose returned calls clear only 1.0.0's markers: 2.0.0's stays (TASK-178).
        var installed = Installed("rad.a", "1.0.0");
        var marker = Marker(installed.Guid, "2.0.0");

        var plan = PlanWithMarkers(installed, "2.0.0", marker);

        var row = Assert.Single(plan.Rows);
        Assert.False(row.SelectedByDefault);
        Assert.Same(marker, row.StoppedRevitHere);
        Assert.Empty(plan.DefaultSelection);
        var note = Assert.Single(plan.Notes);
        Assert.Contains("'rad.a' 2.0.0", note);
        Assert.Contains("its OnLoad was running", note);
        Assert.Contains(marker.Path, note);
        Assert.Contains("not selected", note);
        Assert.Contains("stopped Revit here before", row.Describe());
    }

    [Fact]
    public void Plan_AVersionThatStoppedRevitInOnRevitStartup_NamesThatCall()
    {
        var installed = Installed("rad.a", "1.0.0");

        var plan = PlanWithMarkers(installed, "2.0.0", Marker(installed.Guid, "2.0.0", ModuleLoadPhase.OnRevitStartup));

        Assert.Contains("its OnRevitStartup was running", Assert.Single(plan.Notes));
    }

    [Fact]
    public void Plan_AVersionAwaitingTheCore_ThatStoppedRevitHere_IsNotedToo()
    {
        var installed = Installed("rad.a", "1.0.0");
        var check = new SourceCheck(Array.Empty<ModuleCatalogueEntry>(), Array.Empty<CoreBundleEntry>(),
            new[] { "share" }, Array.Empty<string>())
        { ModulesAwaitingCore = new[] { Entry("rad.a", "2.0.0") with { MinCoreVersion = "1.5.0" } } };

        var plan = UpdatePlanner.Plan(check, new[] { installed }, Year, RunningCore, null,
            new[] { Marker(installed.Guid, "2.0.0") });

        Assert.NotNull(Assert.Single(plan.Rows).StoppedRevitHere);
        Assert.Contains("'rad.a' 2.0.0", Assert.Single(plan.Notes));
    }

    [Theory]
    [InlineData("1.0.0")] // the installed version's own marker: it was kept out, and says so in its row
    [InlineData(null)]    // an unreadable marker names no version, so it names no offered one either
    [InlineData("1.9.0")]
    public void Plan_AMarkerForAnotherVersion_ChangesNothing(string? markerVersion)
    {
        var installed = Installed("rad.a", "1.0.0");

        var plan = PlanWithMarkers(installed, "2.0.0", Marker(installed.Guid, markerVersion));

        var row = Assert.Single(plan.Rows);
        Assert.True(row.SelectedByDefault);
        Assert.Null(row.StoppedRevitHere);
        Assert.Empty(plan.Notes);
    }

    [Fact]
    public void Plan_AnotherModulesMarker_ChangesNothing()
    {
        var installed = Installed("rad.a", "1.0.0");

        var plan = PlanWithMarkers(installed, "2.0.0", Marker(Guid.NewGuid(), "2.0.0"));

        Assert.True(Assert.Single(plan.Rows).SelectedByDefault);
        Assert.Empty(plan.Notes);
    }

    [Fact]
    public void Plan_AMarkerWrittenWithADifferentSpelling_OfTheSameVersion_StillMatches()
    {
        // The marker holds module.huml's text; the offered version is the source's, normalised by SemVer.
        var installed = Installed("rad.a", "1.0.0");

        var plan = PlanWithMarkers(installed, "2.0.0", Marker(installed.Guid, "2.0.0+build.7"));

        Assert.NotNull(Assert.Single(plan.Rows).StoppedRevitHere);
    }

    // ------------------------------------------------------------------ TASK-289: a download refused as another module

    [Fact]
    public async Task CheckAndPlan_AnEntryRefusedHereAsAnotherModule_IsNotOffered_AndTheShareEntryIs()
    {
        var installed = Installed("rad.a", "1.0.0");
        var refusedAsset = "https://github.com/someone/repo/releases/download/v2.0.0/rad.a-2.0.0-revit2026.zip";
        var github = new FakeSource("github", modules: new[] { Entry("rad.a", "2.0.0", "github") with { AssetRef = refusedAsset } });
        var share = new FakeSource("share", modules: new[] { Entry("rad.a", "1.5.0", "share") with { Guid = installed.Guid } });
        var refused = new RefusedModuleEntry(installed.Guid, Guid.NewGuid(), "rad.a", SemVersion.Parse("2.0.0"), refusedAsset);

        var (check, plan) = await UpdatePlanner.CheckAndPlanAsync(new IModuleSource[] { github, share },
            new[] { installed }, Year, RunningCore, stagedCore: null, Ct, refused: new[] { refused });

        var row = Assert.Single(plan.Rows);
        Assert.Equal("1.5.0", row.OfferedVersion);
        Assert.Equal("share", row.SourceName);
        Assert.Equal(Assert.Single(check.RefusedEntries), Assert.Single(plan.Notes));
    }
}
