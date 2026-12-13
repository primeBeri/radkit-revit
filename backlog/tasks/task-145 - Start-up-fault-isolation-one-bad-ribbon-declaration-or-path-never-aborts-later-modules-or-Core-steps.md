---
id: TASK-145
title: >-
  Start-up fault isolation: one bad ribbon declaration or path never aborts
  later modules or Core steps
status: Done
assignee:
  - '@claude-S1'
created_date: '2026-12-07T09:10:11Z'
updated_date: '2026-12-07T23:29:39Z'
labels:
  - must-v1
milestone: m-18
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: bug
ordinal: 20300
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
One module's blank tab or panel name, or a ribbon over Revit's limits, can abort `BuildAll` and the rest of `App.OnStartup`, taking other modules and Core steps down with it (V1-06). Moving the start-up steps into a headless `CoreStartup` also gives every later `App.OnStartup` edit one seam to land on (06 D-16).

- **Tier (after decisions):** must-v1 (bug, counts toward V1-31) · V1-06 · Size M · Phase P1, first in its stream · Owner legs: AC#5
- **Depends on:** none. AC#3's `CoreStartup` lands before N-01's App half, N-07 AC#2, N-09 AC#4 and N-16 AC#1; AC#2's panel plan hosts N-34 AC#2's check (D-16)
- **Decisions applied:** decision-004 (AC#5 runs on 2025, 2026 and 2027); decision-016 (a panel belongs to one module; the check sits in AC#2's plan)
- **Source:** 06 §3 N-24 (03 CQ-02)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 `ModuleManifest` validation rejects a blank `tab:` or panel name, with a message (headless)
- [x] #2 `BuildAll` catches failures per tab and per panel and names the Revit limit (20 custom tabs, 100 panels), so later panels and Core steps still run; the per-panel decisions move into a Revit-free panel plan beside `PanelOrdering` (`Ribbon/PanelOrdering.cs`), where N-34 AC#2's check lands
- [x] #3 Each `App.OnStartup` step is isolated, including creating `modules-directory` (`App.cs:144`) and the Core tab (`:368-382`); the steps move into a headless `CoreStartup` that returns a `StartupReport`, with one test per failing step
- [x] #4 The doc at `RibbonConfig.cs:14-15` (‘an empty tab just produces an unlabelled tab’) is corrected
- [x] #5 Smoke-window leg, listed in N-26's checklist (decision-018), on 2025, 2026 and 2027: a module that declares a 21st tab or a blank panel fails alone, and the other modules go Active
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
1. AC#1: ModuleManifest.Validate rejects a blank tab or panel name (fatal tier, module in Error). AC#4: RibbonConfig docs.
2. AC#2: Revit-free PanelPlan beside PanelOrdering (blank names, RAD·kit's own tab count beyond 20, beyond 100 panels per tab); BuildAll builds from the plan and catches per tab (naming the 20-tab limit, which other add-ins share) and per panel.
3. AC#3: headless CoreStartup: StartupStep enum (run order), Requires map, runner that isolates each step and returns a StartupReport; App is the ICoreStartupHost and logs the report. ModuleLoader is constructed before the steps so Core commands never meet a null loader.
4. Validation: standard verification, in-Revit tier, AC#5 leg in-host on 2026 via rvt-mcp with probe modules.
5. End-of-plan review (Pass 1; Pass 2 above 200 lines). 6. Learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Taken into S1 overnight (2026-12-07) with the owner's standing permission: S1's queue was all blocked on it and it was unstarted.
Red/green: PanelPlanTests failed 7/9 against a never-skip stub; CoreStartupTests failed 17/20 with an escaping catch (the pre-TASK-145 abort); manifest blank-name tests 4/4 red first. Standard verification R25+R26 541/541, 0 warnings, format clean. In-Revit tier 2026 12/12.
AC#5 leg in-host on Revit 2026.5 via rvt-mcp with two temporary probe modules (removed afterwards): blank-panel module in Error with the validation message; 25-tab module: tab 17 refused at runtime (Enscape + RAD·kit tabs reached Revit's 20), tabs 18-25 refused by the plan, each logged naming the limit; Alpha, Beta, pyRevit Tools Active with ribbons; "Core startup complete: 16 steps succeeded". Steps recorded on TASK-146 for smoke window 1 (2025, 2027).
Learning capture: corrected ribbon.md (BuildAll now catches) and updater.md (reconcile is a StartupStep). No new rule: ribbon.md is at its 8 KB budget and PanelPlan's doc plus PanelPlanTests carry the guidance.

Pass 1 (ProductionReadiness): 0 Critical, 2 Important, 9 Minor. Fixed: I-1 (per-module catch in the scan; BuildModuleRibbon/DispatchModuleStartup no longer require LoadModules), M-1, M-2, M-3, M-5, M-7, M-8, M-9. Decided: I-2 — "fails alone" means only the refused tabs/panels are skipped, each logged at Error naming the limit; the module stays Active (surfacing in Module Management is DRAFT-004). Deferred: M-4 to TASK-156 (comment), M-6 to the PR description, residual after-Active case to TASK-207 (comment), Validate NRE on null lists DRAFT-005, Core fallback onto Add-Ins DRAFT-006. Reviewer re-check: all fixes accepted.
Pass 2: applied items 1-7 (stale comments, unused using, redundant refusedTabs set, NotNullWhen on TryEnsureTabExists, GetValueOrDefault, AllSucceeded as one expression) under the owner's overnight permission — behaviour-preserving and test-covered; item 8 (collection expressions) skipped as cosmetic.
Final verification on fc81859: R25 + R26 543/543, 0 warnings, format clean; in-Revit tier 2026 12/12.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T23:08:47Z

---

Taken by session S1 (radkit-8d) on 2026-12-07 overnight with the owner's standing permission: S1's queue (TASK-162 → TASK-159 → TASK-160) is all blocked on TASK-145, which was unstarted, and r1 says never delay N-24. Branch fix/task-145-startup-fault-isolation. S3: start at TASK-155.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
**Start-up fault isolation (N-24, V1-06, audit CQ-02).** One bad ribbon declaration, path or module no longer aborts the modules after it or Core's own startup.

- **Manifest (AC#1, AC#4):** `ModuleManifest.Validate()` rejects a blank `tab:` or panel `name:` (fatal tier: the module lands in Error with a message naming the entry). `RibbonConfig` docs corrected. *Module-author-facing:* whitespace-only names and blank-tab entries with no panels are now rejected, at load and when staging an update.
- **Ribbon (AC#2):** a Revit-free `PanelPlan` beside `PanelOrdering` decides build/skip per panel (blank names, RAD·kit's own tabs beyond Revit's 20, beyond 100 panels per tab). `BuildAll` builds from it and catches per tab (naming the 20-tab limit, which other add-ins share and the plan cannot see) and per panel.
- **Startup (AC#3):** `App.OnStartup`'s steps move behind a headless `CoreStartup` runner (`StartupStep` order + `Requires` graph). A throwing step is Failed, only the steps that need it are Skipped, the rest run; `App` is the host and logs the `StartupReport`. The loader exists before any step; the module scan isolates each module; the module ribbon build and `OnRevitStartup` dispatch act on whichever modules loaded; logging starts on defaults if config fails.
- **Decision:** "fails alone" for a refused tab or panel = only those panels are skipped (logged at Error naming the limit); the module stays Active. DRAFT-004 proposes showing it in Module Management.

**Verification:** headless R25 + R26 543/543 (red first: PanelPlanTests 7/9, CoreStartupTests 17/20, manifest 4/4, the scan test), 0 warnings, format clean; in-Revit tier 2026 12/12. AC#5 leg run in-host on Revit 2026.5 via rvt-mcp with probe modules: blank-panel module in Error; 25-tab module refused from tab 17 (Enscape + RAD·kit reached 20) with every refusal logged; other modules Active; "Core startup complete: 16 steps succeeded". The 2025 and 2027 legs are in TASK-146's smoke-window-1 list.

**Follow-ups:** DRAFT-004, DRAFT-005, DRAFT-006 (untriaged); comments on TASK-156 (update check after a failed scan) and TASK-207 (failure after Active). Manual checks worth adding to the smoke: an unreachable `modules-directory` (Core tab present, module steps skipped, then Reload after fixing it), and developer mode during the 25-tab probe.
<!-- SECTION:FINAL_SUMMARY:END -->
