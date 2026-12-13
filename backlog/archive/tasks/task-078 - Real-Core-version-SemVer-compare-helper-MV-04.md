---
id: TASK-078
title: Real Core version + SemVer compare helper (MV-04)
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
  - plans/route-to-v1/04-update-mechanism.md
priority: high
ordinal: 76000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
No project sets any Version property — RadKit.Revit.Core.dll carries the default 1.0.0.0, AboutCommand shows a meaningless version, min-core-version cannot be enforced (TASK-062), and an updater has no "is remote newer?" primitive. Add a central version (single source of truth in Directory.Build.props), surface it (About + an accessible constant/property), and add a small Revit-free SemVer parse/compare helper (System.Version suffices for x.y.z; decide on pre-release tag handling) with unit tests. Prerequisite for TASK-062, the min/max-revit gate work and the whole RV1-F updater.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A central <Version> in Directory.Build.props flows to all assemblies; About shows the real version
- [x] #2 Core's version is programmatically accessible for comparisons (min-core-version gate, update checks)
- [x] #3 A Revit-free version-compare helper exists with unit tests (ordering, equal, malformed input)
- [x] #4 Versioning scheme (pre-V1 0.x → 1.0.0, and its relation to per-Revit-year package versions) is documented
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. Add central `<Version>0.9.0</Version>` to Directory.Build.props (pre-V1 scheme: 0.9.x → 1.0.0 at release) — flows to every assembly in the repo.
2. New Revit-free `RadKit.Revit.Core/Versioning/SemVersion.cs` (internal): TryParse/Parse for `major[.minor[.patch]][-prerelease][+build]`, SemVer 2.0 precedence (prerelease < release; dot-split identifiers, numeric < alphanumeric), build metadata ignored. Lenient 1–3 numeric components (manifest authors write "1.0").
3. New `RadKit.Revit.Core/Versioning/CoreVersionInfo.cs` (internal static): `Current` (SemVersion) from Core's AssemblyInformationalVersion (strips the SourceLink `+sha` suffix), falling back to AssemblyName.Version.
4. AboutCommand shows CoreVersionInfo (single source, replaces raw GetName().Version).
5. Headless tests: SemVersionTests (ordering incl. the SemVer 2.0 canonical prerelease chain, equality, malformed, lenient forms, build-metadata ignored), CoreVersionInfoTests (Current parses and matches assembly version).
6. docs/conventions/versioning.md — scheme, single source, relation to per-Revit-year packages (year is a separate axis, never encoded in the version), min-core-version semantics.
Placement rationale: helper is internal to Core (not SDK) — consumers are the loader gate (TASK-079/062), About, and the RV1-F updater, all Core-side; keeps SDK surface minimal. Reached from tests via existing InternalsVisibleTo.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Implemented on feat/rv1-c-versioning-gates @ 154aa14. Verified: built Core DLL carries FileVersion 0.9.0.0 / ProductVersion 0.9.0+<sha> (SourceLink metadata — stripped by SemVersion as designed); headless suite 313/313 green (39 new tests). AC #1 remains half-open pending the manual Revit smoke (About dialog must display 0.9.0) — recorded in the RV1-C manual test log.

Smoke S1 passed 2026-07-04 (About shows Version 0.9.0) — AC #1 fully verified. See doc-003.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Central `<Version>0.9.0</Version>` in Directory.Build.props now flows to every assembly (verified: Core DLL FileVersion 0.9.0.0, ProductVersion 0.9.0+sha). New Revit-free internal `SemVersion` (full SemVer 2.0 §11 precedence, lenient 1–3-component core, build metadata ignored) and `CoreVersionInfo.Current` (informational version, SourceLink +sha stripped) in `RadKit.Revit.Core/Versioning/`. About dialog uses CoreVersionInfo. 41 new headless tests (SemVersionTests, CoreVersionInfoTests). Scheme documented in docs/conventions/versioning.md (pre-V1 0.9.x → 1.0.0; Revit year is a separate axis, never encoded in the SemVer). Design notes in .claude/rules/loader.md (compatibility-gate section). Commit 154aa14 on feat/rv1-c-versioning-gates. DoD#2: no deferred scope from this task; DoD#3: no HUML schema change. AC#1's About display is smoke item S1 in doc-003 (RV1-C manual log).
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
