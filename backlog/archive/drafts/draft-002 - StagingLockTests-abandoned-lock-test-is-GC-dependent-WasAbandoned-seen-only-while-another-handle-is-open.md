---
id: DRAFT-002
title: >-
  StagingLockTests abandoned-lock test is GC-dependent; WasAbandoned seen only
  while another handle is open
status: Draft
assignee: []
created_date: '2026-12-10T13:57:48Z'
labels: []
dependencies: []
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-175. StagingLockTests.AHolderThatEndsWithoutReleasing_LeavesTheLockAbandoned_AndTheNextHolderIsTold failed twice in the full R26 suite (Assert.True at line 78/83) and passed 4/4 alone. Cause: the 'crashed' thread's StagingLock is dropped unreferenced; if a GC finalises its Mutex SafeWaitHandle before the next TryAcquire, the last handle closes, Windows destroys the mutex, and the next holder creates a fresh one with WasAbandoned false. Fix: keep the dropped lock reachable (store it in a local outside the thread, GC.KeepAlive after the second acquire). Production side: a crashed Revit's handles close at process exit, so WasAbandoned is true only when another Revit already holds a handle; App.cs uses it for one log line and Reconcile recovers regardless, so no behaviour depends on it, but the StagingLock remarks overstate it.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
