---
id: TASK-329
title: >-
  A ribbon sync that throws leaves a module in Error holding its instance and
  any commands it registered
status: Done
assignee:
  - '@claude'
created_date: '2026-12-12T19:11:05Z'
updated_date: '2026-12-13T00:34:45Z'
labels:
  - bug
  - should-v1
milestone: m-19
dependencies: []
priority: low
ordinal: 33635
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-293. TrySyncRibbon (Reload, Retry, Enable, in-session update; TASK-308) catches a sync throw with SetError and keeps the instance: OnLoad returned, so it is classified ReleaseThenLoad and released only by Disable, Retry, Reload Modules or an update. A sync that threw part-way may have registered some proxies, so a button of a module in Error could run its command, the gap TASK-293 closed for OnRevitStartup. Consider releasing at once there too (ReleaseErrorInstance after TrySyncRibbon returns null), and check the TASK-308 GuardedSync tests' expectations.
<!-- SECTION:DESCRIPTION:END -->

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
1. TrySyncRibbon releases at once after a throw (ReleaseErrorInstance: panels hidden, commands dropped, OnUnload, ALC unloaded), as TASK-293 does after OnRevitStartup: the sync runs in a NoInlining helper so the release frame never holds the exception, and the release is guarded so one module's failure never stops the next. TDD: GuardedSync tests assert the instance got OnUnload, its commands are gone and Retry is LoadFresh; an update whose sync throws still gives OnUnload once and rolls back. 2. TASK-271's backstops (Reload Modules, an inactive update, Disable, Remove, Retry's ReleaseThenLoad) stay as defence in depth for a release that fails part-way; their tests build the held state directly. Comments that say the instance is kept are reworded. 3. Fast loop, format, CI matrix; Pass 1 review (Complex).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
TASK-293 Pass 1 review: once a sync throw also releases at once, ErrorRecoveryKind.ReleaseThenLoad, UpdateInactiveModule's releasable branch, the ReloadAll release loop and the LoadHoldingItsInstance test fixture's state become unreachable: remove them then, with the HoldingItsInstance_* tests (ModuleLifecycleTests).

Triage (Claude, TASK-293 finish): Bug Fixes, should-v1, low. The same gap TASK-293 closed for OnRevitStartup, reached only by a ribbon sync that throws (rare: the sync guards each action). When fixed, remove the code it makes dead (see the notes above).

Decision (review M-1): the TASK-293 review's note above proposed removing TASK-271's backstops (Reload Modules, an inactive update, Disable, Remove, Retry's ReleaseThenLoad) and the HoldingItsInstance_* tests once a failed sync releases at once. They stay: a release that throws part-way (InitiateUnload: the WPF scrub, Assemblies or Unload) is caught by ReleaseAfterFailure and leaves the module in Error still holding its instance, and without ReleaseThenLoad a retry would load it beside itself. Their tests set that state directly (TransitionTo), since no lifecycle path produces it. Pass 1: no Critical; I-1 (assert the commands are dropped) fixed and seen failing against master's loader; M-1 to M-3 fixed; the pre-existing double OnUnload of a part-way release is a draft.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A ribbon sync that throws (Reload, Retry, Enable, Reload Modules, an in-session update) now releases its module at once, as an OnRevitStartup that throws has since TASK-293: its panels hidden, its commands dropped (its ALC no longer registered, so no button of a module in Error runs), OnUnload, its ALC unloaded and its shadow copy deleted once collected. The sync runs in a NoInlining SyncRibbonOrSetError, so the release, which waits for the unload, never runs in the frame that caught the exception (loader.md); the guarded release (ReleaseAfterFailure) is shared with StartOrRelease, so one module's failure never stops the next. An update whose new version's sync throws is released once; the rollback finds it released, as before. TASK-271's backstops stay as defence in depth for a release that throws part-way (decision in the notes); their tests set that state directly. Tests: AssertSyncFailed (6 tests) asserts the hide, the dropped commands, OnUnload, no code held and LoadFresh, seen failing against master's loader; a hide that throws during the release still releases; an update guard. Verification: headless 1866, format clean, CI matrix; smoke 312-1 (in-session update) and 110-C (developer-mode reload) on every year. Review: Pass 1, no Critical; I-1 and M-1 to M-3 fixed; out-of-scope double OnUnload of a part-way release is TASK-336.
<!-- SECTION:FINAL_SUMMARY:END -->
