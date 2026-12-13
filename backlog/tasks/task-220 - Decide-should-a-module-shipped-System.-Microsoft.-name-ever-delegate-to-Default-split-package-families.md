---
id: TASK-220
title: >-
  Decide: should a module-shipped System.*/Microsoft.* name ever delegate to
  Default? (split package families)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-08T18:22:35Z'
updated_date: '2026-12-08T19:23:53Z'
labels:
  - must-v1
milestone: m-13
dependencies: []
priority: high
ordinal: 20550
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-126/181 Pass 1 review (2026-12-08). DefaultContextPolicy decides per name (decision-014/022): a framework name the module ships delegates when Default serves it at >= the referenced version. A package family can split across contexts when Revit's runtime serves one member at the referenced version and not another (e.g. module ships M.E.X 10 and M.E.X.Abstractions 11: X delegates, binds Default's Abstractions 10; module code sees Abstractions 11 types) -> InvalidCast/MissingMethod at JIT time instead of a load error. Options: (a) any shipped non-contract name loads privately (the .NET SDK already drops copies at or below the TFM, so delegation only affects Revit-runtime extras such as ASP.NET Core's and other add-ins' copies); (b) keep the rule, document 'keep a family on one version' (done in module-csproj.md) and rely on the Debug log line added in TASK-181. Owner decision: it revisits decision-014's wording.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A module's own copy of a non-contract, non-platform assembly (Microsoft.Extensions.* included) loads into its ALC even when the Default ALC holds the same name at the same version (headless test on a real Default-loaded assembly).
- [x] #2 A name the module does not ship, and every contract name, still resolves from the Default ALC.
- [x] #3 The loader no longer queries what the Default ALC has loaded (DefaultContextCatalog removed); a private System.*/Microsoft.* load is still logged at Debug.
- [x] #4 decision-024 records the choice and supersedes decision-014; loader.md, module-csproj.md, the 2026-07-04 record and the SDK targets comment state the new rule.
- [x] #5 In-Revit suite and production-startup smoke pass on 2025 and 2026.
- [x] #6 Revit's .NET platform (RuntimePlatform, from the TPA list) resolves from Default when Revit's copy is at least as new as the copy the module ships; a newer shipped copy serves every reference to that name, with a Warning (headless tests with real runtime assemblies; in-Revit classification test).
- [x] #7 ContractSurfaceTests fails when a shared assembly public API names an assembly that is neither contract nor platform, and when a contract DLL Core ships is not scanned.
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
Owner chose option (a) on 2026-12-08 (MANUAL-CHECKS.md). Checked first: the SDK references only the Revit API, and Core's shared packages depend only on each other (WPF-UI -> WPF-UI.Abstractions), so no System.*/Microsoft.* type crosses the shared surface.
1. Loader (Complex, TDD): DefaultContextPolicy.ShouldDelegate(name, hasPrivateCopy) = contract or no private copy. Delete DefaultContextCatalog, the served-version seam and its tests; the Debug line logs a private System.*/Microsoft.* load without a served version. Headless proof on a real assembly the test process's Default holds: the module's copy still loads into the module ALC.
2. Records and docs (Standard): decision-024 supersedes decision-014; rewrite loader.md, module-csproj.md (Dependencies), the 2026-07-04 record note and the SDK targets comment; history entry for the rule change.
3. Validation: standard verification on R25/R26, in-Revit suite and production smoke on 2025 and 2026; end-of-plan Pass 1 (Complex task); learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (TASK-126 finishing, 2026-12-08): m-13, must-v1, right after TASK-181. It decides runtime behaviour that the freeze gate fixes, so it must be settled before P3. Owner decision: it revisits decision-014's wording. Claude's recommendation: option (a). The .NET SDK already drops package copies at or below the target framework, so the copies a module ships are its deliberate choice. Always loading them privately removes the split-family failure; the only cost is a duplicate load where Revit's runtime happens to hold an equal or newer copy.

AC#1 amended and AC#6-7 added 2026-12-08: three readiness reviews moved the rule. (1) Loading every shipped name privately broke the platform types the Revit API exposes (RevitAPI returns System.Drawing.Bitmap): Revit's .NET platform stays shared. (2) Always delegating the platform broke Microsoft.Extensions.* 11 under .NET 10 (the binder refuses a higher reference): version-gated. (3) A per-reference gate could put two System.Text.Json in one module: keyed on the shipped copy. The owner's intent (a module's own Microsoft.Extensions.* load privately, deterministic result) holds; flagged to the owner in MANUAL-CHECKS.md. Final evidence at 73df80d: standard verification R25/R26 634/634, 0 warnings, format clean; in-Revit 18/18 on 2025 and 2026; production smoke on both years (fixture Active, dependency from its shadow copy; GammaModule gate-rejected on 2025 as designed).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The owner chose option (a) on 2026-12-08. A module's own copies load privately, so Microsoft.Extensions.* families never split between Revit's copies and the module's. Three readiness reviews refined the rule into decision-024 (supersedes decision-014). The ModuleLoadContext delegates contract names (now including AdskRcManaged, which RevitAPI exposes) and names the module does not ship. It also delegates Revit's .NET platform (RuntimePlatform: the Microsoft.NETCore.App and Microsoft.WindowsDesktop.App folders on the TPA list), when Revit's copy is at least as new as the copy the module ships. Otherwise the shipped copy serves every reference to that name, with a Warning that platform types such as Bitmap then won't match the Revit API's. Everything else the module ships loads privately. The loader never reads what Default has loaded, so the outcome depends only on the module's files and the TPA list. ContractSurfaceTests reads the shared assemblies' public signatures from metadata (SDK, Nice3point, WPF-UI, the Revit API reference assemblies) and fails on anything outside contract plus platform, or on an unscanned contract DLL. A test also keeps RevitAPI.dll out of the headless output. Verified at 73df80d: standard verification R25/R26 634/634, 0 warnings, format clean. In-Revit 18/18 on 2025 and 2026, including the platform classification on Revit's own TPA list. Production smoke on both years. Each of the three rule changes was reproduced red first with real runtime assemblies. Follow-ups: TASK-155 note (the newer-runtime tests need .NET 11 after the net10 retarget), TASK-146 smoke-window leg (a module on Microsoft.Extensions.DependencyInjection 11 plus a helper built against System.Text.Json 10), TASK-085 AC#3 rewritten, DRAFT-002 (one-off unload-timeout warnings in one 2026 run).
<!-- SECTION:FINAL_SUMMARY:END -->
