---
id: TASK-210
title: >-
  Re-enabling a module disabled at startup shows no ribbon when its tab has no
  other panels
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T22:39:27Z'
updated_date: '2026-12-09T08:08:18Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: medium
type: bug
ordinal: 22650
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-161, manual legs on PR #33 (owner, 2026-12-07, Revit 2025 and 2026). Steps: disable a module that owns the only panel on its ribbon tab, restart Revit, enable it in Module Management. Result: no tab becomes visible; the module is Active but has no ribbon until the next restart.

Cause (pre-existing; PR #33 moved this branch verbatim): `RibbonBuilder.BuildAll` (RibbonBuilder.cs:36) builds tabs and panels only for Active modules, so a module disabled at startup never gets its tab. On enable, `RibbonBuilderModuleSync.RestorePanels` takes the "disabled from startup" branch → `RibbonBuilder.BuildModuleRibbon` (RibbonBuilder.cs:136-161): `CreateRibbonPanel` on the missing tab throws `Autodesk.Revit.Exceptions.ArgumentException`, which is logged as "Tabs can only be created at Revit startup" and the panel is skipped. A module sharing a tab with an active module is unaffected.

The premise looks wrong: the Revit 2026 reference assembly (Nice3point.Revit.Api.RevitAPIUI 2026.0.4, metadata) has `CreateRibbonTab` on `UIApplication` as well as on `UIControlledApplication`. Candidate fix: in `BuildModuleRibbon`, create the missing tab with `UIApplication.CreateRibbonTab` and then the panel. Verify first in the in-Revit tier (RibbonIntegrationTests; integration-testing.md repeats the "tabs only at startup" claim) on 2025 and 2026: a runtime restriction would not show in metadata. Fallback if it is restricted: at startup, create the tabs of Disabled modules too (empty, or hidden via AdWindows) so a later enable has a tab to use. Not a release threat: no crash or data loss, and a restart restores the ribbon.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Enabling a module that was disabled at startup builds its ribbon even when its tab does not exist yet: BuildModuleRibbon creates the missing tab with UIApplication.CreateRibbonTab, then the panels. Proven in the in-Revit tier on 2025, 2026 and 2027 (red first).
- [x] #2 A tab Revit refuses (the 20-custom-tab limit, or any other reason) skips that tab's panels with one error naming the tab, the module and the reason, as at startup; nothing throws.
- [x] #3 No rule, doc or code comment still says tabs can only be created at Revit startup (sweep integration-testing.md, ribbon.md, RibbonBuilder comments).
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
1. Red: an in-Revit test loads a copy of RibbonFixtureModule rewritten to a unique GUID, a tab that doesn't exist and a new panel, then calls BuildModuleRibbon (the path RestorePanels takes for a module disabled at startup) and asserts the panel exists on that tab.
2. Green: TryEnsureTabExists takes the create call as a delegate. Startup passes UIControlledApplication.CreateRibbonTab and BuildModuleRibbon passes UIApplication.CreateRibbonTab once per tab; a refused tab skips its panels with the same error.
3. Sweep the 'tabs only at startup' claim.
4. Verify: standard verification, plus the in-Revit tier on 2025, 2026 and 2027.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-09 (Claude). The premise was wrong: Revit allows UIApplication.CreateRibbonTab after startup.

AC#1 (TDD, in-Revit):
- New test Ribbon_ATabThatDoesNotExistYet_IsCreatedAfterStartup_WithTheModulesPanel. It copies RibbonFixtureModule with a rewritten GUID, tab and panel, then calls BuildModuleRibbon (the RestorePanels branch for a module disabled at startup).
- Red on 2026: the tab was not created. Green on 2026 (26.5), 2025 (25.5) and 2027 (27.3), 24/24 each.

AC#2: TryEnsureTabExists takes the create call as an Action<string>. Startup passes UIControlledApplication.CreateRibbonTab and BuildModuleRibbon passes UIApplication.CreateRibbonTab, lazily, once per tab, only when a panel is about to be built, so a tab whose panels all belong to another module is never created empty. A refused tab logs one error (tab, module, reason) and skips that tab's panels. The refused path is the startup helper's, unchanged; it was not forced at run time, because filling the 20-tab limit would pollute the session for the other tests.

AC#3: corrected the conventions/integration-testing.md runbook, the RibbonBuilder comments and a test comment. The rule files never made the claim.

Verification: standard R25/R26/R27 759/759, 0 warnings, format clean.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A module disabled at startup and later enabled now gets its ribbon even when it owns the only panel on its tab. BuildModuleRibbon creates the missing tab with UIApplication.CreateRibbonTab; the belief that tabs can only be created at startup was wrong, and is corrected everywhere. A refused tab is handled as at startup, with one error. Proven by an in-Revit test, red then green, on 2025, 2026 and 2027.
<!-- SECTION:FINAL_SUMMARY:END -->
