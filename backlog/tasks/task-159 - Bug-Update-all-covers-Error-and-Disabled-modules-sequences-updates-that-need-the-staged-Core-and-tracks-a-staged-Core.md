---
id: TASK-159
title: >-
  Bug: Update all covers Error and Disabled modules, sequences updates that need
  the staged Core, and tracks a staged Core
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:37Z'
updated_date: '2026-12-09T15:25:22Z'
labels:
  - must-v1
milestone: m-4
dependencies:
  - TASK-156
  - TASK-161
  - TASK-162
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: bug
ordinal: 30200
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Update all leaves out Error and Disabled modules, drops a module whose `min-core-version` needs the staged Core (`CatalogueFilter.cs:56-57`), and downloads an already staged Core again, so V1-08's update-everything action and V1-10's staged-Core state are not met.

- **Tier (after decisions):** must-v1 (bug) · V1-08, V1-10 · Size L · Phase P2 · Owner legs: AC#5
- **Depends on:** N-01, N-06, N-07 (AC#2's swap without loading uses N-07's transaction, D-17)
- **Decisions applied:** decision-004 (AC#5 on 2025, 2026 and 2027)
- **Source:** 06 §3 N-04 (04 T-06, UL-09, UL-11a, UL-15; 02 G-01; 01 P-E01)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Updates are offered for Active, Disabled and Error modules that have a parsed manifest; parse-error rows are excluded and pointed to Install from file (N-13)
- [x] #2 A Disabled or Error module with no ALC is swapped without being loaded; an Error module that still holds an ALC (it failed in `OnLoad` or `OnRevitStartup`) is unloaded first or staged for restart; headless tests through N-06 cover both Error variants, and every outcome is in the same Output block
- [x] #3 A module whose `min-core-version` is above the running Core but not above the staged Core is listed as ‘after the Core restart’ instead of being dropped (`CatalogueFilter.cs:56-57`), and is offered at the next start whatever the 6 h throttle says (headless)
- [x] #4 While `Staging\core` exists, About and Update Modules show ‘Core X staged; restart Revit to apply’ and do not download it again; `HasStagedCore` gains a production caller
- [x] #5 Smoke-window leg, listed in N-26's checklist (decision-018), on 2025, 2026 and 2027: one source carries updates for two Active modules, an Error and a Disabled module, a module whose `min-core-version` needs the staged Core, and a Core bundle; all outcomes appear in one Output block, the notice and the command list the same set, the Core-dependent module is shown ‘after the Core restart’ and offered again at the next start, and an Active module whose folder is held open is staged for restart and applies at the next start
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. AC#1 (Standard): ModuleRecordState.ManifestParseFailed, set in LoadModule's parse catch and cleared on success; a record keeps its last good Manifest, so the GUID lookups still work. InstalledModuleVersion carries the flag. UpdateChecker.Compare skips such a module with a note pointing to reinstalling it. Headless tests.
2. AC#2 (Complex): ModuleLoader.UpdateInactiveModule(guid, staging, ...).
   - A Disabled or Error record with no ALC (LoadContext null): under the staging lock, CheckStaged, then BeginApplyStagedNow into its folder, then Commit, without loading. Re-read the manifest so the record shows the new version, and keep its state, with a message saying Enable or Reload loads it.
   - An Error record that still holds an ALC (OnLoad or OnRevitStartup threw; unloading it is TASK-207): staged for restart.
   - The command calls it for non-Active rows, so every outcome lands in the one Output block. Headless tests in ModuleLifecycleTests cover both Error variants and Disabled.
3. AC#3 (Complex): CatalogueFilter keeps, per id, the best entry installable now and, separately, a higher one whose min-core-version is above the running Core but not above the future Core (the staged Core, or the Core this check offers).
   - The planner lists such a module as a row marked 'after the Core restart': not selected, never downloaded now, with Describe saying so.
   - UpdateCheckThrottle gains a recheck-at-next-start marker that the startup check writes when it has such rows, so the next start checks whatever the 6 h throttle says. A stamped check clears it.
   - Update Modules with only such rows shows them instead of an Install all that does nothing. Headless tests in CatalogueFilterTests, UpdatePlannerTests and the throttle tests.
4. AC#4 (Standard): a Revit-free StagedCoreText.Line(stagingRoot), built on HasStagedCore (its first production caller) and ReadStagedVersion: 'RAD·kit Core X staged; restart Revit to apply'. About and Update Modules show it, and the planner's note uses the same words. Planner tests already pin no re-download.
5. AC#5 (Standard): the smoke-window leg goes in docs/release/rc-checklist.md (N-26, decision-018); run what can run here on 2026 and 2025 (2027 is the owner's open session).
6. Validation: standard verification, the in-Revit tier on 2026 (the loader changed), and the Revit leg.
7. End-of-plan review: Pass 1 by Radberi-ProductionReadiness (Complex tasks). Pass 2 if more than about 200 changed lines.
8. Learning capture.
Rules: loader.md, updater.md, commands.md, testing.md, huml-schema.md. Skills: Radberi-TDD.

5b (found by the AC#5 leg on 2026, in scope: it blocks AC#5's held-folder clause). An Active module whose folder is held open: ApplyTransaction.Begin's first step (moving the installed folder aside) throws, the IOException escapes UpdateModule, and the module stays unloaded for the session with a begin-only journal. Fix: a failure of that first step deletes the journal (nothing moved) and throws ModuleFolderInUseException; UpdateModule reloads the installed version and UpdateInactiveModule keeps the state, both reporting StagedForRestart. Headless tests hold a real file open.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
From TASK-156 Pass 1: (M-1) a record whose module.huml stops parsing on a reload keeps its previous Manifest (ModuleLoader.LoadModule assigns only on success), so InstalledModuleVersion.From still offers it; AC#1's parse-error exclusion needs a parse-failed marker on the record (clearing Manifest breaks the GUID lookups in ReloadModule/EnableModule). (2) TASK-156 already stages Disabled/Error rows for the next start; Reconcile then commits a Disabled module's update without loading it (TASK-162's decision), so a later Enable that fails has no backup: revisit when AC#2 swaps them in session.

2026-12-09 (Claude), AC#1: ModuleRecordState.ManifestParseFailed is set when a load cannot parse module.huml; the record keeps its last good Manifest for the GUID lookups. InstalledModuleVersion.ManifestUnreadable carries it, and Compare skips the module with a note. Minor call: the note says 'Fix or reinstall the module', because Install from file (N-13, TASK-168) does not exist yet; TASK-168 has a note to repoint it. Tests were seen red by mutation (flag not set; skip removed).

2026-12-09 (Claude), AC#2: ModuleLoader.UpdateInactiveModule swaps a Disabled or Error module in place under the staging lock without loading it, refreshes the record's manifest and keeps its state (Error gets 'Updated to X — use Reload Modules'). HoldsLoadedCode (LoadContext, Module or a live weak ref) keeps an Error module whose ALC is held staged for restart. Commit without a trial load, as Reconcile already does for Disabled.
AC#3: CatalogueFilter.Partition keeps entries needing the staged or offered Core as 'after the Core restart' rows (unselected, never downloaded); an id with an update for now keeps that row and notes the later one. Minor call: the recheck marker (<stamp>.recheck) is written only when the Core is staged; for an offered-only Core the 6 h throttle applies (else every start would check until the user installs it).
AC#4: StagedCoreText.Line (HasStagedCore's first production caller) in About and both Update Modules dialogs; the planner note uses the same words.
In scope, found by the AC#5 leg: a held-open folder made UpdateModule leave an Active module unloaded (Begin's rename failed; IOException escaped). Fixed: ModuleFolderInUseException, no journal, reload, StagedForRestart (commit ffc38b4). Out of scope: DRAFT-002 (an already-staged module update is offered again).

2026-12-09 (Claude): Direction Checks on Tasks 2, 3 and 5b: all findings fixed or recorded (T2 weak reference never stored: fixed; T3 later-version note got no recheck: fixed; awaiting notes kept; wording; CheckAsync parameter order; reload-failure message after a held folder). Deferred: a mid-swap failure in session (DRAFT-003); an orphan *.backup-* left only if deleting a partial cross-volume copy fails (harmless, not swept: noted here, no draft). RC-31 leg: 2026 20/20, 2025 20/20 (scratch run159-<year>.txt); 2027 not run, the owner's Revit 2027 session is open.

2026-12-09 (Claude), Production Readiness Pass 1: I-1 (an in-place update left Enable and Reload Modules diffing v2 against v2, so the ribbon kept stale buttons) fixed: ModuleRecordState.RibbonBeforeUpdate, RestorePanels(builtFrom) syncs buttons when panels exist, ReloadAll diffs against it; two red-first headless tests. I-2 (notes only at Debug) fixed: notes logged at Information, shown in both Update Modules dialogs and in the notice. I-3 (held folder across volumes) deferred to TASK-244, noted there; AC#5's held-folder evidence covers the same-volume layout (the default). Minors M-1..M-6 fixed in comments and messages. Out of scope: a draft for Core bundles with no payload for the year.

2026-12-09 (Claude), Pass 1 re-review: R-1 (ReloadAll dropped RibbonBeforeUpdate for records not Active after the rescan) fixed with a red-first test; R-2 (doc comment) and R-3 (Enable's sync report published via RibbonSyncNotice) fixed. Pass 1 passes.
Pass 2 (simplification): applied 1 (UpdateChecker.CoreAhead: one definition of the Core the restart brings, used by the planner's Core row and FutureCore, so TASK-245's year filter lands in one place) and 4 (SourceCheck.ModulesAwaitingCore as one init property). Declined 2 (RestorePanels as guard clauses: Revit-bound with no headless cover, for clarity only) and 3 (removing CatalogueFilter.Reduce: a documented convenience kept by 7 tests; churn for nothing).
Ribbon leg (I-1 + R-1, in Revit, run by Claude): Disable a fixture with a ribbon, Update Modules installs v2 (Ping renamed Pong) without loading it, Reload Modules, Enable. Pong added, Ping gone from the ribbon (UIA), 'ribbon synced after its update (2 change(s))'. 2026: 9/9 PASS; 2025: 8/8 PASS (the 2 ERR lines are the owner's local GammaModule, which needs 2026). 2027 owed while the owner's Revit 2027 is open.

Closed per decision-018, like TASK-162: AC#5's leg (RC-31) passed 20/20 on 2025 and 2026; the 2027 leg is a smoke-window leg on TASK-146 (comment added), owed while the owner's Revit 2027 is open. AC#1's pointer is 'Fix or reinstall the module' until Install from file exists; TASK-168 carries the note to repoint it. Learning capture: .claude/rules/updater.md updated in 573469d (Partition, the recheck marker, the held folder, UpdateInactiveModule); Pass 1's ribbon lesson is pinned by tests named for it, nothing further to record.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-09T15:25:22Z

---

2027 legs (2026-12-09): RC-31 update leg 20/20 PASS. Ribbon leg: the sync is right on 2027 (Pong added, Ping gone), but Module Management intermittently never opens on 2027 (TASK-250, dialog owner); rerun the ribbon leg after TASK-250.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
### What changes

- **Unreadable manifests (AC#1).** A reload whose `module.huml` no longer parses keeps the record's last good
  manifest, now marked `ManifestParseFailed`. The update check offers it nothing and notes:
  "its module.huml could not be read, so no update is offered. Fix or reinstall the module."
  - Minor call: the note does not point to Install from file yet. That command is TASK-168, which carries a note to
    change this.
- **Disabled and Error modules in session (AC#2).** `ModuleLoader.UpdateInactiveModule` swaps the staged version
  into the module's folder under the staging lock (TASK-172) and commits it, without loading it.
  - The module keeps its state: Enable, or Reload Modules, loads the new version.
  - An Error module that still holds its code stays staged for the restart. That covers a module that threw in
    `OnLoad` or `OnRevitStartup`, and an unload that timed out; `UnloadModule` now keeps the weak reference for
    exactly that case.
  - Rows say "installs without loading it" or "applies at the next Revit start". Every outcome is in the one Update
    Modules Output block.
- **Updates that need the staged Core (AC#3).** `CatalogueFilter.Partition` replaces the drop at
  `CatalogueFilter.cs:56-57`. An entry whose `min-core-version` the staged Core, or the Core offered in the same
  check, satisfies is listed "after the Core restart (needs RAD·kit Core X)". Such a row is never selected or
  downloaded.
  - When the Core it needs is **staged**, the startup check and Update Modules write `last-check.stamp.recheck`,
    so the next start checks whatever the 6 h throttle says.
  - Minor call: an offered-only Core does not force the check. Otherwise every start would query the sources until
    the user installs it.
- **A staged Core is visible (AC#4).** `StagedCoreText.Line` gives `HasStagedCore` its first production caller.
  About and both Update Modules dialogs say "RAD·kit Core X is staged; restart Revit to apply it.", and the staged
  Core is not offered again.
- **Found by the AC#5 leg, fixed in scope.** A file held open in an Active module's folder made the first swap step
  throw. The `IOException` escaped `UpdateModule`, and the module stayed unloaded for the session.
  - Nothing has moved at that point, so `ApplyTransaction.Begin` now drops its journal and throws
    `ModuleFolderInUseException`.
  - `UpdateModule` reloads the installed version; `UpdateInactiveModule` keeps the state. Both report
    StagedForRestart, and the update applies at the next start.
- **From the Production Readiness review.**
  - **The ribbon after an in-place update.** A Disabled or Error module updated in place kept stale buttons on
    Enable or Reload Modules, because both compared the new manifest with itself. The record now keeps
    `RibbonBeforeUpdate`, and it survives Reload Modules. Enable syncs the buttons against it and publishes the
    ribbon notice.
  - **Plan notes.** They were logged at Debug only, so no user saw them. They are now shown in both Update Modules
    dialogs and in the start-up notice; AC#1's "reinstall" note is one of them.
  - **One definition of the Core the next restart brings.** `UpdateChecker.CoreAhead` is used by both the planner's
    Core row and `FutureCore`, so the rows marked "after the Core restart" always match the Core that is offered.

### Test plan

- Standard verification on 2025, 2026 and 2027: locked restore, a build with no warnings, and 880 headless tests
  each.
  - The R27 build shows 13 local warnings because the owner's Revit 2027 session locks its Addins folder; CI has no
    such lock.
  - Format is clean, the CI guards and coverage ratchet pass, and the test-count floors are raised to 880.
- In-Revit tier (Revit 2026): 32 of 32.
- RC-31 smoke leg (rewritten in `docs/release/rc-checklist.md`), run by Claude through UI Automation:
  - **2026:** 20 of 20.
  - **2025:** 20 of 20.
  - **2027:** not run, because the owner's Revit 2027 session is open. It is listed in MANUAL-CHECKS.md for the next
    window.
  - The leg covers two Active modules (one with its folder held open), an Error module with no loaded code, an Error
    module that threw in `OnLoad`, a Disabled module, a module needing the staged Core, and a Core bundle (0.9.50).
  - Session 1 checks:
    - the notice and the command list the same 6 + 1;
    - every outcome lands in one Output block;
    - no journal is left;
    - About and the second Update Modules name the staged Core;
    - the recheck marker is written.
  - Session 2 checks:
    - the Bootstrap applies Core 0.9.50;
    - both staged module updates are applied;
    - the check runs 2 to 3 minutes after the last stamp;
    - the Core-dependent module is offered as installable;
    - About shows 0.9.50.
- Ribbon leg (in Revit, run by Claude): Disable a module that has a ribbon, update it in place to a version that
  renames a button, run Reload Modules, then Enable.
  - Expected: the new button is added, the old one disappears from the ribbon (read through UI Automation), and the
    log says "ribbon synced after its update (2 change(s))".
  - **2026:** 9 of 9. **2025:** 8 of 8. **2027:** owed, for the same reason as above.
- Direction Checks on Tasks 2, 3 and 5b; every finding was fixed or deferred below.
- Production Readiness:
  - **Pass 1:** 3 important findings and 6 minor ones, then 3 more on re-review. All were fixed, except the held
    folder across volumes, which is now on TASK-244. Pass 1 passes.
  - **Pass 2:** 2 of 4 suggestions applied. Declined: rewriting `RestorePanels` as guard clauses (Revit-bound code
    with no headless tests, for clarity only) and removing `CatalogueFilter.Reduce` (a convenience method that
    7 tests use).

### Drafts captured and their triage

- **TASK-243** (from DRAFT-002), placed in Bug Fixes at ordinal 33470, low: Update Modules offers a module update
  that is already staged. This predates the task.
- **TASK-244** (from DRAFT-003), placed in Bug Fixes at ordinal 33480, medium: a failure mid-swap in session leaves
  the module unloaded and says "installed version untouched". This also predates the task; the first-step case is
  fixed here. Pass 1 added the held folder on a different drive from staging to it.
- **TASK-245** (from the Production Readiness review, out of scope), placed in Bug Fixes at ordinal 33490, low:
  the future Core and the Core row consider Core bundles that have no payload for the running year.

### Deferred

- An orphan `*.backup-*` folder remains only if deleting a partial cross-volume copy fails. It is harmless and noted
  on the task.
<!-- SECTION:FINAL_SUMMARY:END -->
