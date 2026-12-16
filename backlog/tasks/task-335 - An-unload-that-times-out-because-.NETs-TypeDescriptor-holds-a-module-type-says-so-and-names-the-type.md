---
id: TASK-335
title: >-
  An unload that times out because .NET's TypeDescriptor holds a module type
  says so, and names the type
status: Done
assignee:
  - '@claude'
created_date: '2026-12-12T23:21:39Z'
updated_date: '2026-12-16T09:06:08Z'
labels:
  - post-v1
  - loader
milestone: m-20
dependencies: []
priority: low
ordinal: 90330
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-327 (Pass 1 review). A module that bound a window to a module type WPF describes through TypeDescriptor (a source without INotifyPropertyChanged, a module enum property, a module object as Content or as an item without DisplayMemberPath, DataGrid AutoGenerateColumns) times out at unload with the generic leak note; WpfTypeCachePins names WPF subclasses only. Reading ReflectTypeDescriptionProvider's s_propertyCache / TypeDescriptor's provider table for the module's types (read only) would let the Error message say 'a window bound to <Type> through <path>; see wpf.md', so an author knows which binding to change. Evidence: ModuleUnloadCollectionTests' StillPinsTheAlc_AfterTheRelease tests; the review's 16-scenario experiment (TASK-327 notes).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 An unload that times out while TypeDescriptor's caches hold a module type logs and shows a message naming that type and pointing at wpf.md's binding rule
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
Task 1 (Standard, TDD; rules: loader.md, testing.md): new TypeDescriptorPins.FindModuleTypes reads, read-only, ReflectTypeDescriptionProvider's four static caches (s_propertyCache, s_eventCache, s_attributeCache, s_extendedPropertyCache; keys Type or MemberInfo) and TypeDescriptor.s_providerTypeTable (keyed by Type), names module types (through array elements and generic arguments), copies keys with a short retry rather than locking .NET's tables. ModuleRecordState.BoundTypesHoldingIt beside WpfClassesHoldingIt; UnloadModule's timeout branch fills both through FindTypesHolding (NoInlining, each diagnosis guarded), logs, and notes ErrorRecovery.HoldNote. ErrorRecovery gains BoundTypeCause, KnownHoldCause (both causes), HoldNote; the update message and the refusal use KnownHoldCause. Minor call: the note points module authors at the public guide's 'Keep it unloadable' (module-authoring.md), not the internal wpf.md the AC names; that guide now lists content and DisplayMemberPath too. Tests (red first): TypeDescriptorPinsTests; ModuleUnloadCollectionTests names the real holder for a non-INPC source, a module enum and content; ModuleLifecycleTests for the message, note, refusal and both causes. Task 2: validation R25/R26/R27 + format + docs; in-Revit R26. Review: inline against loader.md/testing.md. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (TASK-327 wrap-up): Mop-up, post-v1, low. The guidance and limit tests already tell authors what pins; this only improves the diagnosis when one does.

Validation: R25/R26/R27 0 warnings; headless 2100 each before the rebase onto #63, then R26 2102 after it (floor 2102); format clean; strict docs build clean; in-Revit R26 70/70. The five fields exist on .NET 10.0.16 (four Hashtables, a ConcurrentDictionary). Inline review against loader.md and testing.md: the scan runs only after the timeout, in a NoInlining method, and keeps only names; each diagnosis is guarded. No drafts.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
When a module's unload times out because .NET's TypeDescriptor holds one of its types, the log, the module's row note, the update message and the retry refusal now name that type. Each points the module's author at the binding rule. Before, they gave the generic "something still holds it" note.

TypeDescriptor holds a type when a window is bound to an object without INotifyPropertyChanged, through a property of a module enum, or shows a module object as content.

## What changed
- **`TypeDescriptorPins.FindModuleTypes`** is new and reads only.
  - It scans `ReflectTypeDescriptionProvider`'s four static caches (keyed by a type or a member of one) and `TypeDescriptor`'s provider table.
  - It names the module types those keys are, or are built from.
  - It copies keys with a short retry rather than locking .NET's tables. A missing field is logged as the WPF scrubber's are.
- **Loader.** `UnloadModule`'s timeout branch reads WPF's classes and TypeDescriptor's types in one `NoInlining` method, each guarded. It stores them on the record (`BoundTypesHoldingIt`, beside `WpfClassesHoldingIt`, cleared when a load starts), logs a Warning, and notes `ErrorRecovery.HoldNote`.
- **Messages.** `ErrorRecovery` gains `BoundTypeCause`, `KnownHoldCause` (both causes when both apply) and `HoldNote`. The update message and the refusal use the known cause.
- **Minor call.** The note sends authors to the public guide's *Keep it unloadable* (`module-authoring.md`), not the internal `wpf.md` the AC names. That guide now also warns against showing a module object as content or as a list item without `DisplayMemberPath`. `loader.md`'s line names both diagnoses.

## Tests
- **`TypeDescriptorPinsTests`**: a type described through its properties and an enum whose converter was looked up are named; an unrelated assembly and an empty list give nothing.
- **`ModuleUnloadCollectionTests`**: on the ALC that each real pin from TASK-327 leaves alive (a non-INPC source, a module enum, a module object as content), the diagnosis names the type really holding it.
- **`ModuleLifecycleTests`**: the update message, the note, the refusal, and both causes together.

The tests were red before the change, except the both-causes test, which passed against the empty-string stub and checks the wording only once the cause has text.
<!-- SECTION:FINAL_SUMMARY:END -->
