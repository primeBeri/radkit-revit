---
id: TASK-374
title: >-
  Headless tests: CommandRegistry's process-wide dictionaries are corrupted by
  parallel module loads, failing serial lifecycle tests
status: Done
assignee:
  - '@claude'
created_date: '2026-12-16T15:29:27Z'
updated_date: '2026-12-16T15:46:12Z'
labels:
  - bug
  - tests
  - must-v1
milestone: m-19
dependencies: []
priority: high
type: bug
ordinal: 41130
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-373 (PR #77's CI, R25 job, 2026-12-16). Two ModuleLifecycleTests failed (ReloadModules_ARibbonSyncThatThrows_ErrorsThatModuleOnly_AndStartsTheRest, ReloadModules_APanelHideThatThrows_StillUnloadsRescansAndStartsEveryModule) with InvalidOperationException 'Operations that change non-concurrent collections must have exclusive access', at CommandRegistry.UnregisterModule from ModuleLoader.ReloadAll. The PR changed one smoke script, so this is unrelated to it. CommandRegistry keeps its stores in AppDomain data, shared by every ALC and every thread. In Revit only the UI thread writes them. In the headless suite, the parallel phase's ModuleLoaderTests, ModuleIdentityTests, ModuleVersionCheckTests and ModuleLoaderConcurrencyTests each load modules (RegisterModuleAlc, RegisterModuleServices) at once. That corrupts the dictionaries, and the serial AlcCollectionTestGroup tests fail on their next write. Same class as TASK-372. Fix: make the stores ConcurrentDictionary and lock GetOrCreate, with the key versions bumped. A parallel stress test should fail first. The alternative, moving five classes into the serial group, is slower and leaves the trap for the next test class.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Registering and unregistering modules from many threads at once leaves CommandRegistry whole, shown by a test seen red first
- [x] #2 The in-Revit tier passes on 2026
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
Task 1 (Standard, TDD): CommandRegistry's five AppDomain stores become ConcurrentDictionary, GetOrCreate locks creation, and the key versions are bumped. A parallel stress test is seen red first. Task 2: validation, R25/R26/R27, format, docs; the in-Revit tier on 2026 (dispatch reads the registry). Review: inline against commands.md and testing.md. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Red 3/3 (CI's message), green 3/3. Verified: R25/R26/R27 0 warnings, 2144/2144; after rebasing onto #77/#78, R26 2146/2146; format 0; docs no issues; in-Revit R26 75/75. Inline review: commands.md (dispatch reads the registry; behaviour unchanged on one thread); the load wall is unchanged (UIApplication stays a property, not a field). Learning capture: the stress test's message names the rule; nothing for the rule files.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
`CommandRegistry`'s stores are now concurrent, so parallel module loads in the headless suite no longer corrupt them.

## Cause
`CommandRegistry` keeps its stores in AppDomain data, so the whole process shares one of each, across every ALC and thread. In Revit only the UI thread writes them.

The headless suite's parallel phase is different. `ModuleLoaderTests`, `ModuleIdentityTests`, `ModuleVersionCheckTests` and `ModuleLoaderConcurrencyTests` each load modules at the same moment, through `RegisterModuleAlc` and `RegisterModuleServices`. That corrupted the plain `Dictionary`s.

The serial `AlcCollectionTestGroup` tests then failed on their next write. PR #77's CI showed it: two `ModuleLifecycleTests` failed at `CommandRegistry.UnregisterModule` with "Operations that change non-concurrent collections must have exclusive access". This is the same class of bug as TASK-372.

## Change
- The five stores are `ConcurrentDictionary`s, and `UnregisterModule` uses `TryRemove`.
- `GetOrCreate` locks around creating a store, so two threads can't both create one and lose one's writes.
- Every store key's version is bumped (`ProxyEntries.v3`, the others `.v2`). A store of the old type under an old key is then never read as the new type.
- The class comment explains why.

Moving the five test classes into the serial group was rejected: it slows the suite and leaves the trap for the next class that loads a module.

## Tests
- `CommandRegistryConcurrencyTests.ModulesRegisteredAndUnregisteredFromManyThreadsAtOnce_LeaveTheRegistryWhole`: red 3/3 against the plain dictionaries, with CI's exact message; green 3/3 with the fix, alongside the 128 lifecycle tests.
- R25, R26 and R27: 0 warnings, 2144/2144 before the rebase; R26 2146/2146 after rebasing onto #77 and #78. Format and docs strict build pass.
- In-Revit tier on 2026: 75/75. Command dispatch reads the registry.
<!-- SECTION:FINAL_SUMMARY:END -->
