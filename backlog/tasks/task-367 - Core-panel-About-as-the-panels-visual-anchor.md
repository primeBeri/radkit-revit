---
id: TASK-367
title: 'Core panel: About as the panel''s visual anchor'
status: To Do
assignee: []
created_date: '2026-12-16T11:21:28Z'
labels:
  - ribbon
  - must-v1
milestone: m-20
dependencies: []
priority: low
type: enhancement
ordinal: 41650
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner's answer to MANUAL-CHECKS (TASK-349, 2026-12-16): 'I like it. I feel maybe the about button should either be the first or last button as a visual anchor.' Claude's call: last, so the panel reads Output Log, Modules, Links, About; About closes a panel, as in most applications' Help menus. The owner can say first instead.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 About is the last button of the RAD·kit Core panel on every year
- [ ] #2 The ribbon capture in both themes shows the new order
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
