---
id: TASK-370
title: >-
  An in-session update leaves {guid}.target until the next start; smoke 312's
  year check flags it
status: To Do
assignee: []
created_date: '2026-12-16T12:14:41Z'
updated_date: '2026-12-16T12:15:06Z'
labels:
  - bug
  - updater
  - must-v1
milestone: m-19
dependencies: []
priority: medium
type: bug
ordinal: 41700
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-366 (smoke 312-1 on 2026, 2026-12-16). Leg 312-1 passed, 11/11. The year check failed: added Staging\22222222-2222-2222-2222-222222222222.target. Since TASK-265 (#60), ModuleLoader.UpdateModule and UpdateInactiveModule call RememberInstalledFolder first. A successful in-session apply never deletes the record; only the next start's SweepRememberedFolders does. It is harmless, but every in-session smoke leg (312, and 346 when it applies) now leaves a file the harness counts. Fix one of two ways: (a) delete the record when the in-session apply commits (DiscardStaged-like), or (b) have the harness ignore a .target whose staged folder is gone. (a) is cleaner; the reconcile sweep stays as the backstop.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
