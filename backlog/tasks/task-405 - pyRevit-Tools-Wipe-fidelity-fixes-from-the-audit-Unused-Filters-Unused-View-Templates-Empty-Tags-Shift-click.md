---
id: TASK-405
title: >-
  pyRevit Tools: Wipe fidelity fixes from the audit (Unused Filters, Unused View
  Templates, Empty Tags Shift-click)
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-18T16:12:08Z'
updated_date: '2026-12-18T16:55:00Z'
labels:
  - pyrevit
  - should-v1
milestone: m-24
dependencies: []
priority: low
ordinal: 41795
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-350.12 (pyRevit develop f0e5556). (1) Wipe Unused Filters: pyRevit deletes each filter in its own try and carries on (script.py:70-78); ours deletes all in one call (WipeUnusedFiltersCommand.cs:112-127), so one refused filter rolls back every deletion. (2) Wipe Unused View Templates: pyRevit never offers a template whose name contains 'master', any case (script.py:25), protecting office master templates; ours offers them (WipeUnusedViewTemplatesCommand.cs:41-43), undocumented. (3) Wipe Empty Tags Shift-click: pyRevit's select_views(use_selection=True) asks 'You currently have N views selected. Do you want to proceed with currently selected item(s)?' and shows the list on No (pyrevitlib forms/selection.py:386-394, forms/checks.py:179-204); ours uses the selection without asking (WipeEmptyTagsCommand.cs:76-77). Match pyRevit in each, test first; record any kept difference in gap-analysis.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Unused Filters deletes each filter on its own and reports a refused one without undoing the rest
- [x] #2 Unused View Templates never offers a template whose name contains 'master', in any case, as pyRevit
- [ ] #3 Empty Tags' Shift-click asks before using the views selected in the Project Browser, and shows the list on No, as pyRevit
- [x] #4 Headless tests first for each; gap-analysis.md updated
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Self-approved (standing delegation). radkit-module-pyrevit-tools, branch feat/task-405-wipe-fidelity from feat/task-404-attached-constraints, local. Headless first (WipeBatch6PlanTests): UnusedFiltersWipePlan.Split/Summary, UnusedViewTemplatesWipePlan.IsOffered, EmptyTagsWipePlan.UseSelectedViewsQuestion. Commands: Unused Filters pre-checks CanDeleteElement then deletes each in its own try inside one transaction, naming and linking any kept; Unused View Templates filters 'master' (any case, substring, as pyRevit); Empty Tags' Shift-click with selected views asks pyRevit's question (Yes/No), No shows the list. Gap analysis. Headless R25-R27, format; Revit 2026 smoke for filters and templates; the Shift-click needs real input, so it goes to MANUAL-CHECKS.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Module commit 17f2fd1 (branch feat/task-405-wipe-fidelity, local). Red first: WipeBatch6PlanTests failed to compile (CS0103/CS0117), then 8 green. Verification: headless 360/360 on R25, R26, R27; 0 warnings each; format clean. Revit 2026.5 smoke on a scratch Snowdon Towers copy: added an unused template 'Master Check' via rvt-mcp; Wipe > Unused View Templates offered '(20 unused)' of the 21, not it (UIA). Wipe > Unused Filters, both rows ticked, Delete Filters: 'Deleted 2 parameter filter(s) (2 total elements deleted).', both read back gone. No log warnings or errors; Revit closed, copy deleted. A refused filter could not be provoked in the sample (both unused filters were deletable); the split and summary are tested headless. AC#3 (the Shift-click question) is implemented and its text tested, but a Shift-click needs real input: MANUAL-CHECKS item 5. Learning capture: nothing to record.
<!-- SECTION:NOTES:END -->
