---
id: TASK-385
title: >-
  Flaky headless test:
  SelectFromListWindowTests.TheFilter_WaitsForTheTypingToPause_ThenApplies on
  CI's 2025 runner
status: Done
assignee:
  - '@claude'
created_date: '2026-12-17T20:02:13Z'
updated_date: '2026-12-17T23:05:46Z'
labels:
  - bug
  - should-v1
milestone: m-19
dependencies: []
priority: medium
type: bug
ordinal: 41950
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-384 (PR #110, CI run 50143340616, job Build + headless tests (Revit 2025)). Assert at SelectFromListWindowTests.cs:112 'debounced: nothing yet' expected 2000 visible rows and found 325: the filter had already applied. The test types, calls Idle() once, and asserts the 150 ms debounce (SelectFromListWindow.FilterDelay) has not fired; one dispatcher pump that lays out 2,000 rows can outlast 150 ms on a slow hosted runner (the test took 7.6 s), more so since TASK-375's WPF-UI row templates. Passes locally on R25/R26/R27. Fix in the test: stop the clock rather than race it (e.g. an injectable delay or time source for the Debouncer, or assert the pending state before any pump), not a longer delay in the product.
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
1. Assert the debounce before any dispatcher pump: right after box.Text = ..., the model is unchanged (TextChanged only triggers the Debouncer). Drop the assertion after one Idle(), which raced the 150 ms FilterDelay on a slow runner.
2. Show the new assertion still catches the regression: make TextChanged apply the filter at once, see the test go red, revert.
3. Fast loop (tools/run-tests.ps1), then CI's matrix on the PR.
4. Inline self-review against testing.md; learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (Claude, 2026-12-17): Bug Fixes, should-v1, medium. A flaky test fails a PR's CI for reasons unrelated to the PR, and merges wait on green CI.

The test asserts the debounce before any dispatcher pump. TextChanged only triggers the Debouncer, so the model must be unchanged straight after box.Text = ... The old check ran after one Idle(); laying out 2,000 rows in that pump can outlast the 150 ms FilterDelay, so the timer fired first (CI's 2025 runner: 325 rows already filtered).
- Guard kept: with TextChanged mutated to Flush() (filter at once), the test fails with Expected 2000, Actual 325. Reverted.
- Real code: 10/10 runs pass; fast loop 2309/2309; format clean.
- No product change.

Merged as PR #112 (a792329): CI 8/8 on d895c12.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Fixes the flaky SelectFromListWindowTests.TheFilter_WaitsForTheTypingToPause_ThenApplies. Its 'nothing yet' assertion ran after one dispatcher pump, and on a slow runner that pump can outlast the 150 ms filter delay. It now runs straight after the text is set, before any pump: TextChanged only starts the debounce timer, so the model must still show every row. The test still guards the debounce: with the filter applied at once, it fails (2000 expected, 325 found). 10/10 local runs; fast loop 2309/2309. No product change.
<!-- SECTION:FINAL_SUMMARY:END -->
