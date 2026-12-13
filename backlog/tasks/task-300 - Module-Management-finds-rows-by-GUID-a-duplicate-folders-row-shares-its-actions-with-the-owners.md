---
id: TASK-300
title: >-
  Module Management finds rows by GUID: a duplicate folder's row shares its
  actions with the owner's
status: To Do
assignee: []
created_date: '2026-12-11T02:04:50Z'
updated_date: '2026-12-11T03:54:17Z'
labels:
  - post-v1
  - ui
milestone: m-20
dependencies: []
priority: low
ordinal: 90190
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-171 (review Pass 1). RefreshRow, Disable, Enable and UpdateOne in ModuleManagementDialog look records up by GUID. With a duplicate folder (TASK-179, same GUID) the two rows are ambiguous for those actions. Remove is already keyed by the row's folder (TASK-171). Harmless today, since those actions are non-destructive and greyed for the Error duplicate, but keying every action by the row's record would remove the ambiguity.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
TASK-105 Pass 1 found one more by-GUID lookup: ModuleManagementDialog.RefreshRow finds the row and record by GUID, so with duplicate folders it may refresh the wrong row (predates TASK-105).
<!-- SECTION:NOTES:END -->
