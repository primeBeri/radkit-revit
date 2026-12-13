---
id: TASK-161
title: Loader ribbon seam, so the module lifecycle runs headless
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:41Z'
updated_date: '2026-12-07T22:39:27Z'
labels:
  - must-v1
milestone: m-4
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: chore
ordinal: 20200
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
`ReloadModule`, `UpdateModule`, `DisableModule`, `EnableModule` and `ReloadAll` call the ribbon statics directly, so the module lifecycle, including the RolledBack and StagedForRestart outcomes, can only be tested inside Revit. This seam is first on the r0 critical path: N-04, N-07, N-08, N-15 and N-47 build on it.

- **Tier (after decisions):** must-v1 · V1-08, V1-11 · Size M · Phase P1 · Owner legs: none
- **Depends on:** none
- **Decisions applied:** none
- **Source:** 06 §3 N-06 (03 CQ-06)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 `ReloadModule`, `UpdateModule`, `DisableModule`, `EnableModule` and `ReloadAll` reach the ribbon only through an internal `IModuleRibbonSync`, injected like `IModuleActivator`; the default implementation wraps today's statics, so behaviour does not change and the in-Revit suite still passes on 2026
- [x] #2 Headless tests with fakes cover the RolledBack and StagedForRestart outcomes, reload from Error, and Disable/Enable
- [x] #3 The ‘in-Revit only’ wording in `rules/loader.md:34-37` is updated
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
1. Add internal IModuleRibbonSync (HidePanels, SyncButtons, RestorePanels) + default RibbonBuilderModuleSync in Loader/IModuleRibbonSync.cs; inject as 4th optional ModuleLoader ctor param; route ReloadAll, ReloadModule, FinishReload, UpdateModule, DisableModule, EnableModule through it (CommandRegistry stays direct). ModuleLoader drops Autodesk.Revit.UI. TDD: DisableModule headless test red first.
2. Headless lifecycle tests with fakes (ModuleLifecycleTests, AlcCollectionTestGroup): RolledBack (HappyFixture files on disk, fake activator throws for staged version), StagedForRestart (activator pins the ALC), reload from Error via ReloadAll + characterisation of ReloadModule-on-Error no-op (TASK-105 changes it), Disable/Enable incl. Error-state disable. Shared LoaderTestDoubles.cs.
3. Update loader.md:34-37 headless-safe wording; sweep docs/conventions/testing.md and history.
4. Validation: standard verification R25+R26, in-Revit tier on 2026; manual legs for smoke window 1 (Disable/Enable/Reload in Module Management, Reload Modules, in-session update) on 2025/2026/2027.
5. End-of-plan review: Radberi-ProductionReadiness Pass 1.
6. Learning capture (admission test).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
- Seam: IModuleRibbonSync (HidePanels, SyncButtons, RestorePanels) + RibbonBuilderModuleSync in Loader/IModuleRibbonSync.cs; ModuleLoader 4th optional ctor param; ModuleLoader names no Autodesk type. CommandRegistry stays outside the seam.
- Tests: ModuleLifecycleTests, 12 headless cases (AlcCollectionTestGroup); shared doubles in LoaderTestDoubles.cs. Red proof: with the default sync injected, 8 of 9 original cases failed on FileNotFoundException RevitAPIUI.
- Pass 1 review: no Critical/Important. Fixed: failed-load shadow-copy leak in the RolledBack test, an added BOM, ribbon calls pinned to record state, 3 extra cases, a test rename.
- Verification: standard verification R25 + R26 502/502, 0 warnings, format clean; in-Revit tier on 2026 12/12 (incl. DisableThenEnable, Reload, UpdateModule in-session).
- Smoke window 1 legs (decision-018), 2025/2026/2027: Module Management Disable then Enable (panels hide/return, command runs); enable a module disabled at startup (panels built first time); Reload Modules with a button added/removed (diff applies); dev-reload a single module; in-session update ends Updated.
- Drafts: DRAFT-002 (failed OnLoad leaves its ALC and shadow copy), DRAFT-003 (fixture shadow-copy leak in older tests), DRAFT-004 (loader.md over budget).

Manual legs (owner, 2026-12-07): all five passed on Revit 2025 and 2026. 2027 not run: RAD·kit does not build for 2027 yet (N-63/TASK-155, N-58/TASK-154); the 2027 legs fall to smoke window 1 after those. Observation: a module disabled at startup whose tab has no other panels shows no ribbon on re-enable — pre-existing (not caused by this PR), captured as a draft.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## Summary

`ModuleLoader` now reaches the ribbon only through an internal `IModuleRibbonSync` (`HidePanels`, `SyncButtons`, `RestorePanels`), injected as a fourth optional constructor parameter, like `IModuleActivator`. So reload, update, disable and enable all run headless with a fake. The default `RibbonBuilderModuleSync` wraps the previous `RibbonBuilder` calls unchanged, including `EnableModule`'s restore-or-build branch and its `is UIApplication` check, and `ModuleLoader` no longer names any `Autodesk.Revit` type. `CommandRegistry` stays outside the seam: it is Revit-free, and the tests rely on the real registry.

- **AC#1:** all eight ribbon call sites go through the seam; the call order is unchanged (hide → unregister → unload; sync before `OnRevitStartup`). The in-Revit suite passes 12/12 on 2026.
- **AC#2:** `ModuleLifecycleTests`, 12 headless cases (non-parallel ALC group), cover:
  - Updated, **RolledBack** (real fixture files on disk, the new version throws in `OnLoad`) and **StagedForRestart** (the activator pins the ALC, so the bounded GC wait times out).
  - Reload from Error via `ReloadAll`. `ReloadModule` on an Error module is pinned as today's no-op; TASK-105 changes that.
  - Disable/Enable, including Error-state disable and failed re-loads.
  - The fake records the module state at each call, so hide-before-unload is asserted.
  - Red proof: with the default sync injected, 8 of the 9 original cases fail on `FileNotFoundException: RevitAPIUI`.
- **AC#3:** `loader.md` marks the whole loader headless-safe behind the seam and names the failure signature; the history entry records the change and the rejected alternative.

Test doubles moved to `LoaderTestDoubles.cs`.

## Verification

- Standard verification for 2025 and 2026: 502/502 headless tests, 0 warnings, `dotnet format` clean.
- In-Revit tier on 2026: 12/12, including `DisableThenEnable`, `Reload` and `UpdateModule_SwapsInSession`.
- End-of-plan review: Pass 1 found no Critical or Important issues, and its minor points were fixed. They included a failed-load shadow-copy leak in the RolledBack test and an added BOM. Pass 2's six test-only simplifications were applied.

## Manual legs (smoke window 1, decision-018), on 2025, 2026 and 2027

1. In Module Management, Disable then Enable a module (panels hide and return).
2. Enable a module that was disabled at startup (its panels are built for the first time).
3. Reload Modules with a button added and another removed (the diff applies).
4. Dev-reload a single module.
5. An in-session update ends Updated.

## Follow-ups (promoted)

- **TASK-207** (m-4, should): a failed `OnLoad` leaves its ALC and shadow copy.
- **TASK-208** (Mop-up): older headless tests leak fixture shadow copies.
- **TASK-209** (Mop-up): condense `loader.md` under its 8 KB budget.
<!-- SECTION:FINAL_SUMMARY:END -->
