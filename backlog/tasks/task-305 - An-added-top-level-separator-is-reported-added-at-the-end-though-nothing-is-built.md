---
id: TASK-305
title: >-
  An added top-level separator is reported 'added at the end' though nothing is
  built
status: To Do
assignee: []
created_date: '2026-12-11T05:13:00Z'
updated_date: '2026-12-16T00:08:23Z'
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
Also (TASK-192 review): a Slideout declared in session builds nothing, yet buttons added after it are reported 'added into the panel's slideout' though no slideout exists; and RibbonSyncPlannerTests.cs's comment on an added Separator says it adds one at the panel end, which BuildButton does not.
<!-- SECTION:NOTES:END -->
