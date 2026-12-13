# History: .claude/rules/updater.md

RV1-F (Updater v1) decisions. Source-model design record: `docs/decisions/2026-07-05-update-sources-model.md`
(UP-01/TASK-083).

## Staging · shared staging area and crash-safe reconciliation
- **Date / task:** UP-03 · TASK-092.
- **Rule now:** `updater.md` › *Staging and crash-safe reconciliation*.
- **Why:** `Updates/UpdateStaging.cs` is the shared mechanism for the module updater (UP-05) and core
  self-update (UP-06). Null year → un-scoped root, same convention as every year-scoped store. `App.OnStartup`
  step 3b runs `Reconcile` before `LoadAllWithoutStartup` scans. `StageFromZip`'s zip-slip guard was the 4th
  `PathContainment` call site. Reconcile re-validates because disk content can rot or be tampered with between
  sessions. Journal `begin` recovery: if the target vanished but the backup is complete, the rename beat the
  step write. Backups outside `Modules\` because the scanner loads any subdirectory with `module.huml` as a
  duplicate module. `FindInstalledDirectoryByGuid` treats an unparseable installed `module.huml` as not a
  candidate; a fresh install uses the manifest `id` (path-safe by `Validate()`, contained anyway).
  `ManifestHuml.Options` (kebab-case + `GuidConverter` + `LenientEnumConverterFactory`) is shared by
  `ModuleLoader` and the reconciler so the two parsers cannot drift. The failed-unload → "restart to complete
  the update" wiring was assigned to UP-05/TASK-094.
- **Evidence:** `UpdateStagingTests` (headless).
- **Rejected:** Deleting rejected content (quarantined instead, as evidence); merging a partial target.
- **Superseded entries:** —

## Sources · `IModuleSource` layer
- **Date / task:** UP-02 · TASK-091.
- **Rule now:** `updater.md` › *Sources*.
- **Why:** `Updates/`: `IModuleSource` (`ListAvailableAsync` → `ModuleCatalogueEntry`s; `DownloadAsync` →
  seekable Stream), `GitHubReleasesSource`, `FileSystemSource`, `UpdateAssetName`, `CatalogueFilter`,
  `UpdateCatalogue`. Config: `sources::` + `check-for-updates` in config.huml (`UpdateSourceConfig`,
  soft-skip validation — see huml rules); `store-url` deprecated. Try/catch inside sources would hide the seam
  the tests pin. `CatalogueFilter.Reduce` order: year → sidecar compat fields → highest-version-per-id by
  SemVer precedence. Null year never drops entries (the compatibility-gate convention); malformed sidecar
  `min-core-version` drops with a warning (mirror of the gate's unreadable-gate-must-not-be-ignored contract).
  GitHub: one release may carry several modules/years, so the filename is authoritative; `TryParse` anchors
  from the right and picks the right-most hyphen whose suffix is valid SemVer, so hyphenated ids and
  dotted prerelease tags stay unambiguous (not a hyphen before a digit in a tag: corrected by TASK-248). Prerelease channels are post-V1. Cache dir is
  `UpdateCatalogue.DefaultCacheDirFor(year)`. Private-repo auth is post-V1. GitHub GUID is null; identity is
  verified post-download (design note §2).
- **Evidence:** `UpdateAssetNameTests`, `CatalogueFilterTests`, `FileSystemSourceTests`,
  `GitHubReleasesSourceTests`.
- **Rejected:** Release tag as version authority; polymorphic source config.
- **Superseded entries:** —

## Startup check · notify-only
- **Date / task:** UP-04 · TASK-7.
- **Rule now:** `updater.md` › *Notify-only startup check*.
- **Why:** Flow: `App.StartUpdateCheck` (step 9, after all startup work) → `Task.Run` → throttle → gather →
  `UpdateChecker.Compare` → Output-window notification. A bare `CoreOutputChannel.WriteLine` from framework
  code writes nothing because `OutputHistory.AppendEntry` needs an open block; the notification is a real
  `BeginCommand("Update check")` … `EndCommand` block written in one dispatcher hop (`WriteUpdateNotification`
  via one `Dispatcher.InvokeAsync`). The snapshot is `SnapshotModules` + manifest projection. Throttle is a V1
  constant with injected time for tests. Not-installed catalogue modules are Module-Store territory. Core
  self-version notify rides UP-06 (TASK-095).
- **Evidence:** —
- **Rejected:** Auto-apply in this slice.
- **Superseded entries:** —

## In-session update · `UpdateModulesCommand` → `ModuleLoader.UpdateModule`
- **Date / task:** UP-05 · TASK-094.
- **Rule now:** `updater.md` › *In-session module update*.
- **Why:** Command sits in the Core ribbon stacked beside Modules. The `StageFromZip` installed-GUID check is
  the design note's post-download identity check. The staged-on-timeout message is the UP-03 promise.
  `InSessionApply` handle with `Commit()`/`Rollback()` (restore + reload previous version) is what makes
  "failures leave the installed version untouched" true for a bad-but-valid-looking package; a crash between
  swap and commit is recovered by the same journal state machine (swap-done → keep new). `IsOperationInProgress`
  is the flag the dev watcher's INT-01 guard reads. Synchronous UI-thread download is a deliberate V1 trade;
  progress-pumped async download is backlog polish.
- **Evidence:** `UpdateModule` and the command are Revit-bound — smoke-verified; the staging half
  (`BeginApplyStagedNow`/Commit/Rollback) is headless-pinned in `UpdateStagingTests`.
- **Rejected:** Dead-end Error on unload timeout; forking `FinishReload`.
- **Superseded entries:** —

## Core self-update · staged by Core, applied by the bootstrap at next start
- **Date / task:** UP-06 · TASK-095.
- **Rule now:** `updater.md` › *Core self-update*.
- **Why:** Since TASK-095 `RadKit.Revit.Bootstrap` is the `.addin` entry assembly. Core references Bootstrap
  for deployment and shared validation statics only; loading Core into the Default ALC keeps identity
  unchanged for modules, the ALC whitelist and the integration tests' two-copies-resolve-to-one behaviour.
  `RevitApiReferenceMatchesYear` is the PEReader trick from `build.md`, so a 2025 payload can never land in a
  2026 host. Backup copies rather than moves so the install dir is never in a hole. `backup-done` → restore is
  the crash-mid-overlay fallback. Overlay leaving dropped files is noted in the class doc. `CoreUpdateStager`
  validates richly (clear exception to the command); the bootstrap re-validates minimally. The .addin entry
  moving from Core.dll to Bootstrap.dll is why Bootstrap's csproj carries the same sign target.
- **Evidence:** S6 smoke finding 2026-07-05: the stager assumed a bare `Contents/{year}/` root and staged
  nothing from a real bundle (`pack-bundle.ps1` zips the `.bundle` folder itself, the ApplicationPlugins
  layout); both shapes now pinned in `CoreUpdateStagerTests`. `CoreUpdateTests` covers the apply.
- **Rejected:** A separate core-repo config field; a `*.journal` in the staging root for the core apply (the
  module reconciler would eat it); moving files to backup.
- **Superseded entries:** —

## TASK-162 (2026-12-08): rollback on the restart path

- **Replaced:** "the reconciler has no rollback" and "`swap-done` → finish cleanup". `ApplyStaged` deleted
  the backup and journal at swap-done, so an update whose `OnLoad`/`OnRevitStartup` threw left the module
  broken (V1-11, audit CQ-03).
- **Now:** one `ApplyTransaction` for both appliers; the start-up apply is pending until two startup steps
  confirm it. Owner decision: a journal left at `swap-done` rolls back (alternative rejected: keep the new
  version and rely on TASK-178's crash marker).
- **Journal markers** (`committed`, `rolling-back`, `new-quarantined`, header `had-previous`) were added
  after walking every crash point: without them a crash mid-commit or mid-rollback looked like a finished
  swap. The Direction Check found two more hazards, both fixed and pinned: a cross-volume backup move
  (copy + delete before `backup-done`) whose crash discarded the complete backup, and an unjournalled undo
  that could delete an already-restored previous version.
- **Disabled modules:** their start-up update is committed; rolling back an update that never ran was
  judged worse than a later Enable failing like any load failure.

## TASK-156 (2026-12-08): one update plan, stamp only after a real check

- **Replaced:** "isolate failures only in `UpdateCatalogue.GatherAsync`" (now `CheckAsync`, one pass that
  also returns the module and Core lists and names the failed sources) and "Throttle with
  `UpdateCheckThrottle`" (the stamp was written even when no source answered, so a failed check
  suppressed the next one for 6 h; V1-08).
- **Why a planner:** the startup notice compared every module with a manifest, Update Modules only Active
  ones, and each picked the Core bundle itself, so they could list different sets (V1-07). Both now call
  `UpdatePlanner.CheckAndPlanAsync`; the offered set includes Disabled and Error modules with a GUID and an
  id (not a full `Validate()`: an update can fix an invalid ribbon entry).
- **Stamp rule, a minor call recorded on the task:** stamp when at least one source answered and the scan
  finished. Stamping only when every source answered was rejected: a permanently broken share would make
  every start re-query GitHub. After a failed or skipped LoadModules step the Core is still compared,
  without a stamp (TASK-145 Pass 1 M-4).
- **Removed:** the `UpdateChecker.Compare` bullet; it listed what `UpdateCheckerTests` already pins.

## TASK-159 (2026-12-09): inactive modules in session, updates after the Core restart, a held folder

- **Replaced:** "`CatalogueFilter.Reduce` is the single reduction" (it dropped every entry whose
  `min-core-version` was above the running Core, so an update needing the Core already staged vanished;
  `Partition` keeps it for after the restart, `Reduce` delegates to it).
- **Added, the held folder:** the RC-31 leg on Revit 2026 held a file open in an Active module's folder.
  `ApplyTransaction.Begin`'s first step (the rename aside) threw, the `IOException` escaped `UpdateModule`,
  and the module stayed unloaded for the session with a begin-only journal (recovery at the next start was
  fine). Nothing has moved when the rename fails, so the journal is now dropped and
  `ModuleFolderInUseException` lets both in-session paths reload or keep the module and report
  StagedForRestart. A holder with `FileShare.None` would also break the reload's shadow copy; the tests and
  the leg use a read share, the realistic case (an editor), which is enough to block the rename.
- **Recheck marker, a minor call:** written only when the Core a waiting row needs is **staged**. A Core that
  is only offered would make every start check until the user installs it; the throttle applies then.
- **Inactive modules:** swapped without loading, and committed without a trial load, as the start-up
  reconciler already did for a Disabled module. An Error module whose ALC is still held (TASK-207) stays
  staged for restart.

## A bounded, off-thread source check · updater-sources.md split out
- **Date / task:** 2026-12-09 · TASK-157 (V1-13, V1-15; audit N-02, CQ-05)
- **Rule now:** `updater-sources.md` › Sources (first bullet); `updater.md` › In-session (the threading bullet)
- **Why:** Update Modules ran the check sync-over-async on the UI thread with no overall bound, one source after
  another; `FileSystemSource` lists synchronously, so a dead UNC share froze Revit for as long as Windows waited
  (20 s or more per listing, twice per source: modules and Core bundles). Now `CheckAsync` runs every source's
  `ListAsync` at once on the thread pool and returns at the bound (10 s), abandoning a blocked listing; a path
  source lists its folder once. Update Modules waits behind `ModalProgress` (a modal, cancellable progress window
  whose message loop keeps Revit responsive).
- **Evidence:** `UpdateCatalogueTests` (abandoned at a 300 ms bound in 303 ms; cancelled in 108 ms with a source
  blocked; one warning per failed source through a collecting sink; one listing). Revit leg (2026, 2027, 2025):
  `\\10.255.255.1\radkit` plus a github-repo source behind a dead HTTPS_PROXY; progress window at 0.12 s, 91/91
  WM_NULL probes answered during the check, result at 10.3 s naming each source once, Cancel closed in 0.11 s.
- **Split:** `updater.md` was 8.7 KB, over budget; the sources and startup-check sections moved to
  `updater-sources.md`, loaded only for the source, catalogue, planner and check files, the command and `App.cs`.
- **Rejected:** a per-source timeout only (N sources × the timeout is no bound); cancelling a blocked
  `Directory.EnumerateFiles` (it cannot be cancelled, only abandoned).
- **Superseded entries:** the TASK-158 entry's pointer to "updater.md › the sync-over-async bullet" now means the
  threading bullet of `updater.md` › In-session.

## TASK-164 (2026-12-09): Core self-update keeps its backup until the new Core starts

- **Replaced (updater-core.md, compatibility.md):** "Recovery: `copy-done` → keep new". A `copy-done` journal left at
  the next start now means the new Core's start was never confirmed (Revit ended during it), so the backup is restored,
  as for the new `start-failed` step. Before, a Core that could not start stayed installed with no way back.
- **Added:** never a downgrade, on both sides (the stager refuses a bundle not newer than the running Core, or not the
  version its name says, or needing a newer Bootstrap; the Bootstrap quarantines a staged Core not newer than the
  installed one); `bootstrap.status` for what the user sees, claimed once by Core.
- **Measured:** a Core the runtime fails to load (`BadImageFormatException` on a metadata-only assembly) still keeps
  its file open for the life of the process: the second `Apply` in the same process deferred with "in use by another
  process". Hence the rule line on reading versions from metadata, and why the headless restore test starts from the
  journal state rather than after the failed hand-off.

## 2026-12-10, TASK-237: downloads routed by source instance

`UpdateModulesFlow` found the download's source with `sources.First(s => s.Name == entry.SourceName)`, so with two
sources sharing a `name:` every download went to the first. Path entries hid it (`FileSystemSource` opens the entry's
absolute path whichever instance runs), a GitHub source listed first did not. `CheckAsync` now stamps each entry and
Core bundle with its source and `UpdateDownloads.Open` downloads through it; `UpdateDownloadsTests` pins a path and a
GitHub source named "Shared". Added the `updater-sources.md` line, since the next download path (Module Management's
row action, TASK-168) is the likeliest place to bring the lookup back.

## 2026-12-10, TASK-163: one rule for when `Commit()` runs

**Corrected:** the in-session line read "`BeginApplyStagedNow` → `Commit()` only after `LoadModule` reaches Active".
`UpdateModule` followed it and committed before `FinishReload`, where `OnRevitStartup` runs, so a throw there left the
module in Error with its backup already deleted, reported Updated. Start-up (TASK-162) already waited for
`OnRevitStartup`. The rule is now one line for both paths, and the in-session rollback goes through the start-up's
`RollBackUpdate`. A swap that throws part-way is undone in session through the journal's own recovery
(`RecoverInterruptedApply`). The review found that "staged for restart" was a lie when the swap had consumed the staged
copy before its `swap-done` line failed, so the recovery now reports what it found (`InterruptedApplyRecovery`), and an
unfinished recovery never reloads (the disk may hold the unconfirmed version). `MoveDirectory` already fell back to
copy-and-delete only across volumes; a characterisation test pins it.

## 2026-12-10, TASK-117: the Core apply removes what the new Core dropped

**Replaced:** "The overlay leaves dropped files behind (accepted)." The Bootstrap is never self-updated, so the 1.0
apply's semantics hold for every 1.x install: if 1.0 shipped the overlay, a dropped file would linger for all of 1.x
and could hide a missing-runtime bug (the TASK-112 class). The install directory may be `Addins\{year}`, shared with
other add-ins, so mirroring the payload was rejected. Instead the apply reuses TASK-112's dev-deploy list
(`RadKit.deployed-files.txt`) as the owned-file manifest. Core's build now writes it into the payload, and the
installed copy (from the dev deploy or the previous bundle) is the previous one. Rejected:
- a new file name, which would leave dev installs without a previous list;
- deleting with only one list, which would delete from a pre-manifest install by guesswork;
- failing the update on a locked leftover. It stays listed instead, as the dev deploy does.

Deletions go into the backup before `backup-done`, so the existing restore paths needed no change.
Pass 1 found that the first filter compared strings while `File.Exists` and `File.Delete` resolve Windows aliases, so a
damaged list's `RadKit.addin.` deleted `RadKit.addin`; this was reproduced in a test. Listed names are now matched to
the directory's real entries, and any `*.addin` is excluded. The installed list is also rewritten as what the payload
placed, so a damaged staged list cannot license a later delete.

## 2026-12-10, TASK-211: a consumed cross-volume source is renamed before it is deleted

With the modules folder on another volume, the swap copied `Staging\{guid}` into place and then deleted it. A crash
during that delete left a half-deleted `{guid}`: the `backup-done` undo restored v1, then the apply loop re-applied
the half-deleted folder, and `ReadValidManifest` does not notice a missing dependency. `DeleteConsumed` now renames
the source to `.tmp-consumed-*` first (atomic on its own volume, swept with the other `.tmp-*`), then deletes it best-
effort. A failed rename throws before anything is deleted. Tested through `CopyIntoModulesDirectory`, the cross-volume
branch called directly, with a read-only file standing in for the crash. No Revit leg: the dev PC has one local volume.

## 2026-12-10, TASK-284: the modules side consumes by renaming too, and the scan skips `.radkit-*`

TASK-211's review found the same in-place delete on the modules side. `Begin` deleted the installed folder after
copying it to the backup across volumes, and `MoveDirectory`'s fallback deleted it after copying it to quarantine.
Both now rename to `.radkit-consumed-*` first. The `\\?\` spelling of the modules path has a different path root, so
.NET refuses the move ("identical roots") and `AcrossVolumes` takes the copy route on one volume. That runs Begin's
real branch in tests, and it reproduced the bug: 4 files in, 1 out, after `backup-done`. Begin's own rename failure
now undoes the copy and throws `ModuleFolderInUseException`, matching the same-volume contract. The review's I1: the
backup is deleted only once the journal is, because a surviving journal with a partial backup would quarantine the
intact module.

Leftovers can outlive the sweep: a held file, or a reconcile skipped under another Revit's lock. A `.radkit-*` name
sorts before every module, so the scan loaded it as the Active copy and flagged the real module as a duplicate. The
GUID lookup also picked it as an update's target. Both now skip it. The Revit smoke on 2025, 2026 and 2027 held a
planted copy's manifest open, and the module loaded once.

## 2026-12-10, TASK-212: the quarantine is pruned and orphaned backups are swept

Every rollback since TASK-162 moves a full module copy into `quarantine\`, and a lost journal leaves its backup for
ever. Reconcile's last step now keeps the 3 newest entries per key (a module GUID, or `core` for the Bootstrap's) and
deletes `{guid:N}.backup-{ms}` folders that no journal names. The Pass 1 review found three problems:
- `\d` matches Arabic-Indic and full-width digits, which `long.Parse` refuses. A hand-named folder would then have
  thrown out of Reconcile after its applies, so every restart-path update would roll back at every start. The fix is
  `[0-9]`, and the catch filters are widened, since this is best-effort tidying.
- An unreadable journal is deleted by recovery, which would make its backup, the only copy of the previous version,
  an orphan in the same pass. The fix is a one-day minimum age.
- A clock set back (a restored VM snapshot) would rank a fresh quarantine entry oldest and prune it while the Output
  block names it. The fix: entries this reconcile made always stay and count towards the 3. A snapshot taken before
  recovery tells them apart.

Keys are never retired, so an uninstalled module keeps its last 3 entries. That was accepted for v1. Revit smoke
(planted entries on every year) and TASK-162's legs are recorded on the task.

## Downloads run off the UI thread, bounded per read (TASK-116, 2026-12-10)

- **Before:** Update Modules downloaded each item sync-over-async on Revit's UI thread: no progress, no cancel, and
  the GitHub source buffered the whole body inside `DownloadRefAsync`, where `HttpClient.Timeout` (30 s) covers only
  the wait for headers, so a stalled body could hang Revit with no bound at all.
- **Now:** `UpdateDownloads.DownloadAllAsync` downloads every selected item first, behind a determinate `ModalProgress`
  window; staging, the swap and the apply then run on the UI thread from the buffered streams, so a cancel installs
  nothing. Each open and each read races a 30 s delay (`DefaultStallBound`), which also bounds a `FileStream` read
  that ignores the token; there is no total-time limit.
- **Measured:** with the old buffering source, a 1 MB body trickled over 2 s trips a 300 ms per-read bound at the
  open (`ASlowGitHubDownloadThatNeverStalls_…`); streamed, it completes. That test is the guard against buffering
  creeping back into a source.
