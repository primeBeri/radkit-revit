---
id: TASK-213
title: 'OutputState write queue: backpressure and a bounded drain'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T22:56:52Z'
updated_date: '2026-12-10T21:12:06Z'
labels:
  - should-v1
milestone: m-3
dependencies: []
priority: medium
type: enhancement
ordinal: 33100
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-158 (Pass 1, M1). The posted write queue is unbounded and one posted Drain runs until the queue is empty. A module that logs per element from Parallel.ForEach in developer mode (Verbose) can outpace the UI thread (each Log entry is an Add plus RemoveAt(0) on a bound ObservableCollection, and LogPane reconciles per entry, CQ-55): memory grows without bound and the drain holds Revit's UI thread past the end of the burst. The old blocking Invoke also starved input but throttled producers. Options: a posted drain dequeues at most a snapshot count or a time budget then re-posts; coalesce Log appends beyond MaxLogEntries (500) since older ones are evicted at once. UI-thread writes must still drain fully (ordering).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A posted drain applies at most a bounded batch (count or time budget) and re-posts itself, so the UI thread is released between batches
- [x] #2 Log appends beyond MaxLogEntries are coalesced so evicted entries are never materialised in the bound collection
- [x] #3 Writes made on the UI thread still drain fully and in order (OutputStateDispatchTests extended)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Self-approved (standing delegation); full plan in the session scratchpad (plan213.md).
1. TDD in OutputStateDispatchTests with a fake IUiDispatcher: a posted drain applies at most 256 writes or 15 ms, then re-posts itself at Background priority (below input); the drain-posted flag is held for the whole drain and cleared at its end with a full fence, so writes made meanwhile post nothing; a failed re-post inside a posted drain is traced, not thrown. UI-thread writes still drain fully, in order.
2. Log appends go through their own pending queue, capped at MaxLogEntries (the oldest pending entry is dropped, since it would be evicted on arrival), flushed by one queued action: evicted entries are never materialised.
3. Standard verification; Pass 1 review (Complex); output-window.md line + history.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Verification: standard verification green on R25/R26/R27 at 9777d65 (1400 tests each, 0 warnings, format clean); an earlier run had one unidentified R27 failure (six re-runs and the final run green; the script now names failing tests). Review: Pass 1 found 1 Critical (the Log flush itself was unbounded), 3 Important, 6 Minor; all fixed except I1, placed as TASK-294 with two out-of-scope notes; re-check PASS (residuals R1/R2 are shutdown-only, accepted). Pass 2: items 2, 3, 5, 6 applied; 1 (flag helpers), 4 and 7 skipped as cosmetic churn on a just-re-checked fence protocol. No in-Revit tier needed: Background priority already drives the Log pane's auto-scroll in Revit's main loop. Smoke-window leg added to TASK-146.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Output and Log writes from worker threads can no longer hold Revit's UI thread. A posted drain applies at most 256 writes or 15 ms, then re-posts itself at Background priority, below input and rendering; the first post from an idle queue stays at Normal so output still appears at once. The drain-posted flag is held for the whole batch and cleared with a full fence before the queue is re-checked, so a worker writing mid-drain joins the batch instead of posting its own drain. Log entries wait in their own queue trimmed to the Log's 500-entry cap and are flushed at most a cap at a time, so an entry that would be evicted on arrival never reaches the bound collection (2,000 writes: 500 Adds, no Removes; were 2,000 and 1,500). UI-thread writes still drain everything first, in order. EnsureVisibleForOutput keeps one pending post; a failed post or re-post never strands writes or throws from a drain; the inline fallback at shutdown drains in a loop instead of recursing. Review: Pass 1 (1 Critical, 3 Important, 6 Minor) fixed; I1 and two out-of-scope notes are TASK-294; re-check PASS; Pass 2 partly applied. Standard verification green on every year; the worker-flood responsiveness leg is in TASK-146.
<!-- SECTION:FINAL_SUMMARY:END -->
