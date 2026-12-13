---
id: TASK-130
title: 'pyrevit-tools Wipe: bound constraint output and fix O(n·m) count'
status: Done
assignee:
  - '@claude'
created_date: '2026-11-08T20:35:00Z'
updated_date: '2026-12-05T16:31:40Z'
labels: []
milestone: m-20
dependencies: []
references:
  - ../radkit-module-pyrevit-tools/PyRevit.Modules.Tools.Project/Wipe
priority: low
type: chore
ordinal: 124000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
From the TASK-121 review (pre-existing). WipeAllConstraintsCommand writes one WriteElementLink per constraint, which is unbounded output on large models: summarise or cap it. WipeUnusedViewsCommand counts with deleted.Count(id => targetIds.Contains(id)) over a List, which is O(n·m): use a HashSet.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Constraint output is capped or summarised
- [x] #2 Unused-views count uses a HashSet
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for both Revit years (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Done with TASK-140 on the same branch: constraint output summarised (counts by outcome; element links only for skipped constraints, capped) and WipeUnusedViews counts with a HashSet.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Code in ../radkit-module-pyrevit-tools, local branch fix/task-130-140-wipe-constraints (commit b972ecc, based on chore/task-121-radkit-module-plumbing; that repo has no remote, so no PR — the user merges it locally). AC1: Wipe All Constraints no longer writes a link per constraint — one summary line; links only for skipped (still existing) constraints, capped at 25 (ConstraintWipePlan.MaxSkippedLinks, unit-tested). AC2: WipeUnusedViews counts removed views with a HashSet<ElementId>. Verified: family solution builds 0 warnings for R25 and R26; new headless suite 7/7 both years. Note: dotnet format reports pre-existing whitespace issues in WipeUnusedFilters/Views/ViewTemplates initialisers (not in changed code; that repo has no format gate yet — TASK-129).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Wipe All Constraints output is now a summary (plus at most 25 links to skipped constraints) instead of one link per constraint, and Wipe Unused Views counts with a HashSet. Done together with TASK-140 in the pyrevit-tools repo (local branch fix/task-130-140-wipe-constraints).
<!-- SECTION:FINAL_SUMMARY:END -->
