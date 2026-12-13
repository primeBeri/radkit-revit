---
id: TASK-326
title: >-
  Unexplained: one Revit 2027 headless run lost 115 tests at once under the
  three-years-at-once stress
status: Done
assignee: []
created_date: '2026-12-12T15:44:35Z'
updated_date: '2026-12-12T23:55:47Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: low
ordinal: 33597
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-320, 2026-12-12. Stress run (worktree build of e5adf41): the 2025, 2026 and 2027 suites (Release, dotnet test --project, no hangdump) started 4 s apart, 10 rounds. Rounds 1-9 clean; round 10 R27: total 1794, failed 115. First failures: ModuleLoaderTests.LoadAll_AssemblyBuiltAgainstAnotherSdkMinor_IsGatedBeforeActivationOnlyWhenNewer(minorOffset: -1, expected: Active); ModuleLoaderDuplicateIdentityTests.Scan_SkipsAnUpdateLeftover_SoTheInstalledFolderLoads (both leftover cases). Full output was not captured. A rerun of 10 rounds capturing output was clean. Ruled out: NTFS creation-time tunnelling of a recreated process folder (probe: a recreated folder gets a fresh creation time). Mitigated in TASK-320: the sweep also requires an hour without writes before touching another process's folder. If it recurs, the stress script in TASK-320's notes saves each failing run's output.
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
Triage (TASK-320 finishing, 2026-12-12): promoted, not archived, because it is an unexplained failure, seen once, in the area TASK-320 fixed. should-v1 low: seen only under a harsher stress than CI (three full suites started 4 s apart, ten rounds), never in CI, and its worst case is limited by TASK-320's quiet-hour gate. Next step if it recurs: read the saved output (the TASK-320 stress script writes each failing run's output to a file).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Not reproduced; closed as mitigated. Since TASK-320 merged (2026-12-12 16:08 UTC) CI's matrix ran 37 times, three years at once on one machine, the stress shape, with no lost tests (its one failure was the secrets scan, PR #190); TASK-320's two later stress sets of 10 rounds were clean too. The likeliest cause, the end-of-run sweep deleting another live run's copies, is closed twice over by TASK-320 (ownership by process, and an hour without writes before touching another process's folder). Reopen with the captured output if a run loses a batch of tests again; TASK-320's notes hold the stress script that saves it.
<!-- SECTION:FINAL_SUMMARY:END -->
