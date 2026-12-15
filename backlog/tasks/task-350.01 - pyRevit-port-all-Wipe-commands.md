---
id: TASK-350.01
title: 'pyRevit port: all Wipe commands'
status: To Do
assignee: []
created_date: '2026-12-15T12:07:59Z'
updated_date: '2026-12-15T12:20:31Z'
labels:
  - pyrevit
  - must-v1
milestone: m-24
dependencies: []
parent_task_id: TASK-350
priority: medium
type: feature
ordinal: 41710
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Part of the bundled pyRevit subset. Project › Wipe holds scripts that delete classes of unused or unwanted elements, behind selectors. Four are already ported (Unused View Templates, Unused Filters, Unused Views, All Constraints); this task ports the rest of the group.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Every command in pyRevit's Project › Wipe group exists in the module, with pyRevit's behaviour, confirmations and undo as one transaction
- [ ] #2 Each command's pure part (what it would delete) has a headless test; an in-Revit test or smoke covers the deletion on every year
- [ ] #3 The gap analysis lists each command and any gap it exposed
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
