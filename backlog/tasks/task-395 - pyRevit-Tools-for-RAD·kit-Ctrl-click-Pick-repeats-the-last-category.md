---
id: TASK-395
title: 'pyRevit Tools for RAD·kit: Ctrl-click Pick repeats the last category'
status: To Do
assignee: []
created_date: '2026-12-18T11:41:04Z'
labels:
  - pyrevit
  - post-v1
milestone: m-21
dependencies: []
priority: low
type: enhancement
ordinal: 95420
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner notes, 2026-12-18; placed in 1.1 (Ideas) at the owner's choice. Ctrl-click Pick should repeat the last pick's category without showing the list. pyRevit has no equivalent: its Ctrl-click turns on debug logging (pyRevitLabs.PyRevit.Runtime ScriptCommands.cs, DebugMode), and nothing in Selection › Pick remembers the last category. RAD·kit's SDK reports Control in CommandModifierKeys (IRevitCommandContext.ModifierKeys). Module: ../radkit-module-pyrevit-tools, PickCommand.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Ctrl-click Pick goes straight to the rectangle pick with the last category picked (saved in the module's settings, so it survives a restart); with none saved, it shows the list as a plain click does
- [ ] #2 The tooltip and the gap analysis say so, as a RAD·kit addition; the button keeps its ' ●' mark
- [ ] #3 Headless test of the choice; Revit smoke of a Ctrl-click on every year
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
