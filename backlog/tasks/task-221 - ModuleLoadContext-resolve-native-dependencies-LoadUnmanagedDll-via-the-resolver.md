---
id: TASK-221
title: >-
  ModuleLoadContext: resolve native dependencies (LoadUnmanagedDll via the
  resolver)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-08T18:22:35Z'
updated_date: '2026-12-09T15:27:26Z'
labels:
  - should-v1
milestone: m-13
dependencies: []
priority: medium
ordinal: 30450
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-126 Pass 1 review (2026-12-08). The payload now ships runtimes/{rid}/native/* with the .deps.json, but ModuleLoadContext has no LoadUnmanagedDll override using _resolver.ResolveUnmanagedDllToPath, so a module's native dependency does not resolve. module-csproj.md says dependencies must be pure managed for now. Needs a fixture with a native asset and an in-Revit leg.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A [DllImport] in a module's assembly resolves a native library the module ships under runtimes/{rid}/native through ModuleLoadContext.LoadUnmanagedDll and AssemblyDependencyResolver; a name the module does not ship still falls back to default probing
- [x] #2 The module ALC still collects after unload with a native library loaded (the native library itself stays loaded until Revit exits, documented)
- [x] #3 In Revit, a fixture module with a native NuGet dependency loads Active and calls into it, from the module folder and from an installed zip
- [x] #4 module-csproj.md no longer says dependencies must be pure managed; it states how native assets load and that they lock the session's shadow copy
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
> **Execution:** This plan is implemented via `Radberi-PlanExecute`.

TASK-221: ModuleLoadContext resolves a module's native dependencies (LoadUnmanagedDll via the resolver).

Context: TASK-126 ships `runtimes/{rid}/native/*` with the `.deps.json` (RadKitResolveModulePayload), but
ModuleLoadContext has no LoadUnmanagedDll override, so a `[DllImport("e_sqlite3")]` in a module's ALC falls back to
the default probing (Revit's folder, PATH) and fails. Native libraries cannot unload: the module ALC must still
collect, and the native file stays locked in that session's shadow copy until Revit exits (documented, not fixed).

**Task 1:** LoadUnmanagedDll override
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:** `ModuleLoadContext.LoadUnmanagedDll(string name)`: `_resolver.ResolveUnmanagedDllToPath(name)`;
  a path → `LoadUnmanagedDllFromPath(path)` (Debug log: module ALC loads native {Name} from {Path}); null →
  `IntPtr.Zero` (default probing, unchanged behaviour). Native fixture: PackageDownload of a package with a
  win-x64 native asset (SQLitePCLRaw.lib.e_sqlite3, exact version, as the newer-System.Text.Json download does),
  copied to TestAssets; the headless test writes a module folder with an entry DLL, a `.deps.json` listing the
  native asset under runtimeTargets, and the DLL at `runtimes/win-x64/native/`. Rules: loader.md, testing.md.
**Acceptance Criteria:**
- Headless test seen failing first (base returns IntPtr.Zero), then passing: the handle is non-zero and exports
  `sqlite3_libversion_number`, loaded from the module folder
- A name the module does not ship returns IntPtr.Zero (default probing unchanged)
- The module ALC still collects after Unload with a native library loaded (AlcCollection group)

**Task 2:** In-Revit leg: a module with a native dependency loads Active and calls it
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:** PrivateDepFixtureModule (or a sibling) takes a PackageReference to the native package and calls a
  `[DllImport]` export in OnLoad; PrivateDependencyIntegrationTests asserts Active, the call's result, and that the
  native module's path is in the module's shadow copy. Rules: integration-testing.md.
**Acceptance Criteria:**
- In-Revit test passes on 2026 (and 2025; 2027 owed while the owner's Revit 2027 is open)
- Payload/zip carry `runtimes/win-x64/native/e_sqlite3.dll` (TASK-182's harness unaffected: RADKIT008 skips DLLs without metadata)

**Task 3:** Docs: module-csproj.md drops "pure managed only"; states native assets resolve from the payload's
  runtimes folder, stay loaded until Revit exits (no unload), and lock their shadow copy for the session.
  loader.md if a gotcha passes the admission test.
**Complexity:** Trivial

**Task 4:** Validation: standard verification; in-Revit integration tier (2026, 2025); commit
**Task 5:** End-of-plan review: ≤3 Standard tasks → inline self-review against loader.md/testing.md
**Task 6:** Learning capture (may be empty)
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (TASK-126 finishing, 2026-12-08): m-13, should-v1, after TASK-182 (packaging). Native dependencies (e.g. Microsoft.Data.Sqlite's e_sqlite3) are common in AEC tooling; module-csproj.md says pure managed only until this lands.

2026-12-09 (Claude):
- Headless (seen red first with DllNotFoundException): a DllImport in the module loads the module folder's e_sqlite3; an unshipped name returns IntPtr.Zero; the ALC still collects with the native library loaded.
- In-Revit: PrivateDepFixtureModule's OnLoad calls e_sqlite3; the suite asserts it loaded from the module's shadow copy (module folder, reload, installed zip). 32/32 on Revit 2026 (26.5), 2027 (27.3) and 2025 (25.5).
- BuildModulesDir now copies subfolders (it dropped runtimes/ before): in scope, it blocked AC#3.
- Review: inline, against loader.md and testing.md (three Standard tasks). Learning capture: nothing passes the admission test.
- Standard verification: 883/883 on R25, R26 and R27; format, CI guards, coverage ratchet; the test floor raised to 883.
- Found while: the 2027 smoke legs, TASK-250 (dialog owner on 2027), placed next.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A module's native dependencies now load. ModuleLoadContext.LoadUnmanagedDll asks the module's AssemblyDependencyResolver, so a [DllImport] in the module (or a private dependency it loads) resolves to the copy the module ships under runtimes/{rid}/native, as its .deps.json lists it; a name the module does not ship still goes to Windows' default search. A native library never unloads: it stays loaded, its file in that session's shadow copy locked, until Revit exits; it does not pin the collectible ALC, and a reload loads the new copy beside the old one. module-csproj.md no longer says dependencies must be pure managed and documents this.

Tests: PrivateDepFixtureModule gains a private native dependency (SQLitePCLRaw.lib.e_sqlite3, PrivateAssets so no test process holds its own copy) and calls it in OnLoad. Headless: three tests on its staged payload (seen failing first). In-Revit: the private-dependency suite asserts e_sqlite3 loads from the module's shadow copy, from the module folder, after a reload and from an installed zip: 32/32 on Revit 2025, 2026 and 2027. BuildModulesDir copies subfolders. Standard verification on all three years (883 tests each); the TRX floor is 883.
<!-- SECTION:FINAL_SUMMARY:END -->
