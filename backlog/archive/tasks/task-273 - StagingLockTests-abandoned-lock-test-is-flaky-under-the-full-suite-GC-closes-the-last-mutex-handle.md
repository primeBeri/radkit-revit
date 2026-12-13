---
id: TASK-273
title: >-
  StagingLockTests abandoned-lock test is flaky under the full suite (GC closes
  the last mutex handle)
status: To Do
assignee: []
created_date: '2026-12-10T06:04:12Z'
labels: []
dependencies: []
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-186 (standard verification, R26 only, 1 of 1128; passed 5/5 when run alone). StagingLockTests.AHolderThatEndsWithoutReleasing_LeavesTheLockAbandoned_AndTheNextHolderIsTold keeps only a bool from the 'crashed' thread, so its StagingLock and Mutex are unreachable after Join. If a GC finalises the SafeWaitHandle before the next TryAcquire, the last handle to the named mutex closes, Windows destroys it, and the next holder creates a fresh one: WasAbandoned false. Test fix: keep the crashed holder reachable (GC.KeepAlive) until after the assertion. Also check the production consequence: after a real Revit crash with no other process holding a handle, the next start sees no abandonment either; confirm journal recovery does not depend on WasAbandoned (src/Shared/StagingLock.cs, TASK-172).
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
