---
id: TASK-228
title: >-
  Ribbon: a module adopts another add-in's panel of the same name in a shared
  tab
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T01:32:18Z'
updated_date: '2026-12-11T10:54:48Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 33400
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-150 (Pass 1 review, out of scope). BuildModuleRibbon and GetOrCreatePanel reuse any existing panel of that name in the tab, including a non-RAD·kit add-in's panel in a shared tab such as 'Add-Ins'. PanelOwnership (decision-016) knows only RAD·kit's own claims. Effect: a module's buttons land in, and its disable hides, a foreign panel.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A module never builds into, nor hides on disable, a panel of its panel's name that another add-in made; it is skipped with a reason on its row
- [x] #2 RAD·kit's own panels are still reused (reload, a panel declared twice)
- [x] #3 Headless test on the decision; in-Revit test on the build path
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
> **Execution:** This plan is implemented via `Radberi-PlanExecute`. Worktree RadKit-s95, branch fix/task-228-foreign-panel.

**Task 1:** `PanelOwnership` records the panels RAD·kit made and refuses a foreign panel of the same name
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- Add `RecordMade(tab, panel)` and `ForeignPanelReason(tab, panel, claimant)` to `Ribbon/PanelOwnership.cs`.
  - `ForeignPanelReason` returns null when RAD·kit made the panel this session.
  - Otherwise it returns a reason naming the tab, the panel and the module, and saying another add-in made the panel.
- Ordinal keys, as the claims use.
- Headless tests in `PanelPlanTests` (or a new `PanelOwnershipTests`).
- Rules: `ribbon.md`, `testing.md`.

**Acceptance Criteria:**
- Tests are seen failing first.
- A made panel: null. An unmade panel: a reason naming all three.
- The record is per instance (no static leak).

**Task 2:** Wire it into the three panel-creation sites
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- A shared helper `GetOrCreateModulePanel(getPanels, createPanel, tab, panel, claimant, out skipReason)` is used by both `BuildAll` and `BuildModuleRibbon`:
  - a found panel RAD·kit didn't make → skip, `Conflict: true`, logged as a Warning, and noted on the module row via `NoteSkippedPanel`;
  - a created panel → `RecordMade`.
- `App.CreateCoreRibbonPanel` records both of Core's panels as made, and also claims the Add-Ins fallback panel for Core, as it already does for its own tab.
- In-Revit test `Ribbon_APanelAnotherAddInMade_IsNotBuiltInto` in `RibbonIntegrationTests`:
  - a panel is created directly through `UIApplication` on a unique tab;
  - a retargeted fixture declares it;
  - `BuildModuleRibbon` skips it with the foreign reason and `Conflict` set;
  - the panel gets no items, isn't in `OwnedPanels`, and `HideModulePanels` leaves it visible.

**Acceptance Criteria:**
- The module's buttons never land in a foreign panel, and disabling the module never hides one.
- Existing ribbon tests are unchanged and green (reload reuses RAD·kit's own panels).

**Task 3:** Validation
- Standard verification on every year.
- In-Revit tier on every year.
- Startup smoke on every year (leg308: ribbon, reload, enable). On 2026, pyRevit is installed: if practical, a module declaring one of pyRevit's panel names on its tab should log the foreign skip.

**Task 4:** Inline self-review against `ribbon.md`, `ribbon-highlight.md` and `testing.md`.
**Task 5:** Learning capture (may be empty).
<!-- SECTION:PLAN:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-09T01:39:38Z

---

Triage (TASK-150): Bug Fixes, should-v1. Pre-existing; affects only a module declaring a panel name another add-in already uses in a shared tab (e.g. Add-Ins). decision-016's ownership covers RAD·kit's own modules.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A module no longer adopts another add-in's ribbon panel that has the same name in a shared tab. It used to: its buttons landed in that panel, and disabling the module hid it.

## Changes
- **`PanelOwnership`**, already the decision-016 record and Revit-free:
  - It now also records each panel RAD·kit made this session (`RecordMade`).
  - `ForeignPanelReason` names a panel Revit already has but RAD·kit never made.
- **`RibbonBuilder.TryGetOrCreateModulePanel`** replaces `GetOrCreatePanel` and serves both build paths: start-up `BuildAll`, and `BuildModuleRibbon` for enable, sync and retry.
  - A panel RAD·kit made is reused, as on a reload.
  - A new panel is created and recorded.
  - A panel of that name that another add-in made is skipped. The skip is a Warning, on the module's row, with `Conflict: true`, as another module's claim is: renaming fixes it, not a restart.
- **Deviation from the plan:** `App.cs` is unchanged. Core's own panel is already claimed for Core, so a module never reaches it.

## Verification
- **Standard on 2025, 2026 and 2027:** 0 warnings, format clean. Headless 1645/1645 on 2025 and 2027; 1644/1645 on 2026, from the known flake TASK-266, which passed 10/10 right after (noted on TASK-266).
- **In-Revit, 56/56 on each year**, including the new `Ribbon_APanelAnotherAddInMade_IsNotBuiltInto_NorHiddenOnDisable`. It was seen failing with the fix stashed, then passing. The test makes the panel through `UIApplication` as another add-in would, and checks four things:
  - the skip names the panel, with `Conflict` set;
  - the panel gets no items;
  - the panel isn't among the module's owned panels;
  - `HideModulePanels` leaves it visible.
- **Headless:** `PanelOwnershipTests` (5), seen failing to compile first.
- **Revit smoke on every year** (leg308: Reload Modules, Alpha Reload, Disable and Enable, the ribbon button, the log): 7/7 PASS on 2025, 2026 and 2027. RAD·kit's own panels are still reused.
- **Not run:** a real third-party panel clash, such as with pyRevit's tab. The in-Revit test reproduces it through the same API, and the change only acts when such a panel is found.

## Review
- **Inline self-review** against `ribbon.md`, `ribbon-highlight.md` (one module per panel) and `testing.md` (`PanelOwnership` stays Revit-free).
- **Sweep:** a `PanelPlan` comment named the removed method and was updated.
- **Learning capture:** nothing to record.
- **Drafts:** none.
<!-- SECTION:FINAL_SUMMARY:END -->
