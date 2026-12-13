---
id: TASK-243
title: Update Modules offers a module update that is already staged
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T12:47:52Z'
updated_date: '2026-12-11T12:42:10Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 33470
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-159 (AC#5 leg, Revit 2026, 2026-12-09). An Error module whose code is still loaded gets its update staged for restart; a second Update Modules in the same session lists the same version again ('applies at the next Revit start') and Install all would download and re-stage it. The Core row already skips a Core at or below the staged one (UpdatePlanner.Plan); module rows have no such check. Expected: a module whose staged version (Staging\{guid}\module.huml) is at or above the offered one is shown as staged, not offered. Not a regression: before TASK-159 every Disabled/Error update was staged-only and re-offered the same way.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A module whose staged update (Staging\{guid}) is at or above the offered version is shown as staged, not offered or downloaded again
- [x] #2 Headless planner test; the notice and Update Modules agree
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
> **Execution:** via `Radberi-PlanExecute`. Worktree RadKit-s101, branch fix/task-243-staged-not-reoffered.

A module whose update is already staged (`Staging\{guid}`) at or above the offered version is noted as staged, not offered again. The startup notice, Update Modules and Module Management's "Update available" all come from `UpdatePlanner.Plan`, so they agree.

**Task 1:** Staged version in the planner
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- `InstalledModuleVersion` gains `string? StagedVersion`.
- `InstalledModuleVersion.WithStaged(installed, stagingRoot)` reads `{root}\{guid:D}\module.huml` with `UpdateStaging.TryReadManifest`, taking it only when the GUID matches.
- `UpdateChecker.Compare` skips an entry at or below the staged version, with the note "'{id}' {staged} is already staged; it applies at the next Revit start." Both comparisons (now, and after the Core restart) go through it, and the note is de-duplicated as other notes are.
- **Call sites:** `App.StartUpdateCheck` (off the UI thread, inside the Task) and `UpdateModulesFlow` (before the check) apply `WithStaged`.
- **Rules:** updater.md, updater-sources.md.
**Acceptance Criteria:**
- Headless tests, seen failing first:
  - staged == offered → no row, and the note;
  - staged < offered → offered;
  - an awaiting-Core entry at or below the staged version → no row;
  - `WithStaged` reads a matching staged manifest, and ignores a missing one or another GUID's.

**Task 2:** Validation
- Standard verification on every year.
- In-Revit tier: not needed. The planner is headless, and the call sites change by one line each.
- Revit smoke: leg308 on every year (Update Modules is not driven by it; the startup path is).

**Task 3:** Inline self-review against updater.md.
**Task 4:** Learning capture (may be empty).
<!-- SECTION:PLAN:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A module whose update is already staged (`Staging\{guid}`) at or above the offered version is now noted, not offered or downloaded again. The startup notice, Update Modules and Module Management's "Update available" all come from `UpdatePlanner.Plan`, so they agree (AC#2).

## Changes
- **`InstalledModuleVersion`:**
  - gains `StagedVersion`;
  - `WithStaged(installed, stagingRoot)` reads `{root}\{guid:D}\module.huml` with `UpdateStaging.TryReadManifest`, and takes it only when its GUID is the module's.
- **`UpdateChecker.Compare`:**
  - after the newer-than-installed test, skips an entry at or below the staged version with the note "'{id}' {v} is already staged; it applies at the next Revit start.";
  - both comparisons (now, and after the Core restart) go through it, and the planner already de-duplicates notes.
- **Call sites:**
  - `App.StartUpdateCheck` applies `WithStaged` inside its `Task.Run` (off the UI thread);
  - `UpdateModulesFlow` applies it to its snapshot.
- **Tests in `UpdatePlannerTests`, seen failing first against a stub:**
  - `Plan_AModuleWithAStagedUpdate_IsOfferedOnlyAboveTheStagedVersion`: 4 cases (equal, staged later, staged older, none);
  - `Plan_AnUpdateAwaitingTheCore_AtOrBelowTheStagedVersion_IsNotListed`;
  - `WithStaged_ReadsAMatchingStagedManifest_AndIgnoresAMissingOneOrAnotherGuids`.
- **Docs:** `rc-checklist.md` RC-31 step 4 expects the two staged modules not to be offered again.

## Verification
- **Standard on 2025, 2026 and 2027:** 0 warnings, format clean, headless 1705/1705 on each year.
- **Revit smoke on every year** (leg308: the start-up path, Reload Modules, Alpha Reload, Disable and Enable, the ribbon button, the log): 7/7 PASS on 2025, 2026 and 2027.
- **Not run: the in-Revit tier.** The planner is headless-tested, and the two call sites change by one line each. RC-31's step 4 checks it in Revit at the next smoke window.

## Review
- **Inline self-review** against updater.md and updater-sources.md:
  - the staged read never throws (`TryReadManifest`);
  - a folder holding another GUID's manifest is ignored;
  - a newer version than the staged one is still offered, and staging it replaces the staged one, as before.
- **Learning capture:** nothing to record.
- **Drafts:** none.
<!-- SECTION:FINAL_SUMMARY:END -->
