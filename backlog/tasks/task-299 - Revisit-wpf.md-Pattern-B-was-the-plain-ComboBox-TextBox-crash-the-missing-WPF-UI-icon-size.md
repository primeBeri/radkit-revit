---
id: TASK-299
title: >-
  Revisit wpf.md Pattern B: was the plain ComboBox/TextBox crash the missing
  WPF-UI icon size?
status: To Do
assignee: []
created_date: '2026-12-11T01:25:34Z'
updated_date: '2026-12-11T01:34:26Z'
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

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
