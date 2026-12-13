---
id: TASK-216
title: >-
  Core ribbon: fall back to a Core panel on Add-Ins when Revit's 20 custom tabs
  are taken
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T23:26:26Z'
updated_date: '2026-12-11T07:14:41Z'
labels:
  - should-v1
milestone: m-19
dependencies: []
priority: medium
type: bug
ordinal: 33300
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-145 (Pass 1, out of scope). When other add-ins already hold Revit's 20 custom tabs, CreateCoreRibbon fails (now isolated, so startup continues) and RAD·kit has no UI at all: no Reload, Modules or Output button. Idea: catch the tab refusal and CreateRibbonPanel("Core") on the Add-Ins tab instead.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 When CreateRibbonTab for the RAD·kit tab is refused, Core creates its Core panel on the Add-Ins tab instead and logs one Warning naming the limit
- [x] #2 Module ribbons that target the RAD·kit tab are reported as refused, not silently lost (ties into TASK-214's note)
- [x] #3 In-Revit check with the tab limit reached (the TASK-145 25-tab probe): Reload Modules, Output Log and About are reachable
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
1. Ribbon/CorePanelPlacement.TryCreateCoreTab(createTab, tabName): true when created or it exists (ArgumentException); on InvalidOperationException (Revit's 20-tab limit) one Warning naming the limit and the fallback, false; other exceptions propagate to the isolated startup step. App.CreateCoreRibbonPanel puts the panel on the RAD·kit tab ('Core') or on Tab.AddIns as 'RAD·kit'; claims ownership only on the RAD·kit tab; BuildAll's existingTabs names Core's tab only when it exists. In-Revit tests (Revit exceptions made with GetUninitializedObject: no public ctor): created, exists, refused, other propagates.
2. Validation: standard verification x3, in-Revit tier x3; AC#3 leg on every year with a scratch probe add-in filling the custom tabs before RAD·kit (never committed): one Warning, Core's buttons in Add-Ins > RAD·kit, AlphaModule's row note names the limit (AC#2); a normal start after removing the probe.
3. Inline self-review (two Standard tasks).
4. Learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Plan self-approved under the owner's standing delegation (2026-12-11). Research: AC#2 already holds through TryEnsureTabExists + TASK-214's row note; the leg confirms it. Minor call: the fallback panel is named 'RAD·kit' (on Add-Ins, 'Core' would not say whose it is).

Leg (AC#3) run by Claude on 2025.5, 2026.5, 2027.3 with a scratch tab-filler add-in (RadKis-TabFiller.addin sorts just before RadKit.addin, so it loads first): 14/14 checks each. In-Revit tier 55/55 on each year. Learning: uninitialised Revit exceptions hang Revit (rule in integration-testing.md). No drafts.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
When other add-ins have taken Revit's 20 custom tabs, RAD·kit no longer loses its own buttons.

## What changed
- **The bug:** `App.CreateCoreRibbonPanel` caught only "the tab already exists". At the limit, Revit's refusal (`Too many tabs have been created by the API. Instead, you may add your Ribbon Panels to the Add-Ins tab.`) escaped, and RAD·kit was left with no Reload, Modules or Output button.
- **`Ribbon/CorePanelPlacement.TryCreateCoreTab`** treats that refusal as a fallback. It logs one Warning naming the limit and the new location. Core's panel is then built as **RAD·kit on the Add-Ins tab**, with the same buttons. "Already exists" still means the tab is used; any other exception still goes to the isolated startup step.
- Panel ownership is claimed only on the RAD·kit tab, and `BuildAll` counts Core's tab as existing only when it was actually created.
- **AC#2 already held, and is now proven in Revit.** A module whose tab Revit refuses stays Active, and its Module Management row names the limit (TASK-214's note).

## Verification
- **Standard verification on 2025, 2026 and 2027:** 0 warnings, 1611/1611 headless each, format clean.
- **In-Revit tier:** 55/55 on 2025.5, 2026.5 and 2027.3. That includes four new `CorePanelPlacementIntegrationTests`, which drive Revit's real exceptions: created, already exists, refused, and any other failure propagating.
- **AC#3 leg, run by Claude on every year (14/14 checks each).** A scratch add-in, never committed, filled the tabs before RAD·kit started: it made 19 tabs before Revit refused one. Then:
  - one Warning, and no RAD·kit tab;
  - Add-Ins › RAD·kit holds Reload Modules, About, Output Log, Modules and Update Modules;
  - Module Management opens from that panel, and Alpha's row names the 20-tab limit;
  - Revit closed cleanly.
- **Self-review:** done inline (two Standard tasks). Known edge, left as is: the fallback panel claims no ownership, so it could collide only with a module that declares a custom tab literally named "Add-Ins", which Revit refuses anyway.

## Learning
- **The finding:** a Revit exception made with `GetUninitializedObject` hangs Revit when thrown. Revit exceptions have no public constructor, and the whole in-Revit suite timed out.
- **Where it's recorded:** a rule line in `integration-testing.md`, with the story in the testing history.
- **The checklist:** RC-21 gains step 6, and the leg index a TASK-216 row.
<!-- SECTION:FINAL_SUMMARY:END -->
