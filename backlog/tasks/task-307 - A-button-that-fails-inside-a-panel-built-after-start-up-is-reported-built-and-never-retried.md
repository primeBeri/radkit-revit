---
id: TASK-307
title: >-
  A button that fails inside a panel built after start-up is reported built and
  never retried
status: To Do
assignee: []
created_date: '2026-12-11T05:32:07Z'
updated_date: '2026-12-16T00:08:23Z'
labels:
  - bug
  - ribbon
  - post-v1
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 90230
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-192 (review minor 8; predates it). BuildPanel catches a per-button failure and only logs it; SyncModuleButtons reports the panel 'new panel built' (Applied) and Own records the whole config as built, so later syncs never plan that button again. Fix: BuildPanel returns its failed buttons; report them RestartRequired and leave them out of the materialised config.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
