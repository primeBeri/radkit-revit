---
id: TASK-134
title: 'Log pane: debounce the text filter so typing does not lag'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-05T15:01:00Z'
updated_date: '2026-12-06T13:12:37Z'
labels: []
milestone: m-20
dependencies: []
references:
  - src/RadKit.Revit.Core/UI/LogPane.cs
priority: low
ordinal: 128000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why (user smoke, 2026-12-05):** the Log pane filters as you type, which users like, but each keystroke stalls typing. `LogPane` wires `TextBox.TextChanged` straight to `PopulateLogPane()`, which calls `ICollectionView.Refresh()` on the whole view per character. The predicate itself is cheap (at most 500 entries, `OutputState.MaxLogEntries`, three `Contains` each), so the cost is most likely the DataGrid regenerating and re-measuring rows after every Refresh (column virtualisation is off, Message wraps); measure before assuming. A short debounce (about 300-400 ms after the last keystroke) keeps filter-as-you-type without per-key work. The Level/Module/Command combos are single discrete changes and can stay immediate.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Typing in the Log filter box no longer stalls on each keystroke with a full 500-entry buffer (DEBUG "Generate 1000" fills it)
- [x] #2 The filter applies automatically once typing pauses (debounce of roughly 300-400 ms), and immediately on Enter
- [x] #3 Combo-box filters still apply immediately; clearing the text box restores the full list
- [x] #4 Any debounce timer is stopped when the pane is detached/closed, so it never fires against a closed window
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for both Revit years (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. (TDD, StaFact) Core/UI/Debouncer: DispatcherTimer wrapper — Trigger() restarts the delay, Flush() runs a pending action now, Stop() cancels; headless tests pump the dispatcher.
2. LogPane: TextChanged -> _logTextFilter + debouncer.Trigger (350 ms); Enter -> Flush; combos stay immediate; Detach() stops the debouncer.
3. Standard verification both years; manual Revit smoke steps for the user (AC1 feel, AC2-4 behaviour). Same PR as TASK-135.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Debouncer (Core/UI, DispatcherTimer) with StaFact tests: burst -> one run after the quiet period; Enter/Flush runs now and cancels the timer; Stop cancels (called from Detach, AC4). LogPane: TextChanged -> Trigger (350 ms); KeyDown Enter -> Flush; combos unchanged (immediate). Not measured in Revit: the debounce removes the per-key Refresh whichever of predicate or row re-layout dominates. Standard verification both years 490/490.
BLOCKED ON USER for AC1 (typing feel) — Manual Revit smoke (user), Revit 2026 with a DEBUG build deployed: 1) Open the Output window > Log tab, click "Generate 1000 (debug)" to fill the 500-entry buffer. 2) Type quickly in Filter: no per-keystroke stall; the list filters ~0.35 s after you stop; Enter applies it at once; clearing the box restores the full list; Level/Module/Command combos filter immediately (TASK-134 AC1-3). 3) Hover each Log column header edge: resize cursor; drag to resize Time/Lvl/Module/Command; columns stop at a minimum width; Message keeps filling the rest; sort by clicking a header still shows the arrow (TASK-135 AC1-3). 4) Toggle Revit theme dark<->light and switch Output/Log tabs a few times: header colours, arrows and widths hold; log capture continues after tab switches (TASK-135 AC4, output-window.md regression). 5) Close the window while typing in Filter: no error (TASK-134 AC4). Then check AC1, drop Blocker, mark Done.

AC1 verified by the user on 2026-12-06: Log-pane manual smoke in a Debug build of Revit 2026 behaved as expected.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Log filter text box now debounces: the view refreshes ~350 ms after typing pauses, immediately on Enter; combo filters stay immediate; the timer is stopped in Detach so it never fires on a closed window. New Core/UI/Debouncer with headless StaFact tests. Outstanding: manual Revit smoke for typing feel (AC1).
<!-- SECTION:FINAL_SUMMARY:END -->
