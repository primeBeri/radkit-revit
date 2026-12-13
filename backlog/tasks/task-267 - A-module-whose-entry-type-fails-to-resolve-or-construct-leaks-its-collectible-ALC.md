---
id: TASK-267
title: >-
  A module whose entry type fails to resolve or construct leaks its collectible
  ALC
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T03:03:15Z'
updated_date: '2026-12-12T17:42:17Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: low
ordinal: 33600
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-125 (Pass 1, out of scope, pre-existing). IModuleActivator.cs:56-62 (ReflectionModuleActivator.CreateModule): when GetType or CreateInstance throws after the ModuleLoadContext is created, the context is never Unload()ed, so a collectible ALC leaks and the shadow-copied DLL stays mapped until Revit exits. TASK-125's SDK backstop reports bind failures down this path. Fix: unload the context in a catch before rethrowing; a headless test with a throwing entry type checks the context is collected (the pattern in the unload tests).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A context whose entry type fails to resolve or construct is unloaded before the failure is reported, and a headless test shows it is collected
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
Self-approved (owner's standing delegation; usage floor ok, 18% left, floor 4.7%).
Measured context: a collectible ALC never Unload()ed is still collected eventually (its finalizer starts the unload; TASK-207 saw it for a missing type), so the fix makes the release deterministic, not possible.
Task 1 (Standard, TDD; rules: loader.md, testing.md): ReflectionModuleActivator unloads its context in a catch before rethrowing (missing type, a type that cannot be created, a type that is not an IRadKitModule, a throwing constructor). LoadModule's activator catch drops record.Error after SetError has logged it (ErrorMessage keeps the reason; Core's Log pane keeps text only), so Core holds no exception whose stack trace may name module code. Tests in ModuleUnloadCollectionTests with the real HappyFixtureModule and the real activator: entry-type missing / static class / not a module -> Unloading raised before the load returns, the context collected, record.Error null. A throwing constructor is not asserted collected (testing.md: the LogCapture sink keeps the exception).
Task 2: standard verification; inline review; learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
From TASK-207's Pass 1 review (2026-12-10; was DRAFT-003): TASK-207 measured that an abandoned collectible ALC is collected once unreferenced, but only for a MISSING entry type. When the entry type's constructor throws, record.Error holds a TargetInvocationException whose inner stack trace has module frames, so it pins the abandoned ALC until the record's next load. Fix: null record.Error on that path (ErrorMessage keeps the reason), with a headless test using a real fixture whose constructor throws.

Red first, each guard on its own: record.Error not null (3/3), then with only that fixed 'left its context to the finalizer' (3/3); green with both. Standard verification: 1816 on each year, 0 warnings, format clean. Inline review against loader.md and testing.md: Unload() on a fresh collectible context does not throw; the SDK-bind description is computed from the exception before the record drops it; Core's Log pane sink keeps text only (OutputWindowSink renders ToString), so after this Core holds no reference to the exception. A constructor that throws is not asserted collected (testing.md: LogCapture keeps the exception; in Revit, its first-chance logger does). No in-Revit tier: the path is the same code headless. Learning capture: loader.md already says to drop record.Error; nothing new to record.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A module whose entry type cannot be resolved or created no longer leaves its collectible context to chance. ReflectionModuleActivator unloads the context in a catch before rethrowing (missing type, a type that cannot be created, one that is not an IRadKitModule, a constructor that throws), so the shadow-copied DLL is released at once rather than when the context's finalizer happens to run. The loader then drops the logged exception from the record (ErrorMessage keeps the reason): a throwing constructor's stack trace names module code and pinned the context until the module's next load. Three headless cases with the real fixture and real activator (missing, static class, not a module) show Unloading raised before the load returns, the context collected and record.Error null; each guard was seen failing on its own first. Standard verification on all three years (1816 each).
<!-- SECTION:FINAL_SUMMARY:END -->
