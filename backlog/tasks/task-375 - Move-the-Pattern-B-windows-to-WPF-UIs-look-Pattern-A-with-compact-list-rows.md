---
id: TASK-375
title: >-
  Move the Pattern B windows to WPF-UI's look (Pattern A), with compact list
  rows
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-16T16:06:48Z'
updated_date: '2026-12-17T10:53:46Z'
labels:
  - ui
  - should-v1
milestone: m-20
dependencies: []
priority: low
ordinal: 41920
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-299 (2026-12-16). Pattern B (wpf.md) existed because a window-scope WPF-UI ControlsDictionary crashed plain ComboBox/TextBox/DataGrid controls on first measure in Revit. TASK-299 showed the cause was the missing DefaultIconFontSize, seeded since TASK-298: those controls now lay out under a window-scope merge on 2025, 2026 and 2027. The Pattern B windows (Output/Log, the IRadKitUiService dialogs, Update Modules, Select from list) could therefore take ApplyWpfUiControls and drop the per-button merges and some code-only templates in wpf-templates.md. WPF-UI would restyle their combos, text boxes and grids, so this is a look-and-feel decision for the owner. A spike would capture one dialog both ways in both themes. Wpf.Ui.Controls.DataGrid's own templates were not tested and stay excluded.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Every Core window takes WPF-UI's controls dictionary at window scope (Output/Log, Alert, Ask, Choose, Progress, Select from list, Update Modules, Available modules); no Core button merges a dictionary of its own
- [ ] #2 Select from list and Update Modules check boxes are compact: a 16 px box, and a multi-select row no taller than today's 22 px
- [ ] #3 Read-only views keep their own look: the selection list's row labels, the Output pane's rich text and the Log grid take no WPF-UI style
- [ ] #4 Our themed scrollbars still win in every converted window (DialogScrollBarTests)
- [ ] #5 Each converted window captured in Revit, dark and light, for the owner's confirmation; smoke on 2025, 2026 and 2027
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Owner decision 2026-12-17: A, WPF-UI with compact rows (the third column of artifacts/task-375/sheet-list.png); build it for 1.0 (re-placed should-v1, m-20, ordinal 41920).
1. WPF-only WpfUiControls.Apply(window) (ThemeManager holds Revit-typed statics, so headless tests cannot load it); ThemeManager.ApplyWpfUiControls delegates.
2. Each Core window calls it first; DialogChrome.Button/MakeToolbarButton stop merging a dictionary per element; drop NewControlsDictionary and the shared row/toggle dictionaries (TASK-193's cost goes away entirely).
3. DialogChrome.TextBox and ApplyComboBoxTheme stop setting the code-only templates (WPF-UI's apply); brushes stay, as in the approved capture. ThemeScrollBars stays (window keys beat merged ones).
4. Compact check boxes: CheckBoxWidth/Height 16 and CheckBoxIconSize 11 at list scope; MinHeight/MinWidth/Padding 0 locally on each box (a local value beats the template's MinWidth 30 trigger).
5. Opt-outs by an explicit empty Style: selection row labels, the Output RichTextBox, the Log DataGrid (and its column-header presenter).
6. Rules: wpf.md, wpf-templates.md, ui-service.md rewritten for one pattern.
Tests first (headless StaFact): a source convention that every Core Window applies the dictionary; per-dialog window-scope merge and no per-button merge; row height <= 22 under WPF-UI; label/RichTextBox/DataGrid opt-outs. Then R25/R26/R27, Pass 1 review, Revit captures and smoke.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Owner decision (2026-12-17, working through the decision tasks together): run the spike first. Capture one Pattern B dialog both ways (as is, and with ApplyWpfUiControls) in both themes on Revit 2026, for the owner to judge before any change lands.

Spike run 2026-12-17 (Revit 2026.5, by rvt-mcp script; Revit.ini untouched: Core's theme dictionaries swapped in place and restored). Select from list (groups, filter, multi-select) and Ask for text, each rendered as today (Pattern B) and converted: the code-only TextBox/ComboBox/CheckBox templates cleared, then ApplyWpfUiControls at window scope. No crash, no layout error on either theme. Differences: rounded ComboBox with a chevron; TextBox with an accent underline; Fluent 20 px check boxes, which make each list row about 38 px instead of 22, so a conversion needs a compact row style. Captures for the owner: artifacts/task-375/sheet-list.png and sheet-ask.png (main checkout, git-ignored), MANUAL-CHECKS item 1. Waiting for the owner's A / B / mixed.

Implemented in eb4386d. Plan step 1 changed: ThemeManager.ApplyWpfUiControls was removed, not made to delegate; Module Management and the in-Revit tests call WpfUiControls.Apply. Pass 1 review (2026-12-17): one Important finding, fixed. WPF-UI's ScrollViewer lays its bar over the content, so in Select from list and Choose, which keep the opaque ThemeScrollBars bar, a row's Locate button and a command link's right 10 px sat under the bar once the list scrolled. Their ScrollViewers now keep WPF's own template (KeepOwnLook), pinned by AScrollingDialogsContent_EndsWhereItsScrollbarBegins, which failed first (content to 407 px, bar from 397). Minor: the Log pane joined the WPF-UI template test; the integration test was renamed; wpf.md now names window scope only and the Aero2 fallback when a merge fails. Left for Revit: Output caption buttons and pin, the progress bar at 18 px, the AskForNumber slider, WPF-UI tooltips, and WPF-UI's overlaid scrollbars in Output/Log.
<!-- SECTION:NOTES:END -->
