---
id: TASK-320
title: >-
  Flaky on CI:
  ModuleLoaderTests.LoadAll_DisabledGuidOnScan_EndsDisabledWithoutInstantiation_SiblingActive
  (the enabled sibling ends Error)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T13:38:59Z'
updated_date: '2026-12-12T16:01:43Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: low
ordinal: 33596
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-280 (PR #155 CI, 2026-12-11, Revit 2027 headless job on the self-hosted runner; the 2025 and 2026 jobs ran the same commit green). Expected the enabled sibling Active, actual Error. TASK-280 changed no C# or test code. The test writes two modules under %TEMP%\RadKit.Tests\{guid} and loads them with a fake activator; Error means the load failed before activation. Seen once, beside the known StagingLockTests flake (TASK-266) in the same run. Next: record the module's ErrorMessage in the assertion message, and look for shared state under load (three CI jobs run at once on one machine).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The end-of-run test sweep never deletes the shadow copies of a test process that is still running; a headless test with a live, an ended and this process's folder covers it
- [x] #2 The full headless suite for 2025, 2026 and 2027 run at the same time on this machine (as CI runs them) passes 10 rounds in a row
- [x] #3 DRAFT-002 (the same race, seen as a kept copy found deleted) is resolved with this task
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Self-approved (owner's standing delegation; usage floor ok, 19% left).
Diagnosis: TestShadowCopySweep (the assembly fixture, run when each test process ends) walked every process folder under the shared null-year shadow root and deleted any test copy created after its own run started. With CI's three year-jobs running at once on one machine, a run that ended swept a later-started run's fresh copies; that run's next load from one failed before activation (Error: TASK-320's sibling), or found its kept copy gone (DRAFT-002).
1. (Standard, TDD) Sweep by process, as production's CleanStale does: this process's folder and ended processes' folders only (ShadowCopyHelper.ProcessIsRunning, which tolerates PID reuse); a running process's folder is never touched. The new test was seen failing first ('a running process's copies are never touched').
2. Standard verification, then the AC#2 stress: the three years' suites at once, 10 rounds.
3. Close DRAFT-002 as resolved by this task. Learning capture: testing.md, one line if it passes the admission test.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
DRAFT-002 (CI flake: ReloadModule_AnUpdateWhoseUnloadTimedOut_IsRefused_StaysError_AndItsCopyIsKept finds its shadow copy deleted, 2026-12-11) is archived as resolved by this task: the same race, a kept copy deleted by another run's end-of-run sweep.

Stress (AC#2): first 10 rounds of the three years at once: 9 clean, round 10 R27 lost 115 tests at once (output not captured; captured as a draft, see the draft list 'Unexplained: one Revit 2027 headless run lost 115 tests'). A rerun of 10 rounds, saving any failing run's output, was 10/10 clean. Probe ruled out NTFS creation-time tunnelling of a recreated process folder. Minor call: the sweep also requires another process's folder to have had no write for an hour, so a misjudged liveness check can never cost a live run its copies; the new test case was seen failing with the gate off. A further 10 captured rounds follow on the final commit.

Id note: the CLI reused the id DRAFT-002 for the new 'Unexplained: one Revit 2027 headless run lost 115 tests' draft; the archived DRAFT-002 (the kept-copy flake this task resolves) is a different draft.

Triage: the unexplained-cascade draft is promoted to TASK-326 (m-19, should-v1, bug, ordinal 33597, next to this task).

AC#2: met by the final set on 723e5e5 (10/10 rounds, the three years at once, 0 failures), after a capturing set that was also 10/10. The first set's one failing round (before the quiet-hour gate) is TASK-326. Final commit 08e904c adds one line to a unit test (no effect on the stress); standard verification on it: 1794 on each year, 0 warnings, format clean.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The end-of-run test sweep (TestShadowCopySweep) now decides ownership by process, as production's CleanStale does: it sweeps this process's folder and those of ended processes, never a running one's, and leaves another process's folder alone until it has had no write for an hour. It used to delete every test copy made after its own run started, in every process folder, so on CI (three year-jobs at once on one machine) a run that ended swept a later-started run's fresh copies; that caused this flake (a sibling module in Error) and the archived DRAFT-002 (a kept copy found deleted). Tests: a live, an ended, a just-ended and the current process's folder, each guard shown failing without it. Verification: standard on all three years (1794 each); the three years' suites at once, 10 rounds, clean on the final code. One unexplained cascade in an earlier stress round is TASK-326. Rule: testing.md, one line; story in history.
<!-- SECTION:FINAL_SUMMARY:END -->
