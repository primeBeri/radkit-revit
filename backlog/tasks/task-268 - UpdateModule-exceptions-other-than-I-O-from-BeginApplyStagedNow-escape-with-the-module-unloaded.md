---
id: TASK-268
title: >-
  UpdateModule: exceptions other than I/O from BeginApplyStagedNow escape with
  the module unloaded
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T03:39:23Z'
updated_date: '2026-12-12T16:14:24Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
type: bug
ordinal: 33596
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-163 (Pass 1 review). ModuleLoader.UpdateModule catches ModuleFolderInUseException and IOException/UnauthorizedAccessException from BeginApplyStagedNow; anything else (e.g. a manifest read throwing something unexpected inside ApplyTransaction.Begin) escapes after the unload, leaving the module Unloaded with its panels hidden until the next start recovers the journal. Consider a final catch that recovers the journal as the I/O path does.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 An exception of any type from BeginApplyStagedNow in UpdateModule leaves the installed version Active again, the update staged, no journal, and an outcome saying so; never an exception escaping with the module unloaded
- [x] #2 The same holds for UpdateInactiveModule: the module keeps its state and the call returns an outcome instead of throwing
- [x] #3 An exception of an unexpected type is logged with its stack trace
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
Self-approved (owner's standing delegation; usage floor ok, 19% left, floor 5.0%).
Task 1 (Standard, TDD; rules: loader.md, updater.md): both BeginApplyStagedNow call sites in ModuleLoader (UpdateModule, UpdateInactiveModule) catch every exception after ModuleFolderInUseException, not only IOException/UnauthorizedAccessException, and route it through the existing journal recovery (RecoverInterruptedApply / RecoverInactiveSwap), which already handles 'no journal' (NothingMoved). An unexpected type is logged with its exception. Test seam: internal UpdateStaging.BeforeApply hook (Action<Guid>, no-op default) run just before ApplyTransaction.Begin, in the style of ModuleLoader.FindWpfTypesHolding. Tests: UpdateModule and UpdateInactiveModule (Disabled, Error) with the hook throwing InvalidOperationException; seen failing first.
Task 2: standard verification. Review: inline self-review (one Standard task). Learning capture: likely nothing.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Standard verification: 1797 on each year, 0 warnings, format clean. In-Revit tier not run: the change is in a catch filter whose paths are covered headless (the recovery itself is TASK-163's, already tested). Inline self-review against loader.md and updater.md: no new field types (headless wall), the seam is an Action<Guid>; ModuleFolderInUseException keeps its own catch first. Learning capture: nothing to record (a reader of the code would not get this wrong now; the tests pin it).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
UpdateModule and UpdateInactiveModule caught only I/O exceptions from BeginApplyStagedNow; any other type escaped after the unload, leaving the module Unloaded with its panels hidden until the next start. Every exception now goes through the journal recovery the I/O path already used (which handles 'nothing moved' too), so the installed version runs again, the update stays staged, and Update Modules gets an outcome instead of an exception. An unexpected type is logged at Error with its stack trace. Test seam: internal UpdateStaging.BeforeApply (no-op by default). Tests: UpdateModule, and UpdateInactiveModule for Disabled and Error, with the apply throwing InvalidOperationException; all three failed first. Standard verification on all three years (1797 each).
<!-- SECTION:FINAL_SUMMARY:END -->
