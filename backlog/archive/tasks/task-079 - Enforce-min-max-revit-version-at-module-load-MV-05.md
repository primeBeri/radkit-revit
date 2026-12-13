---
id: TASK-079
title: Enforce min/max-revit-version at module load (MV-05)
status: Done
assignee: []
created_date: '2026-07-02 21:22'
updated_date: '2026-07-04 19:21'
labels:
  - route-to-v1
milestone: m-16
dependencies: []
references:
  - plans/route-to-v1/03-multi-version-and-deployment.md
priority: high
ordinal: 77000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
min-revit-version and max-revit-version are deserialized but never checked — nothing in the loader reads application.VersionNumber for gating, so a 2026-built module loads in Revit 2025 and fails later as an opaque MissingMethodException deep inside a command (the ALC whitelist transparently rebinds RevitAPI across versions). Gate at load: a module outside its declared range goes to Error with a message naming both the module's range and the running version. Headless-testable via the existing loader test seams.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A module with min-revit-version above (or max-revit-version below) the running Revit year is set to Error at load, before any assembly load, with a message naming both sides
- [x] #2 Modules with no min/max declared load unchanged
- [x] #3 Headless tests cover below-range, above-range, in-range and unset cases
- [x] #4 The error is visible in the Module Management dialog like other load errors
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. New Revit-free `RadKit.Revit.Core/Loader/ModuleCompatibilityGate.cs` (internal static): `Check(ModuleManifest, int? runningRevitYear, SemVersion coreVersion)` → error list. Revit-year checks: `MinRevitVersion > 0 && year < min` and `MaxRevitVersion is int max && year > max`, each message naming the declared bound AND the running year. Year `null` (headless/unknown) skips the Revit checks. (Core-version check body lands in TASK-062; the gate signature takes the core version now so 062 is additive.)
2. `ModuleLoader` gains an optional third ctor param `int? runningRevitYear = null` (same seam pattern as IModuleActivator/IDisabledModulesStore). The year is NOT derived inside the loader from the revitApplication object — casting to UIControlledApplication/UIApplication in a method executed headless would JIT-load RevitAPIUI (win-error-126 wall, .claude/rules/loader.md).
3. `App.OnStartup` passes `int.TryParse(Application.ControlledApplication.VersionNumber, …)` when constructing the loader (App is Revit-bound; safe there).
4. `LoadModule`: run the gate immediately after `Validate()`, before ShadowCopy/activator — a gated module reaches Error before any file I/O or assembly load (AC #1).
5. Headless tests: `ModuleCompatibilityGateTests` (below-range/above-range/in-range/unset/both-bounds/unknown-year matrix) + `ModuleLoaderTests` loader-level cases (out-of-range manifest → Error with message naming both sides and the activator never invoked; in-range loads Active).
6. AC #4 (Module Management dialog shows the error) rides the existing ErrorMessage path — manual smoke item.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Implemented on feat/rv1-c-versioning-gates @ f22f0da (gate file + loader/App wiring landed in the TASK-079 commit; shared ModuleCompatibilityGate also carries the TASK-062 min-core branch). ACs #1–#3 verified headless (gate unit matrix + loader-level tests: Error before activation, message names both sides, activator never invoked; unset bounds and unknown-year skip covered). AC #4 (Module Management dialog rendering) rides the existing ErrorMessage binding — smoke items S3/S4 in doc-003. DoD: loader.md gate section (#1); no deferred scope (#2); huml.md enforcement notes updated (#3).

Smoke S3/S4 passed 2026-07-04 (Module Management dialog renders the gate errors naming both sides) — AC #4 verified. Full smoke session (S1–S9) passed, including integration suite; see doc-003.
<!-- SECTION:NOTES:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
