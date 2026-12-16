---
id: TASK-313
title: Start-up scan owns every pending update journal, not only this start's applies
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T08:38:40Z'
updated_date: '2026-12-16T07:02:54Z'
labels:
  - bug
  - loader
  - updater
  - post-v1
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 90260
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-303 (review M1). The start-up scan loads with ownsPendingApply: true, so it owns every pending journal: (a) another same-year Revit mid in-session UpdateModule holds the staging lock; this Revit waits 15 s (App.cs), skips reconcile, and its scan loads the folder being swapped; (b) EnsureModulesDirectory fails, reconcile and the scan are skipped, and the first Reload Modules counts as the start-up scan. Not a regression (the scan always loaded these). Fix: pass this start's pending GUIDs (App._pendingStartupUpdates) into the start-up scan and own only those; an unrecovered journal is then refused at start-up too (updater.md: never apply a GUID whose journal is still open).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The start-up scan owns only the journals of this start's pending updates; any other pending journal is refused at start-up with the TASK-303 message
- [x] #2 Headless test: a foreign pending journal at start-up refuses the module; this start's swap-done still loads
- [x] #3 With the reconcile skipped (no StartupApplies), the start-up scan owns no journal, so the first Reload Modules after a missing modules folder is no exception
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
Task 1 (Standard, TDD): ModuleLoader.StartupApplies (set by App from _pendingStartupUpdates just before LoadModules, which runs after Reconcile and before ResolveStartupUpdates); LoadAllWithoutStartup passes it to LoadModule only on the first scan; the TASK-303 guard owns a pending journal for those GUIDs only. Headless: the start-up confirm test now declares its apply; a theory (begin/backup-done/swap-done) refuses a journal this start does not own with PendingApplyMessage, loading nothing; red with the property unused. updater.md line. Task 2: validation R25/R26/R27 + format; smoke leg 162 (start-up updates) on 2025/2026/2027. Review: inline against updater.md and loader.md. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Validation: R25/R26/R27 0 warnings, headless 2067/2067 each (floor 2067); format clean. Smoke on 2025, 2026 and 2027: leg 162 (162-1 to 162-5, start-up updates incl. a confirmed apply and a crash restore) PASS. In-Revit tier: not run (the start-up path is the smoke's; loader logic headless). Inline self-review against updater.md and loader.md. Learning capture: updater.md line (own a pending journal only from its own apply; the start-up scan owns StartupApplies). No drafts.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
At start-up, a module whose update another Revit is still applying is now refused, with the Retry message, instead of being loaded from a folder that may be half swapped. The start-up scan now owns only the updates this start's own reconcile began.

## What changed
- **The fault.** The first scan loaded with `ownsPendingApply: true`, so it owned every pending update journal. Two cases loaded a folder that could be missing, half swapped, or about to be rolled back:
  - **Another Revit was mid-update.** A same-year Revit in the middle of an in-session update held the staging lock. This start waited 15 s, skipped reconcile, and its scan loaded the folder being swapped.
  - **Reconcile was skipped.** When `EnsureModulesDirectory` failed, reconcile and the scan were both skipped, so the first Reload Modules counted as the start-up scan.
- **The fix.**
  - `ModuleLoader.StartupApplies` holds the GUIDs of this start's pending updates. App sets it from `_pendingStartupUpdates` just before `LoadModules`, which runs after Reconcile and before `ResolveStartupUpdates`, so the list is exactly what the reconcile began.
  - Only the first scan passes the set, and the TASK-303 guard owns a pending journal for those GUIDs only.
  - Any other pending journal is refused at start-up with `PendingApplyMessage` ("…press Retry"), and nothing loads.
  - When reconcile was skipped the set is empty, so the scan owns nothing.
- **Rule.** `updater.md` says to load a module whose journal is pending only from its own apply.

## Tests
- `Scan_AModuleWhoseUpdateIsBeingConfirmed_LoadsTheNewVersion` now declares its apply as this start's.
- A new theory, for `begin`, `backup-done` and `swap-done`: a journal this start does not own leaves the module in Error with the TASK-303 message, with no instance made and no load context held. It was red with the property added but unused.
<!-- SECTION:FINAL_SUMMARY:END -->
