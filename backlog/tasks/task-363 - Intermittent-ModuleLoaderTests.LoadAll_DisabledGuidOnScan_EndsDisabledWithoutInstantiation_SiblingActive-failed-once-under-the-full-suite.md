---
id: TASK-363
title: >-
  Intermittent:
  ModuleLoaderTests.LoadAll_DisabledGuidOnScan_EndsDisabledWithoutInstantiation_SiblingActive
  failed once under the full suite
status: To Do
assignee: []
created_date: '2026-12-16T08:37:50Z'
updated_date: '2026-12-16T08:38:01Z'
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

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
