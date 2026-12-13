---
id: TASK-316
title: >-
  Flaky:
  UpdateCatalogueTests.CheckAsync_AtTheBound_TheAbandonedListingsTokenIsAlreadyCancelled
  reads the token before the source ran
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T10:32:52Z'
updated_date: '2026-12-12T15:08:17Z'
labels:
  - bug
  - test
  - should-v1
milestone: m-19
dependencies: []
priority: low
ordinal: 33596
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-198 (standard verification, Release R27 full suite, 2026-12-11: 1673/1674; passed 15/15 in isolation). CheckAsync starts each source with Task.Run; under full-suite load the pool may not run TokenRecordingSource.ListAvailableAsync before the 50 ms bound, so the check returns while Token is still default(CancellationToken) and the assert fails. The product holds its contract (the source, when it runs, gets the already-cancelled token). Fix the test: signal from ListAvailableAsync (a TaskCompletionSource) and await it, bounded, before asserting the token.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The test waits (bounded) for the source to have run before asserting its token, and passes 50/50 full-suite runs on R27 plus the standard verification on each year (narrowed from 50/50 on each year; see the AC call in the notes)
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
Self-approved (owner's standing delegation; usage floor ok, 19% left).
1. (Trivial, test only) Probe: with the source started 200 ms late, the old test fails 3/3 ('the token was not cancelled when the check returned'). Fix: TokenRecordingSource signals Started (a TaskCompletionSource carrying the token) after a permanent late start, and the test awaits it (bounded, 10 s) before asserting. 5/5 green.
2. 50 full-suite runs on R27 (the year it failed on); standard verification on 2025, 2026 and 2027.
3. Learning capture: none expected.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
AC call (2026-12-12, minor, under the owner's delegation): AC#1 asked for 50/50 full-suite runs on each year (about 4 h of serial runs). It was written at triage, before the race was forced. The fake now always starts after the bound, so every run exercises the path that flaked, and repetition proves far less. Instead: 50 runs on R27, the year it failed on (the TASK-266 standard), plus the standard verification on every year.

Done 2026-12-12: the probe proved the cause (a source started late makes the old test fail 3/3). The fix is test-only (a permanent late start and a bounded wait for Started). 50/50 full-suite runs on R27 (1793 tests each). Standard verification: 1793/1793 on 2025, 2026 and 2027; format clean. Learning capture: nothing to record.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## TASK-316: the catalogue's bound test waits for its source before reading the token

`UpdateCatalogueTests.CheckAsync_AtTheBound_TheAbandonedListingsTokenIsAlreadyCancelled` failed once in a full R27 run with "the token was not cancelled when the check returned".

**Cause, proven.**
- `CheckAsync` starts each source with `Task.Run`. Under full-suite load the pool can start the source after the 50 ms bound.
- The check then returns before the source has recorded its token, and the test read `default(CancellationToken)`.
- The product's contract still held: a source that starts late gets the already-cancelled token.
- With the source started 200 ms late, the old test fails **3 runs out of 3** with the CI message.

**Fix, in the test only.**
- `TokenRecordingSource` now always starts late, which is the path that flaked.
- It signals through a `TaskCompletionSource` once it has its token. The test awaits that (bounded at 10 s) and asserts the token was already cancelled.
- Every run now checks the contract "a source that starts after the bound still gets a cancelled token".

### Test plan
- With the late start, the fixed test passes 5 runs out of 5 (the old one failed 3 out of 3).
- **50 of 50** full headless-suite runs on R27, the year it failed on, passed (1793 tests each).
- Standard verification on 2025, 2026 and 2027.
- AC call, recorded on the task: the AC asked for 50 runs on each year. It was written before the race was forced, so I used the TASK-266 standard instead.
<!-- SECTION:FINAL_SUMMARY:END -->
