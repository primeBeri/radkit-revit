# 04 — Feature completeness: load/update loop, update UI and module distribution

Date: 2026-12-06 · Audited commit: 28d7a08 (master) · Status: audit finding, proposals only

**Method.** This is a read-only audit. It covers two areas: (a) the Core load/update loop and the UI for updating
all modules at once or one at a time, and (b) module distribution from a local folder, a network share and a
URL/GitHub release (there is no web store). Every code path was read end to end: `Bootstrap`,
`CoreStagedUpdate`, `App.OnStartup`, `ModuleLoader`, `UpdateStaging`, `CoreUpdateStager`, `UpdateCatalogue`,
`CatalogueFilter`, `UpdateChecker`, `FileSystemSource`, `GitHubReleasesSource`, `UpdateModulesCommand`,
`ModuleManagementDialog` and the `sources::` config.

The audit also read:
- the SDK build targets, `tools/pack-bundle.ps1` and the CI and release workflows;
- `docs/installation.md`, `docs/conventions/core-config.md`, the update-sources decision record and the design spec;
- the backlog, through the read-only CLI: open tasks TASK-042, 085, 105, 108, 110, 116, 123, 125, 126, 128 and 142, plus doc-005 and doc-006;
- the dev machine's `%APPDATA%\RadKit\Revit\config.huml`, its RAD·kit logs and its `2026\Staging\bootstrap.log`.

Two capability sweeps ran: update loop (20 items) and distribution (18 items). An adversarial verifier then
re-opened every citation and challenged every claim and proposed task. While writing this document, the
load-bearing line references were re-opened again at `28d7a08`. That pass refuted one of the verifier's own
corrections, a claim about the in-session swap (appendix A28).

Outcome: two items were downgraded (UL-11, DS-08). Four sub-claims were refuted and nine were downgraded or
corrected (appendix), and the refuted claims do not appear in the body. Overlapping proposals were merged into one task list, which was checked against the
open backlog. Effects that were not observed at runtime are labelled "unverified". Nothing was built or run,
and no file other than this one was written.

**IDs.** `UL-nn` are rows for the load/update loop and the update UI; they map to sweep IDs `FC-update-loop-nn`.
`DS-nn` are distribution rows; they map to `FC-distribution-nn`. `T-nn` are proposed new tasks and `E-nn` are
proposed edits to open tasks.

**Sources and baselines.**
- `docs/audit/2026-12/00-v1-definition.md` is the final input: it supplies the V1-xx IDs, the tags and OD-1…OD-11.
- The orchestrator's headless run: both years build with 0 warnings and pass 490/490. Coverage: Updates 74.1%, Commands 3.5%, `App.cs` 0%, `UpdateCatalogue` 0% (`test-results.md:36,43-44,46-49`, reproduced in [03's appendix](03-code-quality.md#appendix---test-resultsmd-verbatim)).
- The pyRevit v7.1.0 capability inventory (P-C03, P-C04, P-C06, P-C08, P-D06, P-E01, P-E05, P-E07), at tag [v7.1.0.26319+1907](https://github.com/pyrevitlabs/pyRevit/releases/tag/v7.1.0.26319%2B1907).
- GitHub documentation: [REST best practices](https://docs.github.com/en/rest/using-the-rest-api/best-practices-for-using-the-rest-api) and [immutable releases](https://docs.github.com/en/code-security/supply-chain-security/understanding-your-software-supply-chain/immutable-releases).
- Baselines were re-verified, not copied: `plans/route-to-v1/04-update-mechanism.md` (2026-07-02), `.Analysis/Review_20260621*.md` and `docs/planning/2026-06-13-pyrevit-feature-review.md`.

## Summary

- **The update happy path works end to end on Revit 2026 and needs extending, not redesigning.** The chain runs startup reconcile, then load, the notify-only check, Update Modules, an in-session swap (or staged for restart) and finally the bootstrap's Core apply. Evidence: `radkit-20261206.log:151-174` (alpha-module 1.0.0 → 1.2.0 in-session from the path source), doc-006 S1/R2, and `bootstrap.log` ("Core update applied", 2026-09-14 and 2026-11-08). Journalled staging, quarantine and year-scoped staging roots are already in place. No update-loop run is recorded on 2025 (TASK-110).
- **Update all only partly works, and update one does not exist (V1-08 and V1-09, both Must).** The confirm step offers only "Install all" or "Cancel" (`UpdateModulesCommand.cs:118-119`), and only Active modules qualify (`:85-86`). The startup notice, however, counts Error and Disabled modules too (`App.cs:257-260`). Module Management has no update, install, remove or retry action (`ModuleManagementDialog.cs:20-21`). No open task covers selective update.
- **"A failed update never leaves things worse" is not yet true (V1-10 and V1-11).**
  - The startup reconciler and the bootstrap delete the backup before the new version loads (`UpdateStaging.cs:496-504`; `CoreStagedUpdate.cs:165-168`).
  - An in-session `OnRevitStartup` throw is committed and reported as "Updated" (`ModuleLoader.cs:362-364`).
  - Neither Core nor module payload versions are ever compared, so a downgrade is possible (`CoreStagedUpdate.cs:91-126`; `UpdateStaging.cs:300-318`).
- **Update Modules can freeze Revit and then report "up to date" (V1-13, Not met).** The source check runs sync-over-async on the UI thread with no cancellation token or bound (`UpdateModulesCommand.cs:73-76`). Each path source is listed twice, and each GitHub source is fetched twice with a 30 s timeout (`FileSystemSource.cs:54,90`; `GitHubReleasesSource.cs:49,56,84`). Source failures are swallowed (`UpdateCatalogue.cs:82-86`), so an all-failed check shows "All modules and RAD·kit Core are up to date." (`UpdateModulesCommand.cs:102`).
- **The three channels differ in maturity.**
  - **Local folder:** complete, and live-verified on 2026 only.
  - **UNC share:** the same `path` type, never run live. Every backslash must be doubled in HUML (`.claude/rules/huml.md:16`).
  - **GitHub:** implemented and headless-tested, but never run live because the repo is private (TASK-123). Its rate-limit design rests on a false premise: an unauthenticated 304 is not free.
  - **Generic HTTPS URL:** absent by decision (Post-v1, V1-20).
- **There is no public install or update path today.** There is no "Install from file" action (V1-17) and no pack command (V1-18), and private dependencies are dropped (TASK-126). No GitHub release and no published bundle exist: `release.yml:40-45` pushes NuGet packages only. The generated config ships with no source (`ConfigLoader.cs:114-121`), so Core self-update is inert out of the box.
- **Trust is entirely by configuration, and this is undocumented (V1-37, Must).** Any configured source can serve a Core bundle that replaces Core at the next start (`IModuleSource.cs:29-33`). That bundle is checked only for the presence of `Core.dll` and its RevitAPI major (`CoreStagedUpdate.cs:107-118`).
- **Proposed tasks:**
  - Must-v1: 15 new tasks (T-01…T-15) and 6 edits to open tasks (E-01…E-06).
  - Should-v1: 8 new tasks (T-16…T-23) and 3 edits (E-07…E-09).
  - Post-v1: 2 new tasks (T-24, T-25).

  The edits replace parallel tasks wherever an open task already covered the ground: TASK-042, 085, 105, 108, 116, 123, 125, 126 and 128.

## 1. Capability matrix — (a) load/update loop and update UI

Status counts: 4 Complete, 11 Partial, 6 Missing (21 rows; UL-11 is split into a/b). Tags: 16 Must-v1, 5 Should-v1.

| ID | Capability | Status | Evidence | Gap | v1 tag (V1-xx) |
|---|---|---|---|---|---|
| UL-01 | Startup sequence: bootstrap entry, staged-Core apply, hand-off, then Core order (config, shadow clean, reconcile, Core ribbon, load, module ribbon, `OnRevitStartup`, watcher, update check) | Complete (implementation); acceptance recorded on 2026 only | `Bootstrap.cs:25-53`; `App.cs:118-240` (config :125, CleanStale :141, reconcile :149-165, Core panel :169, load :176-180, BuildAll :201, OnRevitStartup :228, watcher :233, check :240); doc-006 S5 | The one 2025.5 session scanned the 2026 folder (`radkit-20261206_001.log:4`), so it is not a smoke (TASK-110). `App.cs` has 0% headless coverage | Must-v1 (V1-01, V1-06, V1-30) |
| UL-02 | Year scoping of runtime state, and config load | Partial | Shared config `ConfigLoader.cs:25-27`; `{year}` expansion only (`:88-93`); dev `config.huml:4` holds the literal `…\2026\Modules`; 2025.5 log: loads, watches and hot-reloads from the 2026 folder (`radkit-20261206_001.log:4,21,41,63-77`). Year-scoped: `UpdateStaging.cs:105-113`, `CoreStagedUpdate.cs:47-55`, `UpdateCatalogue.cs:22-30`, `ShadowCopyHelper.cs:69-89`, `DisabledModulesStore.cs:44-58,76-84`. Reconcile and swaps write into the *configured* folder (`App.cs:153`; `UpdateStaging.cs:477-481`). `core-config.md:31-41` omits Staging and UpdateCache | A pre-`df76361` config (year literal) is neither migrated nor warned about. A 2025 session therefore scans, watches and reconciles into the 2026 folder. For a module Active in both years, a 2025 asset (`CatalogueFilter.cs:36`) would be swapped into the 2026 folder; the write leg is unverified. TASK-142 would not stop this, because the 2025 asset passes a 2025 RevitAPI check. Affected: configs first generated before `df76361` (2026-07-04 20:57), i.e. the dev machine and early testers | Must-v1 (V1-03, V1-43) |
| UL-03 | Discovery and load-time gates (manifest, min/max Revit, min-core, RevitAPI major, SDK reference) | Partial | `ModuleLoader.cs:86-112`; gates `:513-553`; `ModuleCompatibilityGate.cs:33-66,78-104`; runtime rejection on 2025.5 (`radkit-20261206_001.log:6`); the stage-time gate is manifest plus entry type only (`UpdateStaging.cs:382-389`) | No SDK-reference check at load or stage (TASK-125 AC#2). A newer-SDK module fails opaquely at activation (`ModuleLoadContext.cs:18`; `ModuleLoader.cs:584-587`). In-session this rolls back, but the startup reconciler would replace a working module with one in Error (no startup rollback, UL-06) | Must-v1 (V1-05) |
| UL-04 | Shadow copy, collectible ALC, in-session unload | Complete | `ModuleLoader.cs:563-573,580-582,617-703`; `ShadowCopyHelper.cs:36-58`; `ModuleLoadContext.cs:12-52`; TASK-122 AC#3 (2026; in-Revit 12/12). The 2025.5 log shows WPF cache entries released and no unload timeout (`radkit-20261206_001.log:69,97`), but that is a log, not a recorded smoke | No recorded 2025 smoke or in-Revit run (TASK-110); relies on reflection over private WPF fields | Must-v1 (V1-24, V1-29) |
| UL-05 | Ribbon build and post-update ribbon sync, with one coalesced advisory | Complete | `App.cs:169,201`; `ModuleLoader.cs:236-263`; `UpdateModulesCommand.cs:212`; `RibbonSyncNotice.cs:15-30`; `radkit-20261206.log:152-174` (advisory at :168) | 2026 only. Buttons are synced before `OnRevitStartup` runs (`ModuleLoader.cs:250-260`), so a module that throws there ends in Error with its buttons shown (UL-12) | Must-v1 (V1-08, V1-30) |
| UL-06 | Startup reconcile of staged module updates (journal, quarantine, rollback) | Partial | Runs before the scan inside try/catch (`App.cs:149-165`); `UpdateStaging.cs:260-280`; journal recovery `:590-722`; quarantine `:518-546`; "no rollback at startup" `:465-467`; backup deleted at swap-done `:503-504`; outcomes only logged (`App.cs:155-159`); doc-006 S3/R1b (2026) | A reconciled module that throws in `OnLoad`/`OnRevitStartup` lands in Error with the previous version already deleted; the user is not told in the Output window | Must-v1 (V1-11, V1-06) |
| UL-07 | Notify-only startup check (async, throttled, never applies) | Partial (implemented; acceptance 2026 only) | `App.cs:250-312` (Task.Run :263; throttle :267-274; `MarkChecked` unconditional :281); `UpdateCheckThrottle.cs:48` ("Records a successful check"); doc-006 S1. The snapshot includes Error/Disabled modules (`App.cs:257-260`) but the command uses Active only (`UpdateModulesCommand.cs:85-86`): "all 4 modules" with 3 in Error (`radkit-20261206_001.log:43`). Core notes are not printed (`App.cs:322-325`) | Notice and command list different sets. An offline start stamps the 6 h throttle and logs "up to date" (`App.cs:293-296`). "Update check skipped" is Debug-level (`App.cs:272`) and is visible only with `developer-mode: true` (`AppLog.cs:32-34`) | Must-v1 (V1-07, V1-08) |
| UL-08 | Update Modules source check without freezing Revit; one warning per unreachable source | Missing | Sync-over-async on the UI thread (`UpdateModulesCommand.cs:73-76`; design note `:21-22`); no token (`UpdateCatalogue.cs:64-68,100-101`); two listings per path source (`FileSystemSource.cs:54,90`), whose comment assumes a caller timeout (`:33-35`); two GitHub requests with 30 s timeouts (`GitHubReleasesSource.cs:49,56,84`); failures swallowed and logged twice per source (`UpdateCatalogue.cs:84,116`); "up to date" (`UpdateModulesCommand.cs:100-103`) | An offline share or blocked GitHub host blocks Revit (SMB duration unverified; up to 2 × 30 s per GitHub source), then misreports. A token cannot interrupt a blocked enumeration: it is checked only between files (`FileSystemSource.cs:56,92`) | Must-v1 (V1-13, V1-15, V1-16) |
| UL-09 | **Update all**: one action updates Core and every installed module that has an update | Partial | Active only (`UpdateModulesCommand.cs:85-88,166-174`); Core first, then modules, in one block (`:138-209`); min-core above the running Core is dropped silently (`CatalogueFilter.cs:56-57`); `HasStagedCore` has test-only callers (`CoreUpdateTests.cs:264,308,323`); runs recorded for one module (`radkit-20261206.log:151-174`) and for Core alone (doc-006 R2) | Error and Disabled modules are never updated. A module that needs the staged Core stays invisible until after the restart, when the check may be throttled. There is no "Core staged" state, so a staged Core is re-offered and re-downloaded. The combined scenario has never been run | Must-v1 (V1-08) |
| UL-10 | **Update one**: choose individual modules, or Core alone | Missing | The confirm dialog offers "Install all" or "Cancel" only (`UpdateModulesCommand.cs:112-122`); Module Management offers Reload/Disable/Open (`ModuleManagementDialog.cs:20-21,301-349`); a checkable list window exists (`UI/SelectFromListWindow.cs`). pyRevit: CLI `extensions update` takes `--all` or one name ([UsagePatterns.txt L58](https://github.com/pyrevitlabs/pyRevit/blob/v7.1.0.26319%2B1907/dev/pyRevitLabs/pyRevitCLI/Resources/UsagePatterns.txt#L58), P-E05); the in-Revit Update button is all-at-once (P-E01) | No subset; Core alone only when no module update exists; no per-module Update | Must-v1 (V1-09) |
| UL-11a | Update an Error- or Disabled-state module | Missing | Excluded (`UpdateModulesCommand.cs:85-86,166-174`; `ModuleLoader.cs:294-300`, whose message "update stays staged" the command never reaches); the reconciler can install by GUID (`UpdateStaging.cs:477-481`) | Delivered by the UL-09 task (T-06) | Must-v1 (V1-08) |
| UL-11b | Retry an Error-state module | Partial | Full-set retry only: Reload Modules (`ReloadModulesCommand.cs:43`) → `ReloadAll` (`ModuleLoader.cs:148-186`) re-runs `LoadModule` for every folder (`:101-111`); seen on 2025.5 (`radkit-20261206_001.log:110-121`). Per row, Reload and Disable are disabled for Error (`ModuleManagementDialog.cs:307,321`); parse-error rows have no GUID (`:165-168`) | No per-row Retry; the dev watcher dead-ends (TASK-105) | Should-v1 (V1-49) |
| UL-12 | In-session swap, reload and rollback of a module update | Partial | `ModuleLoader.cs:287-368`: pre-check :307, unload :319-321, restart fallback :323-332, swap :334, apply-null :335-345, rollback :347-360, `Commit()` :362 **before** `FinishReload`'s `OnRevitStartup` (:363 → :253-260), outcome `Updated` :364. Copy-then-delete fallback `UpdateStaging.cs:727-738`. Tests: headless NotApplied (`ModuleUnloadCollectionTests.cs:70-96`), `InSessionApply` Commit/Rollback (`UpdateStagingTests.cs:557-592`), in-Revit happy path (`LoaderIntegrationTests.cs:118-148`) | (1) An `OnRevitStartup` throw leaves the module in Error with the backup gone, reported "Updated"; this contradicts TASK-094 AC#2. (2) An `IOException` from the swap escapes `UpdateModule`: the module stays Unloaded with panels hidden, while the command says "The installed version is untouched." (`UpdateModulesCommand.cs:194-197`); a part-moved folder is unverified at runtime. (3) The RolledBack message is unconditional (`:352-358`). (4) The failed ALC is overwritten without `Unload()` at `:353` (unverified). There is no test of the RolledBack or StagedForRestart outcomes | Must-v1 (V1-11, V1-06) |
| UL-13 | Release notes, versions and source shown for each update | Partial | Captured: `GitHubReleasesSource.cs:163-165,181,203-205,223`; sidecar `FileSystemSource.cs:75`; none for path-source Core bundles (`:95`). First notes line in the startup notice only (`App.cs:330-333`); Core notes never shown (`:322-325`); confirm dialog has no notes and no source on the Core line (`UpdateModulesCommand.cs:107-111`) | No notes before confirming; Core notes and Core source missing | Should-v1 (V1-12) |
| UL-14 | Download progress and cancel (modules and Core) | Missing | Synchronous downloads on the UI thread (`UpdateModulesCommand.cs:148,179`); GitHub buffers fully in memory (`GitHubReleasesSource.cs:66-79`) with a 30 s client (`:84`); `BeginProgress` exists but is unused by the updater (`RadKitUiService.cs:183-188`); TASK-116 is To Do, Low, m-7 | No progress, no cancel | Should-v1 (V1-45) |
| UL-15 | Core self-update: discovery and staging by Core | Partial | Strictly newer only (`UpdateChecker.cs:72-84`); needs a known year (`UpdateModulesCommand.cs:96-98`); stages the running year's `Contents/{year}/` only (`CoreUpdateStager.cs:29-100`, prefix :40); prereleases excluded (`GitHubReleasesSource.cs:158-159`); doc-006 R2 (0.9.0 → 0.9.1, 2026); `bootstrap.log` 2026-09-14 and 2026-11-08 | The other year updates only from its own session (each year compares with its own running Core, `UpdateChecker.cs:78`); this needs documenting. No restart-pending state; RC channel depends on OD-11; no 2025 run | Must-v1 (V1-10) |
| UL-16 | Bootstrap apply on restart: recovery, rollback, failure surfacing | Partial | Apply before Core loads (`Bootstrap.cs:33-34`); `CoreStagedUpdate.cs:91-126` (unknown-year skip :101-105, `Core.dll` check :107-112, RevitAPI :113-118); journal :145-168; crash recovery :182-228; quarantine :247-263; staged and backup deleted at copy-done (:165-168); Core load failure shows only a TaskDialog (`Bootstrap.cs:46-53`); outcomes go only to `bootstrap.log` (`CoreStagedUpdate.cs:279-291`); no self-update (:35-36,134-141); contract hard-coded (`Bootstrap.cs:39-43`) | No version comparison, so a downgrade is possible. No rollback when the new Core fails to load. Apply failures and quarantines are invisible to the user. Contract not frozen | Must-v1 (V1-10, V1-11, V1-44) |
| UL-17 | Module Management as the lifecycle and update UI | Partial | Rows `ModuleManagementDialog.cs:177-258`; actions `:301-349`; single-flight `:363-397`; modal `:22`; pyRevit's Extension Manager installs, enables and removes (P-C04, [script.py L639-L710](https://github.com/pyrevitlabs/pyRevit/blob/v7.1.0.26319%2B1907/extensions/pyRevitCore.extension/pyRevit.tab/pyRevit.panel/Extensions.smartbutton/script.py#L639-L710)) | No install-from-file, no update-available indicator (remove: UL-18; retry: UL-11b) | Must-v1 (V1-17, V1-09) |
| UL-18 | Remove a module | Missing | No Remove action (`ModuleManagementDialog.cs:301-353`); `docs/installation.md:63-67` gives no removal steps and still says "once RV1-F lands". Unverified workaround: Open folder, delete it, Reload Modules (modules run from shadow copies, `ShadowCopyHelper.cs:9-12`; `ReloadAll` hides panels first, `ModuleLoader.cs:160-166`) | No supported per-year removal, including for Error modules | Should-v1 (V1-46, V1-39) |
| UL-19 | Two same-year Revit instances: no race on staging, shadow copies, module folders or the Core apply | Missing (effect unverified) | No `Mutex`, `FileShare.None` or `EventWaitHandle` in Core or Bootstrap (grep). `CleanStale` deletes every directory under the year's shadow root (`ShadowCopyHelper.cs:69-89`). Reconcile works on the shared Staging root (`UpdateStaging.cs:260-280`). If another instance holds `Core.dll`, the overlay throws, `RestoreBackup` rethrows to the outer catch (`CoreStagedUpdate.cs:122-125`), and the next start restores and quarantines (`:212-221`), recorded in `bootstrap.log` only. TASK-100 shows multi-instance use | Unverified at runtime, but nothing prevents it | Should-v1 (V1-47) |
| UL-20 | Single-flight between Update Modules, Module Management and the dev watcher | Complete | `UpdateModulesCommand.cs:36-41,51,57-60`; `ModuleManagementDialog.cs:369-370,395`; `DevReloadHandler.cs:58-62`; TASK-094 AC#3 | `ReloadModulesCommand` does not check the flag (`ReloadModulesCommand.cs:35-43`). That is safe only because Revit runs commands serially and Module Management is modal; worth a code comment | Must-v1 (V1-08) |

## 2. Capability matrix — (b) module distribution

Status counts: 2 Complete, 10 Partial, 6 Missing (18 rows). Tags: 12 Must-v1, 5 Should-v1, 1 Post-v1.

| ID | Capability | Status | Evidence | Gap | v1 tag (V1-xx) |
|---|---|---|---|---|---|
| DS-01 | Local folder channel (`type: "path"`) | Complete; live on 2026 (check, in-session and staged module update, Core self-update) | `FileSystemSource.cs:37-104`; `UpdateCatalogue.cs:52-55`; `FileSystemSourceTests.cs:39,57,80,93,102`; doc-006 N2 "DONE (automated + live)", S1, R2; in-session update from `C:\Temp\RadKitStore` (`config.huml:14`; `radkit-20261206.log:151-174`); 2025.5 ran only a no-op listing (`radkit-20261206_001.log:43`) | No update exercised on 2025 (TASK-110). Flat top-level scan (`FileSystemSource.cs:54`) and the sidecar schema (`:19-28`) appear in no user doc. Not Met under 00's rules until both years are recorded | Must-v1 (V1-14, V1-30) |
| DS-02 | UNC share channel (`\\server\share`): path handling, unreachable shares, permissions, credentials | Partial | Doc comment "Absolute local or UNC directory" (`UpdateSourceConfig.cs:22`), but `Validate` checks only non-empty (`:61-66`); env-var expansion (`ConfigLoader.cs:80-86`); generated example with doubled backslashes (`:121`); two synchronous listings (`FileSystemSource.cs:54,90`); zip streamed from the share (`:100-101`) and extracted to `.tmp-*` (`UpdateStaging.cs:129-145`); HUML escapes are `\b \f \n \r \t \v \\ \"` only (`.claude/rules/huml.md:16`); a parse failure means all defaults (`core-config.md:57-59`); no UNC run in doc-006 | (a) No time limit on an unreachable share (UL-08). (b) No live run. (c) A single-backslash path either fails the whole file, losing every source with only a log warning, or is silently garbled: `"\\fileserver\bim"` parses to `\fileserver` + backspace + `im`. `core-config.md:17` does not say so. (d) Not required to be fully qualified; validation runs before expansion (`ConfigLoader.cs:68` then `:71`). (e) Admins need copy-then-rename guidance; a half-copied zip fails safely per module. (f) Long paths, locked files, read-only shares and alternate credentials are unverified | Must-v1 (V1-15, V1-13) |
| DS-03 | Source failures bounded and isolated; the contract matches the threading | Partial | The startup check is off-thread (`App.cs:263`), but the command is not (`UpdateModulesCommand.cs:73-76`); the contract says "never … UI block" and "callers run off the Revit UI thread" (`IModuleSource.cs:13-15,18`); sources run in sequence (`UpdateCatalogue.cs:72-87`); no test exercises `UpdateCatalogue` (0% coverage; it is named only in comments at `FileSystemSourceTests.cs:97` and `GitHubReleasesSourceTests.cs:144`); stamp written after failures (`App.cs:281`) | V1-13 not met. The only failure-isolation point is untested. An offline start (laptop off VPN) suppresses notices for 6 h | Must-v1 (V1-13, V1-07) |
| DS-04 | GitHub release channel (public, unauthenticated) | Partial | `GitHubReleasesSource.cs:29-232`; tests `GitHubReleasesSourceTests.cs:101,120,140,149`. Two requests per check (`:49,56`; the comment at `:55` says "no extra API call"). Claims a 304 "does not count" (`:20-23`, also decision record `:103-107`), but GitHub exempts a 304 only for requests "correctly authorized with an Authorization header" ([best practices](https://docs.github.com/en/rest/using-the-rest-api/best-practices-for-using-the-rest-api)). A 304 serves the cache; any other non-success throws (`:102-108`; a 403 is pinned at `GitHubReleasesSourceTests.cs:140-146`). `per_page=30`, unpaged (`:92`). Plain `HttpClient`, no proxy configuration; `Accept: application/vnd.github+json` is also sent on asset downloads (`:68,81-87`). Drafts and prereleases skipped (`:156-159,196-199`). TASK-123 To Do (repo private) | No live run. Each check spends 2 requests per source per year against 60/h/IP, and the cache saves nothing. When rate-limited the source throws instead of serving its cache, so offices behind one IP see no updates. Only the newest 30 releases are read, although family sub-modules release independently (`module-naming.md:135`). Proxy and redirect-with-Accept behaviour unverified. RCs invisible (OD-11). Tokens and private repos are Post-v1 by decision (`2026-07-05-update-sources-model.md:108-110`; pyRevit has them, P-C06) | Must-v1 (V1-16) |
| DS-05 | Generic HTTPS URL source | Missing (by decision) | Unknown types rejected (`UpdateSourceConfig.cs:68`); `HttpDirectorySource` deferred (decision record `:108-110`); pyRevit takes catalogue sources by path or HTTP(S) URL (P-C08) | None for v1; the V1-27 config-schema freeze must leave room for a new `type` value | Post-v1 (V1-20, OD-5) |
| DS-06 | Asset naming rules and parsers (`{id}-{version}-revit{year}.zip`; `RADkit.bundle-{version}.zip`) | Complete | `UpdateAssetName.cs:21-61`; `CoreBundleAssetName.cs:31-44`; `FileSystemSource.cs:58,62`; `GitHubReleasesSource.cs:214`; `UpdateAssetNameTests.cs`; `CoreUpdateTests.cs:13` (CoreBundleAssetNameTests); decision record `:56-62` | Documented only in the decision record; not yet frozen (V1-27). Misnamed assets are logged at Debug (`FileSystemSource.cs:63`) or skipped silently (`GitHubReleasesSource.cs:214-215`), not "skipped with a warning" as decided (`:61`), and Debug is dropped outside developer mode (`AppLog.cs:32-34`). Dev deploy names the folder after the AssemblyName (`RadKit.Revit.SDK.targets:63`), but updates match by `module.huml` id (`UpdateChecker.cs:33-45`) | Must-v1 (V1-27, V1-40) |
| DS-07 | Payload checks after download: identity, version, compatibility | Partial | GUID must match (`UpdateStaging.cs:306-308`); gate plus entry type (`:309-310,382-389`); zip-slip guard (`:293-296`); the version returned by `StageFromZip` is ignored (`UpdateModulesCommand.cs:183`); success reports whatever loaded (`ModuleLoader.cs:365`); Core: `Core.dll` plus RevitAPI only (`CoreUpdateStager.cs:75-80`); bootstrap never compares versions (`CoreStagedUpdate.cs:91-126`) | `foo-2.0.0-revit2026.zip` containing 1.0.0 installs as a silent downgrade. A mislabelled zip is re-offered at every check. An older Core inside a newer-named bundle is staged and applied, breaking V1-10's "never a downgrade" | Must-v1 (V1-10, V1-31, V1-05) |
| DS-08 | Catalogue filtering per year, and reduction across sources | Partial | Year and min/max filters complete (`CatalogueFilter.cs:34-43`; min-core `:45-58`). One entry per id across all sources (`:66-69`) is chosen before the GUID check (`UpdateChecker.cs:47-52`), against the decision record, which drops sidecar-GUID mismatches at catalogue time (`:82-83`). The conflict note is Debug only (`App.cs:284-285`; `UpdateModulesCommand.cs:91-92`) | A higher-versioned, GUID-conflicting entry from one source can permanently hide a valid update from another. Invisible outside developer mode | Should-v1 (V1-31; V1-48 secondary) |
| DS-09 | First install from a downloaded module zip | Missing | No install action (`ModuleManagementDialog.cs:20-21`); `StageFromZip` needs an expected GUID (`UpdateStaging.cs:129,306-308`); the reconciler can already install a fresh id directory (`:477-481`); `docs/installation.md:63-67` says copy by hand | Only a hand-copy into `%APPDATA%\RadKit\Revit\{year}\Modules`; no identity checks for a fresh install | Must-v1 (V1-17) |
| DS-10 | Catalogue-driven first install (list modules on configured sources that are not installed) | Missing | Installed modules only (`UpdateChecker.cs:20-21,33-45`); GitHub entries carry no GUID (`ModuleCatalogueEntry.cs:18-19`); pyRevit catalogue plus manager (P-C03, P-C04) | Per OD-4 this is Should; install-from-file (DS-09) is Must | Should-v1 (V1-48) |
| DS-11 | Module packaging command producing per-year zips | Missing | SDK targets validate (`RadKit.Revit.SDK.targets:27-53`) and deploy (`:59-74`) only; `tools/` has `pack-bundle.ps1` and `pack-sdk.ps1` only; the SDK package year is the module year (`docs/conventions/module-csproj.md:23-24`) | Authors hand-zip per year: wrong id in the name, wrong year's build, missing private dependencies | Must-v1 (V1-18, V1-21) |
| DS-12 | Private NuGet dependencies travel with the module | Missing | The deploy copies dll, pdb, `module.huml` and icons only (`RadKit.Revit.SDK.targets:69-72`); `ModuleLoadContext.cs:49-51` would resolve them via `.deps.json`; TASK-126 (bug, To Do, m-13) | A module with any private PackageReference fails at runtime; the defect ships in SDK 0.9.1 | Must-v1 (V1-18, V1-31) |
| DS-13 | `sources::` schema (types, validation, expansion, docs) | Partial | `UpdateSourceConfig.cs:14-70`; `CoreConfig.cs:29,35`; `ConfigLoader.cs:80-86,114-121`; `CoreConfigTests.cs:61-105`; downloads routed by display name (`UpdateModulesCommand.cs:146,177`); `core-config.md:74-84` example has no `sources::` and still shows `store-url` | (a) Not required to be fully qualified. (b) Two sources of *different types* with the same `name:` route downloads to the first; same-type duplicates work because the entry carries its own path or URL (`FileSystemSource.cs:100-101`; `GitHubReleasesSource.cs:60-61`). (c) Stale example. (d) Per user only (DS-14) | Should-v1 (V1-31, V1-15) |
| DS-14 | Organisation-wide sources and update policy | Missing | Per-user path (`core-config.md:3`); `check-for-updates` governs only the automatic check (`CoreConfig.cs:27-29`); `installation.md:55-56` says "Disable self-updates" with no mechanism; pyRevit seeds a locked `%PROGRAMDATA%` config (P-D06) and has `usercanupdate` (P-E07) | An admin edits every user's file, and users can re-add sources (OD-6) | Should-v1 (V1-19, V1-39) |
| DS-15 | Integrity and trust of distributed content | Partial | Zip-slip guards (`UpdateStaging.cs:293-296`; `CoreUpdateStager.cs:63-66`); no Authenticode, X509, SHA256, `ComputeHash` or `WinVerifyTrust` in Core or Bootstrap (grep); any source can serve Core, highest wins (`IModuleSource.cs:29-33`; `UpdateCatalogue.cs:100-121`; `UpdateChecker.cs:72-84`), whereas the decision record intended "the core repo's releases" (`:88-89`); "immutable release assets" (`:115`) holds only "When you enable immutable releases" ([GitHub docs](https://docs.github.com/en/code-security/supply-chain-security/understanding-your-software-supply-chain/immutable-releases)); TASK-042 To Do | A third-party module repo, or a share writable by non-admins, can ship `RADkit.bundle-9.9.9.zip` and replace Core at the next start. A Core that fails to load then has no rollback (UL-16). Undocumented for users and admins | Must-v1 (V1-37, V1-39) |
| DS-16 | Core bundle production and publication | Partial | `pack-bundle.ps1:32-57` (gate `:52`), required/forbidden files `:79-88`, RevitAPI checked for `Core.dll` only `:89-107`, zip `:111-113`; copies dll, json and addin only (`:46-48`); CI artefact only (`ci.yml:90-98`); `release.yml:11-45` publishes NuGet only; doc-005 TASK-093 (2026 bundle smoke passed; 2025 structural only); TASK-128, TASK-114 To Do | Never published: no GitHub release, so neither first install (`installation.md:10`) nor GitHub self-update can happen. No LICENSE or notices in the bundle. Bootstrap and Core unsigned for other machines | Must-v1 (V1-33, V1-34, V1-38, V1-01, V1-02) |
| DS-17 | A fresh install knows where Core releases come from | Partial | The generated config ships sources commented out (`ConfigLoader.cs:114-121`); default empty (`CoreConfig.cs:35`); zero sources means no check (`App.cs:254`) and a refusal (`UpdateModulesCommand.cs:43-49`); "deliberately no separate core-repo config field" (`IModuleSource.cs:31-32`); doc-006 R2 used a hand-configured path source | Out of the box, nobody hears of a new RAD·kit release, and no doc names the release repository | Should-v1 (V1-10, V1-39) |
| DS-18 | Distribution documentation for BIM managers and authors | Partial | `installation.md:49-67` (all-user guidance; stale "once RV1-F lands"); `core-config.md:17` (one schema row); TASK-085 AC#2 To Do; design spec `:502,:530,:560` still describe a SharePoint-first store and `store-url`, and only the decision record claims to supersede them (`:4`) | No BIM-manager guide (share layout, naming, sidecar, copy-then-rename, permissions, UNC escaping, mirror for shared IPs) and no author publishing guide; the spec contradicts the shipped model | Must-v1 (V1-39, V1-40, V1-41) |

## 3. The traced load/update loop

The trace was checked step by step against `28d7a08`; the verifier's precision fixes are applied.

**A. Revit start: bootstrap**

1. Revit loads `RadKit.Revit.Bootstrap`. `OnStartup` parses the year and derives the year-scoped staging root and `bootstrap.log` (`Bootstrap.cs:25-31`; `CoreStagedUpdate.cs:47-55,279-291`).
2. A staged Core is applied before Core loads (`Bootstrap.cs:34` → `CoreStagedUpdate.Apply`, `CoreStagedUpdate.cs:91-126`):
   - recover an interrupted apply from the journal (`:95`, `:182-228`);
   - skip the apply if the year is unknown (`:101-105`);
   - quarantine the payload if `Core.dll` is missing (`:107-112`) or its RevitAPI major is not the year (`:113-118`; quarantine `:247-263`);
   - `ApplyValidated`: journal `begin` (`:145-146`), then backup copy (`:148-157`), `backup-done`, overlay copy skipping `Bootstrap.dll` (`:134-141,159-164`) and `copy-done` (`:165`);
   - delete the staged copy and `core.apply`, backup included (`:167-168`);
   - an in-process failure restores and quarantines (`:171-179`).

   **No version comparison is made, and there is no rollback once `copy-done` is reached.**
3. Hand-off: `Assembly.LoadFrom` Core, `GetType("RadKit.Revit.Core.App")`, delegate `OnStartup` (`Bootstrap.cs:39-44`). Any failure is logged to `bootstrap.log`, shows a TaskDialog and returns `Result.Failed` (`:46-53`).

**B. Core startup**

4. Year (`App.cs:118-120`). Load the shared `config.huml` (`App.cs:125` → `ConfigLoader.cs:25-27`): parse, then fallbacks and validation (`:68`), then `{year}` and env-var expansion (`:71`, `:75-94`). Source locations get env-var expansion only (`:80-86`), and a legacy year literal passes through unchanged (`config.huml:4`; `radkit-20261206_001.log:4`).
5. Clean this year's stale shadow copies (`App.cs:141` → `ShadowCopyHelper.cs:69-89`) and create the Modules folder (`App.cs:144`).
6. Reconcile staged module updates before the scan, inside try/catch (`App.cs:149-165` → `UpdateStaging.cs:260-280`):
   - sweep leftovers (`:264`) and recover journals (`:269-270`, `:590-722`);
   - for each staged `{guid}` directory, re-validate it, check the GUID and run `CheckInstallable` (`:459-472`, `:382-389`);
   - resolve the target by GUID, or as a fresh id directory (`:477-481`);
   - journal, then backup, swap and an immediate backup delete (`:494-504`);
   - quarantine failures (`:518-546`).

   Outcomes are only logged (`App.cs:155-159`).
7. Build the Core ribbon panel, including Modules and Update Modules (`App.cs:169`; Update Modules button `:446-456`).
8. Discover and load modules (`App.cs:176-180` → `ModuleLoader.cs:86-112`). The disabled store is read once (`:99`). For each folder with a `module.huml`, `LoadModule` runs:
   - parse, then the disabled check (`:503-509`) and `Validate` (`:513-519`);
   - the manifest gate (`:525-532`) and the RevitAPI-major gate (`:537-553`);
   - shadow copy (`:563-573`), collectible ALC and entry type (`:580-582`), then `OnLoad` (`:593-594`) and Active.

   **There is no SDK-reference gate.**
9. Create the dev watcher if developer mode is on (`App.cs:186-197`). Build the module ribbon (`:201` → `RibbonBuilder.cs:29`). Register theme and UI services (`:206-225`), dispatch `OnRevitStartup` to Active modules (`:228`) and arm the watcher (`:233`).

**C. Notify-only startup check**

10. `StartUpdateCheck` (`App.cs:240` → `:250-312`):
    - return if `check-for-updates` is false or there are no sources (`:254`);
    - snapshot every module that has a manifest, **in any state** (`:257-260`);
    - `Task.Run` (`:263`);
    - throttle (`:267-274`); its "skipped" line is Debug (`:272`), visible only in developer mode (`AppLog.cs:32-34`);
    - `CreateSources`, which re-validates after expansion (`:276` → `UpdateCatalogue.cs:36-58`, `:42`);
    - `GatherAsync`: sources in sequence, each failure turned into a warning (`:277-278` → `UpdateCatalogue.cs:64-94`, `:82-86`), then `CatalogueFilter.Reduce` (`:89` → `CatalogueFilter.cs:23-70`);
    - `GatherCoreBundlesAsync`, whose failures produce a second warning per source (`:279-280` → `UpdateCatalogue.cs:100-121`, `:114-118`);
    - `MarkChecked`, **unconditionally** (`:281`);
    - `Compare` (`:283` → `UpdateChecker.cs:26-66`), and `FindCoreUpdate` if the year is known (`:289-291` → `UpdateChecker.cs:72-84`);
    - one Output block through one dispatcher hop (`:301-305` → `:315-337`; first notes line only, `:330-333`).
11. Source listing:
    - **Path:** `Directory.EnumerateFiles(*.zip)`, synchronous (`FileSystemSource.cs:54`); name parse (`:58`); Core bundles skipped quietly (`:62`); misnamed files logged at Debug (`:63`); optional sidecar (`:68`, `:106-122`); the folder is listed again for Core bundles (`:90`).
    - **GitHub:** `GET /releases?per_page=30` with `If-None-Match` (`GitHubReleasesSource.cs:90-112`); a 304 serves the cache (`:102-106`), anything else unsuccessful throws (`:108`); drafts and prereleases skipped (`:156-159,196-199`); fetched twice per check (`:49,56`).

**D. Update Modules (explicit)**

12. `Execute`: single-flight (`UpdateModulesCommand.cs:36-41`); with no sources, a dialog (`:43-49`).
13. The source check runs on the UI thread, sync-over-async, with no token (`:73-76`). Swallowed failures plus an empty result display "up to date" (`:100-103`).
14. The installed set is **Active modules only** (`:85-88`); then `Compare` (`:90`) and the Core update if the year is known (`:96-98`).
15. A confirm TaskDialog lists a Core line (no source) and module lines (versions, source), with "Install all" or "Cancel" (`:106-122`).
16. `ApplyUpdates` (`:128-213`) writes one Output block (`:138`). Core goes first:
    - find the source by name (`:146`) and download synchronously (`:148`);
    - `CoreUpdateStager.StageFromBundleZip` (`CoreUpdateStager.cs:29-100`: `Contents/{year}/` at :40; `Core.dll` and RevitAPI checks at :75-80) stages it into `Staging\core`.
17. Then each module:
    - re-find the Active record (`:166-174`);
    - download synchronously (`:177-179`; `File.OpenRead` at `FileSystemSource.cs:100-101`, or a buffered GET at `GitHubReleasesSource.cs:66-79`);
    - `StageFromZip(guid)` (`:183` → `UpdateStaging.cs:129-145`): zip-slip-safe extract (`:284-298`), content root (`:327-335`), then manifest, GUID and `CheckInstallable` (`:300-318`).

    **The payload version is never compared with the offered version.**
18. `ModuleLoader.UpdateModule` (`:186-187` → `ModuleLoader.cs:287-368`):
    - Active only (`:294`); `CheckStaged` runs before any unload (`:307`);
    - hide, unregister and unload (`:319-321`); an unload timeout gives StagedForRestart (`:323-332`);
    - `BeginApplyStagedNow` swaps the directories, **without a try/catch** (`:334`; `UpdateStaging.cs:218-252`);
    - if `apply` is null, reload the old version: NotApplied (`:335-345`);
    - `LoadModule` (`:347`); if the module is not Active, roll back and reload the old version: RolledBack (`:348-360`);
    - otherwise `Commit()` deletes the backup (`:362`), and **then** `FinishReload` runs: shadow cleanup, `SyncModuleButtons`, `OnRevitStartup` (`:363` → `:236-263`).
19. Outcome lines and tally (`UpdateModulesCommand.cs:188-209`), then one coalesced ribbon notice (`:212`; `RibbonSyncNotice.cs:15-30`). Runtime on 2026: `radkit-20261206.log:151-174`.

**E. Next Revit start**

20. Step 2 applies `Staging\core` (`bootstrap.log`, 2026-11-08: "Core update applied (14 file(s))"). Step 6 applies any module left StagedForRestart (doc-006 S3, R1b).

**F. Where distributed content comes from**

21. Modules are only deployed locally. `RadKitDeployModule` copies dll, pdb, `module.huml` and icons into a folder named after the AssemblyName (`RadKit.Revit.SDK.targets:59-74`, `:63`); there is no pack target. Core is bundled by `tools/pack-bundle.ps1:32-114` and uploaded only as a CI artefact (`ci.yml:90-98`). `release.yml:31-45` packs and pushes NuGet only. The repository is private with no releases (00, Baseline table).

**Rollback coverage**

| Path | Crash-safe file operations | Restores the previous version when the new one fails to load | Evidence |
|---|---|---|---|
| In-session module update | Yes (journal, `UpdateStaging.cs:218-252`) | `OnLoad` failure: yes. `OnRevitStartup` failure: no. Swap `IOException`: no | `ModuleLoader.cs:334,347-363` |
| Startup reconcile (module) | Yes (`UpdateStaging.cs:590-722`) | No: backup deleted at swap-done | `UpdateStaging.cs:465-467,503-504` |
| Bootstrap Core apply | Yes (`CoreStagedUpdate.cs:182-228`) | No: backup deleted at copy-done; a Core load failure shows a TaskDialog only | `CoreStagedUpdate.cs:165-168`; `Bootstrap.cs:46-53` |

## 4. Update UI — all vs one

### 4.1 What exists today

| Surface | What it does | Evidence | Limits |
|---|---|---|---|
| Startup notice (Output block "Update check") | Lists Core and module updates; first notes line per module; "No update has been applied automatically." | `App.cs:315-337` | Counts Error and Disabled modules the command will not offer (`App.cs:257-260`); no Core notes (`:322-325`); read-only |
| Update Modules (Core ribbon button) | Checks sources, confirms, then updates Core and modules in one batch | `App.cs:446-456`; `UpdateModulesCommand.cs:63-213` | UI thread, no cancel (`:73-76`); Active only (`:85-86`); "Install all" or "Cancel" only (`:118-119`); no notes in the confirm step (`:107-111`) |
| Output block "Module update" | One line per item plus a tally ("n of m module(s) updated; Core staged for the next start") | `UpdateModulesCommand.cs:138-209` | Text only, no results view; "untouched" can be wrong after a swap `IOException` (UL-12) |
| Ribbon sync notice | One coalesced restart advisory per batch | `UpdateModulesCommand.cs:212`; `RibbonSyncNotice.cs:15-30` | None for v1 |
| Module Management | Modal list with state badges; Reload (Active only), Disable/Enable (not for Error), Open | `ModuleManagementDialog.cs:20-22,301-349` | No Update, Install, Remove or Retry |
| Reload Modules | Full rescan; retries Error modules | `ReloadModulesCommand.cs:43`; `ModuleLoader.cs:148-186` | All or nothing; no per-module retry |

### 4.2 What v1 needs

| Need | Criterion | Tag | Today |
|---|---|---|---|
| Update all, including Error and Disabled modules, with Core-dependent sequencing and the same set as the startup notice | V1-08 | Must-v1 | Partly (UL-09, UL-11a) |
| Update one: any subset, Core only, a single module from Module Management | V1-09 | Must-v1 | Not met (UL-10) |
| A check that never freezes Revit, is bounded, and gives one warning per unreachable source | V1-13 | Must-v1 | Not met (UL-08) |
| Honest outcomes, with rollback when a new version fails to load | V1-11, V1-06 | Must-v1 | Partly (UL-06, UL-12) |
| Versions, source and release notes per item before confirming | V1-12 | Should-v1 | Partly (UL-13) |
| Download progress and cancel | V1-45 | Should-v1 | Not met (UL-14) |
| Install from file, Remove, Retry in Module Management | V1-17 (Must); V1-46, V1-49 (Should) | as listed | Not met |

### 4.3 Proposed UI (sketch, proposal only)

One **Updates window** replaces the confirm TaskDialog (`UpdateModulesCommand.cs:112-122`). It is a code-only WPF window, the pattern this codebase already uses (`ModuleManagementDialog.cs:16`). `UI/SelectFromListWindow.cs` is a checkable list that could serve as a starting point, but whether it fits rows with notes, state and progress is unverified. The window has four phases.

```
+-- RAD·kit updates -----------------------------------------------------------------+
| Sources: Office share - OK  |  github acme/radkit-modules - unreachable, skipped    |
|-----------------------------------------------------------------------------------|
| [x] RAD·kit Core   0.9.1 -> 1.0.0  Office share   applies at the next Revit start  |
|       > Release notes                                                             |
| [x] room-sync      1.1.0 -> 1.2.0  Office share   Active   (updates in-session)    |
| [x] sheet-tools    2.0.0 -> 2.1.0  acme/modules   Error    (staged for restart)    |
| [ ] tagger         0.3.0 -> 0.4.0  acme/modules   needs Core 1.0: after restart    |
|-----------------------------------------------------------------------------------|
| [Select all] [Select none]                     [Update selected (3)]  [Cancel]     |
+-----------------------------------------------------------------------------------+
```

| Phase | Behaviour | Serves |
|---|---|---|
| 1. Checking | The window opens within 1 s with one status row per source. The check runs off the UI thread under one overall bound, and Cancel abandons it. A failed source becomes one warning line, and the window never says "up to date" when any source failed | V1-13, V1-15, V1-16 |
| 2. Selection | Core row pinned first. Every row is checked by default, which is "Update all"; unticking rows is "Update one"; ticking only Core is "Core only". State column: Active (in-session swap), Disabled or Error (swap without loading, or staged for restart), "after the Core restart" (greyed; re-offered at the next start). While `Staging\core` exists, the Core row reads "staged; restart Revit to apply" and is not re-offered (`CoreUpdateStager.HasStagedCore`, `CoreUpdateStager.cs:20-21`). Each row has a collapsed "Release notes" expander (GitHub body or sidecar `release-notes`) | V1-08, V1-09, V1-10, V1-12 |
| 3. Apply | One progress line per item (bytes, or indeterminate), with Cancel before the current item's swap. Swap, reload and Core staging stay on the UI thread, with `ConfigureAwait(false)` beneath | V1-45, V1-13 |
| 4. Results | One row per item with its outcome (Updated, Staged for restart, Rolled back, Not applied, Failed, with the reason). The same lines go to the single Output block, followed by one restart advisory | V1-11, V1-06 |

Module Management integration: an "Update available x.y.z" badge per row, with an Update button that opens the window with only that module checked (V1-09). It also gains Retry for Error rows (TASK-105, V1-49), Remove (V1-46) and "Install from file…" (V1-17).

Design constraint: the selection logic is a Revit-free `UpdatePlan` model. Its inputs are the catalogue, the installed modules in *all* states, the running Core and the staged Core. Its output is the rows and the default selection. The startup notice and the window both consume it, so they list the same set (V1-08), and it is headless-testable while `App.cs` and the commands remain behind the load wall.

## 5. Distribution channels

| Channel | Config (`sources::` entry) | How it is read | Constraints | Gaps | Status · tag |
|---|---|---|---|---|---|
| Local folder | `type: "path"`, `location: "C:\\RadKitStore"` (env vars allowed: `"%USERPROFILE%\\RadKitStore"`) | `FileSystemSource`: synchronous `*.zip` listing, twice per check (`FileSystemSource.cs:54,90`); `File.OpenRead` download (`:100-101`) | Flat, top level only; no `{year}` token (`ConfigLoader.cs:80-86`); names must parse (`UpdateAssetName.cs:21-61`); optional sidecar `{same-basename}.huml` | 2025 acceptance (TASK-110); user docs | Complete, live on 2026 · Must-v1 (V1-14) |
| UNC share | `type: "path"`, `location: "\\\\fileserver\\bim\\RadKit"` (**every backslash doubled**) | As local; the zip is streamed from the share and extracted to `Staging\.tmp-*` (`UpdateStaging.cs:129-145`) | Logon credentials only; read access suffices in code (unverified live); publishers should copy then rename so no half-written zip is listed | Unbounded when offline (UL-08); no live run; escaping undocumented (`core-config.md:17`); "fully qualified" not enforced (`UpdateSourceConfig.cs:61-66`); long paths unverified | Partial · Must-v1 (V1-15) |
| GitHub release | `type: "github-repo"`, `repo: "acme/radkit-modules"` | `GitHubReleasesSource`: `GET /releases?per_page=30` with ETag cache under `{year}\UpdateCache` (`UpdateCatalogue.cs:47-49`); 30 s timeout; asset via `browser_download_url`, buffered (`GitHubReleasesSource.cs:66-79`) | Public repo, unauthenticated, 60 requests/h/IP (decision record `:103`); drafts and prereleases ignored; release body = notes; no GUID before download | No live run (TASK-123, OD-1); 2 requests per check; 304 not free without auth; 403 throws instead of using the cache; 30-release window; proxy unverified | Partial · Must-v1 (V1-16) |
| Generic HTTPS URL | Not available: `type` must be `github-repo` or `path` (`UpdateSourceConfig.cs:68`) | n/a | Decision: "a generic URL is served by a GitHub release asset or a UNC path" (`:108-110`) | Whole channel (T-24) | Missing · Post-v1 (V1-20, OD-5) |

**Configuration example** (HUML, in the shape the generated file uses, `ConfigLoader.cs:114-121`):

```huml
check-for-updates: true
sources::
  - ::
    type: "path"
    name: "Office share"
    location: "\\\\fileserver\\bim\\RadKit"
  - ::
    type: "github-repo"
    name: "Acme modules"
    repo: "acme/radkit-modules"
```

**Source layout** (path sources are read flat; the same layout applies to the assets of a GitHub release):

```
\\fileserver\bim\RadKit\
  room-sync-1.2.0-revit2025.zip
  room-sync-1.2.0-revit2026.zip
  room-sync-1.2.0-revit2026.huml   optional sidecar: guid, release-notes, min-core-version,
                                   min-revit-version, max-revit-version (FileSystemSource.cs:19-28)
  RADkit.bundle-1.0.0.zip          a Core bundle; ANY configured source can serve one (IModuleSource.cs:29-33)
```

**Rate-limit arithmetic (inferred, not measured).** Each check costs 2 requests per GitHub source (`GitHubReleasesSource.cs:49,56`). Conditional 304s still count because the requests are unauthenticated. The startup check is throttled to once per 6 h per year, but Update Modules is not throttled. As a result, about 30 users starting Revit within one hour behind one office IP, each with one GitHub source, would exhaust the 60/h allowance. After that, every source throws on 403 rather than serving its cached catalogue (`:102-108`). Until T-14 lands, guidance for offices is a UNC mirror (00, V1-39).

## 6. First install and packaging

| Step in the author-to-user path | Today | Evidence | v1 needs | Tag |
|---|---|---|---|---|
| Build per year | The SDK package year is the module year; the deploy copies into `{year}\Modules\{AssemblyName}` | `module-csproj.md:23-24`; `RadKit.Revit.SDK.targets:59-74` | One command producing both years' zips (T-13) | Must-v1 (V1-18, V1-21) |
| Private dependencies | Dropped | `RadKit.Revit.SDK.targets:69-72`; TASK-126 | Runtime closure plus `.deps.json`, excluding the ALC-delegated assemblies (`ModuleLoadContext.cs:16-24`) (E-02) | Must-v1 (V1-18, V1-31) |
| Name the asset | The rule exists in the decision record only; misnamed assets get no visible feedback | decision record `:56-62`; `FileSystemSource.cs:63`; `GitHubReleasesSource.cs:214-215` | Name taken from `module.huml` id and version by the pack command; rules frozen and documented (T-15) | Must-v1 (V1-27, V1-40) |
| Publish | Copy to a share or attach to a GitHub release by hand; no guide | TASK-085 AC#2 To Do | Author and BIM-manager guides (E-06) | Must-v1 (V1-39, V1-40) |
| First install by a user | Hand-copy into `%APPDATA%\RadKit\Revit\{year}\Modules` | `installation.md:63-67`; `ModuleManagementDialog.cs:20-21` | "Install from file…" with identity checks (T-12) | Must-v1 (V1-17) |
| List installable modules from sources | Not offered ("Module-Store territory") | `UpdateChecker.cs:20-21` | Plain list from configured sources (T-20) | Should-v1 (V1-48) |
| Install Core | Extract `RADkit.bundle-{version}.zip` "from the release" | `installation.md:10`; no release exists (00 Baseline) | Release workflow publishing the bundle (E-04) | Must-v1 (V1-33, V1-34) |

**Proposed "Install from file…" flow** (T-12), built from existing parts:
1. Open the zip and descend into a single root folder, as `StageFromZip` already does (`UpdateStaging.cs:327-335`).
2. Read and `Validate` the manifest, then run the compatibility gate including the RevitAPI major, and the entry-type check (`:382-389`).
3. Check identity:
   - a GUID installed under another id is rejected;
   - an id installed under another GUID is rejected;
   - the same GUID and id follow the update path;
   - anything else is a fresh install, through a new `StageFromZip` variant with no expected GUID (today it requires one, `:129,306-308`).
4. The startup reconciler creates the fresh id directory at the next start (`:477-481`).

An in-session install would need a reconcile step before a rescan. That step does not exist today, so V1-17's "Active after a restart" is the realistic v1 target.

**Proposed pack command** (T-13):
- an MSBuild target, or a template script, that builds `Release R25` and `Release R26`;
- zips named `{id}-{version}-revit{year}.zip` from `module.huml`, not from the AssemblyName (`RadKit.Revit.SDK.targets:63`);
- the per-year RevitAPI-major check that `pack-bundle.ps1:89-107` runs for Core;
- an optional sidecar carrying release notes.

## 7. Risks

| # | Risk | Evidence | Criteria · tag | Addressed by |
|---|---|---|---|---|
| R1 | Cross-year contamination from a legacy year literal (confirmed on the dev machine): a 2025 session scans, watches and hot-reloads the 2026 folder, and reconcile or in-session swaps write into it. Affects configs first generated before `df76361` | `config.huml:4`; `radkit-20261206_001.log:4,21,41,63-77`; `App.cs:153`; `UpdateStaging.cs:477-481`; `CatalogueFilter.cs:36`; `git show df76361` (2026-07-04 20:57) | V1-03, V1-43 · Must-v1 | T-02 |
| R2 | A failed update can leave things worse than before: backups deleted before load (reconcile, bootstrap); an `OnRevitStartup` throw committed as Updated; swap `IOException` reported as "untouched"; no test of the RolledBack or StagedForRestart outcomes | `UpdateStaging.cs:503-504`; `CoreStagedUpdate.cs:165-168`; `ModuleLoader.cs:334,362-364`; `UpdateModulesCommand.cs:194-197` | V1-11, V1-06 · Must-v1 | T-07, T-08, T-09 |
| R3 | Update Modules freezes Revit on an unreachable share or host, then says "up to date" | `UpdateModulesCommand.cs:73-76,100-103`; `FileSystemSource.cs:54,90`; `GitHubReleasesSource.cs:49,56,84`; `UpdateCatalogue.cs:82-86` | V1-13, V1-15 · Must-v1 | T-03, T-04 |
| R4 | Two Must criteria (V1-08, V1-09) depend on UI that has not been started. Only per-row retry has an open task (TASK-105); Reload Modules is the only Error recovery | `UpdateModulesCommand.cs:85-86,118-119`; `ModuleManagementDialog.cs:20-21`; TASK-105; `radkit-20261206_001.log:110-121` | V1-08, V1-09 · Must-v1 | T-05, T-06, E-08 |
| R5 | Any configured source can replace Core; no hash or signature anywhere; undocumented | `IModuleSource.cs:29-33`; `CoreStagedUpdate.cs:107-118`; grep (no Authenticode, X509, SHA256); decision record `:88-89` | V1-37 · Must-v1 | E-05, T-25 (Post-v1) |
| R6 | Silent downgrade or endless re-offer: payload versions never cross-checked, and no Core downgrade guard | `UpdateModulesCommand.cs:183`; `UpdateStaging.cs:300-318`; `CoreStagedUpdate.cs:91-126` | V1-10, V1-31 · Must-v1 | T-09, T-11 |
| R7 | The GitHub channel is unproven and its rate-limit design is wrong; a 403 does not fall back to the cache | TASK-123; `GitHubReleasesSource.cs:20-23,49,56,102-108`; GitHub REST best practices | V1-16 · Must-v1 | T-14, E-03 |
| R8 | No public path to install or self-update: no GitHub release or bundle asset, and no default source | `release.yml:31-45`; `ci.yml:90-98`; `ConfigLoader.cs:114-121`; 00 Baseline (repo private) | V1-33, V1-34, V1-10 · Must-v1 | E-04, T-22 |
| R9 | No supported packaging; private dependencies dropped; misnamed assets invisible, so updates are never offered | `RadKit.Revit.SDK.targets:59-74`; TASK-126; `FileSystemSource.cs:63`; `UpdateChecker.cs:33-45` | V1-18, V1-40 · Must-v1 | T-13, E-02, T-15 |
| R10 | A single-backslash UNC path breaks the whole config (all sources lost) or is silently garbled | `.claude/rules/huml.md:16`; `core-config.md:17,57-59` | V1-15, V1-39 · Must-v1 (docs) | E-06, T-23 |
| R11 | Same-year multi-instance races on shadow copies, staging and the Core apply (unverified) | `ShadowCopyHelper.cs:69-89`; `UpdateStaging.cs:260-280`; `CoreStagedUpdate.cs:122-125,212-221`; TASK-100 | V1-47 · Should-v1 | T-18 |
| R12 | Cross-source id shadowing hides valid updates, silently outside developer mode | `CatalogueFilter.cs:66-69`; `UpdateChecker.cs:47-52`; `App.cs:284-285`; `AppLog.cs:32-34` | V1-31 · Should-v1 | T-19 |
| R13 | Thin evidence outside 2026: no 2025 update-loop run, and the orchestration code is untested headless | TASK-110; `test-results.md:43-46` (03 appendix; Commands 3.5%, `App.cs` 0%, `UpdateCatalogue` 0%) | V1-29, V1-30 · Must-v1 | T-01, T-03 AC#5, T-04 AC#2 |
| R14 | Unverified at runtime: SMB timeout duration, long paths under the staging root, an authenticating proxy, the `Accept` header on redirected downloads, read-only shares | `GitHubReleasesSource.cs:68,81-87`; `UpdateStaging.cs:129-145`; doc-006 (no UNC run) | V1-15, V1-16 · Must-v1 | T-01, E-03 |

## 8. Proposed tasks

The tasks were deduplicated in three ways: against the open backlog (`backlog task list --plain`), against each other across the two sweeps, and against 00. Where an open task already covers the ground, the proposal is an **edit (E-nn)** to that task, not a new one. The verifier's backlog searches found no open task for: an RC checklist, install from file, module packaging, a payload-version cross-check, catalogue shadowing, a machine overlay, a default Core source, selective update, rollback, or a cross-process lock.

| ID | Title | Tag (criteria) | Covers | Dedup / related |
|---|---|---|---|---|
| T-01 | RC checklist and record: update loop and the three channels, both years | Must-v1 (V1-30, V1-14, V1-15) | UL-01, DS-01, DS-02 | New; TASK-110, TASK-120 (Done, dev loop only), TASK-123 |
| T-02 | Year-literal `modules-directory`: migrate or warn; refuse cross-year writes | Must-v1 (V1-03, V1-43) | UL-02 | New; TASK-081 (Done), TASK-110 AC#2, TASK-111 |
| T-03 | Bounded, abandonable source check with one warning per failing source | Must-v1 (V1-13, V1-15) | UL-08, DS-02, DS-03 | New; E-07 (downloads) follows it |
| T-04 | Startup check: same set as Update Modules; stamp only after a successful check | Must-v1 (V1-07, V1-08) | UL-07, DS-03 | New; TASK-7 (Done) |
| T-05 | Updates window: update all or one, Core row, results summary | Must-v1 (V1-09, V1-08) | UL-10, UL-17 | New; TASK-094 (Done) |
| T-06 | Update all covers Error and Disabled modules, Core-dependent sequencing, staged-Core state | Must-v1 (V1-08, V1-10) | UL-09, UL-11a, UL-15 | New |
| T-07 | Startup reconcile: keep the backup until Active; restore on load failure; report | Must-v1 (V1-11, V1-06) | UL-06 | New; TASK-092, TASK-124 (Done) |
| T-08 | In-session update: roll back on `OnRevitStartup` and swap I/O failures; honest outcomes | Must-v1 (V1-11, V1-06) | UL-12 | New; contradicts Done TASK-094 AC#2 |
| T-09 | Core update: no downgrade, restore after a failed start, surfaced outcomes, both-year stance | Must-v1 (V1-10, V1-11) | UL-15, UL-16, DS-07 | New; TASK-095 (Done) |
| T-10 | Freeze the Bootstrap-to-Core contract; minimum-bootstrap check | Must-v1 (V1-44, V1-27) | UL-16 | New; TASK-131 covers SDK API only |
| T-11 | Module payload version cross-check | Must-v1 (V1-31, V1-05) | DS-07 | New; complements TASK-142 |
| T-12 | Module Management: "Install from file…" with identity checks | Must-v1 (V1-17) | UL-17, DS-09 | New; OD-4 |
| T-13 | `RadKitPackModule`: per-year module zips | Must-v1 (V1-18, V1-21) | DS-11 | New; after E-02; TASK-035, TASK-085 |
| T-14 | GitHub source: one request per check, cached fallback, paging | Must-v1 (V1-16) | DS-04 | New; TASK-123 |
| T-15 | Freeze and document asset naming; visible warning for misnamed assets | Must-v1 (V1-27, V1-40) | DS-06 | New; TASK-131, TASK-085 |
| E-01 | TASK-125: move AC#2 into m-4 and add the stage/apply/reconcile leg | Must-v1 (V1-05) | UL-03 | Edit (00 already moves AC#2 to V1-05) |
| E-02 | TASK-126: deploy and pack the runtime closure | Must-v1 (V1-18, V1-31) | DS-12 | Edit |
| E-03 | TASK-123: both years, redirect, proxy; fix the AC#3 premise | Must-v1 (V1-16) | DS-04 | Edit; OD-1 |
| E-04 | TASK-128: GitHub release with the bundle, notices, all-DLL check, immutable releases | Must-v1 (V1-33, V1-34, V1-38, V1-01) | DS-16 | Edit; TASK-114, TASK-093 |
| E-05 | TASK-042: sharpen AC#1 for distribution trust | Must-v1 (V1-37) | DS-15 | Edit |
| E-06 | TASK-085: BIM-manager and author distribution guides (*superseded in part by 06:* #1 and #3 go to N-48, 06 CR-03) | Must-v1 (V1-39, V1-40) | DS-18, UL-18 | Edit |
| T-16 | Release notes, versions and source on every row | Should-v1 (V1-12) | UL-13 | New; builds on T-05 |
| T-17 | Remove a module (including Error and Disabled) | Should-v1 (V1-46) | UL-18 | New; TASK-105 |
| T-18 | Cross-process lock for staging, reconcile, apply and shadow cleanup | Should-v1 (V1-47) | UL-19 | New; TASK-100 |
| T-19 | Catalogue: no cross-source shadowing on id clashes | Should-v1 (V1-31) | DS-08 | New |
| T-20 | List and install not-yet-installed modules from configured sources | Should-v1 (V1-48) | DS-10 | New; shares T-12's identity checks; OD-4 |
| T-21 | Machine-level config overlay and update policy | Should-v1 (V1-19) | DS-14 | New; OD-6 |
| T-22 | Official release repository as the default Core source | Should-v1 (V1-10, V1-39) | DS-17 | New; owner decision; OD-1 |
| T-23 | `sources::` hardening: fully qualified locations, per-instance routing, current example | Should-v1 (V1-31, V1-15) | DS-13, DS-02 | New; TASK-117 (store-url removal) related |
| E-07 | TASK-116: re-scope into m-4 as download progress and cancel | Should-v1 (V1-45) | UL-14 | Edit (00 V1-13 already recommends m-4) |
| E-08 | TASK-105: add ACs for per-row Retry | Should-v1 (V1-49) | UL-11b | Edit (TASK-105 has no ACs) |
| E-09 | TASK-108: add superseded notes to the spec's store and updater sections | Should-v1 (V1-41) | DS-18 | Edit |
| T-24 | `type: "url"` source over a static HTTPS index | Post-v1 (V1-20) | DS-05 | New; OD-5 |
| T-25 | Verify the staged Core's publisher; restrict Core bundles | Post-v1 | DS-15 | New; TASK-042 AC#2-3, TASK-114 |

### 8.1 Must-v1: new tasks

**T-01 — RC checklist and record: update loop and the three channels, both years.**
1. The release-candidate checklist (V1-30) gains numbered update-loop steps:
   - startup notice and throttle;
   - update all, update one, Core only;
   - an Error-state module update and a staged-for-restart apply;
   - Core self-update with a `bootstrap.log` check;
   - rollback after a deliberately throwing update;
   - an unreachable UNC source.
2. It gains channel steps:
   - a local folder holding `{id}-{version}-revit2025.zip`, `{id}-{version}-revit2026.zip` and `RADkit.bundle-{v}.zip` lists only the running year's module update plus the Core bundle;
   - a sidecar's `release-notes` appear in the notice;
   - a `\\server\share` source works under two Windows user profiles, including a share where the user has read-only permission;
   - the GitHub leg runs per E-03.
3. Each step names the expected log line or UI text. A step that relies on a Debug-level line (e.g. "Update check skipped", `App.cs:272`) states that `developer-mode: true` is required (`AppLog.cs:32-34`), or checks the `UpdateCache\last-check.stamp` timestamp instead.
4. The checklist is run on 2025.5 and 2026.5 and recorded, step by step with the Revit build, in an RC backlog doc.

**T-02 — Year-literal `modules-directory`: migrate or warn; refuse cross-year writes.**
1. With `modules-directory` equal to the former default literal (`%APPDATA%\RadKit\Revit\2026\Modules`), a 2025 session either scans `…\2025\Modules`, or logs one Warning and writes one Output-window line naming the literal and the fix. Keep it to one line: the config-error UI is TASK-096, Post-v1.
2. If migration is chosen, only the exact former default literal is rewritten to `{year}`, a `config.huml.bak` is kept, and custom paths are untouched (headless test per case).
3. A Revit-free check refuses to reconcile, stage into or watch a directory that is the default per-year layout of a *different* Revit year (`%APPDATA%\RadKit\Revit\{other}\Modules`), with one Warning. Custom paths that merely contain a year-like segment (e.g. `C:\Standards\2026\…`) are exempt (headless tests).
4. Manual: run 2025.5 and 2026.5 side by side from the dev machine's current config; each log's "Loading modules from" line names its own year.
5. `docs/conventions/core-config.md` lists Staging (including `bootstrap.log`) and UpdateCache among the year-scoped paths.

**T-03 — Bounded, abandonable source check with one warning per failing source.**
1. Update Modules runs the source check off the Revit UI thread behind a cancellable progress window that appears within 1 s. Revit stays responsive (manual, 2025.5 and 2026.5).
2. The whole check has one overall bound: default 10 s, injectable so headless tests use milliseconds. Sources run concurrently or under that single deadline. A path listing runs on a task that can be abandoned, because a token cannot interrupt a blocked `Directory.EnumerateFiles` (`FileSystemSource.cs:54-56`) (headless test with a blocking fake listing).
3. Each path source is listed once per check and serves module and Core entries from that one listing (headless, through a filesystem seam that counts listings).
4. A failed, timed-out or abandoned source yields exactly one result warning and one log warning (today two, `UpdateCatalogue.cs:84,116`). The result never says "up to date" when any source failed (Revit-free message composer, headless).
5. Headless tests cover `UpdateCatalogue.CreateSources` and `GatherAsync`:
   - a throwing source yields one warning while the other sources still contribute;
   - cancellation propagates;
   - the result reports how many sources answered (used by T-04).
6. A truncated or unreadable zip produces one per-module failure line; the installed module and the staging root are untouched (headless).
7. The remarks in `IModuleSource` (`:13-18`) and `FileSystemSource` (`:33-35`) describe the threading and the bound as implemented.

**T-04 — Startup check: same set as Update Modules; stamp only after a successful check.**
1. The startup notice and Update Modules take their module lists from one Revit-free selection function. A headless test covers Active, Error and Disabled modules; T-06 extends the same function.
2. The stamp decision moves out of `App.StartUpdateCheck` (0% headless coverage) into Revit-free code. The stamp is not written when no source answered: with all-throwing fakes, `ShouldCheck` stays true (headless).
3. When any source fails, the log line and the notice name it, instead of "all … up to date" (`App.cs:293-296`).
4. Manual on 2025.5 and 2026.5: an update is listed, and a second start within 6 h makes no source call. Verify with `developer-mode: true` (Debug line), or through an unchanged stamp file.

**T-05 — Updates window: update all or one, Core row, results summary.**
1. The "Install all / Cancel" TaskDialog (`UpdateModulesCommand.cs:112-122`) is replaced by the §4.3 window. Core and each module update are checkable rows showing installed → new version, source and module state. All rows are checked by default, and Update applies only the checked rows.
2. With three module updates offered, selecting one leaves the other two and Core at their old versions (manual, both years).
3. With only Core checked, Core is staged and no module is unloaded (manual; headless on the plan).
4. A Revit-free selection model is headless-tested for: all, none, Core only, one module, and an Error-state module.
5. The window ends with a results summary: one row per item with its outcome (Updated, Staged for restart, Rolled back, Not applied, Failed). The same lines appear in the single Output block.
6. Module Management shows "Update available x.y.z" on a row and offers Update, which opens the window with only that module checked.

**T-06 — Update all covers Error and Disabled modules, Core-dependent sequencing, staged-Core state.**
1. Update Modules offers updates for Active, Disabled and Error modules that have a parsed manifest. Parse-error rows (no manifest) are excluded and pointed to "Install from file…" (T-12).
2. A Disabled or Error module with no loaded ALC is swapped without being loaded. An Error module that failed in `OnLoad` or `OnRevitStartup` still holds an ALC (`ModuleLoader.cs:580-582,594`; `UnloadModule` refuses non-Active records, `:619-623`), so it is unloaded first or staged for restart. Headless loader tests with the fake activator cover both Error variants, and each outcome is in the same Output block.
3. A module update whose `min-core-version` exceeds the running Core, but not the Core being staged, is listed as "after the Core restart" rather than dropped (`CatalogueFilter.cs:56-57`). It is offered at the next start regardless of the 6 h throttle (headless on the selection).
4. While `Staging\core` exists, About and Update Modules show "Core X staged; restart Revit to apply" and do not download it again; `CoreUpdateStager.HasStagedCore` gains a production caller.
5. Manual on 2025.5 and 2026.5 (V1-08 acceptance):
   - one source carries updates for an Active, an Error and a Disabled module plus a Core bundle;
   - all outcomes appear in one Output block;
   - the startup notice and the command list the same set.

**T-07 — Startup reconcile: keep the backup until Active; restore on load failure; report.**
1. Reconcile no longer deletes the `{guid:N}.backup-*` directory at swap-done (`UpdateStaging.cs:503-504`). Backup and journal are kept until the post-scan load reaches Active and `OnRevitStartup` returns.
2. A staged update whose entry throws in `OnLoad` is restored to the previous version in the same startup. The module ends Active at the old version and the staged content is quarantined (headless, through the `IModuleActivator` seam).
3. A throw in `OnRevitStartup` gives the same result (headless through `DispatchRevitStartup` with a fake module, plus one in-Revit test on both years).
4. A crash between swap and load (journal at swap-done, backup present) is recovered at the next start with no data loss (headless).
5. Every applied, quarantined or restored outcome appears once in a startup Output block naming the module, versions and reason (today it is only logged, `App.cs:155-159`).

**T-08 — In-session update: roll back on `OnRevitStartup` and swap I/O failures; honest outcomes.**
1. When the updated module's `OnRevitStartup` throws, the previous version is restored and reloaded and the outcome is RolledBack. The backup is deleted only after `OnRevitStartup` returns (today `Commit()` runs first, `ModuleLoader.cs:362-363`). In-Revit test with a throwing fixture, both years.
2. An `IOException` from the swap (`:334`) is caught, and the previous directory is restored and reloaded in the same session. The message says "untouched" only when no file was moved. Headless for the staging part (hold a `FileShare.None` handle in the target); in-Revit for the reload.
3. When the restored version also fails to load, the outcome and the message say so and name both errors (today the message is unconditional, `:352-358`).
4. The failed version's ALC is unloaded before the rollback reload. Today `record.LoadContext` is overwritten at `:353`; the leak is unverified at runtime.
5. The in-Revit tier gains tests for the RolledBack and StagedForRestart outcomes on 2025 and 2026. `.claude/rules/updater.md` states one rule for when `Commit()` runs; it currently both reserves rollback for an `OnRevitStartup` throw and says "Commit() only after LoadModule reaches Active".

**T-09 — Core update: no downgrade, restore after a failed start, surfaced outcomes, both-year stance.**
1. `CoreUpdateStager` rejects a bundle whose Core version differs from the version in the bundle name, or is not newer than the running Core. The version is `AssemblyInformationalVersion` read through metadata, with the SourceLink `+sha` suffix stripped (headless).
2. The bootstrap quarantines a staged Core that is not newer than the installed Core, with a logged reason. It reads the version through metadata, without loading the assembly (headless).
3. The bootstrap keeps `core.apply\backup` until Core's `OnStartup` returns `Succeeded`. If Core fails to load or start, the bootstrap records the failure and restores the backup at the next start before loading Core. Headless on the journal; manual with a deliberately throwing Core.
4. Core shows each bootstrap outcome since the last start (applied, quarantined, restored) once in the Output window. It reads them from a small status file, not from `bootstrap.log` (headless parser test).
5. A recorded decision either stages every year present in the bundle into that year's staging root, or the user docs state that only the running year updates and the other year updates from its own session (`UpdateChecker.cs:78`).
6. Manual on both years: the RC applies over 0.9.1, About shows the new version, and `bootstrap.log` records the apply.

**T-10 — Freeze the Bootstrap-to-Core contract; minimum-bootstrap check.**
1. A headless test pins:
   - the entry type name `RadKit.Revit.Core.App`;
   - the staging layout `core\`, `core.apply\` and `quarantine\`;
   - the journal steps `begin`, `backup-done` and `copy-done`.
2. A staged Core can declare a minimum bootstrap version. The 1.0 bootstrap quarantines a payload it cannot host, with a logged reason (headless).
3. The contract is listed in the V1-27 compatibility document.

**T-11 — Module payload version cross-check.**
1. A module payload whose `module.huml` version differs from the catalogue entry's version is rejected before any unload, with a message naming both versions (headless).
2. On the update path, a payload that is not strictly newer than the installed module is rejected (headless).
3. The installed module is untouched in every rejection case, and the rejection appears in the same Output block.

**T-12 — Module Management: "Install from file…" with identity checks.**
1. "Install from file…" accepts a module zip, flat or with one leading root folder, from a local, UNC or downloaded location.
2. Before anything is staged, the zip's `module.huml` is checked: `Validate`, the compatibility gate including the RevitAPI major, and the entry type. A failure names the reason.
3. A zip whose GUID is installed under another id, or whose id is installed with another GUID, is rejected with a message naming both (headless).
4. A zip whose GUID and id are already installed follows the update path: same checks, no duplicate folder.
5. A new module is staged through a `StageFromZip` variant with no expected GUID, and is Active after the next restart on 2025.5 and 2026.5. Manual, from a folder, a UNC share and a GitHub asset, recorded in the RC doc.
6. Headless tests cover fresh-install staging and every identity rejection.

**T-13 — `RadKitPackModule`: per-year module zips.**
1. One command (an SDK-package MSBuild target, or a template script) produces `{id}-{version}-revit2025.zip` and `{id}-{version}-revit2026.zip`. `{id}` and `{version}` are read from `module.huml`, not from the AssemblyName.
2. Each zip contains `module.huml`, the module assembly, icons, its `.deps.json` and its private dependencies (through E-02). It contains none of the assemblies the module ALC delegates to Core (`ModuleLoadContext.cs:16-24`).
3. Packing fails if the module assembly references a RevitAPI major other than the year minus 2000; this is the same check as `pack-bundle.ps1:89-107`.
4. The zips parse with `UpdateAssetName` and install through a path source on 2025.5 and 2026.5.
5. Optionally, a sidecar `.huml` carrying `release-notes` is emitted beside each zip.
6. The new MSBuild properties are documented in `module-csproj.md` and listed in the V1-27 compatibility document.

**T-14 — GitHub source: one request per check, cached fallback, paging.**
1. One check, covering both the module listing and the Core listing, sends exactly one releases request per GitHub source (the headless handler counts 1).
2. On a 403, a 429 or a network failure with a cached body present, the source serves the cached catalogue and raises exactly one warning naming the source, plus the reset time when `X-RateLimit-Reset` is present (headless).
3. A repository with more than 30 releases still offers each module's newest asset, through `per_page=100` plus `Link`-header paging up to a fixed bound (headless, two pages).
4. The GitHubReleasesSource remarks (`:20-23,55`), `.claude/rules/updater.md`, decision record `:103-107` and TASK-123 AC#3 no longer claim that an unauthenticated 304 is free.

**T-15 — Freeze and document asset naming; visible warning for misnamed assets.**
1. The V1-27 compatibility document lists both asset rules, with `UpdateAssetNameTests` and `CoreBundleAssetNameTests` named as the tests that enforce them.
2. Those tests' failure messages name the 1.x compatibility promise.
3. The author publishing guide states that `{id}` and `{version}` must equal the `module.huml` id and version.
4. A `.zip` on a source whose name parses under neither rule produces one Information-level warning per check naming the file, as the decision record intended (`:61`). Today it is Debug at `FileSystemSource.cs:63`, or silent at `GitHubReleasesSource.cs:214-215`.

### 8.2 Must-v1: edits to open tasks

**E-01 — TASK-125** (To Do, m-13).
1. Move AC#2 ("A module whose SDK reference is newer than Core's lands in Error with a message naming both versions") into m-4 as Must-v1 (V1-05), or split it out into its own task.
2. Add: `UpdateStaging.CheckInstallable` runs the same metadata-only SDK-reference check, so such an update is rejected at stage, apply and reconcile before any unload (headless).
3. Add: a module built against an older SDK minor still loads Active (headless).
4. AC#1 (RADKIT004) stays in m-13 as Should-v1 (V1-25).

**E-02 — TASK-126** (bug, To Do, m-13).
1. AC#1 becomes: `RadKitDeployModule` and the pack command (T-13) copy the module's runtime closure plus its `.deps.json`, excluding the ALC-delegated and framework assemblies (`ModuleLoadContext.cs:16-24`). The "or the limitation is documented" escape no longer satisfies V1-18.
2. Add: a sample module with a pure-managed NuGet dependency loads Active from the deploy folder and from an installed zip on 2025.5 and 2026.5.
3. AC#2 is kept and strengthened: a build-time check fails when a delegated assembly lands in a module folder or zip.
4. Add: in Revit, the module and its dependency still unload on reload, with no unload-timeout warning.

**E-03 — TASK-123** (To Do, m-4).
1. AC#1: the public release carries assets for both years plus the bundle.
2. AC#2 is extended to 2025.5 and 2026.5.
3. AC#3 is rewritten: a 304 serves the cache, but the request still counts against the unauthenticated limit (the premise is fixed by T-14).
4. Add: asset downloads through `browser_download_url` succeed via GitHub's redirect with the source's default headers (`Accept: application/vnd.github+json` is sent on downloads, `GitHubReleasesSource.cs:68,86`).
5. Add: behaviour behind the system proxy is verified, or recorded as a limitation in the admin guide.
6. Add: results are recorded in the RC doc. This depends on OD-1.

**E-04 — TASK-128** (To Do, m-18).
1. Add: the workflow runs `pack-bundle.ps1` on the tagged master commit and attaches `RADkit.bundle-{version}.zip` to the GitHub release `v{version}`. The asset name parses with `CoreBundleAssetName`, stable releases are not marked prerelease, and RCs follow OD-11.
2. Add: the bundle contains LICENSE and THIRD-PARTY-NOTICES (today it copies dll, json and addin files only, `pack-bundle.ps1:46-48`).
3. Add: `pack-bundle.ps1` checks the RevitAPI reference of every shipped DLL, not only Core's (`:89-107`).
4. Add: the `PackageContents.xml` CompanyDetails URL resolves anonymously (`:66`).
5. Add: the release repository has immutable releases enabled.

**E-05 — TASK-042** (To Do, m-6). AC#1 is made specific and delivered inside the V1-39 user and admin docs. AC#2-3, the signature spike, stay Post-v1. AC#1 should state:
1. Modules and Core run at full trust inside Revit.
2. Sources are trusted by configuration, and any configured source can supply a Core bundle that replaces Core at the next start (`IModuleSource.cs:29-33`). That bundle is checked only for the presence of `Core.dll` and its RevitAPI major (`CoreStagedUpdate.cs:107-118`).
3. Path-source shares must be writable by administrators only, and the docs say why.
4. GitHub release assets are immutable only when the repository enables immutable releases, so module authors are advised to enable it.

**E-06 — TASK-085** (To Do, m-13). *Superseded in part by 06:* #1 (the BIM-manager guide) and #3 go to N-48 under V1-39; TASK-085 keeps #2, the author guide, under V1-40 (06 CR-03, §5). 02 G-13 (user and admin documents) is the gap N-48 takes over; 02 C-06 gives it the README's user-document links.
1. AC#2 is expanded into a BIM-manager guide covering:
   - a flat, top-level share;
   - both asset rules and the optional sidecar fields;
   - copy-then-rename publishing and read-only share permissions;
   - doubled backslashes for UNC locations in HUML (`.claude/rules/huml.md:16`);
   - misnamed assets being invisible outside developer mode until T-15 lands;
   - a UNC mirror where many users share one IP;
   - the trust note (E-05) and how to add the RAD·kit release repository as a source;
   - per-year manual removal.
2. Add an author guide covering the pack command (T-13), per-year zips, uploading assets to a GitHub release, and the id/version rule.
3. The Modules section of `installation.md` is brought up to date, with no "once RV1-F lands" (`:66-67`).

### 8.3 Should-v1

**T-16 — Release notes, versions and source on every row.**
1. Each row in the T-05 window shows installed → new version, the source name and the full notes text (GitHub release body or sidecar `release-notes`), collapsed by default.
2. The Core row shows its source and notes. For a path source, an optional `RADkit.bundle-{version}.huml` sidecar supplies the notes; otherwise the row says "no release notes".
3. The startup notice prints the first notes line for Core, as it already does for modules (`App.cs:322-333`).
4. A Revit-free line composer is headless-tested with and without notes.

**T-17 — Remove a module (including Error and Disabled).**
1. Every Module Management row has Remove. After confirmation, the module is unloaded if it is Active, and its folder moves to a year-scoped `Staging\removed\`. Its panels stay hidden and it does not load at the next start.
2. A locked folder is staged for removal and completed by the startup reconciler (headless).
3. The shared data directory (`core-config.md:43-45`) is kept unless the user opts in, with a note that it is shared across years.
4. `docs/installation.md` gives the per-year manual removal steps.
5. Manual on both years, for an Active module and for an Error module.

**T-18 — Cross-process lock for staging, reconcile, apply and shadow cleanup.**
1. A per-year named mutex guards `Reconcile`, the stage-to-commit window of an in-session update, and Core staging. A second instance waits a bounded time, or skips with a log line (headless, two threads or processes).
2. Shadow copies are per process (`ShadowCopy\{year}\{pid}\…`), and `CleanStale` deletes only folders whose process is no longer running (headless).
3. While another same-year Revit process is running, the bootstrap leaves a staged Core in place, neither applied nor quarantined, and logs why.
4. Manual: with two Revit 2026 instances, update in one while the other starts. There is no journal error and no missing shadow file, and both instances load their modules.

**T-19 — Catalogue: no cross-source shadowing on id clashes.**
1. Path entries whose sidecar GUID conflicts with the installed module are dropped before reduction, as the decision record intends (`:82-83`) (headless).
2. When the chosen entry fails GUID verification after download, the next-best entry from another source is tried, or the Output block names the conflicting source.
3. Headless tests cover two sources offering the same id with different GUIDs: GitHub without a GUID, and a path source with a sidecar.
4. An identity conflict produces one Information-level warning per check, not a Debug note (`UpdateChecker.cs:49-50`; `App.cs:284-285`).

**T-20 — List and install not-yet-installed modules from configured sources.**
1. A list shows the modules that configured sources offer for the running year and that are not installed, with version, source and notes.
2. Installing one downloads it, checks the manifest after download (GitHub entries carry no GUID beforehand, `ModuleCatalogueEntry.cs:18-19`), and stages a fresh install through T-12's identity checks.
3. The same id offered by two sources with different GUIDs, or a GUID that clashes with an installed module, is rejected with a message naming the sources.
4. Headless tests cover the listing and the identity rules.

**T-21 — Machine-level config overlay and update policy (OD-6).**
1. When a read-only `%PROGRAMDATA%\RadKit\Revit\config.huml` exists, its sources merge beneath the user's.
2. A policy key in the machine file disables Update Modules and/or the startup check; the proposal is `updates:` with the values off, notify and allow. User config cannot override it.
3. A malformed machine file never stops startup: it is logged and the user config still applies.
4. Headless tests cover merge order and policy precedence, with the merge kept in Revit-free `ConfigLoader` code.
5. The admin guide documents the file, its keys and its precedence, replacing "Disable self-updates" (`installation.md:55-56`).

**T-22 — Official release repository as the default Core source.**
1. An owner decision is recorded: a default `github-repo` source, or an implicit built-in Core source. This depends on OD-1.
2. A fresh install's generated `config.huml` lists the source (today the example is commented out, `ConfigLoader.cs:114-121`). Existing files are not rewritten silently, and the docs explain how to add it.
3. `installation.md` documents the default source and how to remove it.
4. A headless test pins the generated default content.

**T-23 — `sources::` hardening.**
1. A path location that is not fully qualified *after* env-var expansion is skipped, with a warning naming the entry. The check uses `Path.IsPathFullyQualified`, because `IsPathRooted` accepts `\server\share` and `C:foo`. Env-var locations such as `%TEMP%\\RadKitStore` keep working (`CoreConfigTests.cs:77`) (headless).
2. Downloads are routed by source instance, not by display name (`UpdateModulesCommand.cs:146,177`). Two sources of different types that share a `name:` still download from their own source (headless).
3. Duplicate display names produce one startup warning.
4. The `core-config.md` example (`:74-84`) shows a `sources::` block with a doubled-backslash UNC location, and drops `store-url`.

**E-07 — TASK-116** (To Do, Low, m-7). Move it to m-4 as Should-v1 (V1-45), keeping AC#2 (no dispatcher deadlock; the apply stays on the UI thread). Its ACs become:
1. Each download shows progress (bytes, or indeterminate) through the Core progress window (`RadKitUiService.cs:183-188`) and has a working Cancel.
2. Cancelling before the swap leaves the installed version and the staging area unchanged. Headless on staging; manual on both years.
3. A throttled share leaves Revit responsive during the download (manual).
4. A stalled transfer is cancelled within a stated bound, while a large Core bundle over a slow link completes (headless, with a slow `HttpMessageHandler`, `GitHubReleasesSource.cs:37`).

**E-08 — TASK-105** (To Do, m-16; currently has no ACs). Add:
1. `ReloadModule` accepts an Error-state record. A headless loader test with the fake activator shows Error → Active once the cause is fixed.
2. The dev watcher's re-check accepts Active or Error, and keeps the Disabled guard.
3. Module Management offers Retry on Error rows (today Reload and Disable are disabled there, `ModuleManagementDialog.cs:307,321`).
4. Manual on both years: break `module.huml`, then fix it. Retry, or the watcher prompt, brings the module Active with no restart.
5. Once T-12 lands, a parse-error module (no manifest, `ModuleManagementDialog.cs:165-168`) can be replaced through "Install from file…", matched by folder name, after an explicit confirmation.

**E-09 — TASK-108** (To Do, m-7). Widen it: the design spec's Module Store and Updater sections (`:502,:530,:560`) gain a superseded note pointing to `docs/decisions/2026-07-05-update-sources-model.md`, which today is the only place that claims to supersede them (`:4`).

### 8.4 Post-v1

**T-24 — `type: "url"` source over a static HTTPS index (pending OD-5).**
1. A decision record defines the index format (asset names, URLs, optional notes and compatibility fields) and the HTTPS-only rule.
2. A `UrlIndexSource` implements `IModuleSource`, with the same per-source isolation and bound as T-03.
3. Headless tests use the `HttpMessageHandler` seam: index parse, asset download, an HTTP failure becoming one warning, and rejection of non-HTTPS URLs.
4. No SDK public surface is added; the config schema change is additive (a new `type` value only).

**T-25 — Verify the staged Core's publisher; restrict Core bundles.**
1. When the running Core is Authenticode-signed, `CoreUpdateStager` and the bootstrap reject a staged Core whose signer differs, with a logged reason.
2. Unsigned development builds keep working: there is no check when the running Core is unsigned.
3. Optionally, Core bundles are accepted only from sources marked as Core sources (decision record amended).
4. Headless tests use signed and unsigned fixture assemblies.

Related: TASK-042 AC#2-3 and TASK-114.

## Appendix - adversarial review log

Every capability row was challenged by an adversarial verifier that re-opened its citations. A28 comes from the writer's own re-check while drafting this document. "Upheld" means the item stands as written in the body (corrections noted). "Downgraded" means the status, tag or a sub-claim was weakened. "Refuted" items were removed from the body.

| # | Item | Challenge | Disposition | Reason |
|---|---|---|---|---|
| A1 | UL-01 | Are the anchors and order right, and is the RC-checklist proposal new? | Upheld | Order verified (`App.cs:125-240`; `Bootstrap.cs:25-53`). TASK-120 (Done) covered the dev loop only. ACs fixed because the throttle line is Debug (`App.cs:272`; `AppLog.cs:32-34`) |
| A2 | UL-02 status | Is year scoping Partial, and is the clash confirmed? | Upheld | `config.huml:4`; `ConfigLoader.cs:88-93` replaces only `{year}`; log lines `:4,6,9,16,21,41,63-77` match |
| A3 | UL-02 sub-claim | "The missing stage-time RevitAPI check (TASK-142) lets a 2025 asset be swapped into the 2026 folder" | Refuted | A 2025 session keeps only revit2025 assets (`CatalogueFilter.cs:36`) and stages with year 2025 (`UpdateModulesCommand.cs:132-133`), so a RevitAPI check passes. Only a directory-year check (T-02 AC#3) stops it |
| A4 | UL-02 / R1 population | "Anyone upgrading from 0.9.x" | Downgraded | The literal exists only in configs first generated before `df76361` (2026-07-04 20:57; the 0.9.0 version commit `154aa14` was 17:33 the same day). Population is the dev machine and early testers; V1-43 still applies |
| A5 | UL-02 proposed AC#3 | Does "path names a different year" give false positives? | Downgraded (amended) | Custom paths can contain a year. T-02 AC#3 now targets only the default per-year layout, with an exemption |
| A6 | UL-03 | No SDK-reference gate? Is the proposal a duplicate? | Upheld | No SDK-version check in `src`. The proposal duplicated TASK-125 AC#2, so it was recast as E-01. A safe-fail at activation exists (`ModuleLoadContext.cs:18`; `ModuleLoader.cs:584-587`) |
| A7 | UL-04 | Is it Complete, and does the 2025 log count as a run? | Upheld | Code verified. The 2025.5 WPF-scrub lines are a log, not a recorded smoke; TASK-110 remains |
| A8 | UL-05 | Ribbon sync | Upheld | Verified. Noted that the sync precedes `OnRevitStartup` (`ModuleLoader.cs:250-260`) |
| A9 | UL-06 | Startup reconcile has no rollback | Upheld | `UpdateStaging.cs:465-467,503-504`. Proposed ACs are headless-testable through `IModuleActivator` and `DispatchRevitStartup` |
| A10 | UL-07 | Notice/command mismatch and unconditional stamp | Upheld | `App.cs:257-260,281` vs `UpdateCheckThrottle.cs:48`. Manual AC fixed for the Debug-only line |
| A11 | UL-08 | UI-thread check, double listings, swallowed failures | Upheld | Verified. Nuance: isolation exists but is log-only and doubled (`UpdateCatalogue.cs:84,116`). A token cannot interrupt a blocked enumeration, so the ACs use abandon semantics, an injectable bound and a filesystem seam |
| A12 | UL-09 | Active only; Core sequencing; staged Core re-offered | Upheld | `UpdateModulesCommand.cs:85-88,166-174`; `CatalogueFilter.cs:56-57`; `HasStagedCore` has test-only callers (`CoreUpdateTests.cs:264,308,323`) |
| A13 | UL-09 proposed AC#1 | "Disabled/Error modules can be swapped directly (no ALC loaded)" | Refuted | An Error after `OnLoad`/`OnRevitStartup` keeps its ALC (`ModuleLoader.cs:580-582,594`), and `UnloadModule` refuses non-Active records (`:619-623`). T-06 AC#2 rewritten |
| A14 | UL-10 pyRevit citation | UsagePatterns.txt L29 cited for extension update | Downgraded (corrected) | L29 is `clones update`; extension update all-or-one is L58 (P-E05). pyRevit's in-Revit Update is all-at-once (P-E01) |
| A15 | UL-11 | "Error-state modules: Missing" | Downgraded | Reload Modules retries Error modules as a full rescan (`ReloadModulesCommand.cs:43`; `ModuleLoader.cs:101-111,148-186`; `radkit-20261206_001.log:110-121`). Split into UL-11a (update, Missing, Must) and UL-11b (retry, Partial, Should). The proposal duplicated TASK-105 scope (a)/(c), so it became E-08 |
| A16 | UL-12 defects | `Commit()` before `OnRevitStartup`; unwrapped swap; unconditional message | Upheld | `ModuleLoader.cs:334,352-364`; `UpdateModulesCommand.cs:194-197`; `UpdateStaging.cs:727-738`. Contradicts Done TASK-094 AC#2 |
| A17 | UL-12 sub-claim | "No automated test of UpdateModule outcomes at any tier" | Downgraded (corrected) | Headless tests cover NotApplied (`ModuleUnloadCollectionTests.cs:70-96`) and `InSessionApply` Commit/Rollback (`UpdateStagingTests.cs:557-592`). The gap is the RolledBack and StagedForRestart outcomes |
| A18 | UL-12 sub-claim | "Rollback seen manually on 2026" as current evidence | Downgraded | The TASK-122 AC#3 rollback was a gate rejection before TASK-124's pre-check, which now ends as NotApplied. There is no current runtime evidence for RolledBack |
| A19 | UL-13 | Notes shown only in the notice | Upheld | `App.cs:322-333`; `UpdateModulesCommand.cs:107-111`. Overlaps UL-10, so T-16 builds on T-05 |
| A20 | UL-14 | Synchronous downloads; TASK-116 scope | Upheld | Verified. Re-scoping TASK-116 (E-07) rather than a new task |
| A21 | UL-15 | Other-year payload stays old | Upheld (reframed) | Each year compares against its own running Core (`UpdateChecker.cs:78`), so this is a documentation or decision item (T-09 AC#5). Proposed AC#1 duplicated UL-09 AC#3 and was merged into T-06 AC#4 |
| A22 | UL-16 | Downgrade, no rollback, silent failures | Upheld | `CoreStagedUpdate.cs:91-126,165-168,279-291`; `Bootstrap.cs:46-53`. ACs specify metadata reads (no load) |
| A23 | UL-17 | Module Management lacks lifecycle actions | Upheld | Verified. `StageFromZip` requires an expected GUID (`UpdateStaging.cs:129,306-308`), so T-12 is new code |
| A24 | UL-18 | No removal path | Upheld | Workaround remains labelled unverified |
| A25 | UL-19 | Multi-instance Core-apply mechanism | Upheld (mechanism corrected) | A locked `Core.dll` makes the overlay throw, and `RestoreBackup` rethrows to the outer catch (`CoreStagedUpdate.cs:122-125`). The quarantine happens at the next start (`:212-221`), not in the same session |
| A26 | UL-20 | Single-flight complete? | Upheld | `ReloadModulesCommand` does not check the flag; safe only by serial execution and the modal dialog. Comment-level note |
| A27 | Loop flow trace | Step accuracy | Upheld (precision fixes applied) | Journal `begin` precedes the backup (`CoreStagedUpdate.cs:145-146`); unknown-year skip (`:101-105`); disabled store read once (`ModuleLoader.cs:99`); Debug-only throttle line; two warnings per source (`UpdateCatalogue.cs:114-118`); apply-null branch (`ModuleLoader.cs:335-345`) |
| A28 | DS-01, verifier's added claim | "The in-session swap has never completed live" | Refuted (writer's re-check) | `radkit-20261206.log:151-174` shows `UpdateModule` taking alpha-module 1.0.0 → 1.2.0 in-session on Revit 2026. The only configured source is the path `C:\Temp\RadKitStore` (`config.huml:14`). doc-006 S3/R1b were earlier partial runs |
| A29 | DS-01 status | "Complete in code, unverified at runtime" | Refuted | doc-006 N2 reads "DONE (automated + live)" and R2 is a live Core self-update on 2026. Status: Complete, live on 2026 |
| A30 | DS-01 gap | "No 2025.5 run" | Downgraded | A 2025.5 no-op listing ran (`radkit-20261206_001.log:43`; 00 V1-07 row), but no update was exercised |
| A31 | DS-02 | UNC handling; rooted check | Upheld (gap added) | Added the HUML escaping gap (`.claude/rules/huml.md:16`; `core-config.md:57-59`). The rooted check must run after expansion with `IsPathFullyQualified` (`ConfigLoader.cs:68` vs `:71`; `CoreConfigTests.cs:77`) |
| A32 | DS-03 sub-claim | "No test file references UpdateCatalogue" | Downgraded (corrected) | It is mentioned in comments (`FileSystemSourceTests.cs:97`; `GitHubReleasesSourceTests.cs:144`); the accurate claim is that no test exercises it |
| A33 | DS-04 | Two requests; false 304 premise | Upheld | Verified against the GitHub docs; the premise also appears at decision record `:103-107`. Precision: a network failure throws at `SendAsync` (`:100`), before `EnsureSuccessStatusCode` (`:108`). The second proposed task became E-03 |
| A34 | DS-05 | No URL source | Upheld | `UpdateSourceConfig.cs:68`; decision record `:108-110` |
| A35 | DS-06 | Parsers complete; feedback for misnamed assets | Upheld (gap added) | Debug or silent, contrary to the decision record `:61`, so T-15 AC#4 was added |
| A36 | DS-07 | No payload version check | Upheld | Verified. ACs specify `InformationalVersion` read through metadata with `+sha` stripped |
| A37 | DS-08 | "Complete" | Downgraded | Reduction before the GUID check diverges from the decision record `:82-83`; Debug-only (`App.cs:284-285`). Now Partial; Should-v1 with V1-31 as the primary criterion |
| A38 | DS-09, DS-10 | First install missing | Upheld | No install action under any name; no open task (search "install from" found only TASK-117) |
| A39 | DS-11, DS-12 | Packaging and private dependencies | Upheld | `RadKit.Revit.SDK.targets:59-74`. The DS-12 proposal became E-02 (TASK-126 widened), and T-13 is sequenced after it |
| A40 | DS-13 defect (b) | "Duplicate source names break downloads" | Downgraded | This bites only when the same-named sources are of different types; same-type duplicates carry their own path or URL (`FileSystemSource.cs:100-101`; `GitHubReleasesSource.cs:60-61`) |
| A41 | DS-14 | No organisation policy | Upheld | No `%PROGRAMDATA%` config read in Core |
| A42 | DS-15 | Trust | Upheld (evidence added) | Decision record `:88-89` intended Core from the core repo. No Core rollback (UL-16). The immutable-releases AC moved to E-04 to avoid a duplicate |
| A43 | DS-16, DS-17, DS-18 | Bundle unpublished; no default source; docs | Upheld | Verified. Widened TASK-128 (E-04), TASK-085 (E-06) and TASK-108 (E-09) instead of creating parallel tasks |
| A44 | Distribution flow trace | Accuracy | Upheld (fixes applied) | Validation runs before expansion and re-validation in `CreateSources` (`UpdateCatalogue.cs:42`); the startup snapshot covers all states while the command takes Active only; no Core rollback; `CheckStaged` added |
| A45 | Risk list R4 | "No backlog task covers any of these" | Downgraded | TASK-105 covers Error retry; Reload Modules retries as a full rescan |
| A46 | Proposed-task overlaps | Duplicates within and across the sweeps | Upheld (merged) | Merged: FC-L08 + FC-D03 + FC-D02 task 1 → T-03; FC-L01 + FC-D01 + FC-D02 task 2 → T-01; FC-L17 + FC-D09 → T-12; FC-L16 task 1 + FC-D07 (Core) + FC-L15 AC#2 → T-09; FC-L09 AC#3 = FC-L15 AC#1 → T-06 AC#4; FC-D02 task 1 AC#3 = FC-D13 AC#1 → T-23 AC#1; FC-D15 task 1 AC#4 = FC-D16 AC#6 → E-04 |
