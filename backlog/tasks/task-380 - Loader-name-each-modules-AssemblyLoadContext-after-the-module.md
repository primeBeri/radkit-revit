---
id: TASK-380
title: 'Loader: name each module''s AssemblyLoadContext after the module'
status: To Do
assignee: []
created_date: '2026-12-17T02:47:23Z'
updated_date: '2026-12-17T02:47:50Z'
labels:
  - post-v1
milestone: m-20
dependencies: []
priority: low
ordinal: 90385
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-350.03. Core creates each module's context as base(isCollectible: true) with no name, so a tool listing loaded assemblies (the pyRevit port's Find All Loaded Assemblies, a memory dump chasing an unload pin) cannot tell one module's context from another's: AssemblyLoadContext.Name is null and ToString shows only the type and a number. Passing the module id (or id and version) as the context name is a one-line change in the module context's constructor; check that nothing keys on the name today.
<!-- SECTION:DESCRIPTION:END -->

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
Triage (Claude, TASK-350.03): Mop-up, post-v1. Cheap and Core-only, but nothing on the 1.0 path needs it, and the unplanned share is already high.
<!-- SECTION:NOTES:END -->
