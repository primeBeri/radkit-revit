---
id: TASK-406
title: 'pyRevit Tools: Pick refuses a graphical column schedule, as pyRevit'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-18T16:15:15Z'
updated_date: '2026-12-18T16:58:42Z'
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
- [x] #1 The four Pick commands refuse a graphical column schedule with the same Output line as a table view; headless test on the rule
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Self-approved (standing delegation). radkit-module-pyrevit-tools, branch feat/task-406-pick-column-schedule from feat/task-405-wipe-fidelity, local. Headless first: PickRules.CanPickIn(isTableView, viewType name) theory incl. ColumnSchedule; PickSession.CanPickIn delegates to it (ViewType names via nameof: compiler-checked, no RevitAPI load). Gap analysis line. Headless R25-R27, format; Revit 2026 smoke in a graphical column schedule.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Module commit 116c79b (branch feat/task-406-pick-column-schedule, local). Red first: CS0117 (PickRules.CanPickIn missing), then the 10-case theory green. Verification: headless 370/370 on R25, R26, R27 (the headless run proves nameof(ViewType.X) loads no RevitAPI); 0 warnings each; format clean. Revit 2026.5 smoke on a scratch copy of Snowdon Towers Structural: a graphical column schedule created with Revit's own command (PostableCommand.GraphicalColumnSchedule) is a plain View, not a TableView, so the old rule let a pick start; Pick from the ribbon now writes 'Open a plan, section, elevation, 3D view, drafting view or sheet to pick in.' No log warnings or errors; Revit closed, copy deleted. Learning capture: nothing to record.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The four Pick commands now refuse a graphical column schedule, as pyRevit's schedule context does, with the same Output line as a table view. A graphical column schedule is a plain View, not a TableView, so the old check let a rectangle pick start there. The rule moved into PickRules.CanPickIn, which is headless-tested, and names Revit's view types through nameof so the test process loads no Revit assembly. Verified: headless 370/370 on R25-R27, 0 warnings, format clean; Revit 2026 smoke in a newly created graphical column schedule. Module commit 116c79b, local only.
<!-- SECTION:FINAL_SUMMARY:END -->
