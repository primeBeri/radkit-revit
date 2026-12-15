---
id: TASK-344
title: 'Icon Helper: centre every icon on its square canvas'
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-15T12:06:50Z'
updated_date: '2026-12-15T20:06:05Z'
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

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
> **Execution:** This plan is implemented via `Radberi-PlanExecute`. Worktree RadKit-s344, branch fix/task-344-icon-centring.

**Task 1:** Render every glyph on Material's 24-unit grid, centred
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:** `tools/RadKit.Revit.IconHelper/IconGenerator.cs` `RenderPathToPng` scales the glyph's bounds to fill the
  canvas and anchors them at (0,0). New: scale = size / max(24, bounds.Width, bounds.Height) (one optical size; only the
  41 of 7461 glyphs that spill past the grid shrink), and centre the bounds on the canvas. Expose the render as
  `internal` + `InternalsVisibleTo("RadKit.Revit.SDK.Tests")`; the headless suite gains a ProjectReference to the
  IconHelper (net10.0 Exe) and a new `IconGeneratorTests` that decodes the PNG with SkiaSharp and measures the ink.
  SDK.Tests' three per-year lockfiles regenerate. Rules: `build.md` (lockfiles, per-year), `testing.md` (headless tier).
**Acceptance Criteria:**
- Tests seen red first: Link (wide) and Cellphone (tall) ink box centred within 1 px at 16 and 32 (AC#1)
- Grid scale: Link's ink width and Cellphone's ink height are glyph extent × size/24 within 1 px (AC#2)
- An over-grid glyph (BriefcaseClock) lies inside the canvas, centred (no clipping)
- Locked restore clean for 2025/2026/2027

**Task 2:** Regenerate the committed glyph PNGs
**Complexity:** Standard
**Skills:** None
**Description:** With `--force`, by name, into each folder: Core Resources `console`; AlphaModule `link sync warning`;
  BetaModule `link star`; template `star` (28 files; names, sizes and _D/_L unchanged). Delete the stray root `icons/`
  (CLI default output from the repo root, referenced nowhere). Not the tool's, so unchanged: `placeholder_*`
  (gen-placeholders.ps1), `about_32`/`reload_32` (1x1) and `folder_16`/`modules_16` (note on TASK-349). Re-measure
  every regenerated PNG's ink box. Spec (design spec › Icon Helper CLI): one line on the grid and centring.
**Acceptance Criteria:**
- Every regenerated PNG's ink box is centred within 1 px; file set unchanged except the deleted stray folder (AC#3)

**Task 3:** Validation: CI 7/7 (build + headless every year, template); Revit 2026 with Alpha/Beta deployed: screenshot
  the RAD·kit Test tab in dark and light (restore the theme), read the images; anything only eyes can judge goes to
  MANUAL-CHECKS (AC#4)
**Task 4:** End-of-plan review: inline self-review (two Standard tasks) against build.md and testing.md
**Task 5:** Learning capture (may be empty); note on TASK-350 that the pyRevit family's icons need regenerating
<!-- SECTION:PLAN:END -->
