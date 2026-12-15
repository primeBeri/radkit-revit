---
id: TASK-350.05
title: 'pyRevit port: Tab Colouring'
status: To Do
assignee: []
created_date: '2026-12-15T12:08:07Z'
updated_date: '2026-12-15T12:08:24Z'
labels:
  - should-v1
  - pyrevit
milestone: m-24
dependencies:
  - TASK-350.04
parent_task_id: TASK-350
priority: medium
type: feature
ordinal: 41750
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Part of the bundled pyRevit subset: the Toggles › Tab Colouring tool, built to the settings decision and hooking approach the spike before it records.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The toggle colours view tabs by document as pyRevit's does, with its options set where the spike decided
- [ ] #2 Turning it off, disabling or unloading the module restores Revit's tabs, and the module still unloads
- [ ] #3 Smoke on every year, both themes
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
