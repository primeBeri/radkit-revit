---
id: TASK-314
title: >-
  A module.huml of just 'null' overwrites the last good manifest in LoadModule
  step 1
status: To Do
assignee: []
created_date: '2026-12-11T08:58:10Z'
updated_date: '2026-12-11T11:40:51Z'
labels:
  - bug
  - loader
  - post-v1
milestone: m-19
dependencies: []
priority: low
ordinal: 90270
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-308. HumlApi.Deserialize returns null for a module.huml of 'null'; step 1 assigns it to record.Manifest before anything throws, so the catch's 'the last good Manifest stays for the GUID lookups (TASK-159)' does not hold: the record loses its GUID, Retry cannot find it, and LoadModule then throws a NullReferenceException outside its guarded steps (now caught by LoadModuleIsolated as 'Unexpected failure'). Fix: deserialize into a local and throw on null inside the try (ManifestParseFailed, last good manifest kept). ModuleLoaderTests.LoadAll_ModuleThrowsOutsideTheGuardedSteps uses this as its trigger: give it another (e.g. a throwing IModuleLoadMarkers.Leave).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A module.huml that parses to null is a parse failure (ManifestParseFailed, 'Failed to parse module.huml: …'), and the record keeps its last good manifest, so Retry finds it by GUID; headless test
- [ ] #2 ModuleLoaderTests.LoadAll_ModuleThrowsOutsideTheGuardedSteps uses another trigger (e.g. ArmableLoadMarkers)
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
Duplicate of TASK-242 (same root cause, found again in TASK-308); its AC#1 second half is TASK-242 AC#3. Archived 2026-12-11.
<!-- SECTION:NOTES:END -->
