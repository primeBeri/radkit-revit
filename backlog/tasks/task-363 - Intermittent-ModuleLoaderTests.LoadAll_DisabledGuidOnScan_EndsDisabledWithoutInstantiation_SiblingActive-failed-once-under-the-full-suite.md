---
id: TASK-363
title: >-
  Intermittent:
  ModuleLoaderTests.LoadAll_DisabledGuidOnScan_EndsDisabledWithoutInstantiation_SiblingActive
  failed once under the full suite
status: Done
assignee:
  - '@claude'
created_date: '2026-12-16T08:37:50Z'
updated_date: '2026-12-16T15:54:54Z'
labels:
  - post-v1
  - test
milestone: m-20
dependencies: []
priority: low
ordinal: 90395
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-240 (standard verification, 2026-12-16). The R26 headless run failed this one test (2090/2091); its message was not kept (the verify script's filter kept only the name). It then passed 6/6 in isolation and 2/2 full R26 runs, and R25/R27 passed in the same verification. TASK-240 touches no loader code (build plumbing and docs). Ruled out: real per-year folders (the loader has no year, so no marker, staging or disabled-list file) and a shared GUID (BBBB..B2 appears only in this test). Still open: shared statics under parallel load (CommandRegistry, the shadow-copy root and its CleanStale, the default RibbonBuilderModuleSync). Next step: when it recurs, keep the assertion message; CI's TRX artifact has it.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The failure's most likely cause is identified and fixed, or the assertion message is kept for the next recurrence
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Resolved by TASK-374 (PR #79, 7ecc842), most likely; the original message was never kept, so this is inference from code, not proof. ModuleLoaderTests runs in the parallel phase. LoadModule moves a module to Active and then calls CommandRegistry.RegisterModuleAlc and RegisterModuleServices (ModuleLoader ~1609). While parallel classes loaded modules at once, that plain Dictionary was corrupted. The next write threw ('Operations that change non-concurrent collections...'), so the sibling this test asserts Active failed. TASK-374 caught the same corruption in PR #77's CI (two ModuleLifecycleTests) and made the stores concurrent. If this test fails again after 7ecc842, reopen with CI's TRX message: the cause is then something else.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Closed as resolved by TASK-374. The one failure (2090/2091, R26, during TASK-240) fits CommandRegistry's dictionaries being corrupted by parallel module loads. This test's sibling load registers with that registry right after reaching Active, so a corrupted registry fails it. TASK-374 (PR #79) made the stores concurrent, with a stress test seen red. No code change here. If the test recurs after 7ecc842, reopen with the CI TRX message.
<!-- SECTION:FINAL_SUMMARY:END -->
