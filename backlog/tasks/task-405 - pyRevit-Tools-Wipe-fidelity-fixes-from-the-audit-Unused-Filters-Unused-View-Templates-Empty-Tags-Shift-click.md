---
id: TASK-405
title: >-
  pyRevit Tools: Wipe fidelity fixes from the audit (Unused Filters, Unused View
  Templates, Empty Tags Shift-click)
status: To Do
assignee: []
created_date: '2026-12-18T16:12:08Z'
updated_date: '2026-12-18T16:15:32Z'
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
- [ ] #1 Unused Filters deletes each filter on its own and reports a refused one without undoing the rest
- [ ] #2 Unused View Templates never offers a template whose name contains 'master', in any case, as pyRevit
- [ ] #3 Empty Tags' Shift-click asks before using the views selected in the Project Browser, and shows the list on No, as pyRevit
- [ ] #4 Headless tests first for each; gap-analysis.md updated
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
