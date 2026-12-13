---
id: TASK-341
title: Manifest XML docs disagree with behaviour in five places
status: To Do
assignee: []
created_date: '2026-12-13T02:56:50Z'
updated_date: '2026-12-13T02:57:10Z'
labels:
  - should-v1
  - docs
milestone: m-20
dependencies: []
priority: low
ordinal: 34160
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-085 (writing docs/conventions/module-manifest.md against the code). 1) PulldownItem.Name says 'unique within the pulldown' and ButtonConfig.Name says uniqueness is 'not validated here', but ModuleManifest.Validate hard-fails a duplicate name anywhere in a panel (TASK-103). 2) PulldownItem.Availability says push items only; RibbonBuilder also honours it on resource-link items (TASK-097). 3) ModuleManifest.Highlight says 'top-level buttons'; whether items and stacked children inherit it is not stated. 4) ValidateRibbon warns for a split-button with no items but not for an empty pulldown. 5) huml.md says a bad stack or split-button is 'skipped'; ValidateRibbon only warns and the builder skips (unverified). Fix the XML docs (and 4 if it is a gap), keeping module-manifest.md in step.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
