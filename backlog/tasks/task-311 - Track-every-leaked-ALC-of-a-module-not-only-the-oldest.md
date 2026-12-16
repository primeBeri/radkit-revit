---
id: TASK-311
title: Track every leaked ALC of a module, not only the oldest
status: To Do
assignee: []
created_date: '2026-12-11T06:11:31Z'
updated_date: '2026-12-16T03:40:34Z'
labels:
  - bug
  - loader
  - post-v1
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 90250
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-302 (its implementation note, from TASK-105's review). ModuleRecordState.LoadContextWeakRef is one slot that keeps the oldest live ALC. Two leaks on one record in one session leave the second untracked; if the first is then collected, HoldsLoadedCode goes false and a guarded shadow-copy delete (RetryFromError, Enable's LoadAndRestore) can remove files the untracked ALC still loads lazily (its locked DLL survives, its other assemblies may not). Fix: a list of weak references, pruned of collected ones; HoldsLoadedCode is any alive. Headless test with two leaked fakes.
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
Placed by TASK-302's finish (owner delegation): Bug Fixes, low, post-v1 — needs two leaks of one module in one session plus a guarded shadow-copy delete. Related: TASK-303 (loading beside a leaked ALC).
<!-- SECTION:NOTES:END -->
