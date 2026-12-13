---
id: TASK-150
title: >-
  Pre-freeze contract decisions: apply decision-015 and decision-016, and decide
  IRadKitCommandInitializer visibility
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:20Z'
updated_date: '2026-12-09T09:05:47Z'
labels:
  - must-v1
milestone: m-18
dependencies:
  - TASK-145
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: task
ordinal: 21200
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-27 freezes the SDK surface at TASK-131's baseline, so three contract questions must be settled first. The owner has decided two: decision-015 keeps `OnRevitStartup(object)` and adds an SDK helper, and decision-016 makes a ribbon panel belong to one module. What remains is applying them, and deciding the third after N-40's spike.

- **Tier (after decisions):** must-v1 · V1-27 · Size M (the decision half is done; AC#1 now carries decision-015's helper) · Phase P1 (AC#2's loader change; AC#3 after N-40's spike) · Owner legs: AC#3's decision
- **Depends on:** N-24 (AC#2's check lands in N-24 AC#2's Revit-free panel plan, D-16). AC#3 follows N-40 AC#1, the spike, and precedes N-40 AC#2 (D-14). All of it precedes TASK-131 AC#2's baseline
- **Decisions applied:** decision-015 (AC#1, including its SDK helper, moved here from N-35 so a Must task carries what the decision promises); decision-016 (AC#2)
- **Source:** 06 §3 N-34 (01 P-B09, X-4, G-9; 03 CQ-11, CQ-12)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 decision-015 is applied: `IRadKitModule.OnRevitStartup(object)` keeps its signature; the SDK gains the dual-host event helper that removes the `OnRevitStartup(object)` type switch (tests: its Revit-free half headless, the rest in-Revit, since its signature names UIApplication — the load wall); and the XML docs (`IRadKitModule.cs:19-36`) name both host types and point to the helper
- [x] #2 decision-016 is applied: the loader warns and skips a second module's panel of the same name, naming both modules (headless, in N-24 AC#2's Revit-free panel plan), and `module-naming.md:69` and `RibbonConfig.cs:27-28` agree
- [x] #3 Whether `IRadKitCommandInitializer` stays public is decided after N-40's spike shows whether the harness needs it, recorded with `backlog decision create`, and applied
- [x] #4 All three are in place before TASK-131 AC#2's baseline is committed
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
Scope this branch: AC#1 and AC#2 (decisions 015/016). AC#3 is the owner's decision (MANUAL-CHECKS.md section 2, evidence in the TASK-184 spike record); AC#4 checks once all three are in.
1. AC#2 (Complex, TDD headless): PanelOwnership, a Revit-free session record of (tab, panel) -> owning module (key = GUID, name = id). PanelPlan.Create takes an owner selector and the ownership; a second module's panel of a name already owned in that tab is skipped with a Warning naming both modules; the same module re-declaring its own panel still reuses it. BuildModuleRibbon (enable / reload) claims through the same record before GetRibbonPanels/CreateRibbonPanel. module-naming.md and RibbonConfig.cs say the same.
2. AC#1 (Complex): SDK RevitHost.WhenReady(object application, Action<UIApplication> ready, IRadKitLogger? log = null). UIApplication (reload): ready now. UIControlledApplication (start-up): once, on ControlledApplication.ApplicationInitialized, ready(new UIApplication(sender)). A deferred exception goes to log (else rethrows). One method of frozen surface instead of mirroring ~60 shared events. IRadKitModule XML docs name both host types and point to it; AlphaModule and BetaModule use it. Tests: in-Revit tier (the signature names UIApplication, so the headless runner cannot even call it: testing.md load wall); the start-up path by a Revit smoke (AlphaModule logs a document open).
3. Validation: standard verification; in-Revit tier on 2025/2026/2027; smoke on each year: AlphaModule's DocumentOpened line after start-up with a model; a two-module same-panel fixture shows the Warning.
4. End-of-plan review: Radberi-ProductionReadiness Pass 1 (Complex tasks).
5. Learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
AC#3 evidence (TASK-184 AC#1 spike, docs/decisions/2026-12-09-in-revit-test-harness-spike.md): the harness needs the initializer. Recommendation for the owner: keep IRadKitCommandInitializer public and have SDK.Testing wrap it with public surface only, because with RAD·kit installed a module's tests bind the installed SDK, not their package's, so SDK.Testing must not depend on SDK internals that 1.x does not freeze. The alternative (internal + InternalsVisibleTo Core and SDK.Testing) is in the record.

AC#1 and AC#2 are done on feat/task-150-host-helper-panel-ownership (commits af8a691, fed6288 and 2968d80).

Decisions taken (minor calls, delegated):
- RevitHost.WhenReady is one method of frozen surface. I did not mirror the ~60 shared host events.
- Pass 1 review I1: the `log` parameter is now required. A deferred start-up failure is always caught and logged, never thrown into Revit's event dispatch. On reload the call is synchronous, so a failure still propagates to Core's SetError.
- Pass 1 review I2: the deferred call is cancelled when the module's ALC unloads first, through PendingStartupCall, an internal, Revit-free class tested headless. This closes the stale handler after a start-up rollback.
- Not fixed here: a deferred failure does not move the module to Error, and an update whose start-up work is deferred is committed rather than rolled back. Both are documented as "make WhenReady the last call", with the fix drafted as DRAFT-004.
- AC#1's "(headless tests)" is amended: the Revit-free half of the helper is tested headless and the rest in Revit, because the signature names UIApplication (the load wall).
- The Idling (late add-in load) branch is covered by review only.
- BetaModule's OnRevitStartup is empty, so it had no type switch to replace.
- Panel ownership is keyed by module GUID and lasts for the session. Ties break by module id, then ribbon order. Core claims its own "Core" panel. The reload report excludes refused panels per (tab, name).

Verification:
- Standard verification: 707/707 on R25, R26 and R27, with 0 warnings and format clean.
- In-Revit tier: 21/21 on 2025, 2026 and 2027.
- Smoke (2025.5, 2026.5, 2027.3; AlphaModule plus a clone with a new GUID declaring the same tab and panel):
  - each module logs one "AlphaModule: document opened" after start-up (the deferred ApplicationInitialized path);
  - exactly one Warning names alpha-module and smoke150-clone.
- Not smoked: reload/disable/enable-time conflicts (covered by the PanelPlan tests and BuildModuleRibbon's claim) and the late-load Idling path.

2026-12-09, owner decisions (MANUAL-CHECKS section 2):
- AC#3, item 1: IRadKitCommandInitializer stays public ('as recommended'). Recorded as decision-025 and applied: no code change was needed.
- Item 2: the owner confirmed the shape of RevitHost.WhenReady (object application, Action<UIApplication> ready, IRadKitLogger log), with a void return, a required logger and no cancellation handle. It is frozen in 1.x as built in #52.
- AC#4: decision-015, decision-016 and AC#3 are all in place, and TASK-131 AC#2's baseline is not committed yet.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
TASK-150 settled the SDK contract questions due before the 1.x freeze. decision-015 and decision-016 were applied in #52: RevitHost.WhenReady replaces the start-up type switch, and each ribbon panel belongs to one module. The owner decided that IRadKitCommandInitializer stays public (decision-025, no code change) and confirmed WhenReady's shape. TASK-131's baseline can include all three.
<!-- SECTION:FINAL_SUMMARY:END -->
