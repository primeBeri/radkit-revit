---
id: TASK-366
title: 'Modules window: owner''s icon and layout changes'
status: To Do
assignee: []
created_date: '2026-12-16T11:21:26Z'
labels:
  - ui
  - icons
  - must-v1
milestone: m-20
dependencies: []
priority: medium
type: enhancement
ordinal: 41450
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner's answer to MANUAL-CHECKS (TASK-347, 2026-12-16):
- Disable: use a 'play disabled' style icon (a play glyph struck through) instead of the current one.
- Add from file and Available modules are too nondescript: replace them with one Add button that opens a text menu: 'Add from zip file' and 'Add from sources'.
- Update: use an 'upgrade' style icon, and use the same icon for the ribbon's Update All so both match.
- Align Add, Reload and Update to the right-hand side of the button row; the sort controls stay on the left.

Note: 'play_disabled' and 'upgrade' are Google Material Symbols names; Material.Icons 3.0.2 (Pictogrammers) has neither, so pick the closest glyph there, as the owner chose for v1 icons (e.g. a composed play-with-slash, or an arrow-up-over-bar such as TrayArrowUp/ArrowCollapseUp), and show the candidates in the captures.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Disable shows a struck-through play icon in both themes
- [ ] #2 A single Add button opens a menu with 'Add from zip file' and 'Add from sources', which do what the two old buttons did
- [ ] #3 Update in the Modules window and the ribbon's Update All use the same upgrade-style icon, on every year
- [ ] #4 Add, Reload and Update sit at the right of the row; the sort controls stay at the left
- [ ] #5 Captures in both themes for the owner's look (MANUAL-CHECKS)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
