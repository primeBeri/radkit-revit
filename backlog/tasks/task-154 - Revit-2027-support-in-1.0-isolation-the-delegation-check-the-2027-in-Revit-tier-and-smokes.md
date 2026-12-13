---
id: TASK-154
title: >-
  Revit 2027 support in 1.0: isolation, the delegation check, the 2027 in-Revit
  tier and smokes
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:28Z'
updated_date: '2026-12-08T23:26:37Z'
labels:
  - must-v1
milestone: m-18
dependencies:
  - TASK-109
  - TASK-155
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: feature
ordinal: 20650
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
decision-004 puts Revit 2027 in 1.0, against the audit's recommendation: V1-42 becomes Must and V1-01 covers three years. Revit 2027 runs on .NET 10 and introduces native add-in isolation, which may interact with RAD·kit's collectible module load contexts and the Bootstrap hand-off. TASK-109's spike assesses that at the start of P1; this task implements the result. The build axis (configurations, CI, bundle) is N-63, split out so that it can start beside the spike.

- **Tier (after decisions):** must-v1 · V1-42, V1-01, and the 2027 leg of every criterion · Size M provisionally (06's L included the build axis, now N-63; re-size when TASK-109 reports) · Phase P1, after TASK-109's spike · Owner legs: the 2027 smokes and in-Revit runs
- **Depends on:** TASK-109 and N-63 (the build axis). N-26's 2027 legs follow AC#3 (AC-level)
- **Milestone:** m-18, beside TASK-109 and the per-year release work (CI, bundle, floor), because decision-004 does not create the ‘1.1 — Revit 2027’ milestone
- **Decisions applied:** decision-004 (post-v1 → must-v1; milestone ‘1.1 — Revit 2027’ → m-18; 06's three ACs widened to configurations, CI, bundle, in-Revit tier and RC); decision-010 (the TFM follows TASK-109's spike and is on the freeze-gate list); decision-014 (N-25's delegation rule is reassessed against 2027 isolation); split at the owner's P0b answer (2026-12-07): the build axis, CI and bundle moved to N-63
- **Source:** 06 §3 N-58 (02 TASK-109 split, G-28)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Core dependency isolation on 2027 is implemented through Revit's native add-in isolation model, or a decision not to is recorded, following TASK-109's spike
- [x] #2 The ModuleLoadContext delegation list (after N-25) is reassessed against 2027's isolation, with headless tests for any change
- [x] #3 The in-Revit tier runs on 2027 (the runner's year switch, and a sample model that opens in 2027), and the headless, in-Revit and RC smokes pass on 2027, recorded in N-26
- [x] #4 The supported-years line in `CLAUDE.md` names 2027 once AC#1-3 hold (the owner approves the CLAUDE.md edit)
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
Plan (2026-12-08, owner-delegated overnight run; S size, verification-led; no Complex task, so inline self-review):
1. In-Revit tier on 2027 at master 75ed9aa via `tools/run-integration-tests.ps1 -Configuration "Debug R27"` (the runner's year switch), with the Load Once clicker beside it. Fix the runner header, which still says to click "Always Load" (the checklist skill says Load Once; Always Load is a lasting trust change).
2. The owed 2027 legs of smoke window 1, Claude-run in-host via rvt-mcp and the log: TASK-162 legs 1-6 (start-up rollback), TASK-145 (tab-limit and blank-panel probes), TASK-161 (disable/enable/reload/update lifecycle), TASK-158 (GitHub 304 path), TASK-156 already run on 2027.
3. Record per leg in TASK-146 and here; AC#4: CLAUDE.md already names 2027 (PR #46, owner-merged), so it is met.
4. Standard verification, inline self-review, learning capture, PR (owner delegated merging overnight).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
TASK-109 reported 2026-12-08 (decision-022, decision-023; docs/decisions/2026-12-08-revit-2027-isolation-and-tfm.md).
- AC#1 is met by decision-022 ('a decision not to is recorded'): 1.0 runs in the default context on 2027. Native isolation is TASK-218, after 1.0.
- AC#2: TASK-181's two precisions (Default.Assemblies, never AppDomain.GetAssemblies(); a version check on both the TPA list and loaded copies) are the 2027 reassessment, so there is no further delegation change for 1.0.
- AC#3: the in-Revit suite already runs on 2027.
  - A net10 build with RevitYear=2027 made ricaun launch 2027 from the RevitAPI reference alone; 13/13 passed and sample.rvt opened.
  - What remains: the runner's -Configuration 'Debug R27' after TASK-155, the smokes, and the ApplicationPlugins bundle install on 2027 (unmeasured).
  - No AdWindowsBridge reflection warnings appeared on 2027, across start-up and in-session reloads.
- Re-size: S (was M provisionally).

From TASK-181/126 (2026-12-08): AC#3's 2027 in-Revit run includes PrivateDependencyIntegrationTests (private Microsoft.IO.RecyclableMemoryStream loads into the module ALC from the shadow copy, reload collects, zip install resolves); that run closes TASK-181 AC#4's 2027 leg. AC#2: DefaultContextPolicy reads 'already loaded' from AssemblyLoadContext.Default.Assemblies (decision-022), so Autodesk's 2027 add-in contexts are not counted; reassess only if 1.0's default-context model changes (TASK-218).

2026-12-08 (TASK-220): decision-024 supersedes decision-014. On 2027 the loader delegates the contract, Revit's .NET platform (Microsoft.NETCore.App and Microsoft.WindowsDesktop.App on the TPA list) and names a module does not ship; it no longer reads what Default has loaded. The 2027 leg runs RuntimePlatformIntegrationTests and ContractSurfaceTests against the 2027 API with the rest of the in-Revit suite.

Correction (same day, TASK-220 re-check): Revit's .NET platform delegates only when the runtime has the referenced version; a newer platform reference (Microsoft.Extensions.* 11 under .NET 10) loads the module's copy with a Warning. Run the 2027 leg with that rule.

Correction 2 (TASK-220 third review): the platform gate is keyed on the copy the module ships, not on each reference: Revit's copy when it is at least as new, else the module's copy for every reference to that name.

2026-12-08 (Claude, owner-delegated overnight run): AC#3's remaining legs ran on Revit 2027.3 at master 75ed9aa (Debug R27), all PASS; per-leg record in TASK-146 (smoke window 1, 2027 legs).
- In-Revit tier: run-integration-tests.ps1 -Configuration "Debug R27" 18/18 (the runner's year switch from TASK-155; sample.rvt opens in 2027).
- TASK-162 legs 1-6, TASK-161 legs (incl. in-session Update Modules from a real ribbon click ending Updated), TASK-145 probes, TASK-158 GitHub 304 leg.
- Runner and docs: "Load Once", never "Always Load".
- Learning (admission test passed: the old rule misled): once rvt-mcp has run a script in a Revit session, every module's unload times out, start-up-loaded ones included. Rule in integration-testing.md; how to run commands without rvt-mcp in revit-manual-test-checklist step 4a; story in history/rules/testing.md.
- AC#4: CLAUDE.md has named 2027 since PR #46 (owner-merged).
- Standard verification: R25 657/657, R26 657/657, R27 656/657 then 657/657 on four reruns (one flake, see TASK-225; no compiled code changed), 0 warnings, format clean.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## TASK-154: Revit 2027 support in 1.0, closed by verification

Most of TASK-154 landed with TASK-109 (decision-022/023/024), TASK-181 and TASK-155. This PR records the rest: the 2027 in-Revit tier and every 2027 leg still owed from smoke window 1. All were run unattended on Revit 2027.3, on master 75ed9aa built `Debug R27`. It also fixes the unsigned-prompt advice in the runner and docs, and records how to drive Revit without rvt-mcp spoiling unload results.

### Acceptance criteria
- **AC#1** (isolation): decision-022 records the decision not to use 2027's native isolation in 1.0. TASK-218 takes it up after 1.0.
- **AC#2** (delegation list): reassessed under decision-024 (TASK-220), whose platform and contract rules have headless tests; no further change for 1.0.
- **AC#3** (in-Revit tier and smokes on 2027): `tools/run-integration-tests.ps1 -Configuration "Debug R27"` passed **18/18**. The 2027 smoke legs all **passed**; the results are on TASK-146:
  - **Start-up rollback (TASK-162 legs 1-6):**
    - an update that throws in `OnRevitStartup` rolled back;
    - an update that throws in `OnLoad` rolled back before the ribbon was built;
    - a good update applied;
    - after a crash before confirmation, the previous version was restored at the next start;
    - "Part of its ribbon appears only after a Revit restart" was shown, and the panel was back after the restart;
    - "19 steps succeeded" on every start.
  - **Module lifecycle (TASK-161):**
    - Reload Modules applied the button diff;
    - Disable, Enable, and Enable of a module disabled at start-up all behaved correctly;
    - two developer-mode reloads were clean;
    - **Update Modules clicked on the real ribbon ended Updated** (1.0.3 → 1.0.6, unloaded in session).
  - **Tab limit and blank panel (TASK-145):** the blank panel is in Error; tab 18 was refused at runtime and tabs 19–25 were skipped by the plan.
  - **GitHub 304 (TASK-158 AC#5):** no hang, and the 304 lines appear in order.
- **AC#4**: `CLAUDE.md` has named 2027 since PR #46, which the owner merged.

### Changes
- `tools/run-integration-tests.ps1`, `docs/conventions/{integration-testing,testing}.md`: click **Load Once**, not "Always Load", on the unsigned-add-in prompt, as the checklist skill already said.
- `.claude/rules/integration-testing.md` and `.claude/history/rules/testing.md`:
  - **What was found:** once rvt-mcp has run any script in a Revit session, every module's unload times out, including modules loaded at start-up. The old rule said only modules loaded during a script were affected.
  - **Rule now:** never measure unload in such a session.
- `revit-manual-test-checklist` skill, new step 4a, which runs a command without rvt-mcp:
  - open a model from the command line;
  - click the tab and the button through UI Automation;
  - click TaskDialog buttons with Win32 `BM_CLICK`;
  - close each dialog before the next click.

### Findings
- **TASK-223:** the "could not be unloaded" sighting from TASK-156 was most likely the rvt-mcp pin. A real ribbon click on 2027 unloaded and updated cleanly. A note was added; the task stays open on its own evidence.
- **Requests per check:** each check against a GitHub source sends two requests, one for modules and one for Core bundles. TASK-167 already covers this, so no new draft.
- No drafts were created by this task.

### Test plan
- **Standard verification:** R25, R26 and R27 build with 0 warnings and pass the headless suite; the format check is clean.
- **In-Revit tier on 2027:** 18/18.
- **Revit smoke on 2027.3:** run unattended, as listed above. 2025 and 2026 legs were already recorded in TASK-146.
- **Not run:** the visual Output/Log tab switching (TASK-158 step 4) and TASK-145's optional unreachable-directory leg on 2027.
<!-- SECTION:FINAL_SUMMARY:END -->
