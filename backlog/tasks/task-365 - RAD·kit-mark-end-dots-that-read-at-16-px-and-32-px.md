---
id: TASK-365
title: 'RAD·kit mark: end dots that read at 16 px and 32 px'
status: To Do
assignee: []
created_date: '2026-12-16T11:21:23Z'
labels:
  - icons
  - branding
  - must-v1
milestone: m-20
dependencies: []
priority: medium
type: enhancement
ordinal: 41250
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner's answer to MANUAL-CHECKS (TASK-345, 2026-12-16): the fallback mark is fine for now, but the dots at the ends of the trefoil paths are a bit too small and too close to the central core, so at icon sizes they lack visual separation. Branding refinement before release. The mark's source and the PNGs generated from it (fallback icon, brand assets) change together.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The end dots are larger and further from the core, and read as separate shapes at 16 px and 32 px in both themes
- [ ] #2 Every generated asset that carries the mark is regenerated from the one source
- [ ] #3 The owner approves the new mark from captures (MANUAL-CHECKS)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
