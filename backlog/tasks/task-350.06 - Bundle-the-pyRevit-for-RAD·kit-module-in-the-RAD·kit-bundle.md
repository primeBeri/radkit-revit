---
id: TASK-350.06
title: Bundle the pyRevit for RAD·kit module in the RAD·kit bundle
status: To Do
assignee: []
created_date: '2026-12-15T12:08:09Z'
updated_date: '2026-12-18T00:42:16Z'
labels:
  - pyrevit
  - release
  - must-v1
milestone: m-24
dependencies:
  - TASK-129
  - TASK-350.01
parent_task_id: TASK-350
priority: medium
type: feature
ordinal: 41760
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Part of the bundled pyRevit subset: put the module into RAD·kit's bundle. It has not happened before: until now the bundle carries Core only, and every module installs from a source or a file.

Owner decision: bundled, under its own licence. The module stays GPL v3 and Core stays MIT, so the bundle becomes mixed-licence and needs its notices and a link to the source.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 tools/pack-bundle.ps1 puts a pinned version of the module's per-year payload into the bundle, and a first start installs it like any module, so it can be updated, disabled or removed
- [ ] #2 Its panel, "pyRevit for RAD·kit", is on the RAD·kit tab beside Core's panel
- [ ] #3 The bundle carries the module's GPL v3 licence beside it, THIRD-PARTY-NOTICES.txt names it with its source repository at the bundled version, and docs/installation.md says the bundle includes it and how to remove it
- [ ] #4 The module's own update source is configured, so later module releases arrive through Update Modules without a new Core
- [ ] #5 The bundle checks in pack-bundle.ps1 cover the module's payload, and RC-10/11/12 on the clean VM pass with it
- [ ] #6 Wipe Collab Cache is checked with a cloud model and a cloud link open (needs an ACC project): their cache files are left out by model GUID (deferred from TASK-350.01)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
