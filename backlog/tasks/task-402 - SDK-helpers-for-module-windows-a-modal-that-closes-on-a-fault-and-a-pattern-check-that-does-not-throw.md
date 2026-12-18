---
id: TASK-402
title: >-
  SDK helpers for module windows: a modal that closes on a fault, and a pattern
  check that does not throw
status: To Do
assignee: []
created_date: '2026-12-18T15:46:06Z'
updated_date: '2026-12-18T15:52:58Z'
labels:
  - post-v1
milestone: m-21
dependencies: []
priority: low
ordinal: 91500
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-350.10 (Production Readiness Pass 1, I1/I2). pyRevit Tools had to write both itself: (1) ShowModal(Window): ShowDialog in try/catch that closes the window and rethrows, so a fault in a module's modal frame does not leave an orphaned owned window (Core has the same fix for its own dialogs, TASK-393); (2) a regex check that rejects unfinished patterns without throwing, because each first-chance exception thrown in a module frame is kept by Revit's first-chance logger and can pin the module ALC (loader.md). Either could live in RadKit.Revit.SDK (Ui) so every module gets them; decide whether that's worth an SDK API surface before 1.0, or after.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Decide at the 1.0 retrospective whether the SDK offers a ShowModal-on-fault helper and a non-throwing regex check to modules; if yes, add them as default-free SDK API with tests, and move pyRevit Tools onto them
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
