---
id: TASK-399
title: >-
  pyRevit Tools: Tab Colouring's failure path saves settings from inside a WPF
  layout pass
status: To Do
assignee: []
created_date: '2026-12-18T14:56:34Z'
updated_date: '2026-12-18T15:00:49Z'
labels:
  - pyrevit
  - should-v1
milestone: m-24
dependencies: []
priority: low
ordinal: 41765
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-350.11 (Production Readiness review, out of scope). In radkit-module-pyrevit-tools, TabColourer.Guard's layout-pass branch runs onFailed (ToolsModuleEntry.SaveColouringOff), which writes settings.huml from inside Revit's main-window LayoutUpdated. Bounded (once per failure), but file I/O inside a layout pass should be posted out of it (Dispatcher.BeginInvoke at Background priority). Pre-existing since TASK-350.05.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 TabColouring's failure path no longer writes settings.huml inside a WPF layout pass: the save is posted out of it, and still happens once per failure
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-18T15:00:49Z

---

Triaged from TASK-350.11 (2026-12-18): should-v1, low; pre-existing since 350.05, bounded to one write per failure.

---
<!-- COMMENTS:END -->
