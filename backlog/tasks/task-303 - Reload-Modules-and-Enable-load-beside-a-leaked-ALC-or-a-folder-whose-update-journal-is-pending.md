---
id: TASK-303
title: >-
  Reload Modules and Enable load beside a leaked ALC or a folder whose update
  journal is pending
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T03:54:16Z'
updated_date: '2026-12-11T08:47:49Z'
labels:
  - loader
  - bug
  - should-v1
milestone: m-19
dependencies:
  - TASK-105
priority: medium
type: bug
ordinal: 33370
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-105 (Pass 1, out of scope). Retry now refuses a record that needs a restart (ErrorRecoveryKind.RestartRequired: an unload that timed out, or an update swap or rollback that did not finish, RestartRequiredReason). Reload Modules (ReloadAll rescans through LoadAllWithoutStartup) and Enable do not check: they load a fresh copy beside a leaked ALC, and would run a folder whose apply journal is still pending (TASK-163), the version the next start rolls back. Apply the same rule to the scan: skip, with the reason, a folder whose GUID has a pending journal; decide whether a leaked ALC should block Reload Modules too (today it is the documented way out).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Reload Modules skips, with the reason on its row, a folder whose GUID has a pending apply journal
- [x] #2 Whether a leaked ALC also blocks Reload Modules is decided and recorded, with a test for the chosen behaviour
- [x] #3 Enable applies the same rule as Retry (ErrorRecovery.Classify RestartRequired)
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
## Decisions (minor calls, recorded on the task)
- **AC#2: a leaked ALC does not block Reload Modules.** Reload Modules stays the explicit "load a fresh copy beside it"
  way out, as the developer reload already is (TASK-105 AC#8).
  - Blocking would leave every module that showed its own window unrecoverable until a restart (TASK-312).
  - Retry and Enable, the per-module actions, refuse; their refusal names Reload Modules as the way to load beside.
- **The pending-journal guard is keyed on the caller, not the step.** `LoadModule` takes a required
  `ownsPendingApply`.
  - It is true for the apply that wrote the journal (`UpdateModule`'s loads, its restore) and for the start-up scan,
    which confirms this start's applies.
  - It is false for a later scan, `ReloadModule`, and `LoadAndRestore` (Retry and Enable).
  - Required, so a new call site must decide.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Plan self-approved under the owner's standing delegation (2026-12-11). AC#2 decided: a leaked ALC does not block Reload Modules (the explicit load-beside way out; TASK-312 shows leaks are common for modules with their own windows); Retry and Enable refuse and name Reload Modules.

Review Pass 1 (ProductionReadiness): I1, M2, M3 fixed; M1 drafted, promoted to TASK-313 (Bug Fixes, low, post-v1). Learning capture: nothing to record (the required ownsPendingApply makes each call site decide; reviewer agreed).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
After start-up, Reload Modules, Retry, Reload and Enable no longer load a module whose update has not finished. Enable now refuses a module that needs a restart, as Retry does.

## Changes
- **A pending apply journal.** A journal still pending at `begin`, `backup-done` or `swap-done` after start-up is either an apply that stopped part-way or another Revit of the same year applying now. The folder may then be missing, half swapped, or the version the next start rolls back.
  - `ModuleLoader.LoadModule` now refuses such a module with `PendingApplyMessage`, before the shadow copy and ALC. The message says to restart Revit, or to press Retry once the other Revit has finished.
  - The check reads `UpdateStaging.PendingApply`, which shares a read-only step reader with TASK-287's `UnsettledRollback`.
  - `LoadModule` takes a required `ownsPendingApply`. It is true only for the apply that wrote the journal (`UpdateModule`'s confirming load, its rollback restore) and for the start-up scan, which confirms this start's applies. The other three callers (the later scan, Reload, `LoadAndRestore`) pass false. The compiler makes any new caller decide.
- **Enable follows Retry's rule** (`ErrorRecovery.NeedsRestart`: a timed-out unload, or an update that did not finish).
  - It refuses before the disabled list changes, so the module stays Disabled.
  - The refusal goes to the Output window. It names the way to load beside: Reload Modules, then Enable.
- **AC#2, decided:** a leaked ALC does not block Reload Modules. It stays the explicit way to load a fresh copy beside one, as a developer reload is. A module that has shown its own WPF window class never unloads (TASK-312), so blocking would strand it until a restart. A test pins this.

## Verification
- **Standard, on 2025, 2026 and 2027:** 1627/1627 tests on each year, 0 warnings, format clean.
- **In-Revit:** 55/55 on each year.
- **Smoke on 2025, 2026 and 2027:** PASS for 162-3 (a good start-up update is applied and kept) and 287-1 (a rollback still open keeps the module out), with the folders as before the run.
- **Not run in Revit:** the Output window block for a refused Enable. Its logic is tested headless, and the block copies the reload warning's pattern.
- **Mutation check:** without Enable's guard, exactly the two Enable tests fail.

## Review (Pass 1)
- **Fixed:** the Enable refusal named a step that does not enable (I1); the reload after nothing was swapped now refuses a foreign journal (M2); a Retry hint (M3).
- **Drafted:** the start-up scan owns every pending journal, not only this start's (M1). It is a pre-existing gap, triaged below.

## Draft triage
- **DRAFT-002 → TASK-313** (Bug Fixes, low, post-v1): the start-up scan should own only this start's journals. It needs two Revits of the same year contending for the staging lock, so it is rare, and it is not a regression.
<!-- SECTION:FINAL_SUMMARY:END -->
