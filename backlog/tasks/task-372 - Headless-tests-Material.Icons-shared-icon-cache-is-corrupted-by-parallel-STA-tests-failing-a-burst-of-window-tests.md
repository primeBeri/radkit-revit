---
id: TASK-372
title: >-
  Headless tests: Material.Icons' shared icon cache is corrupted by parallel STA
  tests, failing a burst of window tests
status: Done
assignee:
  - '@claude'
created_date: '2026-12-16T14:12:47Z'
updated_date: '2026-12-16T14:29:09Z'
labels:
  - bug
  - tests
  - must-v1
milestone: m-19
dependencies: []
priority: high
ordinal: 41120
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-365 (R26 full suite, 2026-12-16). One full R26 run failed 6 window tests at once: 5 SelectFromListWindowTests and 1 OutputWindowChromeTests. Another run failed DialogScrollBarTests(SelectFromList) with InvalidOperationException: 'Operations that change non-concurrent collections must have exclusive access', at Material.Icons.MaterialIconDataProvider.Get from MaterialIcon.UpdateData. Material.Icons 3.0.2 caches each icon's data in a static Dictionary and its parsed WPF Geometry. Parallel STA tests insert into it concurrently and corrupt it, after which every icon lookup in the process fails. Revit runs all RAD·kit UI on one thread, so the product is unaffected. Fix: the headless test assembly disables the cache once (MaterialIconDataProvider.DisableCache) through an AssemblyFixture, as ProfileIsolation does. Upstream: a thread-safety issue for Material.Icons could be filed (a public post needs the owner's approval).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The headless test process keeps no shared Material.Icons cache, enforced by a test seen red first
- [x] #2 The full headless suite passes repeatedly on R26, the year that showed the burst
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
Task 1 (Standard, TDD): an assembly fixture turns Material.Icons' shared cache off in the headless test process, as ProfileIsolation and TestShadowCopySweep do. A test asserts the cache stays empty after an icon is created, red first. Task 2: validation, R25/R26/R27 plus three repeat R26 full runs; format; docs. Review: inline against testing.md. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Red first: the cache held 1 icon. Verified: R25/R26/R27 0 warnings, 2142/2142 each; three more full R26 runs clean; format 0; docs no issues. Inline review against testing.md: the fixture is headless-only, and production code is untouched. Learning capture: the test's failure message carries the rule; nothing for the rule files.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The headless suite failed a burst of unrelated window tests at once: one full R26 run lost 5 SelectFromListWindowTests and 1 OutputWindowChromeTests. A repeat caught the message: `InvalidOperationException: Operations that change non-concurrent collections must have exclusive access`, at `Material.Icons.MaterialIconDataProvider.Get`, called from `MaterialIcon.UpdateData`.

## Cause
Material.Icons 3.0.2 caches each icon's data, with its parsed WPF Geometry, in a static `Dictionary`. Revit runs every RAD·kit window on one thread. The headless suite runs each STA test on its own thread, so concurrent inserts corrupted the dictionary. After that, every icon lookup in the process failed.

## Change
- `MaterialIconCacheOff`, an assembly fixture, calls `MaterialIconDataProvider.DisableCache()` once before any test.
- Production keeps the cache, since it has a single UI thread.
- `IconGenerator` and its tests read `GetData`, which never touched the cache.

## Tests
- `MaterialIconCacheOffTests.TheTestProcess_KeepsNoSharedMaterialIconCache`: red before the fixture (the cache held the icon), green after.
- R25, R26 and R27: 0 warnings, 2142/2142.
- Three more full R26 runs (the year that showed the burst) were clean.
- Format and docs strict build pass.

## Upstream
A thread-safety issue could be filed with Material.Icons. That would be a public post, so it waits for the owner's OK.
<!-- SECTION:FINAL_SUMMARY:END -->
