---
id: TASK-340
title: >-
  Module Management status badges: LimeGreen/OrangeRed text fails 4.5:1 on the
  light theme
status: To Do
assignee: []
created_date: '2026-12-13T02:39:52Z'
updated_date: '2026-12-13T02:45:56Z'
labels:
  - should-v1
  - bug
milestone: m-20
dependencies: []
priority: low
ordinal: 34150
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-200. ModuleManagementDialog.cs:284/289 paint the Loaded/Error badges with Brushes.LimeGreen (#32CD32) and Brushes.OrangeRed (#FF4500): on the light RadBackgroundBrush #F5F5F5 about 2.0:1 and 3.2:1 (dark #2D2D2D: about 7:1 and 4:1). Fix: theme tokens (e.g. RadSuccessTextBrush/RadErrorTextBrush per theme) with a ThemeTextContrastTests row each.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
