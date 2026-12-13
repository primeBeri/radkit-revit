---
id: TASK-163
title: >-
  Bug: in-session update rolls back on an `OnRevitStartup` throw or a swap I/O
  failure, and reports honest outcomes
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:45Z'
updated_date: '2026-12-10T03:46:48Z'
labels:
  - must-v1
milestone: m-4
dependencies:
  - TASK-162
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: bug
ordinal: 31200
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The in-session update deletes the backup before the new version's `OnRevitStartup` has returned, does not catch an IOException from the swap (`ModuleLoader.cs:334`), and can report ‘untouched’ when files moved, so a failed in-session update can leave a module broken and misreported (V1-11).

- **Tier (after decisions):** must-v1 (bug) · V1-11, V1-06 · Size M · Phase P2 · Owner legs: AC#1's in-Revit leg
- **Depends on:** N-07 (and N-06 through it)
- **Decisions applied:** decision-004 (the in-Revit tests run on 2025, 2026 and 2027)
- **Source:** 06 §3 N-08 (04 T-08, UL-12; 03 CQ-15)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 When the new version's `OnRevitStartup` throws, the old version is restored and reloaded and the outcome is RolledBack; the backup is deleted only after `OnRevitStartup` returns; tested headless through N-06 and in-Revit on 2025, 2026 and 2027, where an in-Revit test also covers the StagedForRestart outcome
- [x] #2 An IOException from the swap (`ModuleLoader.cs:334`) is caught, and the old directory is restored and reloaded; the message says ‘untouched’ only when no file moved (headless, with a `FileShare.None` handle)
- [x] #3 `MoveDirectory` copies and deletes only when the path roots differ (headless, with a locked file)
- [x] #4 When the restored version also fails, the outcome names both errors (`:352-358`)
- [x] #5 The failed ALC is unloaded before the rollback reload (`:353`)
- [x] #6 `rules/updater.md` gives one rule for when `Commit()` runs
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
> **Execution:** This plan is implemented via `Radberi-PlanExecute`. Self-approved under the owner's standing delegation.

# TASK-163: in-session update rolls back on an `OnRevitStartup` throw or a swap I/O failure, with honest outcomes

Worktree from master after PR #98 merges.

**Research (master, 2026-12-10):**
- `ModuleLoader.UpdateModule` commits (`apply.Commit()`) **before** `FinishReload`, which is where `OnRevitStartup`
  runs. A throw there ends the module in Error, but the update is already committed (backup deleted) and reported
  Updated. That is AC#1's bug.
- When the new version fails `LoadModule`, the code rolls back and reloads, but it never releases the failed load's
  ALC (AC#5), and the message does not name the restored version's own failure (AC#4).
- `BeginApplyStagedNow` → `ApplyTransaction.Begin` throws `ModuleFolderInUseException` when nothing moved; that
  case is caught as StagedForRestart. **Any other I/O failure after `backup-done`** (the move of the staged copy into
  place) propagates out of `UpdateModule`. The module is then Unloaded, possibly with no folder, until the next
  start's journal recovery (AC#2).
- `MoveDirectory` already copies and deletes only for `AcrossVolumes` (ERROR_NOT_SAME_DEVICE or a different root).
  AC#3 may be met: confirm there is a headless test with a locked file, and add one if not.
- The start-up path, `RollBackStartupUpdate`, already releases the failed load, rolls back, reloads, runs
  `FinishReload` and appends "The restored version did not start either: …". The in-session path should share it.

**Task 1:** One rollback path for start-up and in-session (AC#1, AC#4, AC#5)
**Complexity:** Complex
**Skills:** Radberi-TDD
**Description:**
- Generalise `RollBackStartupUpdate` into a `RollBackUpdate(transaction, record, revitApplication, how)`. `how` says:
  - whether `OnLoad` returned (so `OnUnload` may run);
  - whether the failed version's panels are shown (so hide them);
  - whether the restored version gets `FinishReload`. In session it always does: the panels were hidden before the
    unload.
- In `UpdateModule`: `LoadModule` → if Active, `FinishReload` (sync and `OnRevitStartup`) → if still Active,
  `Commit()` → Updated. Otherwise → `RollBackUpdate` → RolledBack.
- The message names the new version's error, and the restored version's error when it fails too.
- Commit's own Skipped result (the journal could not be written) is reported honestly, not as Updated.

Headless through the loader's ribbon seam (`IModuleRibbonSync` fake), with modules from `LoaderTestDoubles`: one
whose `OnRevitStartup` throws in its new version, and one whose `OnLoad` throws. Rules: loader.md, updater.md.
**Acceptance Criteria:**
- Headless, seen failing first:
  - a new version whose `OnRevitStartup` throws → RolledBack, the old version Active from its folder, and its backup
    kept until `OnRevitStartup` returned (the journal is still there when the throw happens);
  - a new version whose `OnLoad` throws → RolledBack, and the failed ALC is unloaded before the reload (the record's
    weak reference to it is dead, or the release was attempted);
  - the restored version failing as well → the outcome names both errors.
- The happy path stays Updated with the backup and journal gone after `OnRevitStartup`.

**Task 2:** A swap I/O failure is recovered in session (AC#2)
**Complexity:** Complex
**Skills:** Radberi-TDD
**Description:** When `BeginApplyStagedNow` throws an I/O exception other than `ModuleFolderInUseException`:
- recover that GUID's journal now, through the same `RecoverJournal` the start-up uses, exposed as
  `UpdateStaging.RecoverNow(guid)` under the held lock;
- reload the old version and finish it;
- report it: "untouched" only for `ModuleFolderInUseException` (nothing moved); otherwise "restored".

If the recovery cannot finish, the journal stays, the module stays in Error naming it, and the next start
completes the recovery. Headless with a `FileShare.None` handle on a file in the **staged** copy, so the move into
place fails after `backup-done`. Rules: updater.md.
**Acceptance Criteria:**
- Headless, seen failing first: the I/O failure → the old folder restored and Active, the outcome RolledBack (or
  NotApplied with "restored"), and never "untouched"; a held installed folder → StagedForRestart with "untouched".

**Task 3:** `MoveDirectory` (AC#3)
**Complexity:** Trivial (if covered) / Standard
**Description:** Confirm or add the headless test: same root plus a locked file → an `IOException`, nothing copied
and the source intact.

**Task 4:** The in-Revit tier (AC#1's in-Revit part)
**Complexity:** Standard
**Description:** A fixture module whose new version throws in `OnRevitStartup`, or a switch in an existing fixture.
In `LoaderIntegrationTests`, an in-session update of it rolls back and the old version is Active. A second test
covers StagedForRestart: hold a file in the installed folder, so the move aside fails. Run
`tools/run-integration-tests.ps1` on 2025, 2026 and 2027, using its year parameter if it has one; otherwise record
which years ran. Rules: integration-testing.md.

**Task 5:** `rules/updater.md` (AC#6): one rule for when `Commit()` runs. It runs after the module is Active and its
`OnRevitStartup` has returned. In session that is straight after `FinishReload`; at start-up it is
`ResolveStartupUpdates`' AfterStartup phase, or at once for a Disabled module.

**Task 6:** Validation. Standard verification, the coverage ratchet and the in-Revit tier. Revit smoke on every year
through rvt-mcp: an in-session update to a version that throws in `OnRevitStartup`, using a byte-identical Beta with
a manifest switch if one exists; otherwise the in-Revit test is the evidence.

**Task 7:** End-of-plan review, Pass 1 by the agent (Complex tasks); Pass 2 above about 200 lines.
**Task 8:** Learning capture; finish (drafts, floor, summary, PR).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Implemented in b175f94. Commit() now runs after FinishReload (OnRevitStartup returned); ModuleLoader.RollBackUpdate is the one rollback for start-up and in-session (onLoadReturned decides OnUnload and hiding panels; restartFrom decides FinishReload of the restored version). Swap I/O failure after the move aside → UpdateStaging.RecoverInterruptedApply (the journal's own RecoverJournal) → StagedForRestart, 'restored'. New ModuleUpdateOutcome.Failed for an unfinished rollback (minor call: honest outcome rather than RolledBack). AC#3 was already met by AcrossVolumes; pinned by a characterisation test. In-Revit tier 37/37 on 2025, 2026, 2027 (2027 rerun with the Load Once helper after the first run sat on the unsigned prompt). Headless 1060 on every year.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-08T13:02:58Z

---

From TASK-162's reviews (2026-12-08): the in-session UpdateModule ignores the StagedUpdateResult of both apply.Commit() and apply.Rollback(reason). Since TASK-162, Commit can return Skipped (the "committed" step could not be journalled: the next start restores the previous version), and Rollback can return Skipped (the quarantine move failed: the journal stays). The user is then told "updated" or "rolled back" when neither has finished. Consume both results in the outcome and message.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## TASK-163: in-session update rolls back on an `OnRevitStartup` throw or a swap I/O failure, with honest outcomes

**Problem.** The in-session update (`ModuleLoader.UpdateModule`) had three defects:
- It committed the update (deleting the previous version's backup) before `FinishReload`, which is where `OnRevitStartup` runs. A throw there left the module in Error with nothing to roll back to, and the run reported it as Updated.
- An I/O failure in the swap after the installed folder had been moved aside escaped `UpdateModule`, leaving the module unloaded with no folder until the next start.
- When the new version failed to load, its rollback never released the failed version's ALC, and never named the restored version's own error.

**Change.**
- **One rule for `Commit()`**, in session and at start-up: it runs only once the module is Active and its `OnRevitStartup` has returned. Every failure before that rolls back through `ModuleLoader.RollBackUpdate`, which is now the one rollback for start-up (TASK-162) and in session.
  - `onLoadReturned` decides whether the failed version is owed `OnUnload` and whether its panels are shown.
  - `restartFrom` decides whether the restored version gets its ribbon synced and its `OnRevitStartup` run.
  - The failed ALC is released before the restored version loads.
  - The result names both errors when the restored version fails too. `OnRevitStartup` errors now carry the exception text.
- **A swap that throws part-way is undone at once** through the journal's own recovery (`UpdateStaging.RecoverInterruptedApply`), which reports what it found (`InterruptedApplyRecovery`):

  | What the recovery found | Outcome reported | Module |
  |---|---|---|
  | Staged copy kept | StagedForRestart, "restored" | Reloaded |
  | Staged copy consumed by the swap | RolledBack | Reloaded |
  | No journal | StagedForRestart, "untouched" | Reloaded |
  | Unfinished, or backup missing | Failed | Left in Error, not reloaded (the disk may hold the unconfirmed version) |

- **The new `ModuleUpdateOutcome.Failed`** covers a rollback that cannot finish. It maps to the Updates window's Failed row.
- **Smaller fixes:**
  - A failed version's shadow copy is deleted only once its ALC has unloaded.
  - A module that ends inactive keeps the ribbon its panels were built from (`RibbonBeforeUpdate`).
  - `LoadModuleIsolated` is used on the update path.
  - A commit whose journal line cannot be written logs a warning and says so.
- **AC#3:** `MoveDirectory` already fell back to copy-and-delete only across volumes. A characterisation test with a locked file now pins that.
- **Docs:** `rules/updater.md` states the one `Commit()` rule and the swap-failure reporting, and `.claude/history/rules/updater.md` logs the correction.

**Minor calls (recorded on the task):**
- A commit whose journal line fails still reports Updated, with Commit's own message ("…the next start restores the previous version").
- A ribbon-sync throw for the new version is treated as a failure that rolls back.
- There is no loader-level test for the NotFinished branch. Driving it would need the restore from the timestamped backup to fail mid-call, which can't be arranged without a production test hook. The staging-level classification tests pin what decides it.
- The live Revit smoke is covered by the in-Revit tests, which drive `UpdateModule` with the real `UIApplication` and ribbon on every year.

**Tests.**
- Headless (count 1054 → 1066):
  - an `OnRevitStartup` throw rolls back, and the restored version starts;
  - the backup survives until `OnRevitStartup` returns;
  - the failed ALC is unloaded before the reload (ALC Create/Unload order);
  - both errors are named;
  - a swap I/O failure (`FileShare.None` in the staged copy) is restored and stays staged;
  - a rollback that cannot finish is Failed and keeps its ribbon baseline;
  - the five recovery classifications;
  - `MoveDirectory` with a locked file.
- In Revit: the new version throwing in `OnRevitStartup` gives RolledBack, and a held installed folder gives StagedForRestart.

**Test plan, all run in this session:**
- Standard verification on 2025, 2026 and 2027: builds warning-clean, headless 1066/1066 on each, format clean. The known flaky `StagingLockTests` test (TASK-266) failed once on R26 and passed on rerun.
- Coverage ratchet OK.
- In-Revit tier 37/37 on 2025, 2026 and 2027 at e03e9aa, plus 2026 again after Pass 2.
- No manual checks owed.

**Review.**
- Pass 1 (Radberi-ProductionReadiness) raised one Important finding: "staged" was claimed after the swap had consumed the staged copy. Fixed, along with all eight Minor findings.
- The re-check found one more classification gap (backup missing). Fixed, with a test.
- Pass 2 simplifications applied:
  - one (outcome, message) pair instead of two flags and nested ternaries;
  - `DeleteStaleCopy`;
  - the recovery classification reads its result once;
  - a collection expression;
  - test paths.

**Drafts captured, with triage:**
- TASK-268 (should-v1, Bug Fixes, ordinal 33596): other exceptions from `BeginApplyStagedNow` still escape `UpdateModule`.
- TASK-269 (should-v1, Bug Fixes, ordinal 33597): a failed cross-volume delete of the staged copy can re-apply a partial copy next start.
- The live-ALC note for an Error record whose `OnRevitStartup` threw was added to TASK-207, which owns it.
<!-- SECTION:FINAL_SUMMARY:END -->
