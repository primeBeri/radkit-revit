---
id: TASK-370
title: >-
  An in-session update leaves {guid}.target until the next start; smoke 312's
  year check flags it
status: Done
assignee:
  - '@claude'
created_date: '2026-12-16T12:14:41Z'
updated_date: '2026-12-16T15:04:36Z'
labels:
  - bug
  - updater
  - must-v1
milestone: m-19
dependencies: []
priority: medium
type: bug
ordinal: 41700
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-366 (smoke 312-1 on 2026, 2026-12-16). Leg 312-1 passed, 11/11. The year check failed: added Staging\22222222-2222-2222-2222-222222222222.target. Since TASK-265 (#60), ModuleLoader.UpdateModule and UpdateInactiveModule call RememberInstalledFolder first. A successful in-session apply never deletes the record; only the next start's SweepRememberedFolders does. It is harmless, but every in-session smoke leg (312, and 346 when it applies) now leaves a file the harness counts. Fix one of two ways: (a) delete the record when the in-session apply commits (DiscardStaged-like), or (b) have the harness ignore a .target whose staged folder is gone. (a) is cleaner; the reconcile sweep stays as the backstop.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 An in-session apply's commit leaves no {guid}.target record for its module, and keeps other modules' records; a test seen red first
- [x] #2 Smoke leg 312's year check passes on 2026
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Task 1 (Standard, TDD): ApplyTransaction.Commit deletes the update's {guid}.target record once nothing of it is staged (the sweep's condition); the reconcile sweep stays as the backstop. A test in UpdateStagingTests, seen red first. Task 2: validation, R25/R26/R27, format, docs; smoke leg 312 on 2026 (its year check saw the record). Review: inline against updater.md. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Red first: the record survived the commit. Verified: R25/R26/R27 0 warnings, 2143/2143; format 0; docs no issues; smoke 312 on 2026: 312-1 PASS, year PASS. Inline review against updater.md: Updates/ stays Revit-free; the record goes only once the staged copy is gone, so 'keep it while the staged copy is' holds; the sweep is unchanged. Learning capture: nothing to record (the doc comments carry it).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
An update applied in session no longer leaves its `{guid}.target` record behind until the next start.

## Cause
Since TASK-265, `ModuleLoader.UpdateModule` and `UpdateInactiveModule` record the folder an update is for before anything can leave it staged. Only the start-up reconcile's `SweepRememberedFolders` deleted that record. Every in-session update therefore left one file in Staging until the next start, and smoke leg 312's year check counted it.

## Change
- `UpdateStaging.ApplyTransaction.Commit` deletes the record once nothing of the update is staged. This is the sweep's own condition, so it cannot delete a record that a retry still needs.
- The start-up sweep stays as the backstop for a record that outlives its update (a crash between commit and delete).
- `RememberedFolderPathIn(root, guid)` is a static helper the transaction shares.

## Tests
- `UpdateStagingTests.ARememberedFolder_GoesWhenItsInSessionApplyCommits`: red without the fix (the record was still there), green with it. Another update's record is kept.
- R25, R26 and R27: 0 warnings, 2143/2143. Format and docs strict build pass.
- Smoke leg 312 on Revit 2026: 312-1 PASS. The year check, which failed on this record during TASK-366, now passes.
<!-- SECTION:FINAL_SUMMARY:END -->
