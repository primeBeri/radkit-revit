---
id: TASK-292
title: >-
  ReloadModule and EnableModule load without per-module isolation, and
  ReloadModule loads beside an ALC whose unload timed out
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T18:57:19Z'
updated_date: '2026-12-12T19:03:00Z'
labels:
  - bug
  - should-v1
milestone: m-19
dependencies: []
priority: medium
ordinal: 33620
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-207 (Pass 1 review). ModuleLoader.ReloadModule calls LoadModule even when UnloadModule timed out (State Error), so a second ALC loads beside the leaked one. ReloadModule and EnableModule call LoadModule directly, not LoadModuleIsolated: a throw LoadModule does not catch (Validate() on panels: null, or RegisterModuleAlc after State = Active) escapes the command and skips ReleaseIfLoadFailed; the RegisterModuleAlc case leaves the module Active with no command registration. Fix: stop after a timed-out unload; use LoadModuleIsolated in both.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A load or ribbon sync that throws on Reload or Enable ends the module in Error, released and retryable, never escaping the command
- [x] #2 A reload whose unload timed out is handled as TASK-105 AC#8 decided
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Checked against master 4eb23ac (Claude, 2026-12-12): no code change needed.
- Isolation: TASK-308 (PR #143) made ReloadModule call LoadModuleIsolated and EnableModule go through LoadAndRestore, which does too; a throw after State = Active (RegisterModuleAlc) is caught there, set to Error and released by ReleaseIfLoadFailed. Pinned by Reload_ALoadThatThrowsOutsideItsGuardedSteps_EndsInError_ReleasedAndRetryable and Enable_ALoadThatThrowsOutsideItsGuardedSteps_EndsInError_ReleasedAndRetryable (ModuleLifecycleTests.GuardedSync).
- 'Stop after a timed-out unload': superseded by TASK-105 AC#8 (PR #135), which decided the reload goes on beside a leaked copy (the dev loop keeps working), warns, and keeps the old copy's files. Pinned by ReloadModule_WhoseUnloadTimesOut_StillLoads_ButNotesTheLeak_WarnsAndKeepsTheOldCopy and Reload_BesideALeakedCopy_ARibbonSyncThatThrows_SaysTheReloadFailed.
All passed in this session's standard verification (1849 on 2025, 2026 and 2027).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Resolved by earlier work; no code change. TASK-308 made Reload and Enable load through LoadModuleIsolated, so a throw LoadModule does not guard ends the module in Error, released and retryable. Stopping after a timed-out unload was superseded by TASK-105 AC#8, which keeps the reload going beside the leaked copy with a warning. Both are pinned by tests that pass on every year.
<!-- SECTION:FINAL_SUMMARY:END -->
