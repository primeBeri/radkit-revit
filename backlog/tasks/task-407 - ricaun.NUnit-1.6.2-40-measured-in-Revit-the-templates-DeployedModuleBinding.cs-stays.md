---
id: TASK-407
title: >-
  ricaun.NUnit 1.6.2 (#40) measured in Revit: the template's
  DeployedModuleBinding.cs stays
status: Done
assignee:
  - '@claude'
created_date: '2026-12-18T20:13:07Z'
updated_date: '2026-12-18T23:29:56Z'
labels:
  - should-v1
  - chore
milestone: m-20
dependencies:
  - TASK-387
priority: low
ordinal: 41975
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Follow-up to TASK-387. ricaun fixed ricaun-io/ricaun.NUnit#40 in ricaun.NUnit 1.6.2 (2026-12-18), but RAD·kit consumes ricaun.RevitTest.TestAdapter, which embeds its own ricaun.NUnit in the adapter DLL: 1.12.1 (our pin) still carries 1.6.1, and so does 1.13.0-alpha.1 (built 2026-12-17). RevitTest's Application references ricaun.NUnit Version="*", so the next RevitTest build picks the fix up. ricaun's fix differs from the one proposed in #40: ReadExistingAssembly now reuses a loaded assembly only from the Default context or an IndividualAssemblyLoadContext (Assembly.LoadFile), so it also skips copies in Revit 2026/2027's non-collectible AddInLoadContext, where Core and its RadKit.Revit.SDK live. A test's SDK reference may therefore bind to the test's own SDK copy, not Core's, on 2026/2027: measure that before removing anything. Blocked until a ricaun.RevitTest release (stable, per TASK-355's rule) carries ricaun.NUnit >= 1.6.2.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 RAD·kit's in-Revit tier passes in full on 2025, 2026 and 2027 with a ricaun.RevitTest that carries ricaun.NUnit 1.6.2
- [x] #2 A template family's in-Revit tests are measured on every supported year with the module deployed and DeployedModuleBinding.cs removed, and each failure's cause is recorded
- [x] #3 DeployedModuleBinding.cs is kept or removed on that evidence, and its comment, integration-testing.md and the template README say why
- [x] #4 The result is reported on ricaun-io/ricaun.NUnit#40
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. Pin ricaun.RevitTest 1.13.0-alpha.2 (carries ricaun.NUnit 1.6.2) in a throwaway worktree; RAD·kit's in-Revit tier on 2025, 2026 and 2027. 2. The pyRevit family with the module deployed and DeployedModuleBinding.cs removed, on all three years. 3. 2025/2026 failed: a temporary in-Revit dump of every AppDomain.AssemblyResolve handler, each asked for the module. 4. Report on ricaun-io/ricaun.NUnit#40 (owner's OK). 5. Keep the file: correct its comment, integration-testing.md and the template README (owner's go-ahead); the pyRevit family's copy too (local commit 0ecbfdb). No pin change: alpha.2 is a pre-release (TASK-355's rule).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Blocked (2026-12-18): waiting on a ricaun.RevitTest release that carries ricaun.NUnit >= 1.6.2. Check with: gh release list -R ricaun-io/ricaun.RevitTest; the adapter embeds ricaun.NUnit, so a NuGet ricaun.NUnit bump alone does nothing.

2026-12-18: asked on ricaun.NUnit#40 (issuecomment-7852232481) for a RevitTest build carrying ricaun.NUnit 1.6.2 (a pre-release is fine for testing). Owner: raise the AddInLoadContext question there only after we've measured it on 2026/2027.

2026-12-18: owner asked to test 1.13.0-alpha.2. Usage check said stop (reading 12.2 h old); owner present, proceeding on their request.

Leg 1 (2026-12-18, worktree RadKit-s407, branch chore/task-407-ricaun-alpha off 2e2c10e): ricaun.RevitTest.TestAdapter 1.13.0-alpha.2 pinned; its Application DLLs embed costura ricaun.NUnit 1.6.2 (checked in the release zip). RAD·kit's in-Revit tier, tools/run-integration-tests.ps1, Core deployed: 77/77 on 2025.5 (25.5.10.17), 2026.5 (26.5.0.55) and 2027.3 (27.3.0.28); each test reported once; TRX shows adapter 1.13.0-alpha.2. So skipping Core's AddInLoadContext copies on 2026/2027 breaks nothing in RAD·kit's own tier.

Leg 2 (2026-12-18): the pyRevit family on alpha.2 with DeployedModuleBinding.cs removed, module deployed (Release R2x): 2027.3 26/26; 2026.5 0/26 and 2025.5 0/26, all 'A non-collectible assembly may not reference a collectible assembly'. Adapter in bin and the Application bundle Revit loaded were both 1.13.0-alpha.2; ricaun.NUnit.1.6.2 loaded.

Cause, measured with a temporary in-Revit dump (never committed) that called each AppDomain.AssemblyResolve handler with the module's name and the test assembly as requester: ricaun.NUnit 1.6.2's handler now returns the test's own copy on every year (the fix works), but it is last in the list. Earlier handlers from Autodesk add-ins that ship with Revit return RAD·kit's collectible copy first: 2025.5 Autodesk.MacroManagerUI (MacroManagerUIApp.AssemblyResolve), Autodesk.PnIDModeler.Application (RevitPnIDIteropRibbonPanel.ResolveAssembly) and FabricationPartBrowser (FabPartBrowserApplication.ResolveAssembly); 2026.5 the PnID and Fabrication ones; 2027.3 none of them is registered. CoreHandOff.Resolve returns null, as designed. This also explains TASK-387's finding that the test context's Resolving event never fired: an AssemblyResolve handler answered first.

RAD·kit Core, Bootstrap and SDK sit in the Default context on 2025, 2026 and 2027 (dump), not in an AddInLoadContext, so ricaun's skipping of other contexts does not touch RAD·kit; the 77/77 tier agrees. Outcome so far: DeployedModuleBinding.cs stays (needed on 2025/2026 whatever ricaun does); integration-testing.md and the template README must stop saying to delete it once ricaun ships #40. Throwaway pyRevit branch and the diagnostic test deleted; RadKit-s407 holds only the uncommitted alpha.2 pin.

Reported on ricaun-io/ricaun.NUnit#40 (issuecomment-7856280480), owner's OK 2026-12-18. The 1.13.0-alpha.2 pin was not committed: a stable 1.13 can be adopted in a routine bump, as it changes nothing for RAD·kit (the template file covers every year either way).

Learning capture: nothing for the rules. The mistake (deleting the file after a ricaun release) is guarded where it would be made: the file's own comment says to keep it, with the cause. DoD#1: comment and docs only; CI's matrix (template job included) on the PR's final commit.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
ricaun fixed ricaun-io/ricaun.NUnit#40 in ricaun.NUnit 1.6.2, which ricaun.RevitTest 1.13.0-alpha.2 carries. Measured with that alpha: RAD·kit's in-Revit tier passes 77/77 on 2025.5, 2026.5 and 2027.3. A template family (pyRevit Tools) with its module deployed and DeployedModuleBinding.cs removed passes 26/26 on 2027.3 but fails 26/26 on 2025.5 and 2026.5 with the old 'A non-collectible assembly may not reference a collectible assembly'.

Cause, from a temporary in-Revit dump of every AppDomain.AssemblyResolve handler: ricaun's handler now returns the test's own copy, but it is last. Earlier handlers from add-ins that ship with Revit return RAD·kit's collectible copy first: Macro Manager (2025), P&ID Modeler and Fabrication Part Browser (2025 and 2026). None is registered on 2027. RAD·kit's own resolver returns null, as designed. Core, Bootstrap and SDK sit in the Default context on all three years, so ricaun's narrowing to Default and LoadFile contexts does not touch RAD·kit.

So the template's DeployedModuleBinding.cs stays. Its comment, docs/conventions/integration-testing.md and the template README now give the measured cause and say to keep it whatever ricaun version is used; before, the file said to delete it once ricaun shipped the fix, which would have broken every family's 2025 and 2026 in-Revit tests. The pyRevit family's copy got the same correction (local commit). The result is reported on #40, with a suggestion that ricaun load test assemblies into a context with its own Load override, which runs before any AssemblyResolve handler.

No pin change: alpha.2 is a pre-release (TASK-355's rule); a stable 1.13 is a routine bump.

Verified: in-Revit tiers above (TRX per year, adapter 1.13.0-alpha.2 confirmed in bin and in the loaded Application bundle); comment and docs only in this PR, checked by CI's template job.
<!-- SECTION:FINAL_SUMMARY:END -->
