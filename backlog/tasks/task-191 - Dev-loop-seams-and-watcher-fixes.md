---
id: TASK-191
title: Dev-loop seams and watcher fixes
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:39Z'
updated_date: '2026-12-09T04:01:32Z'
labels:
  - should-v1
milestone: m-13
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: enhancement
ordinal: 22000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The developer reload loop (V1-24, V1-49) has no headless tests: the pending-reload queue and prompt live in `DevReloadHandler`, `IconRefreshHandler` does not re-check Active as `rules/icons.md:42` says, and rebuilding `X.DrawingSet` prompts for `X.Draw`.

- **Tier (after decisions):** should-v1 · V1-24, V1-49 · Size M · Phase P1 · Owner legs: none
- **Depends on:** none
- **Decisions applied:** none
- **Source:** 06 §3 N-46 (03 CQ-34, CQ-39)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A Revit-free `PendingReloadQueue` and prompt builder are extracted from `DevReloadHandler`, with headless tests for coalescing, deferral and the Active/Error policy, including a regression test for TASK-065 (commit 29ee1d9)
- [x] #2 `IconRefreshHandler` re-checks Active, as `rules/icons.md:42` describes
- [x] #3 `DeveloperModeWatcher` matches on the directory path plus a separator, preferring the longest match, so rebuilding `X.DrawingSet` no longer prompts for `X.Draw` (headless router test)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Plan 2026-12-09 (Claude, owner-delegated overnight run). TDD, headless tier (`testing.md`, `loader.md`, `icons.md`). The new types carry no Revit or WPF fields.
1. (Complex) Core/Commands/PendingReloadQueue.cs, Revit-free:
   - Add, Remove, and Drain(operationInProgress, modules). In progress means nothing drained, nothing returned: the deferral.
   - Drain resolves to the still-Active records in queue order. Error, Disabled and the rest are skipped: the Active/Error policy, today's behaviour, now characterised.
   - DevReloadPrompt.Build(records) gives the content and the Reload / "Reload all" label.
   - DevReloadHandler uses both.
   - Tests cover coalescing, the TASK-065 regression (three modules queued before one drain are all prompted), deferral without draining, Error/Disabled/unknown skipped, Remove, and the prompt text.
2. (Standard) Core/Loader/ModuleChangeRouter.cs, Revit-free:
   - Route(changedPath, modules) gives the Active module whose DirectoryPath plus a separator prefixes the path, preferring the longest match (CQ-39: X.DrawingSet no longer routes to X.Draw).
   - IsActiveModuleDirectory(dir, modules).
   - DeveloperModeWatcher's DLL and PNG paths use Route; IconRefreshHandler.Execute skips icon dirs whose module is no longer Active (AC#2).
3. Validation:
   - the standard verification;
   - the Revit smoke for icons.md's leg: developer-mode, a DLL rebuild prompts and a PNG edit refreshes silently. I run it myself on 2026, if practical unattended; otherwise it is listed.
4. End-of-plan review: it has a Complex task, so Pass 1 by Radberi-ProductionReadiness.
5. Learning capture: icons.md:42 says "not headless-testable". Rewrite it to name the new tests (the sweep).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Revit smoke, icons.md leg, 2026-12-09 on Revit 2026.5 (26.5.0.55), with developer-mode and this branch's Release R26 Core. Claude ran it unattended (scratchpad legs191.ps1, built from the TASK-110 leg C); all 8 checks PASS:
- Revit ready.
- An AlphaModule DLL rebuild was routed to AlphaModule (1 'DLL debounce expired' line); the 'RAD·kit — Developer Reload' prompt was shown and accepted; Alpha reloaded (2 'Module loaded' lines) with no unload-timeout warning.
- A PNG edit was routed to AlphaModule and refreshed (2 'icon debounce expired' lines) with no prompt, and the new Active re-check skipped nothing.
- config.huml and the touched icon were restored.
2025 and 2027 were not run: the change is year-agnostic C# with no Revit API surface, and the headless suite runs on all three years.

Revit smoke after the review fix, 2026-12-09, Revit 2026.5 (26.5.0.55), Core rebuilt at b380018. The review's check 5: modules-directory set to "%APPDATA%/RadKit/Revit/{year}/Modules" (forward slashes; the log shows the mixed spelling C:\...\Roaming/RadKit/Revit/2026/Modules). All 9 checks PASS:
- modules scanned from the forward-slash folder;
- the DLL rebuild routed, prompted, accepted and reloaded, with no unload timeout;
- the PNG edit routed and refreshed with no prompt, and the Active re-check skipped nothing (before the fix it would have skipped every module).
config.huml was restored. The review's checks 1, 3 and 4 (a two-module batch, a disabled module's PNG, X.Draw against X.DrawingSet) are covered by headless tests over the same policy types the handlers call: the TASK-065 regression, IsActiveModuleIconDirectory, and the router tests.

Final, at b2d44df: standard verification R25/R26/R27 734/734 each, 0 warnings, format 0, betterleaks clean. Smoke leg re-run after Pass 2 on 2026.5: 8/8 PASS.

Review:
- Pass 1: one Important finding, fixed (the forward-slash icon re-check); minors fixed.
- Pass 2: S1–S4 applied; moving DevReloadPrompt to its own file skipped (cosmetic).

Drafts triaged:
- DRAFT-002 became TASK-235 (Mop-up, should-v1, 33470).
- DRAFT-003 became TASK-236 (Ideas, post-v1, 91700).

Learning capture: icons.md rewritten to name DevLoopTests (step 2 of the admission test: tests enforce the policy); paths: extended; no other copies found in the sweep.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The developer-reload loop gets headless seams and two fixes (N-46: CQ-34, CQ-39).
- PendingReloadQueue (Revit-free) owns the coalescing set, the in-progress deferral and the Active-only policy. DevReloadPrompt builds the combined prompt, and DevReloadHandler wraps both.
- ModuleChangeRouter.Route matches a changed file to the Active module whose folder holds it, up to a separator and preferring the longest match, so rebuilding X.DrawingSet no longer prompts for X.Draw.
- IconRefreshHandler re-checks Active, comparing like for like through one IconDirectoryOf helper. The review found that a GetDirectoryName round-trip would have skipped every refresh with a forward-slash modules-directory.
- 25 headless tests (the TASK-065 regression, an Add-against-Drain race that fails without the lock, routing and forward slashes).
- icons.md updated.
- Revit 2026.5 smoke passed three times, once with a forward-slash modules-directory.
- Out of scope, filed: TASK-235 and TASK-236.
<!-- SECTION:FINAL_SUMMARY:END -->
