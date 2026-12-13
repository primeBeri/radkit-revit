---
id: TASK-244
title: >-
  An in-session update that fails mid-swap leaves the module unloaded and says
  'installed version untouched'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T12:53:54Z'
updated_date: '2026-12-11T12:56:42Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: medium
type: bug
ordinal: 33480
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-159 (Direction Check, Task 2 MINOR 3). If ApplyTransaction.Begin throws after its first step (the rename aside succeeded, then the staged copy into place failed), UpdateModule and UpdateInactiveModule let the IOException escape: the journal correctly stays for the next start's recovery, but the module stays unloaded (Active path) for the session, its folder may be missing until then, and UpdateModulesCommand's generic catch writes 'The installed version is untouched', which may be false. The first-step failure (a held folder) was fixed in TASK-159 (ModuleFolderInUseException). Expected: a mid-swap failure rolls back in session where it can (restore the backup, reload), or says plainly that the next start finishes it.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A failure after the first swap step in session either restores the previous version and reloads it, or says plainly that the next start finishes the update; never 'The installed version is untouched' when it may not be
- [x] #2 Headless test through an injected I/O failure mid-swap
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
> **Execution:** via `Radberi-PlanExecute`. Worktree RadKit-s102, branch fix/task-244-inactive-midswap.

**Finding at planning:** TASK-163 already fixed the Active path. `UpdateModule` catches a mid-swap I/O failure, runs `RecoverInterruptedApply`, and reports what it found; `UpdateModule_SwapFailsAfterTheInstalledVersionMovedAside_RestoresIt_UpdateStaysStaged` pins it. The production-readiness note (cross-volume held folder) was closed by TASK-211/284's `ConsumeModuleFolder` rename, which throws `ModuleFolderInUseException` with no journal.

**What remains:** `UpdateInactiveModule` (Disabled and Error rows) catches only `ModuleFolderInUseException`. A mid-swap `IOException` escapes to `UpdateModulesFlow`'s generic catch, which reports "The installed version is untouched", possibly falsely; the folder may be missing until the next start.

**Task 1:** Recover a mid-swap failure in `UpdateInactiveModule`, as `UpdateModule` does
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- Catch `IOException` and `UnauthorizedAccessException` from `BeginApplyStagedNow`, run `staging.RecoverInterruptedApply`, and map its result:
  - `NothingMoved` → StagedForRestart ("untouched");
  - `Restored` → StagedForRestart ("the installed version was restored");
  - `RolledBack` → RolledBack ("the previous version was restored, and the new content was quarantined");
  - `NotFinished` / `NotRolledBack` → Failed. The state is kept, and `RestartRequiredReason` is set, so Enable and Retry refuse the folder until a restart (`ErrorRecovery.NeedsRestart`). The message says the next start finishes it.
- The module is never loaded on this path (it is inactive).
- **Rules:** updater.md (In-session module update), loader.md.
**Acceptance Criteria:**
- Headless tests, seen failing first: a Disabled module, and an Error module with no loaded code. In each, a file held in the staged copy fails the move into place after the installed folder moved aside.
- Expect: no exception; StagedForRestart, saying restored and never "untouched"; 1.0.0 on disk; the state kept; the update still staged; no journal.

**Task 2:** Validation
- Standard verification on every year.
- Smoke: leg308 on every year (start-up and reload paths). RC-31 covers in-session updates at the smoke window.

**Task 3:** Inline self-review against updater.md.
**Task 4:** Learning capture: the updater.md line "A swap I/O failure is undone at once" now holds for both paths. Sweep.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-09 (Claude), from TASK-159 Production Readiness I-3: the same mid-swap case is reachable through a held folder when modules-directory is on another volume than Staging. Begin then copies instead of renaming; a read-share holder lets the copy succeed, and Directory.Delete(target) fails part-way after backup-done, leaving a half-deleted folder (the next start recovers it from the journal). A fix: across volumes, first rename the target aside within its own volume (atomic, fails on a held file as TASK-159's ModuleFolderInUseException expects), then copy that folder to the backup.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
An inactive module's update whose swap fails part-way is now recovered at once and reported as found. Before, the `IOException` reached Update Modules' generic catch, which said "The installed version is untouched" while the folder had been moved aside.

**Found at planning:** most of TASK-244 had already been fixed by later work:
- **The Active path:** TASK-163's `RecoverInterruptedApply` in `UpdateModule`, pinned by `UpdateModule_SwapFailsAfterTheInstalledVersionMovedAside_RestoresIt_UpdateStaysStaged`.
- **The cross-volume held folder** (the production-readiness note): TASK-211/284's consume-rename, which throws `ModuleFolderInUseException` with no journal.

Only `UpdateInactiveModule` (Disabled and Error rows) was left.

## Changes
- **`ModuleLoader.UpdateInactiveModule`:** catches `IOException`/`UnauthorizedAccessException` from `BeginApplyStagedNow` and runs the new `RecoverInactiveSwap`, which calls `staging.RecoverInterruptedApply` and reports:
  - `Restored` → StagedForRestart, "the installed version was restored";
  - `RolledBack` → RolledBack, "the previous version was restored, and the new content was quarantined";
  - `NothingMoved` → StagedForRestart, "untouched";
  - `NotFinished` → Failed, "the next start finishes restoring it" (its journal stays);
  - `NotRolledBack` → Failed, "it could not be rolled back" (no journal is left, so no promise about the next start).
  - In both Failed cases the state is kept, and `RestartRequiredReason` is set, so Enable and Retry refuse the folder until a restart (`ErrorRecovery.NeedsRestart`).
  - The module is never loaded on this path.
- **Test:** `ModuleLifecycleTests.UpdateInactiveModule_SwapFailsAfterTheInstalledVersionMovedAside_RestoresIt_UpdateStaysStaged`, for Disabled and for Error with no loaded code. A file held in the staged copy fails the move into place after the installed folder moved aside. Both cases were seen failing first: the `IOException` escaped.
  - Expect: StagedForRestart, saying restored and never "untouched"; 1.0.0 on disk; the state kept; no restart reason; still staged; no journal.
- **Rule:** updater.md, one sentence on the inactive bullet.

## Verification
- **Standard on 2025, 2026 and 2027:** 0 warnings, format clean, headless 1701/1701 on each year.
- **Revit smoke on every year:** leg308, 7/7 PASS on 2025, 2026 and 2027. In-session updates of an inactive module stay with RC-31 at the smoke window.
- **Not run: the in-Revit tier.** The path is headless-tested end to end with the real staging.

## Review
- **Inline self-review** against updater.md:
  - "untouched" is said only for `NothingMoved`;
  - the unconfirmed content is never loaded;
  - the journal semantics are unchanged.
- **Learning capture:** updater.md's inactive bullet now says its swap failure is recovered the same way; the sweep found no other copy.
- **Drafts:** none.
<!-- SECTION:FINAL_SUMMARY:END -->
