---
id: TASK-276
title: >-
  Loader tests that run a fixture's OnLoad still create data folders in the
  developer's real %APPDATA%
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T06:38:44Z'
updated_date: '2026-12-13T01:49:31Z'
labels:
  - should-v1
milestone: m-20
dependencies: []
priority: low
ordinal: 33650
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-086 (Pass 1, out of scope). Tests that drive HappyFixtureModule (and others) through ModuleLoader without ModuleDataRoot create %APPDATA%\RadKit\Revit\Data\{fixture id} in the real profile. TASK-086 added the ModuleLoader.ModuleDataRoot seam; point every such test at its temp root (or default the seam in a shared test helper) so the headless suite never touches the real profile.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 No headless test creates anything under the real %APPDATA%\RadKit; every loader test that runs OnLoad sets ModuleDataRoot (or a shared helper defaults it)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triaged at TASK-086 finish: should-v1 test hygiene (the suite should not write to the developer's profile); placed in the Mop-up run after TASK-260's neighbours.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The headless suite no longer writes into the real profile. Measured by moving both RadKit profile folders aside and running the suite into empty roots: it created 26 module data folders under %APPDATA%\RadKit\Revit\Data and the real %LOCALAPPDATA%\RadKit\Revit\2026\Loading; after the fix, the same run creates nothing (the owner's folders were restored each time). Module data: an internal ambient seam, RadKitServiceProvider.DataRootOverride (like RadKitCommandProxy.CommandActivator), set by a module initializer to a per-process temp folder and deleted by an assembly fixture, so every loader, present and future, is covered without touching its 45 constructions; ProfileIsolationTests fails if the seam is lost (seen failing first). Markers: the eight ModuleLoaderTests loaders given runningRevitYear take NoModuleLoadMarkers. Rule: testing.md, one line; story in history. Headless 1875, format clean, CI's matrix.
<!-- SECTION:FINAL_SUMMARY:END -->
