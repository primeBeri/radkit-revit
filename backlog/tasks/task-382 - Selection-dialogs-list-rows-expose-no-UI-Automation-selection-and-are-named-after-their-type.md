---
id: TASK-382
title: >-
  Selection dialogs: list rows expose no UI Automation selection and are named
  after their type
status: To Do
assignee: []
created_date: '2026-12-17T02:47:23Z'
updated_date: '2026-12-17T02:47:51Z'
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
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (Claude, TASK-350.03): Bug Fixes, should-v1. An accessibility defect in a Core dialog (a screen reader reads the type name), outside any frozen surface; it also blocks the Revit legs of the ported pyRevit commands (TASK-350.x AC#2) that choose from a list.
<!-- SECTION:NOTES:END -->
