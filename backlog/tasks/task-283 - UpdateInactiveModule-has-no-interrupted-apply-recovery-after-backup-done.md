---
id: TASK-283
title: UpdateInactiveModule has no interrupted-apply recovery after backup-done
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T14:36:57Z'
updated_date: '2026-12-12T16:22:39Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: medium
ordinal: 33597
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-211 (Pass 1 review, out of scope 1). ModuleLoader.UpdateInactiveModule (ModuleLoader.cs ~556-568) catches only ModuleFolderInUseException; an IOException from BeginApplyStagedNow after backup-done goes up to UpdateModulesFlow's generic catch, no RecoverInterruptedApply runs, the record keeps the old manifest and the folder holds the uncommitted new version until the next start's recovery. UpdateModule (Active) does run RecoverInterruptedApply (ModuleLoader.cs ~417). Fix: the same recovery for Disabled/Error rows, with a test.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 An IOException from a Disabled or Error row's apply after backup-done is recovered at once, as for an Active row (RecoverInterruptedApply), and the row reports what it found; a headless test covers it
<!-- AC:END -->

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
TASK-284 (Pass 1 review): UpdateInactiveModule (ModuleLoader.cs ~564-574) catches only ModuleFolderInUseException. Any other IOException from Begin propagates with the journal left behind. A cross-volume Begin whose rename fails now throws ModuleFolderInUseException, which is caught.

Triage 2026-12-12 (owner's standing delegation; minor call): already resolved by TASK-244 (72576ae, 2026-12-11 12:45, the day after this task was filed). UpdateInactiveModule now catches the swap's I/O failure and recovers the journal at once through RecoverInactiveSwap, reported as for an Active module; TASK-268 (1d1c667) widened that catch to every exception type. Pinned by ModuleLifecycleTests.UpdateInactiveModule_SwapFailsAfterTheInstalledVersionMovedAside_RestoresIt_UpdateStaysStaged (Disabled, Error) and UpdateInactiveModule_AnUnexpectedExceptionFromTheApply_KeepsItsState_UpdateStaysStaged. No code change.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
No change needed: TASK-244 added the interrupted-apply recovery for Disabled and Error rows (RecoverInactiveSwap), and TASK-268 widened it to every exception. Pinned by the ModuleLifecycleTests named in the notes.
<!-- SECTION:FINAL_SUMMARY:END -->
