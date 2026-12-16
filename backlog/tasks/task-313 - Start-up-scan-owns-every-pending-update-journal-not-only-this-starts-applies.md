---
id: TASK-313
title: Start-up scan owns every pending update journal, not only this start's applies
status: To Do
assignee: []
created_date: '2026-12-11T08:38:40Z'
updated_date: '2026-12-16T03:40:35Z'
labels:
  - bug
  - loader
  - updater
  - post-v1
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 90260
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-303 (review M1). The start-up scan loads with ownsPendingApply: true, so it owns every pending journal: (a) another same-year Revit mid in-session UpdateModule holds the staging lock; this Revit waits 15 s (App.cs), skips reconcile, and its scan loads the folder being swapped; (b) EnsureModulesDirectory fails, reconcile and the scan are skipped, and the first Reload Modules counts as the start-up scan. Not a regression (the scan always loaded these). Fix: pass this start's pending GUIDs (App._pendingStartupUpdates) into the start-up scan and own only those; an unrecovered journal is then refused at start-up too (updater.md: never apply a GUID whose journal is still open).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The start-up scan owns only the journals of this start's pending updates; any other pending journal is refused at start-up with the TASK-303 message
- [ ] #2 Headless test: a foreign pending journal at start-up refuses the module; this start's swap-done still loads
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
