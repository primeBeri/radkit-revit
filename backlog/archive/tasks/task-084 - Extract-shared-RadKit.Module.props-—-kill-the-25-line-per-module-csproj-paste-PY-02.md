---
id: TASK-084
title: >-
  Extract shared RadKit.Module.props — kill the 25-line per-module csproj paste
  (PY-02)
status: Done
assignee:
  - '@claude'
created_date: 2026-07-02 21:23
updated_date: '2026-11-08T13:42:00Z'
labels:
  - route-to-v1
  - dx
milestone: m-13
dependencies: []
references:
  - plans/route-to-v1/01-pyrevit-intent.md
modified_files:
  - src/RadKit.Revit.SDK/build/RadKit.Revit.SDK.props
  - src/RadKit.Revit.SDK/build/RadKit.Revit.SDK.targets
  - src/RadKit.Revit.SDK/RadKit.Revit.SDK.csproj
  - src/modules/Directory.Build.props
  - src/modules/Directory.Build.targets
  - src/modules/AlphaModule/AlphaModule.csproj
  - src/modules/BetaModule/BetaModule.csproj
  - docs/conventions/module-csproj.md
  - docs/conventions/versioning.md
  - docs/conventions/module-naming.md
  - .claude/rules/build.md
priority: medium
ordinal: 82000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
AlphaModule.csproj and BetaModule.csproj carry a byte-identical ~25-line block: Revit references with Private=false (ALC-identity-sensitive), the DeployModule target, and the MSB3277 suppression. Every module author re-pastes framework plumbing that silently breaks deploy or ALC isolation if mis-copied. Extract to an importable RadKit.Module.props/.targets so a module csproj shrinks to a handful of lines; the PY-01 template will emit the import. Coordinate with MV-01 (references may become NuGet packages) and MV-02 (per-year deploy paths).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A shared props/targets file owns the Revit references, deploy target and warning suppressions for modules
- [x] #2 Both sample module csprojs import it and contain no duplicated plumbing; builds and deploys byte-equivalent output
- [x] #3 The import works from a module project OUTSIDE this repo (path or package-based mechanism decided and documented)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
## Research (2026-11-07)
- AlphaModule/BetaModule csprojs share: MSB3277 suppression, SDK ProjectReference Private=false, Nice3point RevitAPI/RevitAPIUI (ExcludeAssets=runtime, PrivateAssets=all), DeployModule target (dll+pdb+module.huml+icons → %APPDATA%\RadKit\Revit\$(RevitYear)\Modules\$(AssemblyName)). Beta adds UseWPF + WPF-UI compile-only (module-specific, stays).
- External evidence of drift: radkit-module-pyrevit-tools csprojs still use Revit 2026 HintPath refs (pre-TASK-080), hard-code 2026 deploy path, omit icon copy.
- SDK is already a per-year NuGet package; its Nice3point refs are PrivateAssets=all BY RULE (testing.md, TASK-080 non-transitivity) — must not change.
- Injecting PackageReferences from a package's build/*.props is a restore chicken-and-egg (props only exist after first restore) — rejected.

## Decisions (user, 2026-11-07)
1. Mechanism: build logic ships INSIDE the RadKit.Revit.SDK package (build/RadKit.Revit.SDK.props/.targets), opt-in via `<RadKitModule>true</RadKitModule>`. No new package.
2. Revit refs: modules DECLARE the two Nice3point refs themselves; the targets FAIL a RadKitModule build with a clear message if RevitAPI is missing (+ warn on year mismatch). In-repo modules get them from src/modules/Directory.Build.props (CPM).

## Steps
1. Baseline: hash Alpha/Beta deploy output (Debug R25 + R26) into a scratch RadKitModulesDir.
2. src/RadKit.Revit.SDK/build/RadKit.Revit.SDK.props (+ imports pack-time generated RadKit.Revit.SDK.Year.props carrying the package's Revit year) and RadKit.Revit.SDK.targets (MSB3277, validation, DeployModule; year = $(RevitYear) else package year).
3. SDK csproj: pack build/*.props/.targets + generated year props into build/.
4. src/modules/Directory.Build.props (chains root props; RadKitModule=true; SDK ProjectReference Private=false; Nice3point refs) + Directory.Build.targets (imports SDK targets).
5. Alpha/Beta csprojs shrink to TFM + AssemblyName (+ Beta WPF).
6. Verify: byte-equal deploy hashes both years; headless suite + format; pack SDK locally and build a throwaway out-of-repo module against the local feed (positive + missing-ref negative case).
7. Docs: docs/conventions (module csproj), .claude/rules/build.md, versioning.md note.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-11-08 verification evidence:
- AC#1: build/RadKit.Revit.SDK.targets owns RadKitDeployModule, MSB3277 demotion and RADKIT000-003 validation. Revit references are owned by src/modules/Directory.Build.props in-repo; for external modules they are DECLARED by the module and ENFORCED by the targets (user decision 2026-11-07: keep the testing.md non-transitivity rule; package-injected PackageReferences rejected as a restore chicken-and-egg).
- AC#2: Alpha/Beta csprojs are now TFM + AssemblyName (+ Beta UseWPF/WPF-UI). Deploy output hashed into a RadKitModulesDir override before/after, Debug R25 + R26, both modules: 36/36 files sha256-identical; DLLs confirmed recompiled (deterministic). Locked-mode restore passes, so lockfiles are unchanged.
- AC#3: packed SDK 2025/2026 as 0.9.1-dev.84 into a local feed, isolated NUGET_PACKAGES + APPDATA, five out-of-repo modules: SDK2026+API2026 deployed to 2026\\Modules (year from package, no RevitYear set); SDK2025+API2025 deployed to 2025\\Modules; no Revit ref gave RADKIT001; API 2025 under SDK 2026 gave RADKIT002; RevitYear=2025 with SDK 2026 gave RADKIT003. Deploy folders hold only dll/pdb/huml. Documented in docs/conventions/module-csproj.md.
- Full sln Release R25 + R26: 0 warnings, headless 453/453 each; dotnet format clean.
- Deferred (DoD#2, NOT yet filed, awaiting user OK): migrate radkit-module-pyrevit-tools csprojs (still on Revit 2026 HintPath refs + hard-coded 2026 deploy) to RadKitModule once the SDK with build/ is published.

DoD#2: deferred external-consumer migration filed as TASK-121 (m-13, depends on TASK-084) at the user's request, 2026-11-08.

2026-11-08: PR #11 reviewed by the user and merged to master.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Module build plumbing now ships inside the RadKit.Revit.SDK NuGet package (build/RadKit.Revit.SDK.props/.targets) and is enabled with <RadKitModule>true</RadKitModule>. Modules get a per-year deploy (RadKitDeployModule: dll/pdb/module.huml/icons to %APPDATA%\\RadKit\\Revit\\{year}\\Modules), MSB3277 demotion, and build-time validation of their Revit references: RADKIT001 for a missing reference, RADKIT002/003 for a year mismatch, RADKIT000 when the year is unknown. The package bakes its Revit year at pack time, so the SDK package version decides the module's year. Revit references stay non-transitive (testing.md rule): modules declare them and the targets enforce them. In-repo, src/modules/Directory.Build.props/.targets import the same files, and the Alpha/Beta csprojs shrank to their name (+ Beta's WPF bits). Deploy output is byte-identical across both years; external consumption was verified against a locally packed SDK. Author doc: docs/conventions/module-csproj.md; gotchas in .claude/rules/build.md.
<!-- SECTION:FINAL_SUMMARY:END -->
