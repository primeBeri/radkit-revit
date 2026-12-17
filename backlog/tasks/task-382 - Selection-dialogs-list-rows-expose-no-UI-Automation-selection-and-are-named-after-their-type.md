---
id: TASK-382
title: >-
  Selection dialogs: list rows expose no UI Automation selection and are named
  after their type
status: Done
assignee:
  - '@claude'
created_date: '2026-12-17T02:47:23Z'
updated_date: '2026-12-17T03:14:16Z'
labels:
  - should-v1
milestone: m-19
dependencies: []
priority: medium
ordinal: 41910
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-350.03 (Revit 2026 smoke). In Core's single-choice list dialog (IRadKitUiService.AskForOneItem, SelectionListModel), each row is a DataItem whose UIA name is 'RadKit.Revit.Core.UI.SelectionListModel+Row' and which supports no SelectionItem pattern (only SynchronizedInput); the row's text is a Text child. A screen reader therefore reads the type name, and a smoke leg cannot choose a row: filtering the search box to one row and pressing OK still cancels. Fix: AutomationProperties.Name from the row label and a ListBoxItem (or SelectionItem peer) so rows can be selected; add a UIA check to the dialog tests.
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
1. [StaFact] tests, red first, on SelectFromListWindow in single- and multi-select: each row's automation peer is a ListItem named with the row's label; in single-select it supports SelectionItem, and Select() makes the row the chosen one (OK returns it); the list's peer is a List whose selection reports the chosen row. 2. Fix in the automation layer only: RowList.OnCreateAutomationPeer returns a RowListPeer (ItemsControlAutomationPeer + ISelectionProvider) creating a RowPeer per item (ItemAutomationPeer + ISelectionItemProvider; Select calls the window's own Select(row)). Rows, visuals and virtualisation unchanged (ui-service.md, TASK-193). 3. Standard verification R25/R26/R27; inline self-review (one Standard task); Revit leg on every year: choose 'Levels' in the pyRevit port's List Elements through UIA (also TASK-350.03's owed listing run).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (Claude, TASK-350.03): Bug Fixes, should-v1. An accessibility defect in a Core dialog (a screen reader reads the type name), outside any frozen surface; it also blocks the Revit legs of the ported pyRevit commands (TASK-350.x AC#2) that choose from a list.

Verification (Claude, 2026-12-17): standard verification on 2025, 2026 and 2027 at 68832f2: 2281/2281 headless each, 0 warnings, samples built, format exit 0, docs strict build clean. Self-review tightened the single-select contract (IsSelectionRequired true; AddToSelection throws when another row is chosen, as WPF's ListBoxItem peer does; RemoveFromSelection throws on the chosen row), each seen red first. Revit leg, 2025.5 and 2026.5: List Elements posted through its proxy id, then UIA alone found the ListItem 'Levels' by name, Select() (IsSelected=True), Invoke OK; Core logged 'ListElements: Levels, 2 lines' and completion (2026: 3405 ms, 2025: 5420 ms); the model has 2 levels; Revit closed cleanly, no issue beyond the known missing icons. 2027: headless only, as no module offers a single-select list there until the pyRevit port builds for 2027 (TASK-129). Learning capture: the tests pin the defect; one clause in revit-manual-test-checklist step 4a says how to drive a pick list.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Core's selection dialog (IRadKitUiService.SelectFromList, AskForOneItem and the typed wrappers) now has its own UI Automation peers. WPF's default item peer named each row after its type, so a screen reader read 'SelectionListModel+Row', and a single-select row had no selection pattern, so assistive technology and the Revit smoke legs could not choose one. The list is now a UIA List of ListItems named with each row's label (the sub-label as help text). In a single-select list each row supports SelectionItem, choosing it as a click does: a chosen row can be replaced but not cleared, and only one is ever chosen. Multi-select rows keep their check boxes' Toggle. Only the automation layer changed: rows, look and virtualisation stay as TASK-193 built them. Tests: SelectFromListAutomationTests (3, headless, seen red first). Verified on 2025, 2026 and 2027 (2281 each), and in Revit 2025 and 2026 by choosing 'Levels' in the pyRevit port's List Elements through UIA alone, which ran the listing. 2027 is headless-only until a module offers a single-select list there (TASK-129).
<!-- SECTION:FINAL_SUMMARY:END -->
