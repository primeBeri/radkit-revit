---
id: TASK-193
title: SelectFromList at scale
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:43Z'
updated_date: '2026-12-13T02:34:45Z'
labels:
  - should-v1
milestone: m-13
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: enhancement
ordinal: 34000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-25: `SelectFromList` gives each row its own Locate-button resource dictionary and neither virtualises nor debounces, which is slow on large lists such as 2,000 sheets (03 CQ-31).

- **Tier (after decisions):** should-v1 · V1-25 · Size M · Phase P2-P3 · Owner legs: AC#1's measurement
- **Depends on:** none
- **Decisions applied:** none
- **Source:** 06 §3 N-53 (03 CQ-31)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Opening and filtering with 2,000 sheets is measured in Revit before and after; target (06 proposal): the list opens in 1 s or less, and the filter settles within 300 ms of the last keystroke
- [x] #2 Row Locate buttons share one `Wpf.Ui` dictionary instance
- [x] #3 The rows use a virtualising ItemsControl
- [x] #4 The filter is debounced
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
1. Baseline in Revit: 2,000 synthesised sheet rows with element ids, SelectFromListWindow constructed and shown reflectively via rvt-mcp; time open-to-idle and the filter. 2. TDD: Row notifies Checked/IsSelected; SelectionListModel.VisibleRows(); window tests (realise only rows in view, one shared WPF-UI dictionary, debounced filter, bulk button applies a pending filter, model->checkbox binding). 3. RowList: virtualising ItemsControl building code rows per realised item; shared dictionary via DialogChrome.Button(controls:); 150 ms DispatcherTimer debounce. 4. Re-measure on 2025/2026/2027. 5. ui-service.md rows line rewritten; history entry.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Minor call (owner leg AC#1 run by me): the measurement uses 2,000 synthesised sheet-like rows with element ids in a scratch sample model, constructing and showing SelectFromListWindow reflectively via rvt-mcp. That times the window itself; SelectSheets' collector time is separate and unchanged. Before (2026.5): construct 16,408 ms, open 21,447 ms; each keystroke re-filtered (21-47 ms). After: open 222 ms (2026.5), 260 ms (2025.5), 251 ms (2027.3); the filter settles 144 / 116 / 130 ms after the last key; 17 Locate buttons realised, 1 dictionary; Locate paints like Cancel on every year (Dark #0FFFFFFF, Light #B3FFFFFF). Headless 1899/0 on the rebased head; R25/R26/R27 build 0 warnings; format clean.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
SelectFromList opens 2,000 rows in about a quarter of a second, down from 21 s.

- The rows are a virtualising ItemsControl (RowList): each row is the same hand-rolled CheckBox/Border row, built in code only as it comes into view and bound to SelectionListModel.Row, which now notifies Checked and IsSelected. Check all, shift-click ranges and single selection write the model; the rows in view follow.
- Every row's Locate button shares one WPF-UI controls dictionary (DialogChrome.Button gains an optional controls argument; DialogChrome.NewControlsDictionary). Parsing one per row was most of the 21 s.
- The filter applies 150 ms after the typing pauses; a bulk button pressed inside that window applies it first, so it acts on the filter as typed.
- Single-select rows are now Transparent rather than null-backed, so the whole row takes the click, not only its text.

Measured in Revit with 2,000 rows: open 21,447 ms -> 222 / 260 / 251 ms (2026 / 2025 / 2027); the filter settles 116-144 ms after the last key (targets 1 s and 300 ms).

Tests: SelectFromListWindowTests (5, STA: only rows in view realise, one shared dictionary, debounced filter, check-all after typing, model-to-checkbox binding) and two SelectionListModelTests. ui-service.md's rows line is rewritten; history in .claude/history/rules/wpf.md.
<!-- SECTION:FINAL_SUMMARY:END -->
