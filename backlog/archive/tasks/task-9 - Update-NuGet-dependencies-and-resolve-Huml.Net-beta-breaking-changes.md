---
id: TASK-9
title: Update NuGet dependencies and resolve Huml.Net beta breaking changes
status: Done
assignee: []
created_date: '2026-06-15 22:15'
updated_date: '2026-06-15 22:48'
labels:
  - housekeeping
  - dependencies
dependencies: []
documentation:
  - src/RadKit.Revit.SDK/ModuleManifest.cs
  - .claude/rules/huml.md
priority: high
ordinal: 500
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Bring all NuGet packages up to date before M1 implementation begins. Huml.Net has its first beta release with known breaking changes — these must be found and fixed before any further development touches HUML parsing.

**Steps:**
1. Run `dotnet list package --outdated` across all projects in the solution (Core, SDK, IconHelper, any test projects)
2. Review the Huml.Net beta changelog/release notes for breaking changes
3. Update Huml.Net to the latest beta release
4. Fix any compilation errors or behavioural regressions caused by breaking changes
5. Run the existing HUML deserialization tests (`SDK.Tests/TestData/` sample manifests)
6. Manually verify module loading in Revit 2026 — confirm AlphaModule and BetaModule load cleanly from their `module.huml` files
7. Update remaining outdated packages where safe (check for any Revit API version constraints before bumping Nice3point packages)

**Huml.Net-specific things to check:**
- KebabCase naming policy API (used in `ModuleManifest` deserialization)
- `GuidConverter` registration API
- Any changes to how `null` / optional fields are handled
- Any changes to vector (`::`) or scalar (`:`) parsing behaviour

The existing skill file `.claude/rules/huml.md` and the `huml-dotnet` skill cover the expected usage patterns — use these as the reference for what correct behaviour looks like after the update.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 dotnet list package --outdated returns no outdated packages (or remaining outdated packages are explicitly justified and noted)
- [x] #2 Huml.Net updated to its latest beta release
- [x] #3 All existing HUML deserialization tests pass after the update
- [x] #4 AlphaModule and BetaModule load without errors in Revit 2026
- [x] #5 Module ribbon tabs appear correctly after load (confirms manifest parsing is intact)
- [x] #6 Any breaking change workarounds or API differences noted in .claude/rules/huml.md
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-06-15 22:41
---
AC #4 and #5 (Revit 2026 manual load) require a deploy-and-launch in Revit — cannot be verified headlessly. Mark once confirmed in Revit. The pre-existing ModuleLoaderTests failure (RevitAPIUI not available in test runner) is unrelated to this task and pre-dates these changes.
---

created: 2026-06-15 22:48
---
Manual Revit 2026 verification complete — AlphaModule and BetaModule load without errors and ribbon tabs appear correctly (AC #4, #5). DoD #2: Nice3point 2027.x upgrade is deferred to the Revit 2027 support milestone; documented in .claude/rules/huml.md under 'Deferred package updates'.
---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Introduced `Directory.Packages.props` (central package management) — all 12 package versions now live in one file; version attributes stripped from Core, SDK.Tests, and IconHelper csprojs.\n\nHuml.Net bumped 0.2.0-alpha.2 → 0.2.0-beta.1. Two breaking changes fixed: static facade renamed `Huml.Net.Huml` → `Huml.Net.HumlSerializer` (5 files updated: ConfigLoader.cs, ModuleLoader.cs, IconGenerator.cs, GuidConverter.cs, ModuleManifestDeserializationTests.cs) and writer context renamed `HumlSerializerContext` → `HumlWriterContext` in GuidConverter.Write. GuidConverter itself is still required (no native Guid support in this release).\n\nSystem.CommandLine bumped 2.0.8 → 2.0.9.\n\nNice3point.Revit.* stays at 2026.1.0 — the latest NuGet release is 2027.0.x (Revit 2027 API boundary; no 2026.x patch exists).\n\nBuild: 0 warnings, 0 errors. HUML deserialization tests: 17/19 pass (1 skipped — needs compiled test module; 1 pre-existing failure — ModuleLoaderTests requires RevitAPIUI.dll at runtime, unrelated to this task). All manifest and config tests green.\n\nManual Revit verification (AC #4, #5) still required."
<!-- SECTION:FINAL_SUMMARY:END -->
