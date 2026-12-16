---
id: TASK-306
title: A panel Revit refused at start-up is retried, and reported, on every sync
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T05:32:07Z'
updated_date: '2026-12-16T08:48:45Z'
labels:
  - ribbon
  - post-v1
milestone: m-20
dependencies: []
priority: low
ordinal: 90220
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-192 (review minor 2). A panel skipped at start-up (tab or panel limit) is absent from ModuleRibbonState.Materialised, so every later sync plans Build for it: each developer reload logs CreateRibbonTab at Error and adds a RestartRequired notice, though a restart does not cure a limit. The skip note's text also differs from the start-up note's (the '(other add-ins' tabs…)' suffix), so the module row gets a second note. Fix: remember refused panels per record (or skip when the record already carries that panel's note) and share one reason text.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A panel Revit refused for its tab or panel limit is not planned again by later syncs: no CreateRibbonTab error, no RestartRequired notice (RibbonSyncPlanner refused set, headless test)
- [x] #2 The plan's own limit skip and Revit's refusal note one text, so the module row has one note per panel (PanelPlan reason helpers, headless test)
- [x] #3 Conflicts and generic refusals still retry; in-Revit ribbon suite green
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
Task 1 (Standard, TDD): PanelPlan.TabLimitReason/PanelLimitReason carry the other-add-ins suffix (callers no longer append it; CorePanelPlacement too) and IsLimitReason(tab, reason) names a lasting refusal. ModuleRibbonState gains Refused/Refuse (keyed by directory, so it survives reloads like the notes); RibbonBuilder.NoteSkippedPanel records a limit skip there; RibbonSyncPlanner.Plan takes refused and plans no Build for one. Tests: RibbonSyncPlannerTests and PanelPlanTests (red first). Docs: ribbon.md bullet (budget-neutral rewrite), rc-checklist RC step text + reload expectation. Task 2: validation R25/R26/R27 + format + docs; in-Revit R26. Review: inline against ribbon.md. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Validation: R25/R26/R27 0 warnings; headless 2093 each (floor raised from 2091); format clean; strict docs build clean; in-Revit R26 70/70 (ribbon tests included). Smoke: the reload expectation was added to RC step 4 (UIA leg) and runs at the next smoke window. That needs a 25-tab probe and fills the session's tabs, which the unit-level planner test covers; minor call. Inline review against ribbon.md: the decision is in the planner, the executor only records. No drafts.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A panel Revit refused at start-up for its tab or panel limit is now left alone by later syncs. Before, every developer reload or update tried it again: each attempt logged `CreateRibbonTab` at Error and showed a "restart Revit" notice, though a restart doesn't lift a limit, and it added a second, differently worded note to the module's row.

## What changed
- **One reason text.** `PanelPlan.TabLimitReason` and `PanelLimitReason` now carry the "other add-ins … count against it" clause themselves. Before, three callers appended it and RAD·kit's own plan didn't. The plan's skip and Revit's refusal now note the same text, so the row gets one note per panel.
- **A limit refusal is remembered.**
  - `PanelPlan.IsLimitReason` recognises a limit refusal. `RibbonBuilder.NoteSkippedPanel`, which every skip passes through, records one in the new `ModuleRibbonState.Refused`.
  - That state is keyed by the module's folder, so it survives reloads, as the notes do.
  - `RibbonSyncPlanner.Plan` takes the refused set and plans no Build for those panels.
  - Conflicts, foreign panels and other refusals are still retried, because a rename or a restart can cure them.
- **Docs.**
  - `ribbon.md`'s baseline bullet is rewritten at about the same size.
  - RC step 4 now has the shared text and a reload expectation (no new Error, no restart notice, no second line).

## Tests
- `RibbonSyncPlannerTests.APanelRefusedForARevitLimit_IsNotPlanned_AtALaterSync`.
- `PanelPlanTests.ALimitReason_IsOneText_WhereverTheRefusalIsFound_AndIsTheOnlyLastingOne`.

Both were red before the change.
<!-- SECTION:FINAL_SUMMARY:END -->
