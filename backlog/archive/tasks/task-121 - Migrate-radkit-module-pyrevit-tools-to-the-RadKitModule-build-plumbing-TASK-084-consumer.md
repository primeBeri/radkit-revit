---
id: TASK-121
title: >-
  Migrate radkit-module-pyrevit-tools to the RadKitModule build plumbing
  (TASK-084 consumer)
status: Done
assignee:
  - '@claude'
created_date: '2026-11-08T13:06:00Z'
updated_date: '2026-12-05T15:01:00Z'
labels:
  - route-to-v1
  - dx
milestone: m-13
dependencies:
  - TASK-084
references:
  - docs/conventions/module-csproj.md
  - ../radkit-module-pyrevit-tools
priority: medium
type: chore
ordinal: 116000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The sibling repo radkit-module-pyrevit-tools (local only, no remote; branch feat/module-ux-m2.5-m2.6) predates TASK-080/089/084. Both csprojs (PyRevit.Modules.Tools.Analysis, PyRevit.Modules.Tools.Project) still reference RevitAPI/RevitAPIUI by HintPath into C:\Program Files\Autodesk\Revit 2026, ProjectReference the SDK via a sibling RadKit checkout (..\..\RadKit\src\RadKit.Revit.SDK), carry a hand-pasted DeployModule target hard-coded to %APPDATA%\RadKit\Revit\2026\Modules, and skip the icons copy. TASK-084 (PR #11) moved this plumbing into the RadKit.Revit.SDK package build/ folder, enabled with <RadKitModule>true</RadKitModule> (docs/conventions/module-csproj.md). Migrate the family to it so it builds for 2025 and 2026 without a Revit install. Blocker: the published RadKit.Revit.SDK 2025/2026.0.9 packages predate build/, so either publish a 0.9.1+ SDK (release.yml) or use a local feed from tools/pack-sdk.ps1 until then. Related: min-core-version was already lowered to 0.9.0 in commit c7d781d of that repo (smoke finding 2026-11-08).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Both csprojs set RadKitModule=true and reference the RadKit.Revit.SDK PACKAGE (no ProjectReference into a sibling RadKit checkout) plus Nice3point.Revit.Api.RevitAPI/RevitAPIUI with ExcludeAssets=runtime PrivateAssets=all; no HintPath references and no hand-written deploy target remain
- [x] #2 The family builds for Revit 2025 and 2026 (per-year configurations or RevitYear-driven package versions) with zero RADKIT000-003 errors, on a machine with no Revit install
- [x] #3 Deploy lands in %APPDATA%\RadKit\Revit\{year}\Modules\{AssemblyName} for each year, icons included, and contains only the module dll/pdb/module.huml/icons (no SDK, Revit or WPF-UI assemblies)
- [x] #4 Both modules load Active in Revit 2026 and one Wipe command runs (manual smoke)
- [x] #5 The repo README (or a module-csproj note) records how to build against a local SDK feed until a package with build/ is published
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Approved 2026-11-08. Decisions: bump RAD·kit to 0.9.1 and publish via release.yml (user-triggered); lower min-revit-version to 2025.
Two repos: RadKit branch chore/task-121-sdk-0.9.1 (PR); ..\radkit-module-pyrevit-tools branch chore/task-121-radkit-module-plumbing (local).

1. Bump Directory.Build.props Version 0.9.0 -> 0.9.1; regenerate all 22 packages.{year}.lock.json (project-ref ranges [year.0.9, ) -> [year.0.9.1, )); doc example in module-csproj.md -> 2026.0.9.1.
2. Pack 0.9.1; verify both nupkgs carry build/{props,targets,Year.props} with the right year; isolated trial restore/build of the migrated sibling (--packages scratchpad, RadKitModulesDir scratchpad) — nuget.org versions are immutable, so verify before publishing.
3. PR + merge; USER triggers "Release (NuGet publish)"; confirm 2025/2026.0.9.1 of SDK + SDK.Testing on nuget.org.
4. Sibling: Directory.Build.props per-year configs + RevitYear + per-year obj; new Directory.Packages.props (SDK $(RevitYear).0.9.1, Nice3point 2025.0.2/2026.0.4); csprojs -> RadKitModule=true + 3 PackageReferences, drop ProjectReference/HintPath/DeployModule; sln per-year configs.
5. Both module.huml: min-revit-version 2025, min-core-version "0.9.1" (SDK assembly 0.9.1 needs Core 0.9.1).
6. Docs: sibling README build section; module-csproj.md "Building against an unpublished SDK" (isolated --packages, never-published version).
7. Validation: standard verification both years + format + pack-bundle; sibling clean R25/R26 from nuget.org, list deploy dirs; manual Revit 2026 smoke (user): both modules Active, Wipe › Unused Filters runs.
8. End-of-plan review: Radberi-ProductionReadiness Pass 1 (Task 4 Complex).
9. Learning capture (may be empty); deferred: sibling missing LICENSE, no lockfiles/CI.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
- Decision (user): bump to 0.9.1 + publish via release.yml; min-revit-version lowered to 2025 (Wipe code compiles against 2025.0.2 refs).
- Decision (user, after review): SDK AssemblyVersion pinned to {major}.{minor}.0.0 (FileVersion keeps patch) — the Default ALC refuses a higher SDK reference than Core's loaded copy, so a patch-level AssemblyVersion would force every rebuilt module onto the newest Core. SdkAssemblyVersionTests guards it; sibling min-core-version therefore stays 0.9.0.
- Version bump moves the project-reference ranges in 4 lockfiles (SDK.Tests, IntegrationTests); regenerated both years.
- Pre-publish check: packed 2025/2026.0.9.1 nupkgs carry build/{props,targets,Year.props} with the correct year; isolated trial (fresh NUGET_PACKAGES, local feed via --configfile — multiple --source mangled the URL, NU1301) built the sibling R25+R26, deployed only dll/pdb/huml, module AssemblyRefs: SDK 0.9.0.0, RevitAPI 25.0.0.0 / 26.0.4.0; RADKIT002 negative check fired from the package targets. Global cache untouched.
- Sibling repo (local, branch chore/task-121-radkit-module-plumbing: bcfd50d, 8e11925).
- Review: Direction Check (Task 4) ✅; ProductionReadiness Pass 1 → fixes (versioning.md, module-csproj.md, README links, review-agent SDK row) → re-check ✅ safe to publish. Follow-ups TASK-125..131.

Status 2026-12-03: 0.9.1 published (release.yml run 42535587164); 2025/2026.0.9.1 of SDK + SDK.Testing listed on nuget.org. Sibling clean-rebuilt R25+R26 from nuget.org (no NUGET_PACKAGES override): 0 warnings, deploy dirs hold only dll/pdb/module.huml. Flaky ModuleUnloadCollectionTests fixed separately in PR #15. ONLY REMAINING: AC#4 manual Revit 2026 smoke (user away) - build RadKit "Release R26", both pyrevit.tools.* modules Active, Wipe > Unused Filters runs with output in the Output window.

2026-12-05: AC#4 manual smoke PASSED (user): Revit 2026 (2026.5, so .NET 10 - the first RAD·kit run on a .NET 10 Revit), all functionality working as expected. Unrelated Output/Log UX observations from the same session filed separately.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Moves the radkit-module-pyrevit-tools family onto the RadKitModule build plumbing that ships in the RadKit.Revit.SDK package (TASK-084). It also produces the SDK release the family needs, 0.9.1: the published 0.9.0 packages predate `build/`.

**RadKit (this PR)**
- `<Version>` 0.9.0 → 0.9.1; the project-reference ranges in 4 lockfiles are regenerated for both years.
- The SDK `AssemblyVersion` is pinned to `{major}.{minor}.0.0`, with `FileVersion` keeping the patch. Modules bind the SDK through Core's Default ALC, which refuses a reference to a higher version than Core has loaded. With a patch-level AssemblyVersion, every module rebuilt against a patch release would need the newest Core. `SdkAssemblyVersionTests` guards the pin (seen red, then green).
- `versioning.md` records the pin, the rule that a patch release adds no SDK public surface, and the rule that min-core-version must be at least the SDK's major.minor. `module-csproj.md` gains "Building against an unpublished SDK". The review agent's SDK-contract row is updated to match.
- Follow-ups filed: TASK-125 to TASK-131.

**Sibling repo** (local only, branch `chore/task-121-radkit-module-plumbing`)
- Both csprojs now use `RadKitModule=true` plus package references. The SDK ProjectReference, the HintPaths and the hand-written deploy target are gone.
- Per-year configurations with a per-year obj, and central pins by RevitYear.
- Manifests: min-revit-version 2025, min-core-version 0.9.0.
- README build section rewritten.

**Verification**
- Standard verification for R25 and R26: 476/476 headless tests each, 0 warnings, format clean.
- `pack-bundle`: green (RADkit.bundle-0.9.1.zip).
- Pre-publish isolated trial of the packed 0.9.1 nupkgs:
  - `build/` files present for each year.
  - The sibling builds R25 and R26 and deploys only dll/pdb/huml.
  - Its AssemblyRefs are SDK 0.9.0.0 and RevitAPI 25.x / 26.x.
  - RADKIT002 fires from the package targets.

**Still owed**
- You trigger "Release (NuGet publish)" after this merges and CI on master is green.
- A clean sibling restore from nuget.org.
- Manual Revit 2026 smoke (AC#4).
- Revit 2025 is allowed but only compile-verified, as with RAD·kit itself.
<!-- SECTION:FINAL_SUMMARY:END -->
