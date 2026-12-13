---
id: DRAFT-002
title: >-
  Headless loader tests leave shadow copies in the un-scoped
  %TEMP%\RadKit\ShadowCopy root
status: Draft
assignee: []
created_date: '2026-12-09T02:51:33Z'
updated_date: '2026-12-09T02:54:38Z'
labels: []
dependencies: []
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-110 (2026-12-09). %TEMP%\RadKit\ShadowCopy\ (the un-scoped root used by null-year loaders) holds 948 radkit.test.* directories, and the suite adds more on every run (e.g. 02:42 today, during a standard verification). The headless suite's real-ALC loader tests do this: ModuleLoaderTests, ModuleLifecycleTests, ModuleUnloadCollectionTests, StartupUpdateResolutionTests, ModuleLoaderConcurrencyTests and ShadowCopyTests copy with a null year. CleanStale(null) deliberately deletes nothing there (loader.md). The in-Revit tests are not the source: Revit gives each session its own %TEMP%\{guid}\ (see the ShadowCopy bug from TASK-110). Fix: the tests' clean-up calls ShadowCopyHelper.TryDeleteCopy after the unload (best effort), or the tests point the shadow root at a per-test temp dir through a seam.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
