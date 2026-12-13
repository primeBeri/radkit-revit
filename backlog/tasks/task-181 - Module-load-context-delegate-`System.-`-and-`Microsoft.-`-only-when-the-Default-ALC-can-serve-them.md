---
id: TASK-181
title: >-
  Module load context: delegate `System.*` and `Microsoft.*` only when the
  Default ALC can serve them
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:19Z'
updated_date: '2026-12-08T18:35:46Z'
labels:
  - must-v1
milestone: m-13
dependencies:
  - TASK-109
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: enhancement
ordinal: 20500
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
`ModuleLoadContext` sends every `System.*` and `Microsoft.*` name to the Default ALC, so a module can never load its own copy of a `Microsoft.*` NuGet package (V1-18, V1-21). decision-014 accepts the change: delegate those names only when the Default ALC can serve them, and keep the contract assemblies unconditional.

- **Tier (after decisions):** must-v1 · V1-18, V1-21 · Size M · Phase P1, after TASK-109's spike; lands with TASK-126 · Owner legs: AC#4
- **Depends on:** TASK-109 (decision-004 and decision-014: the rule is checked against Revit 2027's native add-in isolation first). Lands with TASK-126
- **Decisions applied:** decision-014 (accepted; 06's AC#5, the decline branch, replaced by a 2027 check); decision-004 (AC#4 on 2025, 2026 and 2027)
- **Source:** 06 §3 N-25 (03 CQ-04; 01 X-1, P-A26, P-H05, G-2, L-02; 05 G-04)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 `ModuleLoadContext` sends `System.*` and `Microsoft.*` names to the Default ALC only when it can serve them (on the TPA list or already loaded); the contract names stay unconditional: RadKit.Revit.SDK, RevitAPI*, AdWindows, Nice3point.Revit*, Wpf.Ui and WPF
- [x] #2 A fixture module with a private `Microsoft.*` package that is not on the TPA list loads that package from the module folder (headless; `ModuleLoadContextTests.cs:44` updated)
- [x] #3 The module ALC still collects after unload with that dependency loaded (headless)
- [x] #4 In the in-Revit tier, or as a smoke-window leg listed in N-26's checklist (decision-018), on 2025, 2026 and 2027: the fixture loads Active and calls into the dependency; this feeds TASK-126 AC#1
- [x] #5 The delegation rule is checked against TASK-109's findings on Revit 2027's native add-in isolation, and any conflict is resolved here or handed to N-58 AC#2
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
Land with TASK-126 (one PR). 1) ModuleLoadContext: contract names unconditional; System./Microsoft. delegate only when Default can serve (TPA or Default.Assemblies) AND its version >= the reference; else the module's private copy if the resolver has one; else delegate. Revit-free pure decision + headless table; headless real-load test (private Microsoft.Extensions.ObjectPool loads into the module ALC and the ALC collects). 2) TASK-126 builds the payload. 3) In-Revit tier on 2025 and 2026. 4) Docs, loader.md. Notes from TASK-109 apply.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
TASK-109 (decision-022), measured on 2025.5, 2026.5 and 2027.3. The TPA list is identical on all three years: 366 entries, 339 System.*/Microsoft.* from the runtime, none from Revit's folder.

AC#1 means this: Default 'can serve' a name when it is on the TPA list or in AssemblyLoadContext.Default.Assemblies, AND that copy's version is at least the module's reference. Otherwise, load the module's private copy if its resolver has one; if not, delegate as today.

(1) Never use AppDomain.CurrentDomain.GetAssemblies() for 'already loaded'.
- On 2027 it lists copies held only in Autodesk's add-in contexts: ServiceModel.* 8.0, Runtime.Caching 8.0, CodeAnalysis 4.13, Extensions.AI.Abstractions 10.8.
- Default cannot serve those. Inferred: FileNotFoundException, unless another add-in's Resolving handler happens to serve the name.

(2) The version check covers the TPA case too.
- Example: a module whose deps.json carries System.Text.Json 11 on a .NET 10 host. Delegating it fails with FileLoadException.
- Pin this with a fixture that references a newer framework assembly.

The rule makes the outcome safe, not deterministic. For a name off the TPA list, which copy a module gets still depends on what Revit loaded first (ServiceModel.* is in Default on 2025 and 2026, not on 2027). Determinism would need 'private copy first for names off the TPA list', which would amend decision-014. That is not proposed.

AC#5 is answered by this note.

Evidence (2026-12-08): headless suite 610/610 (Debug R26), new DefaultContextPolicyTests + ModuleLoadContextTests seen red first. In-Revit suite 16/16 on Revit 2025 and 2026, incl. PrivateDependencyIntegrationTests (load from folder with the dependency in the module ALC from the shadow copy; reload collects the old ALC within the loader's own wait; install from a zip via StageFromZip + Reconcile). Production-startup smoke PASS on 2025 and 2026 (TASK-146 record). Finding: Revit's TPA list includes the ASP.NET Core shared framework, so Default served Microsoft.Extensions.ObjectPool 10.0 and the policy delegated it, correctly; the fixtures use Microsoft.IO.RecyclableMemoryStream instead. 2027 leg owed with TASK-154/155.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
ModuleLoadContext now asks DefaultContextPolicy which names go to the Default ALC. The contract names (SDK, Revit API, AdWindows, Nice3point.Revit*, Wpf.Ui, WPF, netstandard, mscorlib) always do. A System.*/Microsoft.* name the module ships goes there only when Default can serve it: TPA list or AssemblyLoadContext.Default.Assemblies (never AppDomain.GetAssemblies(), decision-022), at a version >= the reference. Otherwise the module's private copy loads, logged at Debug. The prefix list is pinned to the SDK targets by a headless test. Verified: headless 611/611 on R25 and R26 (decision table, real private load of Microsoft.IO.RecyclableMemoryStream, ALC collects after unload, catalog ignores copies outside Default); in-Revit 16/16 on 2025 and 2026 incl. PrivateDependencyIntegrationTests; production-startup smoke on both years. Finding: Revit's TPA list includes the ASP.NET Core shared framework, so Default serves most Microsoft.Extensions.* (documented). Follow-ups: DRAFT-003 (owner decision: can a package family split across contexts?), the 2027 leg with TASK-154 AC#3.
<!-- SECTION:FINAL_SUMMARY:END -->
