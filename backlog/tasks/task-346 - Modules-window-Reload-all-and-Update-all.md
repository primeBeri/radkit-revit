---
id: TASK-346
title: 'Modules window: Reload all and Update all'
status: To Do
assignee: []
created_date: '2026-12-15T12:06:54Z'
updated_date: '2026-12-15T12:20:28Z'
labels:
  - ui
  - must-v1
milestone: m-23
dependencies: []
priority: medium
type: enhancement
ordinal: 41300
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner action (2026-12-15): the Modules window should offer Reload all and Update all, so the two bulk actions sit where modules are managed and not only on the ribbon. Owner decision on Update all: it opens Update Modules with every available update ticked, and the user confirms with Update, so they still see the versions and release notes. Reload all is today's Reload Modules: it unloads every module, rescans the folder and reloads, so it keeps the "save your model first" warning. The Core ribbon redesign reuses both.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Reload all in the Modules window does what the ribbon's Reload Modules does, warns to save first, and refreshes every row when it ends
- [ ] #2 Update all opens Update Modules with every available update ticked, Core included when offered; nothing is applied until the user presses Update
- [ ] #3 With nothing to update, Update all says so and opens nothing; under updates: "off" it says updates are turned off
- [ ] #4 Headless tests cover the ticking (every offer ticked, nothing else changed); a smoke on one year drives both buttons
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
