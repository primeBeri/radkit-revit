---
id: TASK-374
title: >-
  Headless tests: CommandRegistry's process-wide dictionaries are corrupted by
  parallel module loads, failing serial lifecycle tests
status: To Do
assignee: []
created_date: '2026-12-16T15:29:27Z'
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

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
