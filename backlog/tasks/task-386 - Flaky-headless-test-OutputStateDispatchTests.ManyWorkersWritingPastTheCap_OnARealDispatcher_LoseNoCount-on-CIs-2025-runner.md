---
id: TASK-386
title: >-
  Flaky headless test:
  OutputStateDispatchTests.ManyWorkersWritingPastTheCap_OnARealDispatcher_LoseNoCount
  on CI's 2025 runner
status: To Do
assignee: []
created_date: '2026-12-17T20:02:13Z'
updated_date: '2026-12-17T22:47:44Z'
labels:
  - bug
  - should-v1
milestone: m-19
dependencies: []
priority: medium
type: bug
ordinal: 41960
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-384, from CI history: master run 49960284584 at 2d355d0 (2026-12-17 02:33Z, before TASK-375) failed only this test, on the Build + headless tests (Revit 2025) job, after 2.0 s; it was not rerun, and later master runs passed. It drives a real dispatcher with many workers past the cap, so it likely has a wall-clock wait that a slow hosted runner can exceed. Read the test, find the timing assumption, and make it deterministic.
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
Triage (Claude, 2026-12-17): Bug Fixes, should-v1, medium, for the same reason as TASK-385.
<!-- SECTION:NOTES:END -->
