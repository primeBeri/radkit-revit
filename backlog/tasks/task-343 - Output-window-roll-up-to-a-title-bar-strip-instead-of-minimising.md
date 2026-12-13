---
id: TASK-343
title: 'Output window: roll up to a title-bar strip instead of minimising'
status: To Do
assignee: []
created_date: '2026-12-13T12:19:47Z'
labels:
  - post-v1
milestone: m-21
dependencies: []
priority: low
ordinal: 90370
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-133 (owner decision A, 2026-12-13). The Minimise button is removed for 1.0; the owner wants a roll-up later: the window collapses to its title bar in place (as some palettes do), keeping it on screen and recoverable, with the state remembered per session.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A roll-up control on the Output & Log window collapses it to its title bar and restores it
- [ ] #2 A rolled-up window is restored by the ribbon button, a command's traceback and new output, as a minimised one was (TASK-133)
- [ ] #3 Works in both themes on 2025, 2026 and 2027
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
