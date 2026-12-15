---
id: TASK-344
title: 'Icon Helper: centre every icon on its square canvas'
status: To Do
assignee: []
created_date: '2026-12-15T12:06:50Z'
updated_date: '2026-12-15T12:20:27Z'
labels:
  - icons
  - must-v1
milestone: m-23
dependencies: []
priority: medium
type: bug
ordinal: 41100
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner report (2026-12-15): icons made by the Icon Helper are not centred; a wide glyph such as `Link` sits at the top of its square. `IconGenerator.RenderPathToPng` scales the glyph's own bounds to fit and anchors them at the top-left corner, so any glyph that is not square is pushed to the top or the left, and glyphs come out at different optical sizes. Material icons are drawn on a 24-unit square grid that already carries their padding.

Every committed PNG made by the tool (Core resources, the sample modules, the template, the test fixtures) was rendered this way. The pyRevit family repository's icons need the same regeneration.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A generated icon of a wide glyph (e.g. Link) and of a tall one is centred on its canvas both ways, within 1 px at 16 and 32 px, checked by a headless test that reads the PNG
- [ ] #2 Icons keep the glyph set's own padding, so glyphs of different shapes render at the same optical size
- [ ] #3 Every committed PNG the Icon Helper made in this repository is regenerated; the _D/_L variants and sizes are unchanged
- [ ] #4 A manual look at the RAD·kit Test tab in both themes on one year: icons centred and none clipped
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
