---
id: TASK-277
title: Themed ScrollBar for the UI-service dialogs in dark theme
status: To Do
assignee: []
created_date: '2026-12-10T07:28:32Z'
updated_date: '2026-12-10T08:19:09Z'
labels:
  - post-v1
  - ui
milestone: m-20
dependencies: []
ordinal: 91700
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-087 (Pass 1, O1). ChooseWindow and SelectFromListWindow (SelectFromListWindow.cs:96) use a plain ScrollViewer, so the scrollbar is the OS default (light) in Revit's dark theme. A code-only ScrollBar template in DialogChrome (Rad*Brush references, as wpf-templates.md does for ComboBox/TextBox) would fix both.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
