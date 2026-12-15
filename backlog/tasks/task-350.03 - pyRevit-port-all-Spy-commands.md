---
id: TASK-350.03
title: 'pyRevit port: all Spy commands'
status: To Do
assignee: []
created_date: '2026-12-15T12:08:03Z'
updated_date: '2026-12-15T12:20:31Z'
labels:
  - pyrevit
  - must-v1
milestone: m-24
dependencies: []
parent_task_id: TASK-350
priority: medium
type: feature
ordinal: 41730
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Part of the bundled pyRevit subset. pyRevit › Spy holds simple debugging tools (inspecting elements and the API); useful to module authors and a test of RAD·kit's Output window for structured, linked output.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Every command in pyRevit's pyRevit › Spy group exists in the module, writing to RAD·kit's Output window with element links where pyRevit links elements
- [ ] #2 Headless tests cover their formatting logic; a smoke on every year runs each
- [ ] #3 The gap analysis lists each command and any gap it exposed
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
