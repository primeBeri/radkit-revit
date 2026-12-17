---
id: TASK-385
title: >-
  Flaky headless test:
  SelectFromListWindowTests.TheFilter_WaitsForTheTypingToPause_ThenApplies on
  CI's 2025 runner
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
ordinal: 41950
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-384 (PR #110, CI run 50143340616, job Build + headless tests (Revit 2025)). Assert at SelectFromListWindowTests.cs:112 'debounced: nothing yet' expected 2000 visible rows and found 325: the filter had already applied. The test types, calls Idle() once, and asserts the 150 ms debounce (SelectFromListWindow.FilterDelay) has not fired; one dispatcher pump that lays out 2,000 rows can outlast 150 ms on a slow hosted runner (the test took 7.6 s), more so since TASK-375's WPF-UI row templates. Passes locally on R25/R26/R27. Fix in the test: stop the clock rather than race it (e.g. an injectable delay or time source for the Debouncer, or assert the pending state before any pump), not a longer delay in the product.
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
Triage (Claude, 2026-12-17): Bug Fixes, should-v1, medium. A flaky test fails a PR's CI for reasons unrelated to the PR, and merges wait on green CI.
<!-- SECTION:NOTES:END -->
