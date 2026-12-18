---
id: TASK-350.09
title: 'pyRevit Tools for RAD·kit: our own icons, read like pyRevit''s'
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-18T11:40:02Z'
updated_date: '2026-12-18T15:20:30Z'
labels:
  - pyrevit
  - ui
  - should-v1
milestone: m-24
dependencies: []
parent_task_id: TASK-350
priority: medium
type: enhancement
ordinal: 41744
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner notes, 2026-12-18: the module's buttons should look like pyRevit's. Today no PNGs are committed, so every button shows the RAD·kit fallback mark and Core logs a warning per icon (gap analysis, 'Icons'). pyRevit's own icons are Icons8's (pyRevit CREDITS.md: 'Icons8 for the tool icons'); Icons8's help page says redistribution is 'strictly prohibited', so the owner chose (2026-12-18) our own icons, drawn with RAD·kit's Icon Helper (Material icons), chosen to read like pyRevit's. Icon rules: RAD·kit .claude/rules/icons.md; the _D/_L theme convention (AGENTS.md).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Every button and menu item has committed _D and _L PNGs made with the Icon Helper, each glyph chosen to read like pyRevit's icon for that tool; none is copied from pyRevit or Icons8
- [x] #2 Start-up on every year logs no missing-icon warning for the module
- [ ] #3 The owner approves the set in captures in both themes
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
Plan (self-approved under the owner's standing delegation): (1) a headless test that every icon: in module.huml has its four PNGs, seen failing; (2) Material.Icons glyphs chosen to read like pyRevit's icon for each tool (pyRevit's own icons only viewed locally, none copied), generated with the Icon Helper from the manifest into the module's icons/ and committed; gap analysis updated; (3) module suite on R25-R27, start-up on each year with no missing-icon warning, captures for the owner's approval (AC#3); (4) inline self-review against icons.md. pyRevit repo branch feat/task-350.09-icons from feat/task-350.11-coexist, local only.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Glyphs: Material.Icons (MDI) kinds, the manifest's icon: values now enum names (Google's snake_case names such as manage_search never parsed, so the Icon Helper had made nothing). pyRevit's own icons were only viewed locally for reference; none copied. Settings CogOutline, Spy Incognito, journals NotebookOutline/Typewriter/FileClockOutline, Tab Colouring Circle, Pick CursorPointer, Pick Detail MathCompass, Pick Model CubeOutline, Pick by Parameter Value FormatListChecks, Wipe and Model Components Broom, Deep Purge TextSearch, Info InformationOutline; the other Wipe items a glyph for what they wipe. 31 glyphs, 124 PNGs, 0 Icon Helper warnings. A headless test (ManifestLayoutTests.EveryButtonAndMenuItem_HasAnIcon_WithItsFourPngs) was seen failing on the missing files first. Verification: module suite 269/269 on R25, R26, R27, 0 warnings, format clean; start-up smoke on 2025, 2026 and 2027, each in the dark and the light theme: 0 IconResolver lines, 0 log issues, the panel captured in the theme asked for, the Spy, Pick and Wipe menus captured, Revit.ini restored byte for byte. Captures for the owner: artifacts/task-350.09 (local). Learning: tools/smoke/README.md says how to capture an open menu (its own Popup HWND). Waiting on AC#3, the owner's approval (MANUAL-CHECKS item 2).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
pyRevit Tools for RAD·kit's buttons and menu items now have icons of their own, drawn with RAD·kit's Icon Helper from Material Design glyphs chosen to read like pyRevit's (pyRevit's are Icons8's, which may not be redistributed): a cog, a spy, a notebook and a typewriter, a filled circle, a pointing hand, a compass and a cube, a broom, a list with a magnifier; where pyRevit has no icon or repeats Wipe's broom, the glyph says what the item does. 124 PNGs (31 glyphs x 16/32 px x dark/light) are committed in the module repository (local only), and a headless test fails if an icon: lacks its PNGs. Start-up on 2025, 2026 and 2027 in both themes logs no missing icon. RAD·kit side: the smoke README says how to capture an open ribbon menu. Open: AC#3, the owner's approval of the captures.
<!-- SECTION:FINAL_SUMMARY:END -->
