---
id: TASK-315
title: HidePanels throws are unguarded in Reload Modules and Reload
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T09:07:44Z'
updated_date: '2026-12-11T10:11:40Z'
labels:
  - bug
  - loader
  - ribbon
  - should-v1
milestone: m-19
dependencies: []
priority: medium
ordinal: 33377
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-308 (review). ModuleLoader.ReloadAll's unload loop calls _ribbonSync.HidePanels per Active module with no try: one throw aborts Reload Modules mid-unload (earlier modules Unloaded, later ones Active, nothing rescanned). ReloadModule calls HidePanels before UnloadModule: a throw escapes to the caller with the record Active and its panels part-hidden. Same class as TASK-308. Fix: guard each HidePanels (log a Warning and go on: hiding is cosmetic, the unload is what matters); headless tests via FakeModuleRibbonSync.ThrowOnHide.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A HidePanels throw in Reload Modules' unload loop is logged and every module is still unloaded, rescanned and loaded; headless test via FakeModuleRibbonSync.ThrowOnHide
- [x] #2 A HidePanels throw in ReloadModule is logged and the reload goes on; headless test
- [x] #3 Every other HidePanels call before an unload (UpdateModule, Disable and Remove, the release of an Error instance) is guarded the same way; the rollback's stays unguarded, as its throw already ends as 'not finished'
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
## Design
- **One guarded hide, `TryHidePanels(record, caller)`.** A throw is logged as a Warning naming the module, and the
  unload goes on: hiding is cosmetic, and the commands are unregistered anyway.
- **Used before every unload:** ReloadAll's unload loop, ReloadModule, UpdateModule, StopActive (Disable, Remove)
  and ReleaseErrorInstance (Retry, the Error release in ReloadAll).
- **Not the rollback's hide** (RollBackUpdate): a throw there already ends as "not finished", the journal stays, and
  the next start rolls it back (pinned by `SettlingOneUpdateThrowsBeforeItsRollback…`).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Plan self-approved under the owner's standing delegation (2026-12-11). AC#3 added: the same guard at every hide that precedes an unload.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A panel hide that throws no longer stops an unload: it is logged as a Warning, and the module is unloaded anyway.

## Changes
- **One guarded hide, `ModuleLoader.TryHidePanels`.** Hiding is cosmetic, and the module's commands are unregistered regardless. It is used before every unload:
  - Reload Modules' unload loop: one throw used to stop it partway, leaving the earlier modules Unloaded and the later ones Active, with nothing rescanned;
  - Reload and the in-session update: the throw used to reach the caller with the module still Active;
  - Disable and Remove (`StopActive`);
  - the release of an Error instance (Retry, Reload Modules).
- **The rollback's hide stays unguarded.** Its throw already ends as "not finished": the journal stays and the next start rolls it back (`SettlingOneUpdateThrowsBeforeItsRollback…` pins this).

## Verification
- **Standard on 2025, 2026 and 2027:** 1640/1640 tests on each year, 0 warnings, format clean.
- **In-Revit:** 55/55 on each year.
- **Revit smoke on every year:** the TASK-308 leg (Reload Modules, Reload, Disable, Enable), with the branch build deployed.
- **Tests:** 5 headless tests, each seen failing first: Reload Modules with two modules, Reload, Disable, an in-session update, and Retry of a module that holds its instance.

## Review
- **Inline self-review** (one Standard task) against `loader.md` and `ribbon.md`:
  - the guard's catch holds a ribbon exception, never a module's, so it pins no ALC;
  - it returns before any unload wait;
  - the ribbon is still reached only through `IModuleRibbonSync`.
- **Learning capture:** nothing to record.
- **Drafts:** none.
<!-- SECTION:FINAL_SUMMARY:END -->
