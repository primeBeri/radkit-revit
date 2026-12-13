---
id: DRAFT-003
title: >-
  ReloadModule and Enable/Retry call LoadModule outside LoadModuleIsolated: a
  throw leaves the record stuck in Loading
status: Draft
assignee: []
created_date: '2026-12-11T06:21:15Z'
labels: []
dependencies: []
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-302 (Pass 1 review). ModuleLoader.ReloadModule (~:349) and LoadAndRestore (~:417, used by Enable and Retry) call LoadModule directly, not LoadModuleIsolated. An exception that escapes LoadModule (e.g. Validate() throwing on a dev-loop reload of a module.huml edited to a literal 'panels: null', TASK-145's example) propagates with the record left in Loading: FindReloadable wants Active or Error and Enable wants IsDisabled, so the row offers neither Reload nor Retry; only Disable then Enable or Reload Modules recovers it. LoadModuleIsolated's own comment says it exists to prevent this. Fix: route both through LoadModuleIsolated (ReleaseIfLoadFailed already follows each). Headless test: a reload whose manifest makes Validate throw ends in Error with a retry offered.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
