---
id: TASK-301
title: >-
  The disabled-modules list is read-modified-written without a cross-process
  lock
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T02:04:51Z'
updated_date: '2026-12-16T04:19:05Z'
labels:
  - bug
  - post-v1
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 90200
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-171 (review Pass 1). Disable, Enable, Remove and FinishPendingRemovals load the year's disabled-modules.txt, change it and save it. Two same-year Revits doing so at once can lose one's change, and a failed Load is saved back as an empty set. The pattern predates TASK-171. Consider the staging lock or an atomic write with retry.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Disable, Enable, Remove's keep-disabled and FinishPendingRemovals change the year's disabled-modules list in one locked read-change-write (IDisabledModulesStore.Change), so two same-year Revits changing it at once both keep their change (headless test: concurrent changes all land)
- [x] #2 A list that cannot be read is left as it is, and the change is logged as not made, never saved back as an empty set (headless test)
- [x] #3 The write goes through a temporary file and a move, so an interrupted write never leaves a truncated list; a change that cannot get the lock in time is logged and not made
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
Task 1 (Standard, TDD): DisabledModulesStore.Change(path, change, wait, readLines seam): lock file {path}.lock (FileShare.None, DeleteOnClose, retry to 5 s), strict read (missing = empty; failure = abort, log), apply, write temp + File.Move(overwrite). IDisabledModulesStore: Change replaces Save; File/Session/Fake stores implement it. Static Save writes atomically (test seeding). Tests: change persists; concurrent changes from two threads all land; unreadable list untouched and Change false; lock held past the wait -> false, untouched; no .tmp/.lock left. Task 2 (Standard): ModuleLoader's four Load/Save pairs become Change calls; existing tests updated to Change. Task 3: validation R25/R26/R27 + format; in-Revit tier (LoaderIntegrationTests DisableThenEnable uses the file store) on one year; smoke not needed (no ribbon/startup UI change). Review: inline self-review against loader.md. Learning capture. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Validation: R25/R26/R27 0 warnings, headless 2043/2043 each (floor 2043); format clean; strict docs build clean; in-Revit tier 67/67 on 2026.5 (DisableThenEnable_RoundTripsTheModule and Remove_ActiveHappyModule through FileDisabledModulesStore). Negative run: with each change given its own lock file, ChangesMadeAtOnce_AllLand failed (the concurrent writes collided), so the test measures the lock. Inline self-review against loader.md: the lock file sits beside the year's list (year-scoped); FinishPendingRemovals runs under the staging lock and the list's lock is never held while taking the staging lock, so no lock-order inversion; the delegate held under the lock is a one-line set operation; worst case a 5 s wait on the UI thread while another Revit writes. Smoke: not needed (no start-up, ribbon or UI change; the in-Revit tier drives the real store). Learning capture: nothing to record (the lenient-Load vs strict-Change split is in the doc comments). No drafts.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Two Revits of one year can now disable and enable modules at the same time without losing a change, and a disabled-modules list that cannot be read is no longer wiped.

## What changed
- **The fault.** Disable, Enable, Remove (a removal kept disabled) and FinishPendingRemovals each loaded the year's `disabled-modules.txt`, changed it and saved it, with nothing in between.
  - Two same-year Revits doing so at once could drop one's change.
  - A read that failed was treated as an empty list and saved back, so one unreadable moment wiped every disable.
- **The fix: one locked read-change-write.** `IDisabledModulesStore.Change(Action<HashSet<Guid>>)` replaces `Save`. The file store:
  - takes `disabled-modules.txt.lock` (`FileShare.None`, deleted on close), waiting up to 5 s;
  - reads the list strictly: a missing list is empty, and an unreadable one aborts the change;
  - applies the change;
  - writes through a temporary file and a move, so an interrupted write never truncates the list.
  - A change it cannot make is logged and returns false. It never throws.
- **Unchanged:** `Load` stays lenient for the start-up scan, where unreadable means "load everything".
- **Callers:** ModuleLoader's four Load/Save pairs are single `Change` calls. FinishPendingRemovals' own catch is gone, since `Change` never throws.
- **Docs:** `docs/conventions/core-config.md` describes the lock.

## Tests
New headless tests:
- a change keeps the list;
- a missing list starts empty;
- 40 concurrent changes all land;
- an unreadable list is untouched and the change is not made;
- a held lock past the wait leaves the list untouched;
- only the list is left behind.

The concurrency test was shown failing with the lock disabled.
<!-- SECTION:FINAL_SUMMARY:END -->
