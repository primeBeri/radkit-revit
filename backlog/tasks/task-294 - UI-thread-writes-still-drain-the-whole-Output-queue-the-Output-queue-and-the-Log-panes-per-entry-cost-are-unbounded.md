---
id: TASK-294
title: >-
  UI-thread writes still drain the whole Output queue; the Output queue and the
  Log pane's per-entry cost are unbounded
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T21:07:57Z'
updated_date: '2026-12-13T02:13:25Z'
labels:
  - should-v1
milestone: m-3
dependencies: []
priority: low
ordinal: 33900
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-213 (Pass 1 review: I1 and two out-of-scope notes).
1. A write made on the UI thread runs Drain() until the queue is momentarily empty (TASK-158's ordering rule, AC#3 of TASK-213). While a worker floods AppendOutput, any UI-thread write, including any Serilog event raised on the UI thread, drains for as long as the worker runs. Ordering needs only the writes queued before the caller's own: drain until it has run, then post the rest behind input.
2. Queued Output writes have no bound: once the open block is at EntryCap, later writes only bump TruncatedCount, so they could be counted at enqueue time instead of queued as closures.
3. Once the Log is full, every landed entry costs an Add and a RemoveAt(0), and each Remove makes LogPane run RefreshLogFilterChoices() over all 500 entries (LogPane.cs, CQ-55). Batch the eviction (one Reset) or reconcile incrementally on Remove.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A UI-thread write applies the queue only through its own write (everything queued before it lands first); writes queued after it are left to a drain behind input, also on AppendLog's claimed-flush path (headless)
- [x] #2 Items 2 (count capped-block writes at enqueue) and 3 (batch the Log's eviction) are split into their own tasks
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A UI-thread write (a command's EndCommand, a Serilog event raised on the UI thread) no longer drains the Output queue until it is momentarily empty, which held it for as long as a worker kept writing. DrainThrough queues the caller's write behind a flag, drains in order until that write has run (so every earlier write still lands first: TASK-158's ordering), and stops; the writes queued after it go to a drain behind input. A worker writing during that drain posts its own drain as on an idle queue; DrainThrough posts one itself only when the queue is non-empty and no drain is posted (the race where a worker has queued but not yet claimed the flag). AppendLog's claimed-flush branch, which ran Drain() then FlushLog(), now drains through the flush the same way. Tests: OutputStateDispatchTests gains two, both seen failing on the old drain-until-empty (a worker's later writes were applied inside the UI-thread call); the existing ordering tests still pass. Items 2 and 3 of the description are split out as TASK-338 and TASK-339 (Mop-up, post-v1, low: optimisations with no reported symptom). output-window.md's write-path rule is reworded. Headless 1882, format clean, CI's matrix.
<!-- SECTION:FINAL_SUMMARY:END -->
