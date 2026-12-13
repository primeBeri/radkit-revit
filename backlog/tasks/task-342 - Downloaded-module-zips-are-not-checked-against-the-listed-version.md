---
id: TASK-342
title: Downloaded module zips are not checked against the listed version
status: To Do
assignee: []
created_date: '2026-12-13T03:35:53Z'
updated_date: '2026-12-13T03:36:07Z'
labels:
  - should-v1
  - updater
milestone: m-19
dependencies: []
priority: low
ordinal: 34170
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-174 (production-readiness review). AvailableModules.Downloaded and Update Modules' post-download check compare the zip's manifest id and GUID with the listing, but not its version: a source listing 1.2.0 whose zip holds 1.0.0 installs 1.0.0 and reports 1.2.0. Refuse (or at least report) a manifest version that differs from the listed one, naming the source.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A downloaded module zip whose manifest version differs from the listed version is refused before staging, naming the source and both versions (Available modules and Update Modules)
- [ ] #2 Headless test seen red then green
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
