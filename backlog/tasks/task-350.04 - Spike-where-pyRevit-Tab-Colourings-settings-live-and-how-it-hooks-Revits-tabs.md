---
id: TASK-350.04
title: >-
  Spike: where pyRevit Tab Colouring's settings live, and how it hooks Revit's
  tabs
status: To Do
assignee: []
created_date: '2026-12-15T12:08:05Z'
updated_date: '2026-12-15T12:20:32Z'
labels:
  - pyrevit
  - must-v1
milestone: m-24
dependencies: []
parent_task_id: TASK-350
priority: medium
type: spike
ordinal: 41740
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Part of the bundled pyRevit subset.

Toggles › Tab Colouring colours Revit's view tabs by document. Its options live in pyRevit's central Settings window. The owner chose it to force a decision on where a module's settings live:
- per command;
- per module family, through the SDK's module settings;
- in a central RAD·kit settings window, which is post-v1 today (m-5).

It also hooks Revit's own tab UI, which bears on unloading a module (ALC pinning: loader.md, wpf.md).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A decision (backlog decision) on where module and command settings live for v1, with the options weighed: per command, the SDK's module settings, a central RAD·kit settings window
- [ ] #2 A proof that the colouring can hook Revit's view tabs on every year and be undone when the module unloads, without pinning its ALC
- [ ] #3 The implementation task's ACs are updated from the findings
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
