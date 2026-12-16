---
id: TASK-311
title: Track every leaked ALC of a module, not only the oldest
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T06:11:31Z'
updated_date: '2026-12-16T06:38:17Z'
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

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A record tracks every ALC an unload or a failed load's release left alive; HoldsLoadedCode is true while any is (headless: two leaks, the first collected)
- [x] #2 A retry after two leaks, the first collected, keeps the shadow copy the second still runs from (headless loader test, red under the old one-slot semantics)
- [x] #3 Reads never mutate the list (safe off the UI thread); collected references are dropped when one is tracked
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
Task 1 (Standard, TDD): ModuleRecordState.LoadContextWeakRef becomes a private list with TrackLeakedLoadContext (prunes collected, adds once), LeakedLoadContexts and AnyLeakedLoadContextAlive (read-only, under a lock); HoldsLoadedCode reads it; ReleaseFailedLoad and UnloadModule track every leak; LoadAndRestore's delete guard reads it. FakeModuleActivator.ReleasePinned lets a test end one leak while another lives. Tests: record-level (two leaks, all collected, tracked twice) and loader-level (install, a reload whose load fails leaks two ALCs, the first released, a successful retry keeps the second's copy), red with the old guard put back. loader.md line. Task 2: validation R25/R26/R27 + format; in-Revit on 2026. Review: inline against loader.md. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Placed by TASK-302's finish (owner delegation): Bug Fixes, low, post-v1 — needs two leaks of one module in one session plus a guarded shadow-copy delete. Related: TASK-303 (loading beside a leaked ALC).

Validation: R25/R26/R27 0 warnings, headless 2064/2064 each (floor 2064); format clean; in-Revit on 2026.5 70/70. Red: the loader test, with the old 'track only when none is alive' guard put back in a temporary copy, failed at 'the second leak is still alive' (restored after). A first version drove Disable/Enable and failed for another reason (Enable refuses a timed-out unload), so it was rewritten around the TASK-207 retry path the task names. Inline self-review against loader.md. Learning capture: loader.md line updated; nothing new. No drafts.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A module record now tracks every load context its unloads have leaked, not only the oldest. While any leaked context is alive, its shadow copy is kept and the module still counts as holding code.

## What changed
- **The fault.**
  - `ModuleRecordState.LoadContextWeakRef` was one slot that kept the oldest live ALC, so a second leak in the same session went untracked.
  - Once the first was collected, `HoldsLoadedCode` went false while the second was still alive.
  - A retry's `LoadAndRestore` then deleted the shadow copy that ALC still ran, and lazily loaded, from.
  - The path that reaches this is a failed load pinned by its exception (TASK-207), which needs no restart. Enable is not affected: it refuses a timed-out unload.
- **The fix.** The slot becomes a list on the record:
  - `TrackLeakedLoadContext` drops collected references and adds a live one once;
  - `LeakedLoadContexts` and `AnyLeakedLoadContextAlive` only read, under a lock, so the update planner can read them off the UI thread;
  - `HoldsLoadedCode` is true while any tracked context is alive;
  - `ReleaseFailedLoad` and `UnloadModule` track every leak, beside older ones, and `LoadAndRestore`'s delete guard reads the list.
- **Test double.** `FakeModuleActivator.ReleasePinned` ends one simulated leak while another goes on.
- **Rule.** `loader.md`'s line on `ReleaseFailedLoad` names the list.

## Tests
- **Record-level:**
  - with two leaks and the first collected, the record still holds code;
  - with every leak collected, it holds none;
  - a leak tracked twice counts as one.
- **Loader-level:** `TwoLeaksOnOneRecord_TheFirstCollected_ARetryKeepsTheCopyTheSecondRunsFrom`.
  - An install, then a reload whose load fails, leaks two ALCs. The first is released and collected, then a retry succeeds; the second ALC's copy must still exist.
  - With the old one-slot guard put back, it failed at "the second leak is still alive".
- Three existing tests now call `TrackLeakedLoadContext` instead of setting the slot.
<!-- SECTION:FINAL_SUMMARY:END -->
