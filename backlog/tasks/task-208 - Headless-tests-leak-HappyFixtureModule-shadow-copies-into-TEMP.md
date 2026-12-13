---
id: TASK-208
title: Headless tests leak HappyFixtureModule shadow copies into %TEMP%
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T21:56:17Z'
updated_date: '2026-12-09T04:33:21Z'
labels:
  - should-v1
milestone: m-20
dependencies: []
ordinal: 22450
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-161 (production-readiness review). Each headless run leaves three radkit.test.happy-fixture-* directories in %TEMP%\RadKit\ShadowCopy (the un-scoped root, which CleanStale(null) never sweeps by design); 385 have built up since 2026-11-18. Likely sources: ModuleUnloadCollectionTests.Dispose deletes only its temp root, never the shadow copies, plus other fixture loads. Fix pattern from TASK-161: track every ShadowCopyPath the test loads (FakeModuleActivator.ShadowCopies) and delete each in Dispose, or sweep rad.test.*/radkit.test.* at the end of the run.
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
2026-12-09 (Claude). Approach: one xUnit v3 assembly fixture (TestShadowCopySweep), not per-class Dispose tracking. Six test classes load the fixture module through the un-scoped root, and an end-of-run sweep covers future ones too.

The fixture deletes test-id copies (radkit.test.*, rad.test.*) under ShadowCopyHelper.RootFor(null) that this run made or that are over an hour old. A copy made before the run but within the hour may belong to a concurrent run, so it is kept; a locked copy is skipped. ShadowCopyHelper.RootFor went from private to internal, so the sweep uses production's root rather than a copy of the path.

TDD: TestShadowCopySweepTests. A mutation that drops the concurrent-run guard fails it (4 deleted, not 3).

Evidence: 1,053 leaked radkit.test.happy-fixture-* directories in %TEMP%\RadKit\ShadowCopy were removed by the first run; after a full R26 run, 0 remain.

Learning capture: nothing for the rules. The fixture's doc comment explains it, and loader.md's test-seam note is unaffected.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-09T03:14:26Z

---

2026-12-09 (TASK-110): measured 948 radkit.test.* directories in %TEMP%\RadKit\ShadowCopy\, with new ones added at every standard verification. The in-Revit tests are not a source, because Revit gives each session its own %TEMP%\{guid}\ (TASK-233). DRAFT-002 was a duplicate and is archived.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Headless runs no longer leak test-module shadow copies. An xUnit v3 assembly fixture sweeps radkit.test.* and rad.test.* copies from the un-scoped shadow-copy root after the run: this run's copies, plus any over an hour old. It keeps copies a concurrent run may own and skips locked ones. 1,053 leaked directories were cleared; a full run now leaves none. 2 tests.
<!-- SECTION:FINAL_SUMMARY:END -->
