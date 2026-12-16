---
id: TASK-369
title: 'Add from zip file: the turned-off notice can stack when clicked repeatedly'
status: To Do
assignee: []
created_date: '2026-12-16T11:54:38Z'
updated_date: '2026-12-16T12:02:53Z'
labels:
  - bug
  - ui
  - post-v1
milestone: m-20
dependencies: []
priority: low
type: bug
ordinal: 94440
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-366 (Pass 1, out of scope, pre-existing). ModuleManagementDialog.InstallFromFile shows the machine-policy 'turned off' TaskDialog before _operationInProgress is set, so repeated clicks can stack copies of that dialog.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
