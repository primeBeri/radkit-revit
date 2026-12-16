---
id: TASK-371
title: >-
  Headless tests: WPF objects shared across STA test threads fail at random
  (DialogScrollBarTests' brushes, SelectFromListWindow.RowStyle)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-16T12:31:22Z'
updated_date: '2026-12-16T12:51:02Z'
labels:
  - bug
  - tests
  - must-v1
milestone: m-19
dependencies: []
priority: high
ordinal: 41100
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-366 (R27 full suite, 2026-12-16). Three full R27 runs on the TASK-366 branch failed 1, 1 and 2 tests, each a different one: DialogScrollBarTests.ADialogsScrollbar_PaintsFromTheThemeBrushes(SelectFromList and Choose) and SelectFromListWindowTests.TheRowsLocateButtons_ShareOneWpfUiDictionary. Each fails with InvalidOperationException: the calling thread cannot access this object because a different thread owns it. Alone, each passes 5/5. Causes: (1) DialogScrollBarTests (TASK-277) keeps two static unfrozen SolidColorBrush fields, which every StaTheory case uses from its own STA thread; (2) SelectFromListWindow.RowStyle is a static Style, owned by the thread that first touched the type until a first use seals it. In Revit there is one UI thread, so the product is unaffected; CI's headless tier flakes.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 No static field in Core or the headless test assembly holds a thread-bound WPF object, enforced by a headless guard test seen red first
- [x] #2 The full headless suite passes repeatedly on R27, the year that flaked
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
Task 1 (Standard, TDD): a headless guard test, SharedWpfObjectTests: no static field in Core or the test assembly holds a thread-bound WPF object. A non-Freezable DispatcherObject is never static; a Freezable one is frozen. Load-wall types are skipped, and OutputWindow._instance is exempt by name with its reason. It went red on RowStyle and DialogScrollBarTests' two brushes. Fix: freeze the brushes, and make RowStyle one per window. Task 2: validation, R25/R26/R27 plus three repeat R27 full runs, format and docs. Review: inline against testing.md and wpf.md. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Red first: the guard failed on SelectFromListWindow.RowStyle, DialogScrollBarTests.Track and .Thumb, and OutputWindow._instance (exempt by name: Revit's one Output window, which no headless test opens). Verified: R25/R26/R27 0 warnings, 2124/2124 each, plus three more full R27 runs clean (the year that flaked); format 0; docs strict build no issues. Inline review against testing.md and wpf.md: the guard is headless-safe, and load-wall types are skipped per type. Learning capture: the guard test carries the rule in its failure message; nothing for the rule files.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The headless suite flaked at random on WPF objects shared across STA test threads. Found while verifying TASK-366: three full R27 runs failed 1, 1 and 2 tests, a different one each time, each with "the calling thread cannot access this object because a different thread owns it". Each passes alone.

## Cause
A WPF object belongs to the thread that made it, unless it is a frozen Freezable. A static field shares it with every thread. Revit has one UI thread, so the product is unaffected, but each STA test runs on its own thread.
- `DialogScrollBarTests` (TASK-277) kept two static, unfrozen `SolidColorBrush` fields, which each theory case used.
- `SelectFromListWindow.RowStyle` was a static `Style`, owned by the thread that first touched the type until a first use sealed it. TASK-277's tests build that window on another thread in parallel, which exposed the race.

## Change
- The test brushes are frozen.
- `RowStyle` is one per window (`_rowStyle`).
- **A guard test, `SharedWpfObjectTests.NoStaticField_HoldsAThreadBoundWpfObject`**, scans Core and the test assembly:
  - a static field may not hold a non-Freezable `DispatcherObject` (a `Style` or a window);
  - a static Freezable must be frozen;
  - types behind the Revit load wall are skipped;
  - `OutputWindow._instance` (Revit's one Output window, which no headless test opens) is exempt by name, with its reason.
  It went red on exactly those three fields and the singleton, before the fixes.

## Tests
R25/R26/R27 builds with 0 warnings and the full headless suite, plus three further full R27 runs; format and docs.
<!-- SECTION:FINAL_SUMMARY:END -->
