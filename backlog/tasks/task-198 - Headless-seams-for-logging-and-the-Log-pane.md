---
id: TASK-198
title: Headless seams for logging and the Log pane
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:52Z'
updated_date: '2026-12-11T10:33:11Z'
labels:
  - should-v1
milestone: m-3
dependencies:
  - TASK-158
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: chore
ordinal: 33400
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-36: the Log pane's filter, `OutputWindowSink` and `SerilogLogger` have no headless tests, so log correctness rests on manual checks. decision-011 keeps diagnostics Should-v1 in m-3.

- **Tier (after decisions):** should-v1 · V1-36 · Size M · Phase P2 · Owner legs: none
- **Depends on:** N-03 (it reuses N-03's `IUiDispatcher` seam)
- **Decisions applied:** decision-011 (stays in m-3)
- **Source:** 06 §3 N-51 (03 CQ-30)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A `LogFilterModel` is extracted from `LogPane`, with headless tests for the filter semantics
- [x] #2 `OutputWindowSink` and `SerilogLogger` get headless tests over constructed LogEvents, covering property mapping, level gating and the ring
- [x] #3 N-03's `IUiDispatcher` seam is reused, not duplicated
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
## Design
- **`Output/LogFilterModel`, WPF-free.** It holds the four filter values (level, text, module, command) and owns:
  - `Passes(LogEntry)`;
  - the level choice index → level map;
  - the module and command choices: distinct ignoring case, in first-seen order, never shrinking (as today);
  - the selection to restore for a filter value: "All" when it is empty or no longer offered.

  `LogPane` keeps the controls and asks the model. Its behaviour is unchanged.
- **`OutputWindowSink` gets an `OutputState` seam** (internal ctor). The parameterless ctor writes to `OutputState.Instance`, as now.
- **Tests build an `OutputState` over N-03's `IUiDispatcher`**, with an inline UI thread: no new seam (AC#3).
- **`SerilogLogger`** is driven through its existing `ILogger` seam into a capturing sink, and through `OutputWindowSink`.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Plan self-approved under the owner's standing delegation (2026-12-11).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The log path now has headless tests. The Log pane's filter is a WPF-free model with its own tests, and `OutputWindowSink` and `SerilogLogger` are tested over constructed Serilog events (V1-36).

## Changes
- **`Output/LogFilterModel` (new, WPF-free)**, extracted from `LogPane`. It holds:
  - the level threshold, and the level choices with their index map;
  - the text match across message, module and command, ignoring case;
  - whole, case-insensitive matches for module and command;
  - the module and command choices: distinct, first-seen, never shrinking;
  - the selection to restore, or "All" when a filter is no longer offered.

  `LogPane` keeps the controls and reads the model. Its own filter, `PassesLogFilter`, and its combo refresh, `RefreshComboFromEntries`, are gone. Behaviour is unchanged.
- **`OutputWindowSink`** gains an internal `OutputState` constructor. The parameterless one still writes to `OutputState.Instance`.
- **Tests (39 new):**
  - `LogFilterModelTests` (19): every filter, the choices, and the selection restore.
  - `LogPathTests` (20), sink: ModuleId and CommandName mapping, with fallbacks for absent, non-string and empty values; each level; the exception line; the ring keeping the newest 500; no throw into the logging call.
  - `LogPathTests`, logger: `SerilogLogger`'s gate for each of its 9 methods at each module level; the chain a module's logger, then LogContext's CommandName, then the sink, then the Log row.
- **AC#3:** the tests build `OutputState` over N-03's `IUiDispatcher` (inline and failing UI threads); no new seam.

## Verification
- **Standard on 2025, 2026 and 2027:** 0 warnings, format clean; headless 1674/1674 on 2025 and 2026, and 1673/1674 on 2027. The one failure was `UpdateCatalogueTests.CheckAsync_AtTheBound_TheAbandonedListingsTokenIsAlreadyCancelled`, a race in that test unrelated to this change (the source may not have run when the test reads its token). It passed 15/15 on its own, and is filed as TASK-316.
- **In-Revit:** 55/55 on each year.
- **Revit smoke on every year** (scripted: the Output window's Log tab driven by UI Automation): all 5 checks PASS on 2025, 2026 and 2027: the Log tab shows rows; a text filter with no match empties the grid; "Core startup complete" narrows it to that one row; clearing the filter brings every row back; no Log pane warnings or errors in the log.
- **Tests that can fail:** `LogFilterModelTests` were seen red first. `LogPathTests` characterise existing code, so three planted faults were used instead: a wrong fallback module, a dropped exception line, and a wrong level gate on `Info`. Each one failed the tests meant to catch it.

## Review
- **Inline self-review** (three Standard tasks) against `output-window.md`, `wpf.md` and `testing.md`:
  - `History` stays lazy;
  - `LogPane`'s constructor order is unchanged;
  - the model names no WPF type;
  - no Revit type is reachable from the new tests.
- **Learning capture:** nothing to record.
## Draft triage
- **The catalogue test race → TASK-316** (m-19, should-v1, low, beside the other flake, TASK-266). It is a test fix, not a product bug.
<!-- SECTION:FINAL_SUMMARY:END -->
