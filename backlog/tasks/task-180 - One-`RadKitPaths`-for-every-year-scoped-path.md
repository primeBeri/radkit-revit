---
id: TASK-180
title: One `RadKitPaths` for every year-scoped path
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:18Z'
updated_date: '2026-12-10T13:46:00Z'
labels:
  - should-v1
milestone: m-4
dependencies:
  - TASK-165
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: chore
ordinal: 32200
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Year-scoped paths (Staging, UpdateCache, the disabled list, ShadowCopy) are built in several places in Core and the Bootstrap (03 CQ-37), so a change to one can silently split them (V1-03, V1-44).

- **Tier (after decisions):** should-v1 · V1-03, V1-44 · Size S · Phase P2 · Owner legs: none
- **Depends on:** N-10. Bootstrap work: on the freeze-gate list
- **Decisions applied:** decision-001, indirectly: 06 tied this task to N-10 AC#7's binding rule, which decision-001 drops (see the open question in N-10)
- **Source:** 06 §3 N-55 (03 CQ-37)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A dependency-free `RadKitPaths(int? year)` in the Bootstrap assembly builds Staging, UpdateCache, the disabled list and ShadowCopy
- [x] #2 Core and the Bootstrap use it, and headless tests pin each path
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
**Call (recorded on the task):**
- AC#1 says "in the Bootstrap assembly". Core may not bind a Bootstrap type (the binding rule decision-017 kept;
  `BootstrapContractTests` fails on a Core reference to the Bootstrap). So `RadKitPaths` is **linked source in
  `src/Shared/`**, compiled into both assemblies, like `CoreStagingLayout`. Its namespace follows the assembly.
- Every path keeps today's value. The staging root is frozen (compatibility.md), and the others are user state.

**Task 1:** `RadKitPaths`, and every year-scoped builder delegating to it
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- `src/Shared/RadKitPaths.cs` (System.IO only): `internal sealed class RadKitPaths(int? year)`. It exposes `Root`
  (`%APPDATA%\RadKit\Revit\{year}`, or the un-scoped root for no year), `Staging`, `UpdateCache`,
  `DisabledModulesFile` (null with no year: no file, as now), `ShadowCopy` (`%TEMP%\RadKit\ShadowCopy\{year|unknown-year}`),
  and static `ShadowCopyBase`.
- It is linked into the Bootstrap and Core csprojs.
- These delegate to it: `CoreStagingLayout.StagingRootFor`, `UpdateCatalogue.DefaultCacheDirFor`,
  `DisabledModulesStore.DefaultPathFor`, and `ShadowCopyHelper.RootFor` and its base.
- Headless `RadKitPathsTests`:
  - each path for 2026 and for no year, in both copies;
  - each former builder returns `RadKitPaths`' value.

Rules: `updater-core.md` (linked source, never a Core reference to the Bootstrap), `loader.md` (year-scoped state),
`testing.md`.
**Acceptance Criteria:** TASK-180 AC#1-2. Every path's value is unchanged (pinned by the tests). There is no new
assembly reference.

**Task 2:** Validation: standard verification on R25/R26/R27. A Revit smoke start on each year: Core starts and
`bootstrap.log` has no new error. It is a pure refactor, so a start shows the paths unchanged.
**Task 3:** End-of-plan review: three or fewer Standard tasks, so an inline self-review against `updater-core.md`,
`loader.md` and `testing.md`.
**Task 4:** Learning capture (may be empty). `updater-core.md` names `src/Shared`; add `RadKitPaths` only if an agent
would otherwise build a path by hand.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Claude's call on AC#1: RadKitPaths is linked source in src/Shared, compiled into the Bootstrap assembly and into Core, not a Bootstrap type Core references: decision-017 keeps the binding rule (BootstrapContractTests fails on a Core AssemblyRef to the Bootstrap). Delegating: CoreStagingLayout.StagingRootFor (both copies), UpdateStaging.DefaultRootFor via it, UpdateCatalogue.DefaultCacheDirFor, DisabledModulesStore.DefaultPathFor, ShadowCopyHelper.RootFor and its base. RadKitPathsTests (4, red first: no type) pins each value for 2026 and no year in both copies and that each former builder returns RadKitPaths' value. Standard verification R25/R26/R27: 1271/1271 each, 0 warnings, samples, format. Revit start on 25.5/26.5/27.3 with this build deployed (it also replaced TASK-117's 1.0.0-test.2 smoke Core): Core startup complete, no bootstrap.log line, no new error (2025's one error is the owner's GammaModule fixture, min-revit-version 2026). In Revit 2026 via rvt-mcp: ShadowCopyHelper.RootFor(2026) = Revit's own temp (Revit sets a per-process %TEMP%\{guid}) + RadKit\ShadowCopy\2026, holding this pid's 4 module copies. Inline self-review (updater-core.md, loader.md, testing.md): no findings. Learning capture: loader.md's year-scoped intro names RadKitPaths; compatibility.md's staging-root row names it; history entry.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Every year-scoped path is now built in one place, so the Bootstrap and Core can no longer drift apart on one (03 CQ-37).

RadKitPaths(int? year), in src/Shared/, is linked into both the Bootstrap and Core. It builds:
- the staging root (frozen for 1.x);
- the update cache;
- the disabled-modules list (none without a year);
- the shadow-copy root (unknown-year without a year).

The former builders delegate to it: CoreStagingLayout, UpdateCatalogue, DisabledModulesStore and ShadowCopyHelper. Every value is unchanged.

Deviation from AC#1, recorded: RadKitPaths is linked source, as CoreStagingLayout is, not a Bootstrap type, because Core may not reference the Bootstrap (decision-017's binding rule).

Verification: standard verification on R25/R26/R27, with 4 new headless tests pinning each path in both copies; a Revit start on 2025, 2026 and 2027. In 2026 the shadow copies were checked in-process.
<!-- SECTION:FINAL_SUMMARY:END -->
