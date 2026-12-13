---
id: TASK-127
title: >-
  Loader: reject a module whose RevitAPI reference major does not match the
  running Revit year
status: Done
assignee:
  - '@claude'
created_date: '2026-11-08T20:35:00Z'
updated_date: '2026-12-05T16:28:39Z'
labels:
  - route-to-v1
milestone: m-20
dependencies: []
references:
  - src/RadKit.Revit.Core/Loader/ModuleCompatibilityGate.cs
priority: low
type: feature
ordinal: 121000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
From the TASK-121 review. min-revit-version is a manifest claim; a 2026-built module DLL hand-copied into Revit\2025\Modules still passes the gate when both years share a manifest (pyrevit-tools declares min-revit-version 2025 for both builds). Read the module assembly's RevitAPI AssemblyRef via System.Reflection.Metadata (no load, as UpdateStaging.EntryTypeProblem does) and compare its major with runningYear - 2000, mirroring pack-bundle's Core check.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A module built against RevitAPI 26.x lands in Error in Revit 2025 with a message naming both
- [x] #2 The check reads metadata only (no assembly load); headless test
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for both Revit years (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. (TDD, headless) ModuleCompatibilityGate.CheckRevitApiReference(assemblyPath, runningRevitYear): read the assembly's RevitAPI AssemblyRef with System.Reflection.Metadata (no load). Null year, missing/unreadable file, or no RevitAPI reference -> no error (activation reports missing files; Revit-free modules stay year-agnostic). Major != year-2000 -> one error naming the assembly, the referenced RevitAPI version/year and the running year. Tests use the staged HappyFixtureModule.dll (built for the test config's year) +/-1 year, and a Revit-free assembly.
2. (TDD) ModuleLoader.LoadModule calls it right after ModuleCompatibilityGate.Check, before shadow copy/activation, resolving the path through PathContainment.ResolveContained; Error state + activator never called (loader test with the fixture DLL).
3. Docs: loader.md compatibility-gate section + design-spec/doc line where the gates are listed.
4. Validation: standard verification both years; in-Revit smoke listed for the user (2026-built module in Revit 2025 -> Error). Inline self-review (<=3 Standard tasks). Scope note: UpdateStaging.CheckInstallable could reuse the same check (follow-up, not in this task's ACs).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Implemented ModuleCompatibilityGate.CheckRevitApiReference (PEReader/MetadataReader over the AssemblyRef table; no load) and a LoadModule call right after the manifest gate, before shadow copy, via PathContainment.ResolveContained. Fails open on unknown year, Revit-free assemblies and missing/unreadable files (activation reports those). TDD: gate tests and loader test seen red before implementation. The tests read the staged HappyFixtureModule's own RevitAPI major, so the R25 run exercises '2025 DLL in Revit 2026' and the R26 run '2026 DLL in Revit 2025' (AC1 both directions; AC2 headless). Verification: standard both years, 485/485. Docs: loader.md (gate + containment site list), versioning.md. Scope note (not done, needs approval for a follow-up): UpdateStaging.CheckInstallable could run the same check, so a wrong-year staged update is quarantined instead of installing and then landing in Error at load. Optional manual smoke: copy a Revit 2026 build of a module into %APPDATA%\RadKit\Revit\2025 Modules and start Revit 2025; Module Management should show it in Error naming 2026 and 2025.

PR #21 CI green — run 47541716780 (R25, R26, format, bundle).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The loader now checks the RevitAPI version a module DLL was compiled against, not just the manifest's min/max-revit-version claim. ModuleCompatibilityGate.CheckRevitApiReference reads the AssemblyRef table via System.Reflection.Metadata (no load) and requires major == running year - 2000. A mismatch puts the module in Error before shadow copy or activation, with a message naming the module's RevitAPI version/year and the running year. It fails open for an unknown year, Revit-free modules and unreadable files. Headless tests cover both directions (gate + loader); standard verification passes for both years. Follow-up candidate: apply the same check in UpdateStaging.
<!-- SECTION:FINAL_SUMMARY:END -->
