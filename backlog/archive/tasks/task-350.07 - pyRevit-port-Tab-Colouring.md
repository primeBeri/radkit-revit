---
id: TASK-350.07
title: 'pyRevit port: Tab Colouring'
status: To Do
assignee: []
created_date: '2026-12-16T02:06:21Z'
labels:
  - pyrevit
  - must-v1
milestone: m-24
dependencies:
  - TASK-350.04
parent_task_id: TASK-350
priority: medium
ordinal: 41745
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Part of the bundled pyRevit subset: Toggles › Tab Colouring, which colours Revit's document tabs one colour per open document. The spike (TASK-350.04, docs/planning/2026-12-16-tab-colouring-spike.md) proved the mechanism from a module ALC on 2025, 2026 and 2027: find the tabs from the main window's WPF root by type name, restyle each with a Style based on its own, restore on unload, ALC collected. Its settings follow decision-033 once the owner settles it.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A toggle command switches colouring on and off; the state persists across restarts (module settings) and is said in its tooltip and in the Output window on each press
- [ ] #2 Each open document's tabs get one colour, assigned in tab order and freed when the document closes; tabs are matched by native document identity, never by title
- [ ] #3 pyRevit's options (styles for project and family tabs, the ordered colours, colours by title regex, sorting) are settable where decision-033 says
- [ ] #4 Unload, reload and disable restore Revit's own tab styles and leave the ALC collectible, on every year (in-Revit test or smoke leg)
- [ ] #5 A missing non-public Revit member (getMFCDoc, a UIFramework or AvalonDock type) logs once and turns colouring off, never throwing on a layout pass
- [ ] #6 The gap analysis lists the command and its gaps
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
