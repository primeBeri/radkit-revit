---
id: TASK-406
title: 'pyRevit Tools: Pick refuses a graphical column schedule, as pyRevit'
status: To Do
assignee: []
created_date: '2026-12-18T16:15:15Z'
updated_date: '2026-12-18T16:15:32Z'
labels:
  - pyrevit
  - should-v1
milestone: m-24
dependencies: []
priority: low
ordinal: 41800
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-350.12 (pyRevit develop f0e5556). pyRevit disables the four Pick commands in schedules through its active-schedule context, which covers Schedule, PanelSchedule and ColumnSchedule (dev/pyRevitLabs.PyRevit.Runtime/ScriptCommands.cs:482-489). Our PickSession.cs:23-24 refuses only TableView, the browsers and Internal views, so a graphical column schedule lets a rectangle pick run. Refuse ViewType.ColumnSchedule too, with the same Output line; headless test on the rule.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The four Pick commands refuse a graphical column schedule with the same Output line as a table view; headless test on the rule
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
