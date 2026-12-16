---
id: TASK-305
title: >-
  An added top-level separator is reported 'added at the end' though nothing is
  built
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-11T05:13:00Z'
updated_date: '2026-12-16T04:28:09Z'
labels:
  - bug
  - ribbon
  - post-v1
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 90210
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-192. RibbonSyncPlanner plans a Build for a top-level Separator added to a kept panel (RibbonSyncPlannerTests pins that an added marker is planned). RibbonBuilder.BuildButton skips separators in session, yet SyncModuleButtons reports the item ApproximatelyPlaced 'added at the end', so the Output notice claims a change that did not happen. Predates TASK-192 (the old SyncModuleButtons did the same). Fix: report a separator added after start-up as RestartRequired ('a separator appears after a restart'), or plan nothing for it; headless test on the planner/report.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A top-level separator added to a kept panel is planned as nothing and reported nowhere: RibbonBuilder never builds one, at start-up either (headless planner test)
- [ ] #2 A slideout marker added to a kept panel is reported RestartRequired ('a slideout was added', under 'Applies only after a Revit restart') and nothing is built (headless planner and notice tests)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Premise corrected: the task proposed 'a separator appears after a restart', but a top-level separator is never built (BuildButton skips it at start-up too), so the honest plan is nothing. The slideout marker had the same false 'added at the end' report; it does take effect at the next start (BuildPanel's AddSlideOut), so it gets a new ButtonSyncKind.AfterRestart (RestartRequired, report only). Task 1 (Standard, TDD): RibbonSyncPlanner.Added skips Separator, plans AfterRestart for Slideout; RibbonBuilder.ApplyButtonAction logs and reports AfterRestart; tests replace AnAddedMarker_IsBuilt_AsAnyNewButtonIs. Task 2: validation R25/R26/R27 + format; in-Revit tier on 2026 (RibbonBuilder changed). Review: inline self-review against ribbon.md. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Also (TASK-192 review): a Slideout declared in session builds nothing, yet buttons added after it are reported 'added into the panel's slideout' though no slideout exists; and RibbonSyncPlannerTests.cs's comment on an added Separator says it adds one at the panel end, which BuildButton does not.
<!-- SECTION:NOTES:END -->
