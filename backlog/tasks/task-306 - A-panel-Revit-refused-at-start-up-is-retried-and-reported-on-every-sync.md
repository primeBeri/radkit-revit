---
id: TASK-306
title: A panel Revit refused at start-up is retried, and reported, on every sync
status: To Do
assignee: []
created_date: '2026-12-11T05:32:07Z'
updated_date: '2026-12-11T05:56:36Z'
labels:
  - ribbon
  - post-v1
milestone: m-20
dependencies: []
priority: low
ordinal: 90220
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-192 (review minor 2). A panel skipped at start-up (tab or panel limit) is absent from ModuleRibbonState.Materialised, so every later sync plans Build for it: each developer reload logs CreateRibbonTab at Error and adds a RestartRequired notice, though a restart does not cure a limit. The skip note's text also differs from the start-up note's (the '(other add-ins' tabs…)' suffix), so the module row gets a second note. Fix: remember refused panels per record (or skip when the record already carries that panel's note) and share one reason text.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
