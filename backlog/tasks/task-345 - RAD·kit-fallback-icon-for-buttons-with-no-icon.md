---
id: TASK-345
title: RAD·kit fallback icon for buttons with no icon
status: To Do
assignee: []
created_date: '2026-12-15T12:06:52Z'
updated_date: '2026-12-15T12:20:28Z'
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
