---
id: TASK-350.05
title: 'pyRevit port: Tab Colouring'
status: To Do
assignee: []
created_date: '2026-12-15T12:08:07Z'
updated_date: '2026-12-16T11:21:38Z'
labels:
  - pyrevit
  - must-v1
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
Part of the bundled pyRevit subset: Toggles › Tab Colouring, which colours Revit's document tabs one colour per open document. The spike (TASK-350.04, docs/planning/2026-12-16-tab-colouring-spike.md) proved the mechanism from a module ALC on 2025, 2026 and 2027: find the tabs from the main window's WPF root by type name (no UIFramework or AvalonDock reference), give each a Style based on its own, restore the originals on unload; the ALC is collected.

Settings (decision-033, accepted 2026-12-16, option B): the module stores its options with GetSettings<T>/SaveSettings<T> and offers its own 'Tab Colouring Settings…' command beside the toggle. Nothing goes into RAD·kit's own settings.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The toggle colours view tabs by document as pyRevit's does, with its options set where the spike decided
- [ ] #2 Turning it off, disabling or unloading the module restores Revit's tabs, and the module still unloads
- [ ] #3 Smoke on every year, both themes
- [ ] #4 Each open document's tabs get one colour, assigned in tab order and freed when the document closes; tabs are matched by native document identity (getMFCDoc), never by title
- [ ] #5 A missing non-public Revit member (getMFCDoc, a UIFramework or AvalonDock type) logs once and turns colouring off, never throwing on a layout pass
- [ ] #6 A layout pass whose tab set is unchanged does no restyling work
- [ ] #7 The on or off state persists across restarts in the module's settings and is said in the command's tooltip and in the Output window on each press (no toggle button type: TASK-359)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
