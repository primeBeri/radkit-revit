---
id: TASK-299
title: >-
  Revisit wpf.md Pattern B: was the plain ComboBox/TextBox crash the missing
  WPF-UI icon size?
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T01:25:34Z'
updated_date: '2026-12-16T16:07:07Z'
labels:
  - post-v1
  - ui
milestone: m-21
dependencies: []
ordinal: 90180
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-298. Pattern B (wpf.md) keeps WPF-UI's controls dictionary off any ancestor of a plain ComboBox/TextBox/DataGrid because their WPF-UI templates threw XamlParseException on first measure in Revit. TASK-298 found WPF-UI icons crash in Revit without DefaultIconFontSize at app scope; in a diagnostic Revit 2026, once it was seeded, a ComboBox and a TextBox under the dictionary laid out. If Pattern B's crash had the same cause, Pattern B could be simplified. Check: a window with the dictionary at window scope and a plain ComboBox/TextBox/DataGrid, opened and tab-switched in Revit, on every year.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Whether Pattern B's crash was the missing icon size is settled by an in-Revit test on every year and a counterfactual
- [x] #2 wpf.md states the true reason, with the history entry and every copy swept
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
Task 1 (Standard): an in-Revit test lays out plain ComboBox/TextBox/DataGrid under a window-scope ControlsDictionary on a tab switch, on every year; a one-off counterfactual probe without the icon size. Task 2: rewrite wpf.md Pattern B's reason, the history entry, a decision-record note, the DialogChrome comment; an Ideas task for moving the windows. Review: inline. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
In-Revit: the new test passes on R25, R26 and R27 (76/76 each). Counterfactual on R26 (a probe test, removed afterwards): the layout threw XamlParseException from SymbolIcon's constructor, inner FontSize '' invalid. Rule, history, decision record and DialogChrome comment are updated; wpf-templates.md's Wpf.Ui.Controls.DataGrid rule is left alone (untested). Follow-up: TASK-375 (Ideas). Learning capture: done, as the rule rewrite and history entry (replace, don't annotate).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Pattern B's crash was the missing WPF-UI icon size. Pattern B is now a look choice, not a crash rule.

## The question
Pattern B (`wpf.md`) keeps WPF-UI's ControlsDictionary off any ancestor of a plain `ComboBox`, `TextBox` or `DataGrid`. The reason given was that their WPF-UI templates threw `XamlParseException` on first measure (a tab switch) in Revit. TASK-298 later found that WPF-UI icons throw in Revit when `DefaultIconFontSize` is missing at app scope. Was Pattern B's crash the same thing?

## What was measured, in Revit
- **New in-Revit test** `WpfUiIntegrationTests.PlainComboBoxTextBoxAndDataGrid_UnderWpfUiControls_LayOutOnATabSwitch`: a window with the dictionary at window scope (`ApplyWpfUiControls`, which seeds the size), and the three controls laid out on tab switches and a drop-down. It passes on 2025, 2026 and 2027 (76/76 each).
- **Counterfactual, a one-off probe on 2026, not committed**: the same window with the key removed and the dictionary merged by hand. It threw at the ComboBox and TextBox tab with `XamlParseException` from `Wpf.Ui.Controls.SymbolIcon`'s constructor, inner `ArgumentException: '' is not a valid value for property 'FontSize'`. That is TASK-298's signature.

## Change
- `wpf.md`'s Pattern A/B section gives the true reason: Pattern B is kept because WPF-UI would restyle the plain controls, and moving a window is the owner's call.
- The history entry is in `.claude/history/rules/wpf.md`.
- A dated update note is added to `docs/decisions/2026-06-18-wpf-spike-ac-records.md`.
- `DialogChrome`'s comment no longer says a Pattern B window "can't" take the dictionary.
- Unchanged: `wpf-templates.md`'s rule on `Wpf.Ui.Controls.DataGrid`, whose own templates were not tested.

## Follow-ups
- TASK-375 (Ideas, post-v1): move the Pattern B windows to Pattern A? A look-and-feel decision for the owner.
- TASK-364: deferral recorded (a comment on the task).
<!-- SECTION:FINAL_SUMMARY:END -->
