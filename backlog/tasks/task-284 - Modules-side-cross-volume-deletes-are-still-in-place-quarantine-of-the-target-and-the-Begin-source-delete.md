---
id: TASK-284
title: >-
  Modules-side cross-volume deletes are still in place: quarantine of the target
  and the Begin source delete
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T14:36:58Z'
updated_date: '2026-12-10T15:18:58Z'
labels:
  - should-v1
milestone: m-4
dependencies: []
priority: medium
ordinal: 32415
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-211 (Pass 1 review, out of scope 2). UpdateStaging.MoveDirectory (cross-volume quarantine of the target, ~line 872) and ApplyTransaction.Begin (Directory.Delete(targetDir) after backup-done, ~line 92) still delete copied sources in place. A held file in the target during the quarantine delete can leave a half-deleted module folder the scanner loads if the hold outlives the next start's retry (journal at rolling-back). Fix: rename first to a swept prefix in the modules folder (as .radkit-incoming-*), then delete. Both are journal-covered today.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The cross-volume quarantine of a target and Begin's delete of a copied target rename it to a swept modules-folder prefix before deleting, so a partial delete never leaves a folder the scanner loads; headless tests cover both through the cross-volume seam
- [x] #2 ModuleLoader's scan and FindInstalledDirectoryByGuid ignore transient .radkit-* folders, so a leftover that outlives the sweep never loads as a duplicate or becomes an update's target; headless tests cover both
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
Plan (self-approved under the owner's delegation), from scratchpad plan284.md:
1 (Complex): DeleteConsumed gains a prefix. A modules-folder source is renamed to .radkit-consumed-* before deletion, in Begin's cross-volume delete (seam ConsumeModuleFolder) and in MoveDirectory's cross-volume fallback (seam CopyOutOfModulesDirectory). SweepLeftovers sweeps .radkit-consumed-*.
2 (Standard): ModuleLoader's scan and FindInstalledDirectoryByGuid skip .radkit-* folders (IsTransientModulesFolder): a leftover that outlives the sweep must not load as a duplicate or become an update target.
3: standard verification, plus a Revit smoke on every year with a held .radkit-consumed-smoke copy.
4: Pass 1 review.
5: learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Verification at c0745af: standard R25/R26/R27 1341/1341 each, 0 warnings, samples, format. Revit smoke (Claude, scratchpad smoke284.ps1), on 2025, 2026 and 2027: a .radkit-consumed-smoke copy of AlphaModule with its module.huml held open (no delete share) beat the start-up sweep (two 'Could not delete directory' warnings, one per attempt). The scan skipped it: 'AlphaModule loaded' once, no 'Duplicate module' line, 'Core startup complete: 20 steps succeeded', Revit closed cleanly, leftover removed afterwards. PASS on all three. 2025's only [ERR] is the known GammaModule fixture (requires 2026).

Pass 1 (review284): I1 (the backup was deleted even when the journal delete failed) fixed and pinned: a test calls Begin directly with the journal held, red without the fix. M3 precondition asserts; M4 two \\?\ tests through the real dispatch, both red when the branch is reverted (checked by mutation); M5 doc line; M6 reworked after the re-check (the per-fixture listing would misattribute a user's own consumed folder; the year row's name diff catches a run's). M1 -> TASK-286 (m-20), the open-rollback load -> TASK-287 (m-4); notes on TASK-212, TASK-283, TASK-285. Pass 2 skipped (Claude's call): the production diff is 82 lines, the rest tests in TASK-211's patterns. Real cross-volume Revit leg: subst R: onto %APPDATA%\RadKit\Revit with modules-directory R:\{year}\Modules; TASK-162 legs 162-1..5 PASS on 2025, 2026 and 2027, year rows clean; the session logs show 'Loading modules from R:\{year}\Modules', so every apply and rollback crossed roots; config and R: restored. Final verification at 09e93b2: 1344/1344 on each year, 0 warnings, samples, format.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
When an update moved an installed module out of a modules folder that lives on another volume from %APPDATA% (to its backup when applying, or to quarantine when rolling back), it copied the module and then deleted it in place. A crash or a held file left a half-deleted module under its own name. Both paths now rename the folder to .radkit-consumed-* first, swept at every start, and then delete it. If that rename fails, nothing has been deleted: Begin undoes its backup copy (journal first; the backup only once the journal is gone) and throws ModuleFolderInUseException, as on one volume, and a quarantine removes its copy and rethrows.

A .radkit-* leftover that outlives the sweep sorts before every module. The scan loaded it as the Active copy, with the real module as its duplicate, and the update's GUID lookup chose it as the target. Both now skip .radkit-* folders.

Tests: a \\?\ modules path has another root, so .NET takes the cross-volume route on one disk. Three tests run Begin's and the rollback's real branches this way and fail if either is reverted. Seam tests cover the partial-delete and held-file cases, a pinned test covers the surviving-journal case, and further tests cover the scan and the lookup.

Revit: a held leftover was skipped on 2025, 2026 and 2027. With subst R: as the modules drive, TASK-162's start-up update legs passed on all three years with nothing left behind, which is the first in-Revit run of the cross-volume branch (TASK-211's too).

Follow-ups: TASK-286 and TASK-287, plus notes on TASK-212, TASK-283 and TASK-285.
<!-- SECTION:FINAL_SUMMARY:END -->
