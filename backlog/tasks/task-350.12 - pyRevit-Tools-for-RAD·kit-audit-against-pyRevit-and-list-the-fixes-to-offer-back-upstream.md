---
id: TASK-350.12
title: >-
  pyRevit Tools for RAD·kit: audit against pyRevit, and list the fixes to offer
  back upstream
status: To Do
assignee: []
created_date: '2026-12-18T11:40:38Z'
labels:
  - pyrevit
  - docs
  - should-v1
milestone: m-24
dependencies: []
parent_task_id: TASK-350
priority: low
type: docs
ordinal: 41755
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner notes, 2026-12-18 (in 1.0 at the owner's choice): RAD·kit and pyRevit should be symbiotic. The port should say what it does differently and why, and the fixes we made to pyRevit's behaviour should go back to pyRevit where they help. The gap analysis (../radkit-module-pyrevit-tools docs/gap-analysis.md) already records many deviations per command, among them pyRevit faults: Data Schema Entities prints None for every field (DisplayUnitType, removed in Revit 2022); Fill Grids reads FillPatternId (removed in 2019); External Services compares GUIDs with names, so it marks none built-in and its per-server Builtin flag is always False; Revision Clouds never finds the revision number parameter; Sheets with Hidden Characters' pairing. Any upstream issue or PR on pyrevitlabs/pyRevit is a public post and needs the owner's OK on its wording first.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The gap analysis gives, per command, each deviation from pyRevit with its reason (a RAD·kit constraint, a Revit API change, or a pyRevit fault), checked against pyRevit's current develop source with the commit named
- [ ] #2 An 'Offer upstream' list names each pyRevit fault found, with a minimal Revit-version-specific repro and the fix as ported, ready to post
- [ ] #3 Nothing is posted upstream without the owner's OK on the wording; each item the owner approves becomes an issue or PR, linked from the list
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
