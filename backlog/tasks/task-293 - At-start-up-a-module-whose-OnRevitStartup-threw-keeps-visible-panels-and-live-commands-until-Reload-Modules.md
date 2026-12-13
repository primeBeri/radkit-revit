---
id: TASK-293
title: >-
  At start-up, a module whose OnRevitStartup threw keeps visible panels and live
  commands until Reload Modules
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T18:57:19Z'
updated_date: '2026-12-12T20:04:15Z'
labels:
  - bug
  - should-v1
milestone: m-19
dependencies: []
priority: low
ordinal: 33630
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-271 (Pass 1 review). DispatchRevitStartup sets Error but leaves the ribbon and CommandRegistry as they were, so its buttons stay visible and run commands of a module in Error. Disable, Reload Modules and an inactive update now release it (TASK-271); start-up itself does not. Decide: hide and unregister at once (giving OnUnload then), or keep and badge the panel.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A module whose OnRevitStartup throws, at start-up, Reload Modules, Reload, Retry, Enable or an in-session update, ends in Error with its panels hidden, its commands unregistered and its instance given OnUnload and released at once
- [x] #2 Retry then loads it fresh; a start-up or in-session update whose new version threw in OnRevitStartup still rolls back to the previous version
- [x] #3 Other modules start as before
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
Self-approved (owner's standing delegation; usage floor ok).
Decision (my call, the task's 'Decide'): hide and unregister at once, giving OnUnload then, not keep-and-badge. Every other Error path leaves no runnable button; a badge would leave a module in Error running commands.
Task 1 (Complex, TDD; rules: loader.md, updater.md (start-up updates)): RunOnRevitStartup returns whether OnRevitStartup returned, and is [NoInlining] so the module reference lives only in its frame; DispatchRevitStartup and SyncAndStart call ReleaseErrorInstance when it threw, after it returned (loader.md: never touch the module in the frame that waits). New tests: start-up dispatch (OnUnload once, Hide, commands unregistered, HoldsLoadedCode false, Classify LoadFresh, the other module Active), and a reload whose new instance throws. Existing TASK-271/105 tests reviewed one by one: the instance is released at the throw, so Disable, Reload Modules and Retry find nothing to release; update their wording and the ReleaseThenLoad expectation where it now reads LoadFresh.
Task 2: ErrorRecovery/ReleaseErrorInstance doc comments; design spec or docs if they describe the kept buttons.
Task 3: standard verification; in-Revit integration tier (tools/run-integration-tests.ps1: Retry_AModuleWhoseOnRevitStartupThrew..., Load_ThrowingModule...); smoke: Invoke-RadKitSmoke all legs on every year (the TASK-162 throw-on-startup legs cover the start-up rollback).
Task 4: Pass 1 by Radberi-ProductionReadiness (Complex task). Task 5: learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Tests: OnRevitStartupThrew_AtStartUp_ItsPanelsAreHidden_ItsCommandsDropped_AndItIsReleasedAtOnce and OnRevitStartupThrew_OnAReload_TheNewInstanceIsReleasedAtOnce seen failing first (UnloadCount 0), then passing. Ten existing tests updated where OnUnload now comes at the throw; the held-instance paths (still reached by a ribbon-sync throw, TASK-308) re-based on LoadHoldingItsInstance with their original assertions (Pass 1 I-1), plus a new Remove case. The in-Revit Retry test now expects LoadFresh (it failed first, then 56/56).
Verification: standard 1853 on 2025, 2026 and 2027, 0 warnings, format clean; in-Revit 56/56 on 2026; smoke task-162 on all three years: 162-1 (OnRevitStartup throws after a start-up update) to 162-4 PASS; 162-5 FAIL after 162-4 from a stale harness crash marker (TASK-330), PASS on all three run alone.
Review: Pass 1 (no Critical; I-1 held-instance coverage and I-2 the SDK doc fixed; M-3 stale comments, M-4 guarded release fixed; M-5 start-up cost noted; M-6 pre-existing, left); re-check passed; Pass 2 three nits applied. A tried HoldsLoadContext skip of the rollback's second hide was reverted: it left SettlingOneUpdateThrowsBeforeItsRollback's guard untriggerable, and hiding is idempotent.
Drafts: DRAFT-002 -> TASK-329, DRAFT-003 -> TASK-330 (both Bug Fixes, should-v1, low). Learning capture: the test-frame pinning trap (an out _ from TryGetModuleAlc keeps the ALC alive in Debug) is loader.md's existing frame rule, now with an IsRegistered helper beside the other NoInlining one; nothing new to record.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A module whose OnRevitStartup throws is now hidden, unregistered and released at once, instead of keeping its buttons visible and its commands live while in Error until a Disable, Reload Modules, Retry or update released it. This holds at start-up and on Reload Modules, Reload, Retry, Enable and an in-session update. Decision (the task's 'Decide'): release at once, giving OnUnload then, rather than keep and badge the panel: every other Error path leaves no runnable button. The release runs after RunOnRevitStartup (now NoInlining) has returned, so no frame that read the module waits for its unload, and a release that throws is logged without stopping the next module's start-up. Retry loads the module fresh; a start-up or in-session update whose new version throws there still rolls back to the previous version (in-Revit tests and smoke 162-1 on all three years). IRadKitModule's remarks (SDK XML docs) and the design spec say OnUnload now comes straight after the throw. Each throwing module now pays its release wait (a few GCs, about 100 ms) at start-up rather than at Retry or Disable. Follow-ups: TASK-329 (a ribbon-sync throw still holds the instance), TASK-330 (the smoke harness's stale crash marker between 162-4 and 162-5).
<!-- SECTION:FINAL_SUMMARY:END -->
