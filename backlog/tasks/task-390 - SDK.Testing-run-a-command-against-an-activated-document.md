---
id: TASK-390
title: 'SDK.Testing: run a command against an activated document'
status: To Do
assignee: []
created_date: '2026-12-18T00:25:12Z'
updated_date: '2026-12-18T00:42:50Z'
labels:
  - sdk-testing
  - post-v1
milestone: m-21
dependencies: []
priority: low
ordinal: 90395
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-350.01 (ProductionReadiness Pass 1). RevitCommandRunner gives a command new UIDocument(options.Document), whose ActiveView, ActiveGraphicalView and GetOpenUIViews() are empty (measured on 2026). Commands that act on the active view (pyRevit's Wipe Empty Tags; Unused Views' active-view exclusion; Model Components' open-view protection) can therefore only be covered by a smoke leg. Consider an option that opens and activates a copy of a sample model for one test, with a documented answer for closing it (an activated document cannot be closed from the API).
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
