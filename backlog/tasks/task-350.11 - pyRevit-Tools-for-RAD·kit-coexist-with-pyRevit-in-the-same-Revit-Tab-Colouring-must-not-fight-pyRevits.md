---
id: TASK-350.11
title: >-
  pyRevit Tools for RAD·kit: coexist with pyRevit in the same Revit (Tab
  Colouring must not fight pyRevit's)
status: To Do
assignee: []
created_date: '2026-12-18T11:40:36Z'
updated_date: '2026-12-18T12:14:15Z'
labels:
  - pyrevit
  - should-v1
milestone: m-24
dependencies: []
parent_task_id: TASK-350
priority: medium
type: task
ordinal: 41748
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner notes, 2026-12-18: a user may run pyRevit and pyRevit Tools for RAD·kit in one Revit. Most commands coexist, but Tab Colouring would clash. pyRevit's tab colouring (develop f87a021, pyRevitLabs.PyRevit.Runtime EventHandling.cs StartGroupingDocumentTabs) restyles each AvalonDock TabItem on DockingManager.LayoutUpdated with a Style based on the tab's current style, saves the original style the first time it sees a tab and restores it on stop, and re-applies only when a tab's title + hash + IsSelected key changes; it has no check for another styler. Two stylers would each base on and restore the other's styles. Detection: assemblies pyRevitLoader and pyRevitLabs.PyRevit.Runtime.<RevitVersion> are loaded; AppDomain data 'PYREVITEnvVarsDict' (keys PYREVIT_VERSION, PYREVIT_TABCOLORIZER); the live state is the static PyRevitLabs.PyRevit.Runtime.DocumentTabEventUtils.IsUpdatingDocumentTabs (reflection); the saved setting is [core] colorize_docs in %APPDATA%\pyRevit\pyRevit_config.ini. Other overlaps to check: ribbon tabs (pyRevit tags its own 'pyrevit_tab'), the favourite-categories store (pyRevit's [favourite_categories] fscats, ours is settings.huml), and Shift-click behaviour. Repository: ../radkit-module-pyrevit-tools, local only.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 With pyRevit's tab colouring on, turning ours on (or starting with it saved on) does not restyle any tab: Output says pyRevit is colouring the tabs and how to switch it off there; this is said once per session, not per layout pass
- [ ] #2 If pyRevit's colouring starts while ours is on, ours stands down and puts Revit's styles back, with no restyle loop between the two (checked in Revit with both installed)
- [ ] #3 The detection reads pyRevit by name only (loaded assembly, AppDomain data, or its static by reflection), never references pyRevit, and fails open with one log line if pyRevit's members change
- [ ] #4 The other commands are smoked with pyRevit loaded on at least one year, and the gap analysis has a Coexistence section naming each overlap and what happens
- [ ] #5 The family's in-Revit Tab Colouring tests pass, or say plainly why not, while the deployed module has Tab Colouring saved on: today two of them fail then, because the deployed copy colours the tabs beside the test's copy (TASK-387, measured 2026-12-18)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
