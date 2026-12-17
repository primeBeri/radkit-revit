---
id: TASK-386
title: >-
  Flaky headless test:
  OutputStateDispatchTests.ManyWorkersWritingPastTheCap_OnARealDispatcher_LoseNoCount
  on CI's 2025 runner
status: Done
assignee:
  - '@claude'
created_date: '2026-12-17T20:02:13Z'
updated_date: '2026-12-17T23:11:39Z'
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
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
CI's failure (run 49960284584) is the worker loop's wall-clock check: 'a worker's output writes blocked on the UI thread' after 2.0 s (OutputStateDispatchTests.cs:568). 20,000 worker writes against a UI thread that keeps writing can take longer than 2 s on a 2-vCPU runner with nothing blocked.
1. Replace the wall-clock budget with a stall check. The loop never pumps the dispatcher, so a worker that blocks on the UI thread makes no progress. Fail only when the workers' write count stops advancing for 10 s.
2. Red/green on the flake: slow the workers past 2 s on purpose; the old check fails and the new one passes. Remove the slowdown.
3. The guard still works: with a blocking write path (the CQ-01 shape) the stall check fails. Revert.
4. Fast loop, then CI's matrix; inline review against testing.md; learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (Claude, 2026-12-17): Bug Fixes, should-v1, medium, for the same reason as TASK-385.

CI's failure was the worker loop's 2 s wall-clock check (OutputStateDispatchTests.cs:568, 'a worker's output writes blocked on the UI thread' at 2.0 s), not a block.
- Reproduced: workers slowed past 2 s on purpose failed the old check at 2.07 s.
- Fix: the loop fails only when the workers' write count stops advancing for 10 s (WorkerStallTimeout). The loop never pumps, so a blocked worker makes no progress, while a slow one does.
- With the slowdown, the new check passes (3.2 s).
- With WpfUiDispatcher.Post mutated to a blocking Invoke, it fails at 10 s ('no worker write landed for 10 s (15000 of 20000 done)'). Reverted.
- 10/10 runs; fast loop 2309/2309; format clean.
- Learning capture: one line in .claude/rules/testing.md (never test a property with a total-time budget), with the story in .claude/history/rules/testing.md.

Merged as PR #113 (f738c6d): CI 8/8 on 1581885.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Fixes the flaky OutputStateDispatchTests.ManyWorkersWritingPastTheCap_OnARealDispatcher_LoseNoCount. Its deadlock check was a 2 s budget for 20,000 worker writes, which CI's 2025 runner exceeded with nothing blocked. The check is now on progress: it fails only when no worker write lands for 10 s, which is what a write blocked on the never-pumped UI thread does. Reproduced red with slowed workers, which the new check passes. The new check still fails on a blocking post (stalled at 15000 of 20000). 10/10 local runs; fast loop 2309/2309. testing.md gains one line: never test a property with a total-time budget (TASK-385 and TASK-386). No product change.
<!-- SECTION:FINAL_SUMMARY:END -->
