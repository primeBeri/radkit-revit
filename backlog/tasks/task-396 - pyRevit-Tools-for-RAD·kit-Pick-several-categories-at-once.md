---
id: TASK-396
title: 'pyRevit Tools for RAD·kit: Pick several categories at once'
status: To Do
assignee: []
created_date: '2026-12-18T11:41:06Z'
labels:
  - pyrevit
  - post-v1
milestone: m-21
dependencies: []
priority: low
type: enhancement
ordinal: 95430
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner notes, 2026-12-18; placed in 1.1 (Ideas) at the owner's choice. Pick should be able to filter the rectangle to several categories at once. pyRevit's Pick takes one category per click (forms.CommandSwitchWindow over the favourites; Selection.panel/Pick.splitpushbutton/Pick.pushbutton/script.py). Module: ../radkit-module-pyrevit-tools, PickCommand and PickRules.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Pick's list lets the user choose several favourite categories, and the rectangle selects elements of any chosen category; choosing one works as today
- [ ] #2 PickRules has headless tests for the multi-category filter; the gap analysis records it as a RAD·kit addition
- [ ] #3 Revit smoke on every year with two categories
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
