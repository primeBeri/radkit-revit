---
id: TASK-342
title: Downloaded module zips are not checked against the listed version
status: Done
assignee:
  - '@claude'
created_date: '2026-12-13T03:35:53Z'
updated_date: '2026-12-13T04:04:24Z'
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
- [x] #1 A downloaded module zip whose manifest version differs from the listed version is refused before staging, naming the source and both versions (Available modules and Update Modules)
- [x] #2 Headless test seen red then green
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Self-approved (owner delegation); Standard, TDD. Correction to the description: Update Modules already refuses a payload that is not the offered version (UpdateStaging.StageFromZip's offeredVersion, TASK-166); only Available modules lacked it.
<!-- SECTION:PLAN:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Available modules now refuses a downloaded zip whose module.huml is not the listed version, before staging, naming the source and both versions (AvailableModules.Downloaded, the hook TASK-174 added). Versions compare as SemVer, so 1.2 matches a 1.2.0 listing and 1.2.0-rc.1 does not. Update Modules already had this check (TASK-166's offeredVersion in UpdateStaging), so the description's 'same gap' was wrong and nothing changed there. module-publishing.md says the zip must hold the module and version it is listed as. Tests: 3 new AvailableModulesTests seen red, then green, plus a guard for the short form; headless suite green; format clean; Core R25/R27 0 warnings.
<!-- SECTION:FINAL_SUMMARY:END -->
