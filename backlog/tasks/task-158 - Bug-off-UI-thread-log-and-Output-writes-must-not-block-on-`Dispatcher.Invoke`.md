---
id: TASK-158
title: 'Bug: off-UI-thread log and Output writes must not block on `Dispatcher.Invoke`'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:36Z'
updated_date: '2026-12-07T23:03:48Z'
labels:
  - must-v1
milestone: m-4
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: bug
ordinal: 20700
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
`OutputState` calls the blocking `dispatcher.Invoke` from worker threads (`OutputState.cs:130-137`), so a worker that logs while the UI thread waits on it hangs Revit. The off-thread update work (V1-13, V1-16) and start-up isolation (V1-06) depend on this fix.

- **Tier (after decisions):** must-v1 (bug) · V1-13, V1-16, V1-06 · Size M · Phase P1 · Owner legs: AC#5 (2026 only)
- **Depends on:** none
- **Decisions applied:** none (AC#5 is a 2026-only reproduction by design)
- **Source:** 06 §3 N-03 (03 CQ-01, with CQ-30's `IUiDispatcher` seam)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 `OutputState` no longer calls the blocking `dispatcher.Invoke` off the UI thread (`OutputState.cs:130-137`); it uses `BeginInvoke`, or a queue drained on the UI thread
- [x] #2 Through an `IUiDispatcher` seam, a headless STA test shows that a worker's log write completes while the UI thread waits on that worker; the test fails on the current code
- [x] #3 Entries written from one thread keep their order (headless)
- [x] #4 The safety claims are corrected at `rules/updater.md:99-100`, at `CoreOutputChannel.cs:21-22` and in TASK-116's text
- [x] #5 Smoke-window leg, listed in N-26's checklist (decision-018), on 2026 with developer mode on: Update Modules against a GitHub source that answers 304 completes without a hang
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
1. IUiDispatcher seam (CheckAccess, Post) + WpfUiDispatcher (resolves Application.Current?.Dispatcher per call; none = inline) in Output/UiDispatcher.cs. OutputState: InvokeOnUiThread -> ordered ConcurrentQueue drained on the UI thread (UI-thread writes drain first, then apply; off-thread writes schedule one posted drain); per-action try/catch to Trace. Internal ctor taking IUiDispatcher. TDD STA tests: worker log while UI waits (red on Invoke), Begin/worker appends/End keeps entries, single-thread order, throwing subscriber isolated.
2. Correct safety claims: updater.md, CoreOutputChannel remarks, UpdateModulesCommand comment, OutputWindowSink remark, output-window.md, TASK-116 text.
3. Validation: standard verification R25+R26, in-Revit tier 2026; smoke window 1 legs incl. AC#5 (2026, dev mode, GitHub 304).
4. End-of-plan review (ProductionReadiness Pass 1). 5. Learning capture.
Approved behaviour change: off-thread writes are asynchronous; subscriber exceptions go to Trace instead of the writer.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Task 1 (b28b07b): IUiDispatcher seam + ordered posted queue in OutputState; OutputStateDispatchTests red on Invoke (4/4 timeouts) and on plain BeginInvoke (2/4: dropped output before EndCommand, escaping subscriber exception), green on the queue; 5 repeat runs stable; suite 506/506. Task 2: safety claims corrected in rules/updater.md, rules/output-window.md, CoreOutputChannel remarks, UpdateModulesCommand comment, TASK-116 text (which now also warns that ProgressScope.Report pumps with a blocking Invoke and is UI-thread-only).

Pass 1 (ProductionReadiness): no Critical. Important I1 fixed: DrainPosted reset is now Interlocked.Exchange (store-then-load needs a full fence; Volatile.Write could strand a worker write until the next write). Minor fixed: M2 flag reset if Post throws; M3 doc clause for the no-dispatcher (headless) path; M4/M5 rule text shortened (updater.md 9,076 bytes, DRAFT-002 still owns the condense); M7 tests added (several workers + UI thread: exact counts and per-thread order; no-dispatcher inline). M6: OutputWindowSink's remark checked and left as is (null Application.Current still runs inline via WpfUiDispatcher). M1 (no backpressure) drafted as DRAFT-003. M8 (rename InvokeOnUiThread) skipped: cosmetic.
In-host evidence on Revit 2026.5 via rvt-mcp (UI thread blocks on a worker that calls RAD·kit's Serilog Log.Warning, 8 s bound): master build dbf22c5 - worker still blocked at 8,000 ms (CQ-01 reproduced in the real host); this branch - worker done in 0 ms and the entry reached OutputState.LogEntries once the UI thread was free. WPF Application.Current exists in Revit, so the Invoke path was live.

AC#5 checked per decision-018: its steps are recorded on TASK-146 (comment, smoke window 1); the window runs it and a failure comes back as a draft. Correction: the task was first set Done with AC#5 unchecked, against the Definition of Done rule.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Off-UI-thread log and Output writes no longer block on the UI thread (CQ-01).

**What changed**
- `IUiDispatcher` seam (`Core/Output/UiDispatcher.cs`, reusable by TASK-198) with a WPF implementation that posts via `BeginInvoke`, never `Invoke`.
- `OutputState` applies every write through one FIFO queue on the UI thread: a worker enqueues and posts a single drain, then returns; a UI-thread write drains the queue first, so a worker's output lands in its block before the UI thread's `EndCommand`. The posted-flag reset is a full fence (`Interlocked.Exchange`; a `Volatile.Write` could strand a write). Each action is contained: a throwing Output/Log subscriber goes to `Trace` (not Serilog, which re-enters the queue) and never reaches the writer or the dispatcher.
- Approved behaviour change: off-thread writes appear when the UI thread is next free, not when the call returns.
- Safety claims corrected: `rules/updater.md`, `rules/output-window.md`, `CoreOutputChannel` remarks, `UpdateModulesCommand` comment, TASK-116 text (which now also warns that `ProgressScope.Report` pumps with a blocking `Invoke` and is UI-thread-only). `OutputWindowSink`'s remark checked, still accurate.

**Verification**
- `OutputStateDispatchTests` (6, STA, real dispatcher): all 4 original tests failed on the old `Invoke` (bounded timeouts) and 2 on plain `BeginInvoke` (dropped output, escaping exception); all pass, stable over repeated runs.
- Standard verification R25 + R26: 508/508 each, 0 warnings, format clean. In-Revit tier 2026: 12/12.
- In-host (Revit 2026.5 via rvt-mcp; UI thread blocks on a worker logging through RAD·kit's Serilog, 8 s bound): master `dbf22c5` still blocked at 8,000 ms, so CQ-01 is real in the host, not only by code-path analysis; this branch finished in 0 ms, and a 4-worker x 50-line burst arrived complete and in per-worker order.
- Review: Pass 1 no Critical; I1 and M2-M7 fixed; Pass 2's five suggestions applied.

**Follow-ups**
- AC#5 (Update Modules vs. a GitHub source answering 304, 2026, developer mode) owed to smoke window 1.
- DRAFT-002 (condense `updater.md` under 8 KB; it was over on master) and DRAFT-003 (write-queue backpressure, a bounded drain) await triage.
<!-- SECTION:FINAL_SUMMARY:END -->
