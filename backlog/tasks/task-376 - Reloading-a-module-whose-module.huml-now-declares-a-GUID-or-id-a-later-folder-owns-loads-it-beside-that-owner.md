---
id: TASK-376
title: >-
  Reloading a module whose module.huml now declares a GUID or id a later folder
  owns loads it beside that owner
status: To Do
assignee: []
created_date: '2026-12-16T19:07:58Z'
updated_date: '2026-12-16T19:38:28Z'
labels:
  - loader
  - post-v1
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 92110
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-304 (Pass 1 review, pre-existing). Reloading an Active module, or retrying an Error owner, after its module.huml was edited to a GUID or id that a later folder owns: the record had a GUID before the load, so LoadModule checks identity against RecordsBefore only, finds no conflict, and the module loads Active beside the later owner under one GUID, with overlapping command registration. The opposite direction of TASK-304's check (a record with no GUID is checked against every other record). Fix idea: on a reload whose parsed GUID or id differs from the record's previous one, check against every other record too.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
