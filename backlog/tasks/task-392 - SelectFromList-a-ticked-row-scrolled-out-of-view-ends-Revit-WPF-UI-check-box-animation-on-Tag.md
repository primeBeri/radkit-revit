---
id: TASK-392
title: >-
  SelectFromList: a ticked row scrolled out of view ends Revit (WPF-UI check box
  animation on Tag)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-18T09:34:27Z'
updated_date: '2026-12-18T09:53:49Z'
labels:
  - bug
  - ui
  - must-v1
milestone: m-19
dependencies: []
priority: high
ordinal: 41990
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-350.02 (owner's mouse check, 2026-12-18, Revit 2026.5). Shift-click Pick opens its favourites list (SelectFromList, multi-select, pre-ticked rows). The virtualising list removed a row with a ticked box: the row left the window, so the window-scoped WPF-UI implicit style went with it; the box dropped WPF-UI's template, and the template's held DoubleAnimation on SymbolIcon.Tag (SlideIn, FillBehavior HoldEnd) then read Tag's default, null: ArgumentNullException 'defaultDestinationValue' in VirtualizingStackPanel.OnCleanUp, out of ShowDialog. The command failed; the window stayed up, and the next cleanup threw again on Revit's own dispatcher during the error dialog: fatal (0xe0434352, CER journal.0987). Since TASK-375 (#107) put list check boxes on WPF-UI's template.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A ticked list check box removed from the window by the virtualising list throws nothing (headless StaFact seen failing first)
- [x] #2 Every other Core window whose WPF-UI check boxes can leave the window while it is open is checked and covered or ruled out
- [x] #3 The Pick favourites list (shift-click) scrolls end to end with ticked rows on 2025, 2026 and 2027 without an error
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
1. Headless StaFact: SelectFromListWindow with ticked rows, scrolled end to end, throws nothing (seen failing first). 2. Fix: DialogChrome.ListCheckBox takes WPF-UI's CheckBox style as a local value from the window, so a row leaving the window keeps its template and the held Tag animation never reads null. 3. Check UpdatesWindow and every other ListCheckBox / WPF-UI CheckBox user. 4. Fast loop, CI; smoke: Pick favourites list on 2025/2026/2027 scrolled with ticked rows. 5. Inline self-review; learning capture (wpf.md line).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Root cause: WPF-UI 4.3.0 CheckBox template, SlideIn storyboard = DoubleAnimation on ControlIcon.Tag (object, default null), held. A ticked box leaving the window loses the window-scoped implicit style, its template is cleared, and the animated Tag re-evaluates against null. Same exception hit the Updates results view at 09:26 the same morning (logged by Modules as 'Update failed'). Fix: DialogChrome.ListCheckBox(window) sets the window's WPF-UI CheckBox style as a local Style. Tests (red first with the crash's exception): SelectFromListWindowTests.TickedRows_FilteredOut_LeaveTheListWithoutAnError, WpfUiWindowScopeTests.TheUpdatesResults_ReplaceTickedRowsWithoutAnError. The scroll route cannot be driven headless (the panel's delayed cleanup never fired in 10 s). AC#2: ListCheckBox's two callers (SelectFromListWindow, UpdatesWindow) are the only WPF-UI check boxes in Core; OutputWindow's caption ToggleButton has its own template, and WPF-UI's ToggleButton template has no animation. Fast loop 2,311/2,311; format clean. Draft triage: DRAFT-002 -> TASK-393 (should-v1, Bug Fixes): close a Core dialog whose ShowDialog throws.

Smoke 2026-12-18, Release R25/R26/R27 of this branch, scratch models: Core's SelectFromListWindow opened through rvt-mcp (Dispatcher.BeginInvoke, owner per RevitWindowOwner) with 300 ticked rows, then driven by UIA: ScrollPattern 25/50/75/100/0/100/0, filter typed and cleared, Cancel. Per year (2025.5, 2026.5, 2027.3): the first ticked box left the window during the scroll (the crash's path in Revit), stayed ticked, no exception, Revit alive; session log has no WRN/ERR beyond missing icons; closed cleanly. Shift-click itself needs real Shift (SendInput), so the owner's mouse re-check of Pick's favourites stays in MANUAL-CHECKS with TASK-350.02. Note: a smoke dialog takes keyboard focus; on the first 2026 run keys typed at the desk reached it and closed it with OK, so the run was repeated with a key and closing trace (the repeat closed by UIA Cancel).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A ticked check box in a Core list no longer ends Revit when the list removes its row. WPF-UI 4.3.0's check box holds an animation on its tick's Tag; a box leaving the window lost the window-scoped WPF-UI style, dropped its template, and the held animation threw ArgumentNullException 'defaultDestinationValue', fatal once it landed on Revit's dispatcher (shift-click Pick's favourites, 2026.5) and logged as 'Update failed' in the Updates results view. DialogChrome.ListCheckBox(window) now gives the box the window's WPF-UI style as a local value. Tests: SelectFromListWindowTests.TickedRows_FilteredOut_LeaveTheListWithoutAnError and WpfUiWindowScopeTests.TheUpdatesResults_ReplaceTickedRowsWithoutAnError, both red first with the crash's exception. Fast loop 2,311/2,311, CI 8/8, Revit smoke on 2025.5/2026.5/2027.3 (ticked list scrolled end to end, filtered: no exception). Rule: wpf.md; story: .claude/history/rules/wpf.md. Triage: DRAFT-002 -> TASK-393 (should-v1, Bug Fixes), close a Core dialog whose ShowDialog throws. Owed: the owner's shift-click Pick re-check with the mouse (MANUAL-CHECKS, with TASK-350.02).
<!-- SECTION:FINAL_SUMMARY:END -->
