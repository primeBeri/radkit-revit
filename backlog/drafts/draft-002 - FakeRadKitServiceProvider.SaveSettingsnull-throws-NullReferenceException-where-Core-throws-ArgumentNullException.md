---
id: DRAFT-002
title: >-
  FakeRadKitServiceProvider.SaveSettings(null) throws NullReferenceException
  where Core throws ArgumentNullException
status: Draft
assignee: []
created_date: '2026-12-17T01:05:05Z'
labels: []
dependencies: []
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-279 (ProductionReadiness Pass 1). Core's ModuleSettingsStore.Save calls ArgumentNullException.ThrowIfNull(settings); the SDK.Testing fake's SaveSettings(null) (and the new named overload, which also leaves an empty entry for the name) throws NullReferenceException from JsonSerializer.SerializeToNode(...)!. The interface's SaveSettings docs do not document ArgumentNullException for settings either. Fix: the fake throws ArgumentNullException as Core does, and the SDK XML docs name it; a shared test runs both.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
