---
id: TASK-362
title: >-
  A top-level separator in module.huml is accepted but never drawn, though
  RibbonPanel.AddSeparator exists
status: To Do
assignee: []
created_date: '2026-12-16T04:28:41Z'
updated_date: '2026-12-16T04:28:58Z'
labels:
  - bug
  - post-v1
  - ribbon
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 90212
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-305. module-manifest.md lists separator as a top-level button type and validation accepts it, but RibbonBuilder.BuildButton skips it ('use separators inside pulldown items only'), at start-up and in session, so an author's separator silently does nothing. Revit's API has RibbonPanel.AddSeparator() ('won't be shown if there are no items already added'). Fix: build it in BuildPanel with AddSeparator; then RibbonSyncPlanner.Added must plan an added separator again (TASK-305 made it plan nothing because nothing was built): in session it appends at the panel end, ApproximatelyPlaced. Until then module-manifest.md says it is not drawn.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A top-level separator is drawn with RibbonPanel.AddSeparator at start-up
- [ ] #2 One added in session is planned again (ApproximatelyPlaced, appended at the panel end), undoing TASK-305's skip
- [ ] #3 module-manifest.md no longer says it is not drawn
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
