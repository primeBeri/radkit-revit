---
id: TASK-109
title: >-
  Revit 2027 spike (start of P1): native add-in isolation, the .NET 10 runtime
  and the target framework (V1-42)
status: Done
assignee:
  - '@claude'
created_date: '2026-07-04T20:02:00Z'
updated_date: '2026-12-08T17:48:01Z'
labels:
  - route-to-v1
  - revit-2027
  - must-v1
milestone: m-18
dependencies: []
references:
  - docs/decisions/2026-07-04-core-dependency-isolation.md
  - plans/route-to-v1/03-multi-version-and-deployment.md
priority: high
type: spike
ordinal: 20100
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Decision-004: 1.0 supports Revit 2025, 2026 and 2027, so this spike is Must-v1 and runs first in P1, ahead of the module load-context change (TASK-181) and the Bootstrap-to-Core contract (TASK-165), because it is the largest unknown. The implementation is TASK-154, with the 2027 build axis split out as TASK-155 so that it can start beside this spike. Report AC#1-2 first (the isolation verdict and the decision-014 check), AC#3 second and AC#4 last: a worst-case AC#1 triggers the owner's review of decision-004 (decision-019).

The scheduled decision point in docs/decisions/2026-07-04-core-dependency-isolation.md:82-90 has arrived. Revit 2027.3 is installed on the dev machine, and 2025.5/2026.5 already run net8 add-ins on .NET 10 (the ".NET 10 preview retrofit" in the old text has shipped; .claude/rules/build.md:25). Revit 2027 runs on .NET 10 and declares a native add-in isolation model in the .addin manifest (PublicAssemblies / ClientIdDependency / ContextNameDependency), which may interact with RAD·kit's collectible module load contexts, the Default-ALC sharing of the SDK and Wpf.Ui, and the Bootstrap hand-off. The bundle is gated to 2025 and 2026 today (pack-bundle.ps1:52).

Decision-010 makes the .NET 10 runtime the support floor and sends the net8.0-windows versus net10.0-windows question for the SDK and Core here; the SDK's target framework is a frozen surface for module authors, so the answer goes on the freeze-gate list. Decision-014 (module dependencies may be private, including System.* and Microsoft.* packages) is checked against 2027's isolation model here.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Revit 2027's add-in isolation model (PublicAssemblies / ClientIdDependency / ContextNameDependency) is evaluated in Revit 2027 against the constraints in the 2026-07-04 decision record (SDK and Wpf.Ui type identity in the Default ALC), against collectible module load contexts and their unload, and against the Bootstrap-to-Core hand-off; the result is recorded in a decision record.
- [x] #2 The ALC delegation change accepted in decision-014 (TASK-181) is checked against 2027's isolation model, and any conflict is recorded before TASK-181 starts.
- [x] #3 The target framework for the SDK and Core (net8.0-windows for every year, or a net10.0-windows axis) is decided and recorded (decision-010), together with the build-matrix approach for 2027 (Release R27 configuration, lockfile, bundle component), and put on the freeze-gate list.
- [x] #4 Every 1.x frozen surface that 2027 support touches is listed: SDK package and year versioning, module.huml year fields, asset names, MSBuild knobs, .addin generation and the Bootstrap-to-Core contract. Each entry states what TASK-154 changes before 1.0.0, and each such change is on the freeze-gate list.
- [x] #5 AC#1-4 are recorded before TASK-181 and TASK-165 start, and in any case before TASK-131's API baseline is committed.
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
Spike in Revit 2027.3 (measured, not inferred): 1) throwaway net10 build vs Nice3point 2027.4 deployed to Addins\2027 (TASK-155 gets the workarounds); 2) default mode (no ManifestSettings): ALC of Bootstrap/Core/SDK/Wpf.Ui, SDK type identity, command dispatch, module unload, theming, probed in-process via rvt-mcp; 3) isolated mode (UseRevitContext=False, ContextName, PublicAssemblies): same probes, Bootstrap LoadFrom target, cost a throwaway patch delegating contracts to Core's ALC -> decision-019 verdict (decision-022); 4) decision-014 vs 2027 TPA and Default-ALC contents (TASK-181); 5) net10 builds on 2025.5/2026.5 -> TFM decision-023 + 2027 build matrix; 6) decision record docs/decisions/2026-12-08-revit-2027-isolation-and-tfm.md, frozen surfaces onto the freeze-gate list (roadmap.md), notes on TASK-154/155/165/181; 7) standard verification, restore deployments; 8) Pass 1 review; 9) learning capture. Known before start: 2025 25.5.10 and 2026 26.5.0 run .NET 10; Nice3point 2027 refs are net10.0-windows only; UseRevitContext defaults True (revapidocs 2027 WhatsNew).
Comments:
--------------------------------------------------
#1 - 2026-12-07 09:12 (UTC)
P0b backlog rewrite (2026-12 audit): rescope to the Must-v1 Revit 2027 spike at the start of P1 (implementation split off), no milestone -> m-18. Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-004, decision-010, decision-014, decision-019.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-08, the spike's run. Everything was measured in Revit; see the record for the tables.

- Throwaway build: net10 against Nice3point 2027.4 compiled with no source changes. Deployed to Addins\2027 and probed in-process via rvt-mcp. Every launch was unattended: a user32 loop clicked 'Load Once' on the 'Security - Unsigned Add-In' prompt.
- Default mode on 2027: identical to 2025 and 2026.
  - The in-Revit suite passed 13/13, including both ALC-collection tests and sample.rvt in 2027.
  - rvt-mcp's unload 'timeouts' appear on 2026 too: it is rvt-mcp's pin (integration-testing.md), not 2027.
- Isolated mode: variants A to D.
  - A: only the Bootstrap is isolated; LoadFrom sends Core back to Default.
  - B: Core is isolated, and that breaks module identity and Wpf.Ui pack URIs.
  - D: B plus host delegation plus a Default.Resolving handler fixes everything measured, including the wpf.md module-window pattern unchanged, ApplyWpfUiControls, the theme swap and dispatch.
- net10 on 2025.5 and 2026.5: start-up, modules Active, dispatch. net8-built modules load beside the net10 Core.
- TPA: identical on all three years (366 entries). On 2027, Autodesk's add-ins hold ServiceModel.*, Runtime.Caching, CodeAnalysis and Extensions.AI.Abstractions in their own contexts.
- Pass 1 review (Radberi-ProductionReadiness) found 15 items. All were applied:
  - the broken roadmap row;
  - .addin updatability through a Core self-update (CoreUpdateStager takes Contents/{year}/ whole, so no bundle reinstall is needed);
  - the 2027 pins at 2027.0.x;
  - the Bootstrap kept net8 on 2025 and 2026, with a floor message;
  - the scoped resolver for TASK-165;
  - the TPA version check for TASK-181;
  - the module-retarget consequence;
  - TASK-155's full sweep list;
  - variant D measured, to settle the 'no frozen surface breaks' claim;
  - the table gaps;
  - inferred claims marked.
- Item 15 remains: the description's 'pack-bundle.ps1:52' year gate is really the  default at line 17. TASK-155's note names both lines.
- Clean-up: throwaway csproj, props and lock files reverted. Addins\2027 is back to RvtMcp only, %APPDATA%\RadKit\Revit\2027 is removed, and the Addins\2025 and 2026 net8 builds are redeployed by the standard verification.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:48Z

---

P0b backlog rewrite (2026-12 audit): rescope to the Must-v1 Revit 2027 spike at the start of P1 (implementation split off), no milestone -> m-18. Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-004, decision-010, decision-014, decision-019.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Revit 2027 spike: the verdict is the best case, so decision-019's tripwire is not triggered. Records: docs/decisions/2026-12-08-revit-2027-isolation-and-tfm.md, decision-022 and decision-023.

- AC#1 (isolation): RAD·kit runs on 2027 in Revit's default add-in context with no change.
  - The in-Revit suite passed 13/13 on 2027, including the ALC-collection tests; SDK identity and Wpf.Ui stay in Default.
  - 2027's native isolation is opt-in. Variant D shows Core can be isolated later with Core-only changes and no change to modules or the wpf.md window pattern.
  - decision-022: 1.0 ships default mode on every year, and isolation is TASK-218 (post-1.0, m-21). The Bootstrap becomes isolation-ready in 1.0 (TASK-165), because it is the one part self-update can't replace.
- AC#2 (decision-014): the rule holds on 2027, with two precisions on TASK-181.
  - 'Already loaded' means Default.Assemblies, never AppDomain.GetAssemblies(), which on 2027 lists copies in Autodesk's add-in contexts.
  - Both the TPA list and loaded copies need a version check.
- AC#3 (TFM): decision-023.
  - net10.0-windows on every year (2027's packages are net10-only; the .NET 10 floor makes it safe on 2025.5 and 2026.5, measured).
  - The Bootstrap stays net8 on 2025 and 2026, with a floor message.
  - 2027 pins at 2027.0.x, and the R27 build matrix goes to TASK-155.
  - On the freeze-gate list (06 §1).
- AC#4: the frozen-surface table is in the record. What changes before 1.0.0: the TFMs (TASK-155) and the Bootstrap hand-off and floor check (TASK-165). The rest is additive or unchanged. Each is on the freeze-gate list.
- AC#5: recorded before TASK-181, TASK-165 and TASK-131's baseline start. Notes are on TASK-154 (re-sized S; AC#1 met by decision), 155, 165, 181, 110 and 217.

Also:
- The smoke skill now drives Revit's unsigned prompt ('Load Once'), so the prompt is no longer a user check; integration-testing.md is aligned, and there is a history entry.
- Standard verification passed on 2025 and 2026: 0 warnings, 587/587 tests, format clean.
- Pass 1 review: 15 findings, all applied.

Risks: 2027 via the ApplicationPlugins bundle is unmeasured (TASK-155 AC#3). The in-Revit suite on net10 on 2025 and 2026 is not yet run (TASK-155).
<!-- SECTION:FINAL_SUMMARY:END -->
