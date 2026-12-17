---
id: TASK-375
title: >-
  Move the Pattern B windows to Pattern A? WPF-UI's dictionary no longer crashes
  their plain controls
status: To Do
assignee: []
created_date: '2026-12-16T16:06:48Z'
updated_date: '2026-12-17T00:45:46Z'
labels:
  - ui
  - post-v1
milestone: m-21
dependencies: []
priority: low
ordinal: 90190
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-299 (2026-12-16). Pattern B (wpf.md) existed because a window-scope WPF-UI ControlsDictionary crashed plain ComboBox/TextBox/DataGrid controls on first measure in Revit. TASK-299 showed the cause was the missing DefaultIconFontSize, seeded since TASK-298: those controls now lay out under a window-scope merge on 2025, 2026 and 2027. The Pattern B windows (Output/Log, the IRadKitUiService dialogs, Update Modules, Select from list) could therefore take ApplyWpfUiControls and drop the per-button merges and some code-only templates in wpf-templates.md. WPF-UI would restyle their combos, text boxes and grids, so this is a look-and-feel decision for the owner. A spike would capture one dialog both ways in both themes. Wpf.Ui.Controls.DataGrid's own templates were not tested and stay excluded.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Owner decision (2026-12-17, working through the decision tasks together): run the spike first. Capture one Pattern B dialog both ways (as is, and with ApplyWpfUiControls) in both themes on Revit 2026, for the owner to judge before any change lands.

Spike run 2026-12-17 (Revit 2026.5, by rvt-mcp script; Revit.ini untouched: Core's theme dictionaries swapped in place and restored). Select from list (groups, filter, multi-select) and Ask for text, each rendered as today (Pattern B) and converted: the code-only TextBox/ComboBox/CheckBox templates cleared, then ApplyWpfUiControls at window scope. No crash, no layout error on either theme. Differences: rounded ComboBox with a chevron; TextBox with an accent underline; Fluent 20 px check boxes, which make each list row about 38 px instead of 22, so a conversion needs a compact row style. Captures for the owner: artifacts/task-375/sheet-list.png and sheet-ask.png (main checkout, git-ignored), MANUAL-CHECKS item 1. Waiting for the owner's A / B / mixed.
<!-- SECTION:NOTES:END -->
