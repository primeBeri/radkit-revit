---
id: TASK-345
title: RAD·kit fallback icon for buttons with no icon
status: Done
assignee:
  - '@claude'
created_date: '2026-12-15T12:06:52Z'
updated_date: '2026-12-16T11:21:54Z'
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
- [x] #1 A push, pulldown or split button with no icon shows the RAD·kit mark at 16 and 32 px: the dark variant in the dark theme and the light one in the light theme, with the heavy cut at 16 px
- [x] #2 A declared icon whose file is missing shows the same mark in place of the grey placeholder, and still logs its warning
- [x] #3 A theme toggle repaints the fallback like any other icon
- [x] #4 module-manifest.md and docs/assets/README.md say what a button without an icon shows
- [x] #5 Smoke on every year, both themes: a button without an icon shows the mark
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

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Minor calls (owner's standing delegation):
- The mark replaces Core's grey placeholder PNGs in place (resource names kept), drawn by a new radkit-icons mark command from docs/assets with SkiaSharp (a small SVG subset; no new package). tools/gen-placeholders.ps1 is removed: it would overwrite the mark with solid squares.
- The mark is drawn at a Material glyph's optical size (20 of 24 units), centred by its ink, so it sits among Material icons rather than filling the button.
- A button with no icon maps to an empty icon name, which resolves to the mark; it is tracked like any icon, so it repaints on a theme switch and a reload. A button whose icon: is removed now shows the mark after a reload (it kept its last image before).
- AC#2 assumed a missing-file warning existed; there was none. It is new: one warning per missing file, re-armed when the module's icon cache is cleared (reload, developer-mode PNG refresh).
- AlphaModule gains a No Icon button. A sample naming a missing icon would break TASK-190's sample-icon test, so the missing-file smoke deletes a deployed icon instead.
- Pass 1 (production readiness, no Critical/Important) and Pass 2 (simplification) by the Radberi-ProductionReadiness agent; all its before-merge items applied, P3-b skipped (it widens ThemeManager's tuple for three ??s). A viewBox clip shifts Skia's anti-aliasing a few levels on edge pixels, so the PNGs were regenerated; no ink lost (compared pixel by pixel).
- Drafts triaged: TASK-357 (a corrupt icon file is not logged; Bug Fixes, post-v1), TASK-358 (Save-SmokeRibbonImage shows only log headers; Mop-up, post-v1).
- The new warning found that the deployed PyRevit.Modules.Tools.Project (its own family repo) lacks five icons on every year; put to the owner in MANUAL-CHECKS.md with the 16 px legibility look.

Verification:
- Headless 2000/2000; format clean; Release R25/R27 builds warning-free.
- In-Revit 67/67 on 2025, 2026 and 2027. Both new in-Revit tests were red on master's RibbonBuilder first.
- Ribbon-image smoke (Save-RibbonImage.ps1) OK on 2025, 2026 and 2027, Light and Dark: No Icon shows the mark. A missing-file run on 2026 showed the mark on every button using the removed icon, with one warning per file.
- Live theme switch on 2026 through rvt-mcp: Light to Dark to Light, and No Icon's Image and LargeImage were the mark of the new theme after each switch. Revit.ini was restored byte for byte.
- Learning capture: nothing passes the admission test. The renderer's subset and the drift fix are enforced by MarkRendererTests' failure messages; the missing-file warning by IconResolverTests.

Owner's look (2026-12-16): fine for now; the trefoil's end dots are too small and too close to the core at icon sizes. Follow-up: TASK-365.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A button with no icon, or whose icon file is missing, now shows the RAD·kit mark: the ink mark in the light theme, the light-lined mark with yellow pads in the dark, the heavy cut at 16 px. Before, a button with no icon showed nothing, and a missing file showed a grey square with nothing logged.

**What changed**
- **Icon Helper:** a new `radkit-icons mark` command draws `docs/assets/radkit-mark*.svg` with SkiaSharp into Core's four fallback PNGs. The mark is drawn at a Material glyph's optical size, 20 of 24 units, centred by its ink.
  - It reads only a small SVG subset and refuses anything else by name: other elements and attributes, other transforms, and colours other than #RGB or #RRGGBB. A redrawn mark therefore fails loudly instead of rendering wrong.
  - It writes all four icons or none. `MarkRendererTests` fails, giving the command to run, if the committed PNGs drift from the SVGs.
  - `tools/gen-placeholders.ps1` is removed.
- **IconResolver:** a null or blank icon name returns the mark with no I/O.
  - A missing file logs one warning naming it. The warning is re-armed when the module's icon cache is cleared on a reload or a developer-mode PNG refresh; the warnings and the bitmap cache share one key scheme.
- **RibbonBuilder:** the blank-icon skips are gone. A button with no icon gets the mark and is tracked for the theme. This covers push buttons, links, stacked buttons, pulldown faces, dropdown items and exhausted placeholders, at build and on reload.
  - A button whose `icon:` is removed now shows the mark after a reload; before, it kept its old image.
- **Docs:** `module-manifest.md`, `module-authoring.md`, the design spec, `ButtonConfig.Icon`, `docs/assets/README.md` (the mark is the one logo on the ribbon) and `icons.md`.
- **AlphaModule:** a "No Icon" button for the smoke.

**Tests**
- Headless: 2000/2000, including the new `MarkRendererTests` and 4 new `IconResolverTests`.
- In-Revit: 67/67 on 2025, 2026 and 2027. Both new in-Revit tests were red on master's RibbonBuilder first.
- Ribbon-image smoke: OK on every year in both themes.
- Missing-file smoke on 2026: the mark appears on every button using the removed icon, with one warning per file.
- Live theme switch on 2026 (Light to Dark to Light): the fallback repainted each time. Revit.ini was restored byte for byte.

**Review**
- Pass 1 and Pass 2 by the Radberi-ProductionReadiness agent. Pass 1 found nothing Critical or Important.
- Every before-merge item was applied. P3-b was skipped: it would widen ThemeManager's tuple to save three `??`.

**Drafts triaged**
- TASK-357, in Bug Fixes (post-v1): a corrupt icon file falls back to the mark without being logged.
- TASK-358, in Mop-up (post-v1): Save-SmokeRibbonImage shows only the header line of each log warning.

**Owed to the owner (MANUAL-CHECKS.md):** a look at the 16 and 32 px mark, which is a brand call.
<!-- SECTION:FINAL_SUMMARY:END -->
