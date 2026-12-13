---
id: TASK-266
title: >-
  Flaky: StagingLockTests.AHolderThatEndsWithoutReleasing… sees a fresh mutex,
  not an abandoned one, under full-suite load
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T02:37:05Z'
updated_date: '2026-12-12T14:04:48Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
ordinal: 33595
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-168 (verification). Failed once in a full R27 headless run (2026-12-10, 1021/1022); passed in 5 isolated reruns and a second full R27 run; passed on R25/R26 in the same loop. Likely cause: the crashed thread's lock object is dropped unreferenced (StagingLockTests.cs:75 keeps only 'is not null'), so under GC pressure its Mutex is finalised and its handle closed after the thread exits. When the last handle to a named mutex closes, the mutex is destroyed, and the next TryAcquire creates a fresh one with WasAbandoned=false. Fix idea: keep the crashed thread's lock in a field and GC.KeepAlive it until after the next acquire (test-only; the product holds its lock for the window). Watch CI's test-count gate for it meanwhile.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The test keeps the crashed thread's lock alive until after the next acquire, and passes 50 full-suite runs on one year without a failure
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
1. (Trivial, test only) Probe: with GC.Collect + WaitForPendingFinalizers before the next acquire, the old test fails 3/3 (WasAbandoned false): a dropped crashed-holder lock is finalised and destroys the named mutex. Fix: keep the crashed lock referenced until after the next acquire and dispose it in finally. Keep the forced GC as a permanent guard. 5/5 green with it.
2. AC#1: 50 full headless-suite runs on R27 (the year it failed on).
3. Standard verification on 2025, 2026 and 2027.
4. Learning capture: none expected. The test's comment carries the reason.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Second occurrence 2026-12-10, found while TASK-186: full R26 headless run, 1 of 1128; passed 5/5 alone and on the R26 rerun. Same diagnosis. Also check the production side: after a real Revit crash with no other process holding a handle, the next start sees no abandonment either, so confirm journal recovery does not depend on WasAbandoned (src/Shared/StagingLock.cs).

TASK-175 (2026-12-10): failed twice in a full R26 run, passed 4/4 alone. Production side, for the fix: a crashed Revit's handles close at process exit, so WasAbandoned is true only when another Revit already holds a handle to the mutex. App.cs uses it for one log line and Reconcile recovers regardless, so no behaviour depends on it, but StagingLock's remarks overstate it: reword them with the fix.

Seen again 2026-12-11 in TASK-228's standard verification (Release R26 full suite, 1644/1645); passed 10/10 in isolation right after.

Done 2026-12-12: probe proved the cause (a forced GC makes the old test fail 3/3, WasAbandoned false). The fix is test-only: the crashed lock is kept referenced and disposed in finally, and the forced GC stays as a guard. AC#1: 50/50 full-suite runs on R27 (1790 tests each). Standard verification: 1790/1790 on 2025, 2026 and 2027; format clean. Learning capture: nothing to record; the test comment carries the reason.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-11T10:16:37Z

---

Seen again 2026-12-11 in TASK-227's standard verification (Release R26, full suite): 1634/1635; passed 10/10 in isolation right after.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## TASK-266: the abandoned-mutex test no longer flakes under full-suite load

`StagingLockTests.AHolderThatEndsWithoutReleasing_LeavesTheLockAbandoned_AndTheNextHolderIsTold` failed once in a full R27 run: the next holder saw a fresh mutex, not an abandoned one.

**Cause, proven.**
- The test dropped the "crashed" thread's `StagingLock`.
- Under the full suite's GC pressure, its `Mutex` was finalised and the named mutex's last handle closed. Windows then destroyed the mutex, so the next `TryAcquire` created a new one.
- With a forced `GC.Collect()` + `WaitForPendingFinalizers()` before the next acquire, the old test fails **3 runs out of 3**, with `WasAbandoned` false: the reported symptom.

**Fix, in the test only.**
- The crashed lock stays referenced until after the next acquire, as a crashed Revit's handle stays open until Windows ends the process. It is disposed in `finally`, which closes the handle from another thread (`StagingLock.Dispose` allows that).
- The forced GC stays in the test, so a regression fails on every run instead of at random.
- Production code is unchanged. The lock's real-world behaviour is not affected, because a process's handles are never finalised before it ends.

### Test plan
- With the forced GC, the fixed test passes 5 runs out of 5 (the old one failed 3 out of 3).
- AC#1: **50 of 50** full headless-suite runs on R27, the year it failed on, passed (1790 tests each).
- Standard verification on 2025, 2026 and 2027.
- No Revit tier: the change is test-only.
<!-- SECTION:FINAL_SUMMARY:END -->
