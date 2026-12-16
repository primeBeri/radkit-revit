---
id: TASK-345
title: RAD·kit fallback icon for buttons with no icon
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-15T12:06:52Z'
updated_date: '2026-12-16T00:23:32Z'
labels:
  - icons
  - ribbon
  - must-v1
milestone: m-23
dependencies:
  - TASK-344
priority: medium
type: enhancement
ordinal: 41200
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner action (2026-12-15): a command without an icon should show the RAD·kit mark rather than a blank button. Today a button with no `icon:` gets no image at all, and one whose icon file is missing gets the grey placeholder PNG.

The marks came in with PR #31 (`docs/assets/radkit-mark.svg` for light, `radkit-mark-dark.svg` for dark, and the heavy `-16` cuts for 16-24 px). They are drawn with strokes and arcs, while the Icon Helper renders only filled Material path data, so they need their own rendering. `docs/assets/README.md` currently says ribbon icons are never logos: that rule changes with this task.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A push, pulldown or split button with no icon shows the RAD·kit mark at 16 and 32 px: the dark variant in the dark theme and the light one in the light theme, with the heavy cut at 16 px
- [ ] #2 A declared icon whose file is missing shows the same mark in place of the grey placeholder, and still logs its warning
- [ ] #3 A theme toggle repaints the fallback like any other icon
- [ ] #4 module-manifest.md and docs/assets/README.md say what a button without an icon shows
- [ ] #5 Smoke on every year, both themes: a button without an icon shows the mark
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
TASK-345: a button with no icon, or whose icon file is missing, shows the RAD·kit mark (dark variant in the dark
theme, light in light; the heavy -16 cut at 16 px).

Design (minor calls, recorded on the task):
- The mark replaces the grey placeholder PNGs (Core's embedded `placeholder_{16|32}_{D|L}.png`; file names kept, so
  no csproj or resolver plumbing changes). One fallback image for both cases: no icon and a missing file.
- "No icon" travels through the existing path as an empty icon name: `IconResolver.Resolve` returns the fallback for a
  null/blank name with no I/O, and RibbonBuilder stops skipping blank icons (ApplyIcons, FinishButton,
  TrackPulldownItem, the pulldown face, BuildProxyNameToIconMap), so the fallback is tracked and repaints on a theme
  toggle like any icon (AC#3) and survives reload re-derivation.
- A declared icon whose file is missing logs one warning per (module dir, icon) naming the file (AC#2: there was no
  warning before; the owner's AC assumed one).
- Rendering: the Icon Helper gains `radkit-icons mark`, which draws the brand SVGs' small subset (circle, path with
  arcs, stroke, fill, translate/scale) with SkiaSharp, no new package. Its PNGs are written to Core's Resources.

Task 1 (Standard; Radberi-TDD): Icon Helper `mark` command: render docs/assets/radkit-mark{,-dark}.svg at 32 and
  radkit-mark-16{,-dark}.svg at 16 into placeholder_{size}_{D|L}.png. Headless tests (IconGeneratorTests): the
  32 L image has ink #16191D pixels and no yellow; the 32 D image has #ECEEF1 lines and #FFC933 pads; the ink is
  centred and fills the canvas within its padding. Regenerate the 4 PNGs.
Task 2 (Standard; Radberi-TDD): IconResolver: blank name -> fallback with no I/O; missing file -> fallback + one
  warning per (dir, name). IconResolverTests ([StaFact]) red first. Rules: icons.md (cache only successful loads).
Task 3 (Complex; Radberi-TDD): RibbonBuilder: no-icon buttons get and track the fallback (push, link, pulldown face,
  dropdown items, stack children, exhausted placeholders), and the reload map keeps them. In-Revit test
  (RibbonIntegrationTests): a button without `icon:` has a non-null Image and LargeImage. A sample button without an
  icon in AlphaModule for the smoke. Rules: ribbon.md, icons.md.
Task 4 (Standard): docs: module-manifest.md (icon row), ButtonConfig.Icon doc, docs/assets/README.md (the ribbon
  rule changes: the mark is the fallback icon), icons.md if the reload-map bullet changes.
Task 5: Validation: standard verification (CI), in-Revit tier on 2025/2026/2027, smoke with
  tools/smoke/Save-RibbonImage.ps1 on each year in both themes (AC#5), including a theme toggle check (AC#3) by
  reading the images.
Task 6: End-of-plan review (has a Complex task): Radberi-ProductionReadiness Pass 1.
Task 7: Learning capture.
<!-- SECTION:PLAN:END -->
