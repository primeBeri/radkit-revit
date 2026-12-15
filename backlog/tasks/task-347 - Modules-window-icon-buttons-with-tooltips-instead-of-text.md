---
id: TASK-347
title: 'Modules window: icon buttons with tooltips instead of text'
status: To Do
assignee: []
created_date: '2026-12-15T12:06:56Z'
updated_date: '2026-12-15T12:20:29Z'
labels:
  - ui
  - must-v1
milestone: m-23
dependencies:
  - TASK-344
  - TASK-346
priority: medium
type: enhancement
ordinal: 41400
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner action (2026-12-15): the Modules window's text buttons take too much room. Its rows carry Reload or Retry, Disable or Enable, Open, Update and Remove, and its top bar Sort: Name, Sort: State, Install from file… and Available modules…. Icons with tooltips save the space.

UI Automation finds these buttons by name: screen readers, and smoke legs such as 312-1. A content-less button therefore needs an AutomationProperties.Name (wpf.md).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Every row and top-bar button shows an icon with a tooltip naming its action, and its state, e.g. Update 1.2.0 or Retry
- [ ] #2 Each button's AutomationProperties.Name is its action's name, so UI Automation and screen readers find it
- [ ] #3 Disabled buttons look disabled in both themes, and icons meet 3:1 contrast against their background in both themes
- [ ] #4 The smoke legs that click these buttons are updated and pass on every year
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
