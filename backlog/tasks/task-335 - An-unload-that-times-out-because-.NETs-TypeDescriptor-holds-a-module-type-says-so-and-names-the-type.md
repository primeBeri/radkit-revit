---
id: TASK-335
title: >-
  An unload that times out because .NET's TypeDescriptor holds a module type
  says so, and names the type
status: To Do
assignee: []
created_date: '2026-12-12T23:21:39Z'
updated_date: '2026-12-12T23:35:41Z'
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
- [ ] #1 An unload that times out while TypeDescriptor's caches hold a module type logs and shows a message naming that type and pointing at wpf.md's binding rule
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (TASK-327 wrap-up): Mop-up, post-v1, low. The guidance and limit tests already tell authors what pins; this only improves the diagnosis when one does.
<!-- SECTION:NOTES:END -->
