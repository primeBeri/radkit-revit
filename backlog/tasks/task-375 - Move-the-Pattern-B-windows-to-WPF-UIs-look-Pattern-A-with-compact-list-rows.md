---
id: TASK-375
title: >-
  Move the Pattern B windows to WPF-UI's look (Pattern A), with compact list
  rows
status: Done
assignee:
  - '@claude'
created_date: '2026-12-16T16:06:48Z'
updated_date: '2026-12-17T19:48:34Z'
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
- [x] #1 Every Core window takes WPF-UI's controls dictionary at window scope (Output/Log, Alert, Ask, Choose, Progress, Select from list, Update Modules, Available modules); no Core button merges a dictionary of its own
- [x] #2 Select from list and Update Modules check boxes are compact: a 16 px box, and a multi-select row no taller than today's 22 px
- [x] #3 Read-only views keep their own look: the selection list's row labels, the Output pane's rich text and the Log grid take no WPF-UI style
- [x] #4 Our themed scrollbars still win in every converted window (DialogScrollBarTests)
- [x] #5 Each converted window captured in Revit, dark and light, for the owner's confirmation; smoke on 2025, 2026 and 2027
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

Pass 2 (2026-12-17): of three test-only suggestions, two applied (one Hosted() helper; LogPaneUiTests' filter-bar test dropped as covered by the theory's Log case); the shared BasedOn walk was skipped (two uses). Revit 2026.5 captures (dark and light, every converted window): Locate buttons clear of the scrollbar in a 60-row list; rows 22 px, 26 px with Locate; Output caption buttons and pin unchanged; progress bar keeps 18 px. One regression found there and fixed (864cc8b): WPF-UI's ComboBox keeps 51 px for padding and arrow, so the Log's 124 px level filter cut 'All (Verbose)' (73 px slot for 78 px of text); now 140 px, pinned by TheLogLevelFilter_ShowsEachChoiceUncut_InWpfUisComboBox, which failed with Revit's numbers first. The Module and Command filters (120 px) show module ids of any length and already cut long ones; their slot is 30 px narrower now. Left as is: 'All' fits, and the full id is in the grid. Start-up log on 2026: no issues beyond the sample modules' known missing icons.

Smoke and captures (2026-12-17, build 864cc8b), on Revit 2025.5, 2026.5 and 2027.3: every converted window rendered dark and light (26 per year, artifacts/task-375/final in the main checkout); start-up logs clean apart from the sample modules' known missing icons; clean close each year. UIA on each year: a modal Select from list (opened as the product does, ShowDialog) with a group selector: ComboBox Expand/Select 'Levels' filtered the rows to Level 1, Level 2, Roof; SelectionItem.Select on 'Level 2'; Invoke OK; ShowDialog returned true with SelectedRows = Level 2. The pyRevit Spy ribbon leg (run35003) no longer dispatches its commands, on master's Core too (A/B on 2026), so not this change: DRAFT-002. A first UIA attempt opened the window with Show(); its OK set DialogResult on a modeless window and Revit ended (test harness only; every product path uses ShowDialog). The Revit test skill now says to use Dispatcher.BeginInvoke(ShowDialog). Indeterminate progress: WPF-UI has no track, and its glow segment pauses 1 s off the edge each 4.8 s cycle (measured: margin -144, then 568); left as WPF-UI draws it, put to the owner in MANUAL-CHECKS item 1 (keep or track), with the Log filter bar's width. Docs: rules wpf.md, wpf-templates.md, ui-service.md; history rules/wpf.md. Learning capture: rule lines in wpf.md (window scope, KeepOwnLook incl. ScrollViewer under ThemeScrollBars, compact check boxes), each with its test; one skill line (ShowDialog from rvt-mcp).

In-Revit tier (2026-12-17, Debug R25/R26/R27): 76/76 on each year, including the three WpfUiIntegrationTests.

2026-12-17, owner (MANUAL-CHECKS item 1): 'WPF-UI looks good'. Taken as keep on both open points: the indeterminate busy bar stays as WPF-UI draws it (no added track), and the Log filter bar keeps its widths.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Every Core window now takes WPF-UI's look at window scope, the owner's choice A (2026-12-17), with compact list rows.

What changed
- One pattern: each Core window calls WpfUiControls.Apply(this) first (a WPF-only helper, so headless tests reach it; ThemeManager.ApplyWpfUiControls removed). No button or row merges a dictionary of its own any more, so TASK-193's per-row parse is gone, and so are the code-built ComboBox/TextBox templates (about 200 lines).
- Compact check boxes in Select from list and Update Modules: 16 px box, 11 px tick (DialogChrome.UseCompactCheckBoxes + ListCheckBox); rows stay 22 px (26 px with a Locate button).
- Opt-outs (DialogChrome.KeepOwnLook) where WPF-UI would draw a read-only view as an input: the row labels, the Output rich text, the Log grid and its headers, and the ScrollViewers of Select from list and Choose, whose opaque themed bar WPF-UI's template would lay over the content (review finding).
- The Log level filter is 140 px: WPF-UI's ComboBox keeps 51 px for padding and arrow, and cut 'All (Verbose)' at 124 (found in the Revit captures).

Verification
- Standard verification on all three years (2,301 headless tests each, 0 warnings, format and docs clean); in-Revit tier on 2025/2026/2027.
- Revit 2025.5, 2026.5, 2027.3: every converted window captured dark and light; UIA drove a modal Select from list (group ComboBox, row, OK) to the right result on each year; start-up logs clean.
- Review: Pass 1 (one Important, fixed and re-checked), Pass 2 (two test simplifications applied, one skipped).

For the owner (MANUAL-CHECKS item 1, not blocking): confirm the final captures; keep or add a track to the indeterminate bar, which under WPF-UI shows nothing for 1 s of each 4.8 s cycle; the Log filter bar's width.

Drafts: DRAFT-002 promoted to TASK-383 (Bug Fixes): the pyRevit Spy ribbon leg stopped dispatching its commands, on master's Core too, so not this change.
<!-- SECTION:FINAL_SUMMARY:END -->
