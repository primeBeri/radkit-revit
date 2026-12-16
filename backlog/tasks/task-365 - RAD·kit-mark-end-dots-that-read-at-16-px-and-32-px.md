---
id: TASK-365
title: 'RAD·kit mark: end dots that read at 16 px and 32 px'
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-16T11:21:23Z'
updated_date: '2026-12-16T11:32:28Z'
labels:
  - icons
  - branding
  - must-v1
  - Blocker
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

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Waiting for the owner's pick (MANUAL-CHECKS, 2026-12-16): artifacts/task-365/mark-variants.png shows today's mark (A) and three variants at 16 and 32 px in both themes. B: hub 14.5, pads r7 at 33 (heavy cut 13 / 9 at 32.75). C: hub 12, pads r7.5 at 33 (heavy 10.5 / 9.5 at 31.5). D: hub 14.5, pads r8.5 at 35 (heavy 13 / 9.5 at 32.75, stroke 9.5). The 11 brand SVGs share two geometries; a generator rewrites them from these numbers and reproduces today's files byte for byte. Resume from: apply the pick to every SVG, regenerate Core's icons (IconHelper mark) and the social preview PNG.
<!-- SECTION:NOTES:END -->
