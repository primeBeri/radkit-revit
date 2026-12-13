---
id: TASK-118
title: >-
  Introduce IModuleActivator/ICommandActivator injection seam to unblock the
  last loader test
status: To Do
assignee: []
created_date: '2026-06-21 22:24'
updated_date: '2026-06-22 07:09'
labels:
  - testability
  - loader
  - tech-debt
milestone: m-10
dependencies:
  - TASK-020
priority: medium
ordinal: 45000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** After TASK-020 made `ModuleLoader` constructible/exercisable headless, three of the four loader tests are green. The fourth — `ModuleLoaderTests.LoadAll_ModuleOnLoadThrows_SetsModuleToErrorState` — remains `[Fact(Skip=…)]` because `ModuleLoader` instantiates modules via `Activator.CreateInstance` with no injection seam, so an `IRadKitModule` whose `OnLoad()` throws cannot be supplied without a real compiled module DLL.

**Outcome:** Introduce `IModuleActivator` (and, per the review, `ICommandActivator` for `RadKitCommandProxy`) with a default reflection-based implementation used in production, injectable in tests. This lets a fake/throwing `IRadKitModule` be loaded so LOAD-04 (module error isolation: OnLoad throws → `ModuleState.Error`, other modules still reach `Active`) can be verified headless.

**Handoff context:** Default impl wraps the current `Activator.CreateInstance(entryType)` path in `ModuleLoader.LoadModule`. Keep production behaviour identical. Un-skip the test once the seam exists.

Ref: `.Analysis/Review_20260621.md` §3.3 and Roadmap Phase 1.2. Companion to TASK-020.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A default reflection-based IModuleActivator is used by ModuleLoader in production with behaviour identical to today's Activator.CreateInstance path
- [ ] #2 ModuleLoader accepts an injected IModuleActivator for tests (constructor or property seam)
- [ ] #3 LoadAll_ModuleOnLoadThrows_SetsModuleToErrorState is un-skipped and passes headless using a fake throwing IRadKitModule
- [ ] #4 Existing unit test suite remains green; manual Revit smoke test unaffected
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Superseded by TASK-021 (2026-06-22). TASK-021 introduced both IModuleActivator and ICommandActivator seams AND un-skipped `LoadAll_ModuleOnLoadThrows_SetsModuleToErrorState` using a fake throwing IRadKitModule via the seam — exactly this task's scope. Archived as a duplicate; no work remaining.
<!-- SECTION:NOTES:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [ ] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [ ] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
