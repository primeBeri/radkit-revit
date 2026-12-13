---
id: TASK-253
title: Decide and document which Revit years a Core self-update updates
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T16:48:52Z'
updated_date: '2026-12-09T22:57:44Z'
labels:
  - must-v1
milestone: m-4
dependencies: []
priority: medium
ordinal: 30810
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Split from TASK-164 (AC#5), which needs an owner decision. Today Update Modules in Revit {year} stages only that year's Core from the bundle (Contents/{year}/); the other years keep their Core until Update Modules runs in them, where the same bundle is offered.

Options:
- **A. Stage every installed year** from the one bundle. One action updates all years, but Core must read each other year's installed version and minimum Bootstrap, and write into staging roots another running Revit may hold (TASK-172's lock is per year).
- **B. Only the running year updates; documented** (recommended). Matches the year-scoped design everywhere else (staging, config, modules); each year's own Bootstrap guards its own install; no new code. The user and admin documents (TASK-195, N-48) say that each year offers its own Core update.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The owner's decision (A or B) is recorded as a decision record
- [x] #2 If B: the user and admin documents (TASK-195) state that a Core update applies to the running Revit year only, and each year offers its own. If A: a task to implement it is created and placed
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. Decision record: the owner chose B (2026-12-09 evening).
2. installation.md: a Core self-update applies to the running year only; each year offers its own.
3. updater-core.md: one line, so that nobody designs cross-year staging.
4. TASK-195 gains a criterion that keeps the statement through its rewrite.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Decision recorded as decision-026: the owner chose B on 2026-12-09, after the TASK-164 merge. Written now, ahead of TASK-195's rewrite, in installation.md's new 'Core self-update: one Revit year at a time' section; TASK-195 gains a criterion to keep it. Checked against the code before writing:
- config.huml is shared by every year, so the section does not claim per-year sources;
- About shows the running Core's version and a staged-update line.
updater-core.md gains one line, so nobody designs a cross-year stage.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The owner chose option B: a Core self-update applies only to the Revit year it runs in, and each year offers its own update.

- **decision-026** records the choice with its context, consequences and the rejected option A. A would mean cross-year staging into roots another running Revit may hold.
- **docs/installation.md** has a new section, 'Core self-update: one Revit year at a time'. It says that Update Modules in a year updates that year's Core and that all years read the same sources. It also says when the staged Core is installed, that About shows each year's version and a waiting update, and that a Core which fails to start is put back.
- **TASK-195** gains a criterion, so its rewrite of the user documents keeps this statement.
- **updater-core.md** gains one line: stage and apply only the running year's Core.

No code changed. The standard verification is the PR's CI run.
<!-- SECTION:FINAL_SUMMARY:END -->
