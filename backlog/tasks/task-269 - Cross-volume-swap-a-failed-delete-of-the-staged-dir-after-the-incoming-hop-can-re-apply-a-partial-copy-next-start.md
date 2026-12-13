---
id: TASK-269
title: >-
  Cross-volume swap: a failed delete of the staged dir after the incoming hop
  can re-apply a partial copy next start
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T03:39:23Z'
updated_date: '2026-12-12T16:22:39Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
type: bug
ordinal: 33597
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-163 (Pass 1 review). UpdateStaging.MoveIntoModulesDirectory: across volumes, after CopyRecursive + Directory.Move(incoming, target), Directory.Delete(stagedDir) can fail part-way. Recovery quarantines the new target, restores the backup, then re-applies the partially deleted staged dir at the next start; re-validation usually rejects it, but not when only a dependency DLL is missing.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage 2026-12-12 (owner's standing delegation; minor call): already resolved by TASK-211 (df30398, 2026-12-10 14:31, eleven hours after this task was filed). CopyIntoModulesDirectory now consumes the staged source through DeleteConsumed: an atomic rename to .tmp-consumed-* first, then a best-effort delete, so a delete that stops part-way never leaves a partial folder under the staged name for the next start to re-apply. Pinned by UpdateStagingTests.ACrossVolumeMove_WhoseDeleteStopsPartway_LeavesNoFolderUnderTheStagedName (its stuck file is a dependency DLL, this task's dangerous case), ACrossVolumeMove_WhoseSourceCannotBeRenamed_Throws_AndDeletesNothingFromIt and Reconcile_JournalBackupDone_OnlyAConsumedLeftover_RestoresThePrevious_AppliesNothing_AndSweepsIt. No code change.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
No change needed: TASK-211 fixed this (the staged source is renamed to .tmp-consumed-* before it is deleted, so a part-way delete never leaves a re-appliable staged folder). Pinned by three UpdateStagingTests named in the notes.
<!-- SECTION:FINAL_SUMMARY:END -->
