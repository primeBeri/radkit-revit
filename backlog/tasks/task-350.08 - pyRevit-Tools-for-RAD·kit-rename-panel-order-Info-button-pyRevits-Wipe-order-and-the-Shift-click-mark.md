---
id: TASK-350.08
title: >-
  pyRevit Tools for RAD·kit: rename, panel order, Info button, pyRevit's Wipe
  order and the Shift-click mark
status: To Do
assignee: []
created_date: '2026-12-18T11:40:00Z'
updated_date: '2026-12-18T11:40:36Z'
labels:
  - pyrevit
  - ui
  - should-v1
milestone: m-24
dependencies: []
parent_task_id: TASK-350
priority: medium
type: enhancement
ordinal: 41742
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner notes, 2026-12-18. The module's panel should say what it is: the tools ported from pyRevit, not pyRevit's Python runtime. pyRevit marks a command that has a Shift-click behaviour by appending ' ●' (U+25CF) to its button text (pyRevitLoader UIManagerConstants.ConfigScriptTitlePostfix; typed by hand in bundle.yaml for tools that read config_mode, e.g. 'Remove Empty Tags ●', 'Tab Coloring ●', 'Pick Elements by Parameter Value ●'); RAD·kit users coming from pyRevit look for the same mark. pyRevit's Wipe pulldown order (Wipe.pulldown/bundle.yaml layout, develop f87a021): Deep Purge, Wipe Model Components, Wipe Attached Constraints, Wipe Selected Families, Wipe Site Designer Line Styles, Wipe Unpurgable Viewport Types, Wipe Data Schema, Wipe Collab Cache, Wipe SubCategories, Wipe Unused Filters, Wipe Unused View Templates, Wipe Empty Elevation Tags, Wipe Empty Tags, Wipe Arrowheads Types, Wipe All Project Parameters, Wipe AVF, Wipe External Services. RAD·kit's Unused Views is not in pyRevit's Wipe. Info text, owner's draft: 'Ported subset of useful tools from pyRevit to demonstrate RAD·kit's capabilities and how they relate to pyRevit. pyRevit is a fantastic RAD tool for Revit and a main part of the inspiration for RAD·kit. Please support the product and team' (with a link to pyRevit). Repository: ../radkit-module-pyrevit-tools, local commits only, never pushed. The Settings button is TASK-350's Settings-window subtask; this task places it.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The module and its panel are named 'pyRevit Tools for RAD·kit' (module.huml name, panel name, README, gap analysis, RAD·kit docs and TASK-350's AC#1); the module id radberi.pyrevit-ports.tools is unchanged
- [ ] #2 The panel reads, left to right: Settings, Spy, Tab Colouring, Pick, Wipe, Info
- [ ] #3 Wipe's items are in pyRevit's order, with RAD·kit-only items placed and named in the gap analysis
- [ ] #4 Every command with a Shift-click behaviour shows ' ●' after its button text, as pyRevit does, and no other does (a headless manifest test pins the list)
- [ ] #5 Info, at the far right, shows the explainer, the module and Core versions, and links to pyRevit and its support page
- [ ] #6 Revit smoke on every year: the panel builds in the new order, and the Info dialog opens
- [ ] #7 docs/conventions/command-authoring.md › Modifier keys recommends the same ' ●' mark for any module command with a Shift-click
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
