---
id: TASK-359
title: >-
  Ribbon toggle state: a module cannot show a command's on or off state on its
  button
status: To Do
assignee: []
created_date: '2026-12-16T02:06:23Z'
updated_date: '2026-12-16T03:40:42Z'
labels:
  - ribbon
  - sdk-contract
  - post-v1
milestone: m-21
dependencies: []
ordinal: 90375
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-350.04. pyRevit's toggles (Tab Colouring and others) show their state on the button's icon. module.huml has no toggle type (push, pulldown, split-button, stack, resource-link, separator, slideout), and the SDK gives a module no call to change its button's icon or text. The Tab Colouring port can say its state in the tooltip and the Output window instead; a visible state needs a 'toggle' button type or an SDK call, either a new 1.x contract.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (Claude, TASK-350.04): promoted to Ideas. Not needed for v1: the Tab Colouring port says its state in the tooltip and the Output window. A toggle type or SDK call is a new 1.x contract, so it waits for the owner's call on whether pyRevit toggles need a visible state.
<!-- SECTION:NOTES:END -->
