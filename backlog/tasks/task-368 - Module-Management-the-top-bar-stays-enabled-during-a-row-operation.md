---
id: TASK-368
title: 'Module Management: the top bar stays enabled during a row operation'
status: To Do
assignee: []
created_date: '2026-12-16T11:54:37Z'
updated_date: '2026-12-16T12:02:53Z'
labels:
  - ui
  - post-v1
milestone: m-20
dependencies: []
priority: low
type: enhancement
ordinal: 94430
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-366 (Pass 1, out of scope, pre-existing). RunOperation disables only the rows' action panels, never the top bar, so Add, Reload all and Update all stay clickable while a row operation runs (and while a TaskDialog owned by Revit's main window is up). The handlers' _operationInProgress guards stop real harm; the bar should still look unavailable.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
