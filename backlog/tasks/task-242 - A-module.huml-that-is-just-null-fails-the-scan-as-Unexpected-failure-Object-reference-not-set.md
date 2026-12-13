---
id: TASK-242
title: >-
  A module.huml that is just null fails the scan as 'Unexpected failure: Object
  reference not set'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T12:11:30Z'
updated_date: '2026-12-11T11:54:04Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 33460
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-215. HumlSerializer.Deserialize<ModuleManifest>("null") returns null (empty or comment-only documents throw a parse error instead). ModuleLoader.LoadModule assigns it with '!' and then dereferences record.Manifest in the disabled check, outside its guarded steps, so the scan's catch-all reports 'Unexpected failure loading module: Object reference not set…' (not actionable). UpdateStaging already turns it into 'module.huml deserialised to null'. Fix: '?? throw' inside LoadModule's parse step, so it reads 'Failed to parse module.huml: …'. Note: ModuleLoaderTests.LoadAll_ModuleThrowsOutsideTheGuardedSteps uses this as its trigger; give it another when fixing.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A module.huml that parses to null puts the module in Error with 'Failed to parse module.huml: …', not 'Unexpected failure' (headless test)
- [x] #2 ModuleLoaderTests.LoadAll_ModuleThrowsOutsideTheGuardedSteps gets another trigger outside the guarded steps
- [x] #3 A module.huml that parses to null keeps the record's last good manifest (ManifestParseFailed), so Retry finds the module by GUID (from TASK-314)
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
> **Execution:** This plan is implemented via `Radberi-PlanExecute`. Worktree RadKit-s98, branch fix/task-242-null-manifest. TASK-314 (same root cause, from TASK-308) is folded in as AC#3 and archived as a duplicate.

**Task 1:** A module.huml that parses to null is a parse failure
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- In `LoadModule` step 1, deserialise into a local and use `?? throw` inside the try, so the existing catch sets `ManifestParseFailed`, keeps the last good `Manifest` and reports `Failed to parse module.huml: …`.
- Headless tests in `ModuleLoaderTests` (the first scan) and `ModuleLifecycleTests` (a reload after the file went null, then the rescan). Rules: `loader.md`.

**Acceptance Criteria:**
- TASK-242 AC#1 and AC#3 (from TASK-314: the last good manifest is kept, so Retry finds the module by GUID).
- Tests are seen failing first.

**Task 2:** `LoadAll_ModuleThrowsOutsideTheGuardedSteps` gets another trigger
**Complexity:** Standard
**Description:** `ArmableLoadMarkers` throws on `Leave` for one GUID only (`OnlyFor`). OnLoad's `Leave` runs outside the guarded steps, so the test still lands in "Unexpected failure", and the module after it still loads.

**Acceptance Criteria:** TASK-242 AC#2.

**Task 3:** Validation: standard verification on every year. In-Revit isn't needed (a headless path; LoadModule's other steps are unchanged); a loader start-up smoke runs on every year (leg308).
**Task 4:** Inline self-review against `loader.md`.
**Task 5:** Learning capture (may be empty).
<!-- SECTION:PLAN:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A module.huml that is just `null` now fails as a parse error the user can act on, and keeps the module's last good manifest. Before, it read "Unexpected failure loading module: Object reference not set…", and on a reload the record lost its GUID, so Retry could not find it. TASK-314 (the same root cause, found again in TASK-308) is folded in as AC#3 and archived as a duplicate.

## Changes
- **`ModuleLoader.LoadModule` step 1:** `HumlApi.Deserialize(…) ?? throw new InvalidDataException("the document is null, not a module manifest")`, inside the try and before the assignment. The existing catch therefore sets `ManifestParseFailed`, keeps the last good `Manifest` (the TASK-159 contract) and reports "Failed to parse module.huml: the document is null, not a module manifest".
- **Tests:**
  - `ModuleLoaderTests.LoadAll_AModuleHumlOfJustNull_IsAParseFailure_AndLaterModulesStillLoad` (first scan);
  - `ModuleLifecycleTests.ReloadModule_ModuleHumlBecomesJustNull_IsAParseFailure_KeepingTheLastManifest` (a reload after the file went null keeps the GUID, and the rescan recovers). Both were seen failing first.
- **AC#2:** `LoadAll_ModuleThrowsOutsideTheGuardedSteps` now triggers through OnLoad's crash marker. Its `Leave` runs in a `finally` outside the guarded steps, and `ArmableLoadMarkers.OnlyFor` makes it throw for one module only.

## Verification
- **Standard on 2025, 2026 and 2027:** 0 warnings, format clean, headless 1692/1692 on each year.
- **Revit smoke on every year** (leg308: Reload Modules, Alpha Reload, Disable and Enable, the ribbon button, the log): 7/7 PASS on 2025, 2026 and 2027.
- **Not run: the in-Revit tier.** The change is one headless-tested line in the parse step; the loader's other steps are unchanged.

## Review
- **Inline self-review** against `loader.md`: the last good manifest stays for the GUID lookups (TASK-159), and the parse step is still the only place `Manifest` is assigned from disk.
- **Learning capture:** nothing to record.
- **Drafts:** none.
<!-- SECTION:FINAL_SUMMARY:END -->
