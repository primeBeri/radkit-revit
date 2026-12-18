---
id: TASK-404
title: >-
  pyRevit Tools: port pyRevit's Wipe Attached Constraints (constraints on the
  selected element)
status: To Do
assignee: []
created_date: '2026-12-18T16:12:07Z'
updated_date: '2026-12-18T16:15:31Z'
labels:
  - pyrevit
  - should-v1
milestone: m-24
dependencies: []
priority: low
ordinal: 41790
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-350.12. pyRevit's Wipe Attached Constraints (Wipe.pulldown/Wipe Attached Constraints.pushbutton/script.py:21-27, 53-67) deletes only the dimension constraints whose references include a selected element, listing each one, and alerts 'No attached_constraints found.' otherwise. Our WipeAllConstraintsCommand (ported before TASK-350) deletes every constraint in the model after a confirmation; gap-analysis.md wrongly listed it as pyRevit's command. Either port the selection-scoped command beside All Constraints, or record All Constraints as this port's own and pyRevit's as not ported (decide when planning).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Either pyRevit's selection-scoped Wipe Attached Constraints is ported beside All Constraints, or the gap analysis records it as not ported; the choice is recorded on the task
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
