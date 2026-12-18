---
id: TASK-400
title: 'pyRevit Tools: pre-check stored title-filter patterns before new Regex'
status: To Do
assignee: []
created_date: '2026-12-18T15:51:54Z'
updated_date: '2026-12-18T15:52:57Z'
labels:
  - pyrevit
  - should-v1
milestone: m-24
dependencies: []
priority: low
ordinal: 41770
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-350.10 (Pass 2 review, out of scope). TabColouringPlan.CompileFilters (radkit-module-pyrevit-tools, Toggles/TabColouringPlan.cs) runs new Regex on each title filter read from settings.huml inside a catch, once per TabRestyler (Tab Colouring start or an options change). The Settings window now refuses to save an invalid pattern, so a bad one only arrives by a hand edit or an older pyRevit-format file; but each such compile throws a first-chance exception in the module frame, which can pin the ALC on hot reload (RAD·kit loader.md). Fix: skip patterns for which TabColouringMenu.IsValidPattern is false before new Regex (same 'unusable' warning). Small; headless test with a first-chance counter like PatternCheckTests.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 CompileFilters skips a stored pattern that TabColouringMenu.IsValidPattern refuses, before new Regex, with the same unusable warning; a headless test counts no first-chance exception for an unfinished stored pattern
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
