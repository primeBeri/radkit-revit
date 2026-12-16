---
id: TASK-309
title: A module folder renamed in session collides with its own hidden panels
status: To Do
assignee: []
created_date: '2026-12-11T05:32:08Z'
updated_date: '2026-12-16T03:40:34Z'
labels:
  - bug
  - ribbon
  - post-v1
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 90240
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-192 (review out-of-scope a; predates it). ModuleRibbonRegistry keys state by folder, so a renamed folder gets a fresh ModuleRibbonState; BuildModuleRibbon then reuses the old hidden panel via GetRibbonPanels without setting Visible = true, and re-adding its buttons throws 'The name already exists' (the registry is per panel). Fix: key by GUID plus folder, or show and diff a reused panel instead of building into it.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
