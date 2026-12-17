---
id: TASK-379
title: >-
  FakeRadKitServiceProvider.SaveSettings(null) throws NullReferenceException
  where Core throws ArgumentNullException
status: To Do
assignee: []
created_date: '2026-12-17T01:05:05Z'
updated_date: '2026-12-17T01:14:21Z'
labels:
  - should-v1
milestone: m-19
dependencies: []
priority: low
ordinal: 41900
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-279 (ProductionReadiness Pass 1). Core's ModuleSettingsStore.Save calls ArgumentNullException.ThrowIfNull(settings); the SDK.Testing fake's SaveSettings(null) (and the new named overload, which also leaves an empty entry for the name) throws NullReferenceException from JsonSerializer.SerializeToNode(...)!. The interface's SaveSettings docs do not document ArgumentNullException for settings either. Fix: the fake throws ArgumentNullException as Core does, and the SDK XML docs name it; a shared test runs both.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 FakeRadKitServiceProvider.SaveSettings(null) and SaveSettings(null, name) throw ArgumentNullException naming settings, as Core does, and store nothing
- [ ] #2 The SDK XML docs of both SaveSettings overloads name ArgumentNullException for a null settings object
- [ ] #3 One test runs Core and the fake against a null settings object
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
Triage (Claude, TASK-279 finish): Bug Fixes, should-v1. A test double that throws a different exception than Core lets an author's test pass where Revit fails; the fix is small and non-breaking, and the docs should name the exception before the 1.0 freeze.
<!-- SECTION:NOTES:END -->
