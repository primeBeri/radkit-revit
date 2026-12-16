---
id: TASK-339
title: 'Log pane: batch the eviction once the Log is full'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-13T02:13:01Z'
updated_date: '2026-12-16T09:45:41Z'
labels:
  - post-v1
milestone: m-20
dependencies: []
priority: low
ordinal: 90360
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-213 (Pass 1 review), split from TASK-294 item 3. Once the Log is full, every landed entry costs an Add and a RemoveAt(0), and each Remove makes LogPane run RefreshLogFilterChoices() over all 500 entries (LogPane.cs, CQ-55). Batch the eviction (one Reset) or reconcile the filter choices incrementally on Remove. Needs the manual Log-pane smoke (output-window.md › Verification).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Once the Log is full, an eviction makes LogPane do no work over the buffered entries for its drop-downs: the decision is in LogFilterModel.EntriesToObserve, tested headless (red first)
- [x] #2 The drop-downs are unchanged: an evicted module stays offered and its selected filter is kept; an add still offers a new module; any other change reads every entry
- [x] #3 Log-pane smoke in Revit 2026: a flood past the cap with a filter selected, then Output→Log tab switches; Log and Output capture continue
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
1. LogFilterModel.EntriesToObserve(change, all): an Add's own entries, nothing for a Remove, all for any other change; headless tests red first (Standard). 2. LogPane.OnLogEntriesChanged reads it, so an eviction runs no reconcile (Standard). 3. Validation: standard verification on R25/R26/R27; the Log-pane smoke in Revit 2026 (output-window.md › Verification), with tab switches. 4. Inline self-review (two Standard tasks). 5. Learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Validation: R25/R26/R27 0 warnings, 2107 headless each (before the rebase onto #65); R26 2118 after it (floor 2118); format clean. Log-pane smoke in Revit 2026.5: all 11 checks pass (see the final summary). Review: inline self-review (two Standard tasks); no finding. Learning capture: nothing passes the admission test. Drafts: none.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Once the Log is full, an evicted entry no longer makes the Log pane recheck all 500 buffered entries for its Module and Command drop-downs. Every landed entry evicts the oldest, so that check ran once per entry.

## Change
`LogFilterModel.EntriesToObserve(change, all)` decides what a change of the Log asks the drop-downs to read:
- an Add: its own entries;
- a Remove: nothing. A removal adds no choice, and choices never shrink, so it can't invalidate a selection;
- anything else (Reset, Replace, Move): every entry.

`LogPane.OnLogEntriesChanged` reads it.

**Minor call:** I reconciled on Remove (by doing nothing) rather than batching the eviction into one Reset. A Reset would make the grid's collection view rebuild and lose its scroll position, which is more work than it saves.

## Tests
- `LogFilterModelTests` (TASK-339 section): an Add offers only its entries; an eviction asks for nothing (both red first); a theory over Reset, Replace and Move reads every entry.
- **A pane-level test was dropped.** It passed alone but failed beside the other Log tests. The test process shares one Log, and a pane built on another STA test thread holds a collection view that rejects changes from any other thread. The two-line pane change is covered by the Revit smoke below.

## Smoke (Revit 2026.5, this branch's Release R26 deploy, driven in-process through rvt-mcp)
- **Filter set:** with Log tab open, one entry from module A, then select A as the filter. It shows 1 row.
- **Flood:** 1,500 entries from module B, taking 3 ms. The Log stays at 500 and A is evicted.
- **Drop-downs after the flood:** A and B are both offered. A's filter is still selected and shows 0 rows; "All" shows 500.
- **Tab switches:** after Output→Log→Output→Log, a new entry reaches the grid and its module is offered.
- **Output capture:** a Core channel write lands in the Output history.
- **Shutdown:** Revit closed cleanly.
<!-- SECTION:FINAL_SUMMARY:END -->
