---
id: TASK-276
title: >-
  Loader tests that run a fixture's OnLoad still create data folders in the
  developer's real %APPDATA%
status: To Do
assignee: []
created_date: '2026-12-10T06:38:44Z'
updated_date: '2026-12-10T07:05:31Z'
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
- [ ] #1 No headless test creates anything under the real %APPDATA%\RadKit; every loader test that runs OnLoad sets ModuleDataRoot (or a shared helper defaults it)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triaged at TASK-086 finish: should-v1 test hygiene (the suite should not write to the developer's profile); placed in the Mop-up run after TASK-260's neighbours.
<!-- SECTION:NOTES:END -->
