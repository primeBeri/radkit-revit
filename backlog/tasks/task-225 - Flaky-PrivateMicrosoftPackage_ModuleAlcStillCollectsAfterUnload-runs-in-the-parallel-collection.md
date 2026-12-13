---
id: TASK-225
title: >-
  Flaky: PrivateMicrosoftPackage_ModuleAlcStillCollectsAfterUnload runs in the
  parallel collection
status: Done
assignee: []
created_date: '2026-12-08T21:09:30Z'
updated_date: '2026-12-09T00:14:20Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: medium
type: bug
ordinal: 33370
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-156. The standard verification at R27 failed this test once (3.18 s, so GcUntilCollected's 30 passes ran out); 8 reruns of the R27 suite then passed (1 in 9). It also failed 1 in 7 during TASK-155, before it moved to GcUntilCollected. It lives in ModuleLoadContextTests, which run in parallel, whereas ModuleUnloadCollectionTests run alone after the parallel tests precisely because parallel load starves the background unload (ModuleUnloadCollectionTests.cs:199-204). Fix: move this test (and any other collect assertion) into the serial collection.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (TASK-156): Bug Fixes, should-v1. An intermittent failure in the standard verification costs a rerun on every PR and hides real ALC regressions. Ordinal beside TASK-223 (the in-Revit unload timeout), which touches the same GC wait.

Sighting 2026-12-08 (TASK-154 standard verification, Release R27): one failure in 657, test name not captured (the loop printed only the summary); four reruns 657/657. The branch changed no compiled code. Capture names with the 'failed <name>' lines next time.

Sighting 2026-12-08 (TASK-165 standard verification, Release R25): PrivateMicrosoftPackage_ModuleAlcStillCollectsAfterUnload failed once (3.1 s, GC passes exhausted); five reruns 688/688. TASK-165 added collectible-context tests (CoreHandOffTests) to the parallel collection; the rate (1 in 6) is in line with the earlier 1 in 9 and 1 in 7. Seen now on R25, R27 and in TASK-155: not year-specific.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Fixed on TASK-165's branch (commit 239116d), because TASK-165's new collectible-context tests raised this flake to 4 failures in 16 R25 runs and blocked its verification. PrivateMicrosoftPackage_ModuleAlcStillCollectsAfterUnload moved to ModuleLoadContextCollectionTests in AlcCollectionTestGroup (non-parallel), with the other collection assertions; it was the only collection assertion left in the parallel collection. 0 failures in 10 R25 runs after; standard verification 689/689 on all three years. No docs needed; learning: nothing to record (the class comment explains the placement).
<!-- SECTION:FINAL_SUMMARY:END -->
