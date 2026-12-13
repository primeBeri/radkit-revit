---
id: TASK-294
title: >-
  UI-thread writes still drain the whole Output queue; the Output queue and the
  Log pane's per-entry cost are unbounded
status: To Do
assignee: []
created_date: '2026-12-10T21:07:57Z'
updated_date: '2026-12-10T21:08:23Z'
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

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
