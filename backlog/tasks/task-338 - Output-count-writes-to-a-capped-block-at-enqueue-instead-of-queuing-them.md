---
id: TASK-338
title: 'Output: count writes to a capped block at enqueue instead of queuing them'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-13T02:13:01Z'
updated_date: '2026-12-16T09:27:11Z'
labels:
  - post-v1
milestone: m-20
dependencies: []
priority: low
ordinal: 90350
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-213 (Pass 1 review), split from TASK-294 item 2. Queued Output writes have no bound: once the open block is at EntryCap, later writes only bump TruncatedCount, so they could be counted at enqueue time instead of queued as closures. Needs a thread-safe read of the open block's cap state off the UI thread.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The count is exact: the closed block's TruncatedCount includes the counted writes; a write queued after a BeginCommand, EndCommand or Clear is never counted against the full block (theory over the four); a 4-worker real-dispatcher stress loses no count
- [x] #2 Once the UI thread has seen a command's block drop an entry, and while no change of where the next write lands is queued, a worker's Output write to it is counted at enqueue: a burst queues exactly one fold (headless test, red first). The blocked-UI-thread case is TASK-364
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
Task 1 (Complex, TDD; rules: output-window.md): OutputState publishes the open command block once it has dropped an entry (PublishFullBlock, UI thread, after each applied append) only while no open-block change is queued; BeginCommand, EndCommand and both Clears go through InvokeChangingTheOpenBlock, which withdraws it and counts the change until applied. A worker's AppendOutput then takes a small lock and, with a published block, counts the write; the first of a burst queues one FoldCountedDrops closure (FIFO, so it runs ahead of any later change) that adds the count with OutputCommandBlock.CountDropped. Ad hoc blocks roll over, so are never published. Seams: OutputState entryCap parameter, PendingWrites. Tests in OutputStateDispatchTests. Rule: one line in output-window.md (route open-block changes through InvokeChangingTheOpenBlock). Task 2: validation R25/R26/R27 + format. Review: Pass 1 by Radberi-ProductionReadiness (Complex, concurrency). Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Validation: R25/R26/R27 0 warnings; headless 2104 each before the rebase onto #64, then R26 2113 after it (floor 2113); format clean. Output tests ran three times green. No in-Revit tier: the change is in OutputState and OutputHistory, which are headless and STA-tested through their real WPF dispatcher; no Revit path. Pass 1 review: see the final summary. Drafts: TASK-364 (promoted: Mop-up, post-v1, low, ordinal 90355).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Once the UI thread has seen a command's Output block drop an entry, a worker's later writes to that block are counted when they are made, instead of each being queued as a closure that would only be counted when the UI thread ran it. A burst queues a single "fold" that adds its count to the block. A module that keeps writing far past the 5,000-entry cap while Revit's UI thread is busy (but pumping) no longer grows memory with writes that are never shown.

## How it stays exact
- **What counts against the block.** `OutputHistory.DroppingCommandBlock` is the block the next write would be dropped into: the open command block once it has dropped an entry, with no begun command waiting to open its own. Ad hoc blocks roll over rather than drop, so they never qualify. The UI thread publishes it after each applied append.
- **Changes withdraw it.** Every write that can change where the next write lands (BeginCommand, EndCommand, both Clears) goes through `InvokeChangingTheOpenBlock`. Under one lock it withdraws the published block and counts the change until it applies. Nothing is published while a change is queued.
- **Order.** A worker counts only under that lock, and the first count of a burst enqueues the fold inside it. The fold therefore always runs ahead of any later change, and the closed block's count, the copy text and `BlockTruncated` are unchanged.
- **Small cases.**
  - A counted write whose fold's post failed tries the post again, as a queued write would.
  - The counts saturate at `int.MaxValue`.
- **Limit (TASK-364).** While a command blocks the UI thread, no drain runs, so no block is published and workers' writes still queue. Writes outside a command (ad hoc blocks) always queue. Both are filed as TASK-364.

## Review
Pass 1 (Radberi-ProductionReadiness) found no Critical issue, 2 Important and 5 Minor; all fixed and confirmed on re-check.
- **I1:** narrowed the claim, and filed the blocked case as TASK-364.
- **I2:** added a test that pins the queued-change guard (red with the guard removed).
- **M1:** moved the predicate into `OutputHistory` and made it respect an armed start.
- **M2:** a failed post is retried.
- **M3:** saturation.
- **M4:** tighter tests, and a stress test that really races the fold.
- **M5:** the rule wording.

The re-check's N1 (a misplaced doc comment) and N2 (`Add` saturates too) are fixed. Pass 2 was skipped (minor call): the production change is 152 lines, half of them comments; the rest of the diff is tests.

## Tests
`OutputStateDispatchTests` (TASK-338 section) covers:
- a burst queues exactly one write and one post (red before);
- counted writes are in the closed block's count;
- a write queued after EndCommand, BeginCommand, ClearOwn or Clear is never counted;
- a block filled while its end is still queued is not counted against (the I2 test);
- a failed post is retried (red before);
- a real-dispatcher stress run with four workers and the UI thread racing loses no count.

`OutputHistoryTests` covers `DroppingCommandBlock` (an armed start, ad hoc blocks).
<!-- SECTION:FINAL_SUMMARY:END -->
