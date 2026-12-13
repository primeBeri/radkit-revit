---
id: TASK-302
title: >-
  Loader: module state changes through a TransitionTo helper with an
  allowed-transition table; delete dead loader state
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T03:09:48Z'
updated_date: '2026-12-11T06:24:51Z'
labels:
  - loader
  - refactor
  - should-v1
milestone: m-13
dependencies:
  - TASK-105
priority: low
ordinal: 33210
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Split from TASK-105 (its AC#10, 03 CQ-40). Every ModuleRecordState.State write in ModuleLoader (about 30 sites: LoadModule, UnloadModule, SetError, ReloadModule, Update, Disable/Enable, Remove, start-up updates) goes through one TransitionTo(record, to, reason) that checks an allowed-transition table and logs a refused transition. Dead loader state is deleted (states or fields no path reads, e.g. a ModuleState no code assigns). Split because it is a refactor orthogonal to TASK-105's Error recovery, and bundling it would put most of that review outside its risk; TASK-105 adds Error -> Loading as a legal transition, which this table must keep.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Every State write in the loader goes through TransitionTo; a headless test (reflection or a grep-style source test) fails on a direct assignment outside it
- [x] #2 The allowed-transition table is headless-tested: each legal transition passes, an illegal one is refused and logged without changing State
- [x] #3 Dead loader state is deleted, each deletion named in the final summary
- [x] #4 Standard verification on every year; in-Revit tier on 2026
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
1. ModuleStateTransitions (Revit-free table): ->Loading from Discovered/Unloaded/Error/Disabled; ->Active only from Loading; ->Unloading only from Active; ->Unloaded only from Unloading; ->Error from any; ->Disabled from Discovered/Loading/Unloaded/Error/Disabled; ->Discovered never. ModuleRecordState.State becomes init-only over a field (direct assignment no longer compiles); TransitionTo(to, reason) applies the table, logs a refusal at Warning, leaves State, calls an internal RefusedTransitionObserver seam. All 10 loader writes go through it. A test-assembly module initializer makes a refusal throw (AsyncLocal opt-out for the refusal tests), so the whole headless suite checks the table. Delete dead ModuleLoader._revitApplication. Tests: 49-pair matrix, refusal logged and State unchanged, reflection pin of the init-only setter.
2. Validation: standard verification x3; in-Revit tier (2026 per AC#4, plus 2025/2027); no refused transition in the Revit log; design spec's ModuleState line points at the table; draft the LoadContextWeakRef list idea.
3. Production Readiness Pass 1 (Complex task); Pass 2 if >200 lines.
4. Learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
From TASK-105's review: LoadContextWeakRef is a single slot that keeps the oldest live ALC. Two leaks on one record in one session leave the second untracked; if the first is then collected, a guarded shadow-copy delete (RetryFromError/Enable's LoadAndRestore) could remove files the untracked ALC loads lazily (its locked DLL survives). Consider a list of weak refs in the dead-state pass.

Plan self-approved under the owner's standing delegation (2026-12-11). Research: 10 State writes, not ~30. Minor call: Loading and Unloading are kept (the spec's lifecycle, StateText, logs; the table makes them the only way into Active and Unloaded), so 'dead state' is ModuleLoader._revitApplication. The implementation note's LoadContextWeakRef list is a behaviour change to unload tracking: a draft, not this refactor.

Pass 1 (Important): the guard's throw could be swallowed by LoadModuleIsolated's catch-all; fixed with a recorded queue plus an assembly fixture that fails the run (probe proved exit 2). Learning capture: nothing to record; the compiler (init-only State) and the guard enforce the rule, and the guard's message names ModuleStateTransitions. No manual smoke: no startup, ribbon or UI change beyond the in-Revit tier.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Module state changes now go through one checked method.

## What changed
- `ModuleStateTransitions.IsAllowed` (new, Revit-free) is the lifecycle table:
  - Loading from Discovered, Unloaded, Error (retry) or Disabled (Enable).
  - Active only from Loading. Unloading only from Active. Unloaded only from Unloading.
  - Error from any state.
  - Disabled from Discovered, Loading, Unloaded, Error or Disabled.
  - Discovered never: it is only the initial state.
- `ModuleRecordState.State` is init-only over a private field. A direct assignment after creation no longer compiles; a reflection test pins the accessor.
- `TransitionTo(to, reason)` applies the table and logs each change at Debug. A refused change is logged at Warning and leaves State unchanged.
- All 10 loader writes go through it. There were 10 writes, not the ~30 the task estimated.
- **Dead state deleted:** `ModuleLoader._revitApplication`, which was assigned in `LoadAllWithoutStartup` and never read.
- **Kept on purpose:** `Loading` and `Unloading` are never read as values, but they are not dead. The design spec, the logs and Module Management show them, and the table makes them the only way into Active and Unloaded.
- **Test guard:** a `[ModuleInitializer]` in the headless test assembly makes a refused transition throw, and records it. An assembly fixture then fails the run if any refusal was recorded, even one a loader catch-all swallowed. So every lifecycle test also checks the table against what the loader really does.
  - Removing Error → Loading from the table made the retry, update and start-up rollback tests fail.
  - A probe test that swallowed the throw passed, yet the run exited 2 and named the test.
- `ModuleState`'s doc no longer calls Error and Unloaded terminal. The design spec's state machine points at the table.

## Verification
- **Standard verification on 2025, 2026 and 2027:** restore, build with 0 warnings, headless 1611/1611 each, Alpha and Beta modules build, format clean.
- **In-Revit tier:** 51/51 on 2026.5, 2025.5 and 2027.3. The Revit logs contain no "refused state transition".
- **Review:** Production Readiness Pass 1 found one Important issue: the guard could be swallowed by the loader's catch-alls. It is fixed and re-reviewed. Pass 2 led to one tidy.

## Follow-ups
- **TASK-311** (from DRAFT-002): track every leaked ALC of a module, not only the oldest. Bug Fixes, low, post-v1.
- **DRAFT-003** was folded into **TASK-308** as a new acceptance criterion. The finding: `ReloadModule` and `LoadAndRestore` call `LoadModule` outside `LoadModuleIsolated`, so a throw leaves the record in Loading. These are the same call sites, with the same fix shape.
<!-- SECTION:FINAL_SUMMARY:END -->
