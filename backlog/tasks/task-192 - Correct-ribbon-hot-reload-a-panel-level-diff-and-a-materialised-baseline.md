---
id: TASK-192
title: 'Correct ribbon hot reload: a panel-level diff and a materialised baseline'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:41Z'
updated_date: '2026-12-11T05:56:59Z'
labels:
  - should-v1
milestone: m-13
dependencies:
  - TASK-161
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: bug
ordinal: 33300
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Ribbon hot reload diffs against the declared ribbon rather than what was built, so adding or removing a panel, enabling after an edit, or reloading after a gate Error can leave the ribbon wrong, and a missing tab reports Applied (V1-24, V1-31).

- **Tier (after decisions):** should-v1 (bug) · V1-24, V1-31 · Size L · Phase P2 · Owner legs: AC#4
- **Depends on:** N-06
- **Decisions applied:** decision-004 (AC#4 on 2025, 2026 and 2027)
- **Source:** 06 §3 N-47 (03 CQ-18, CQ-19, CQ-20)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A Revit-free `RibbonSyncPlanner` with an injected slot-name resolver drives `SyncModuleButtons`, with one headless test per `rules/ribbon.md` rule
- [x] #2 Adding a panel builds only that panel, removed panels stay hidden, outcomes are reported per panel, and a missing tab reports RestartRequired, not Applied
- [x] #3 The diff baseline is the last materialised ribbon, recorded in `ModuleRibbonState`; Enable after an edit, and ReloadAll after a gate Error, diff against what was built, and `RebuildModule` is retired
- [x] #4 In-Revit tests cover add-panel and remove-panel reloads on 2025, 2026 and 2027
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
## Design (decided here)

- **The baseline is what was built, panel by panel.** `ModuleRibbonState` gains a Revit-free `MaterialisedRibbon`:
  `(tab, panel) → PanelConfig` for each panel the ribbon layer actually built or synced for that module folder. It is
  written by `BuildAll`, `BuildModuleRibbon` and the sync, only for panels that materialised. A panel skipped because
  its tab was refused, another module owns it, or the panel limit was hit is not recorded, so the next sync tries it
  again. `ModuleRibbonRegistry` is keyed by folder, so a fresh `ReloadAll` record and Enable after an update see the
  same baseline.
- **The loader stops carrying ribbons.**
  - `IModuleRibbonSync.SyncButtons(record, oldRibbon, newRibbon, app)` becomes `SyncButtons(record, app)`, and
    `RestorePanels(record, app, builtFrom)` becomes `RestorePanels(record, app)`. Both diff the record's current
    manifest against the materialised baseline.
  - `ModuleRecordState.RibbonBeforeUpdate` and every site that sets or carries it are deleted: ReloadAll's
    `oldRibbonByDir`/`panelsFrom`, `ReloadModule`'s `??= oldRibbon`, `RetryFromError`'s `builtFrom`, the update and
    rollback `restartFrom` plumbing where it only feeds the ribbon, and `UpdateInactiveModule`'s `??=`.
  - The headless fake mirrors production: it keeps a per-folder baseline, set when it "builds" or syncs, and records
    each `(baseline, new)` pair, so the loader tests still assert which ribbon a sync diffed from.
- **`RibbonSyncPlanner` (Revit-free, `Ribbon/RibbonSyncPlanner.cs`).**
  - Inputs:
    - the materialised panels;
    - the new ribbon;
    - a slot-name resolver, `Func<string panel, ButtonConfig, IReadOnlyList<string>>` (production:
      `GetLivePanelItemNames`);
    - a live-item snapshot, `panel → set of item names` (production: `panel.GetItems()`).
  - Output: an ordered plan of per-panel and per-button actions, each with its `RibbonSyncTier` and reason.
  - **Panel level:**
    - a new panel → `BuildPanel`;
    - a materialised panel no longer declared → `HidePanel`;
    - a surviving panel → `ShowPanel`, plus its button diff.
  - **Button level:** the existing `ribbon.md` rules, unchanged in behaviour:
    - a removed key → hide its names;
    - an added key with every name present → restore; with none present → build; with a mix → restart;
    - a surviving key → content diff and dropdown sync.
  - `SyncModuleButtons` becomes the executor. It gathers the snapshot, runs the plan, records the outcome per panel,
    and updates the baseline as each panel materialises.
- **`RebuildModule` is retired.** Enable syncs like a reload: with panels and an unchanged manifest, the plan is "show
  each panel, nothing to change", plus re-registration, re-icon and the highlight. Without panels, it builds.
- **A refused tab is RestartRequired, not "new panel built" (absorbs TASK-229).** `BuildModuleRibbon` takes the panels
  to build, so it never re-enters a panel that already exists, and it returns, per panel, whether it materialised.

## Tasks

**Task 1:** `RibbonSyncPlanner` and the `MaterialisedRibbon` baseline, Revit-free
**Complexity:** Complex
**Skills:** Radberi-TDD
**Description:**
- **Files:** new `src/RadKit.Revit.Core/Ribbon/RibbonSyncPlanner.cs` and `Ribbon/MaterialisedRibbon.cs` (records:
  `PanelKey(Tab, Panel)`, `RibbonSyncAction` with kind, panel, button, names, tier and reason).
- **Behaviour:** the planner projects through `RibbonLeafWalker` (`EnumerateTopLevel`); it never hand-walks.
- **Tests:** a new `RibbonSyncPlannerTests`, with one test per `ribbon.md` › Hot-reload sync rule, plus the panel-level
  ones:
  - add a panel, remove a panel, re-add a removed panel (show, not build);
  - a panel moved to another tab is a new panel, and the old one hides;
  - nothing changed: every panel shown, no builds.
- **Rules:** `ribbon.md`, `testing.md` (keep it free of `Autodesk.*`/`System.Windows.*`).
**Acceptance Criteria:**
- Each test was seen failing first, then passing; there is one test per `ribbon.md` hot-reload rule.
- The planner and the baseline name no Revit or WPF type; the headless suite runs them.

**Task 2:** `RibbonBuilder` executes the plan; the baseline is recorded; `RebuildModule` is retired; TASK-229
**Complexity:** Complex
**Skills:** Radberi-TDD
**Description:**
- **Files:** `Ribbon/RibbonBuilder.cs`, `Ribbon/ModuleRibbonState.cs` (`Materialised`), and
  `Loader/IModuleRibbonSync.cs` (`RibbonBuilderModuleSync`).
- **`SyncModuleButtons(record, app)`:**
  - takes a snapshot of the owned panels' item names;
  - runs the planner, then executes each action with today's code: hide, restore with
    `RestoreItemIconAndTracking`, `BuildButton`, the 7b content diff, `SyncDropdownContents`, and the 7c re-layout;
  - shows only declared panels and hides removed ones;
  - builds new panels through `BuildModuleRibbon(record, app, panels)`;
  - reports a missing or refused tab as RestartRequired.
- **Baseline writes:** `BuildAll`, `BuildModuleRibbon` and the sync record each materialised panel.
- **`RestorePanels(record, app)`:** sync when the module owns panels, else build. `RebuildModule` is deleted.
- **Rules:** `ribbon.md`, `icons.md` (theme re-tracking), `ribbon-highlight.md`.
- **Tests:** this code is behind the load wall; it is covered by Task 4 in Revit and by Task 1's planner tests.
**Acceptance Criteria:**
- `SyncModuleButtons` makes no keep/hide/build decision of its own: every decision comes from the plan.
- Adding a panel builds only that panel; removed panels stay hidden; outcomes are reported per panel.
- A missing tab reports RestartRequired.
- `RebuildModule` has no callers and is deleted.

**Task 3:** The seam and the loader diff against the materialised baseline; `RibbonBeforeUpdate` deleted
**Complexity:** Complex
**Skills:** Radberi-TDD
**Description:**
- **Files:** `Loader/IModuleRibbonSync.cs` (new signatures), `Loader/ModuleLoader.cs` (delete the `RibbonBeforeUpdate`
  plumbing listed in the design), `Loader/ModuleRecordState.cs`, and `SDK.Tests/LoaderTestDoubles.cs` (the fake keeps
  a per-folder baseline, set by an explicit `MarkBuilt(record)` for the startup build, by Restore when it builds, and
  by Sync).
- **Rewrite the loader tests that asserted `RibbonBeforeUpdate`** (TASK-159/162/163/105) to assert the fake's
  `(baseline, new)` pairs, so each keeps the same intent:
  - Enable after an update diffs from the pre-update ribbon;
  - a failed reload, then a retry, diffs from the last good build;
  - ReloadAll after a gate Error diffs from what was built;
  - a rollback diffs from the failed version's ribbon only when its panels were shown.
- **Rules:** `loader.md`, `updater.md`.
**Acceptance Criteria:**
- `RibbonBeforeUpdate` no longer exists.
- No loader method passes a ribbon to the seam.
- Every rewritten test was seen failing on the old intent's mutation, e.g. a baseline not updated after a sync.
- The headless suite passes on every year.

**Task 4:** In-Revit tests: add-panel and remove-panel reloads (AC#4)
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- **Files:** `SDK.IntegrationTests/RibbonIntegrationTests.cs`.
- Use a `RetargetedRibbonFixture` identity per test (`integration-testing.md`). Build, add a panel to `module.huml`,
  ReloadModule: the new panel exists and its button is registered, the old panel is untouched (no "name already
  exists" in the log), and the report says the new panel was built. Then remove it and reload: the panel is hidden and
  the report says so.
- Also: Enable after an edit diffs against what was built.
**Acceptance Criteria:**
- In-Revit 2025, 2026 and 2027 are green.
- The run's log has no "The name already exists" line for these identities.

**Task 5:** Validation
**Complexity:** Standard
**Skills:** revit-manual-test-checklist
**Description:**
- Standard verification on every year; the in-Revit tier on every year.
- UIA smoke leg `leg192` (RC-52) on every year. With developer mode on:
  - add a panel to Alpha's `module.huml` and rewrite its DLL, then accept the prompt: the new panel's button is on the
    ribbon and runs, and the Output notice says what was built;
  - remove the panel and reload: its button is gone;
  - restore everything.
- A theme switch through rvt-mcp after the add: the new panel's icons switch.
- Update RC-52's text and the index row in `docs/release/rc-checklist.md`, `ribbon.md` › Hot-reload sync (Enable now
  syncs; panel-level rules; baseline) and the design spec only if it names `RebuildModule`.
**Acceptance Criteria:** every tier green on every year, with its evidence read.

**Task 6:** End-of-plan review: Pass 1 by the `Radberi-ProductionReadiness` agent (Complex tasks); Pass 2 if more than
200 changed lines.

**Task 7:** Learning capture (may be empty), with the sweep.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Plan self-approved under the owner's standing delegation (2026-12-11). TASK-229 (a refused tab reported as 'new panel built') is absorbed by AC#2 and closes with this task. Decision: the baseline lives in the ribbon layer, keyed by module folder, recorded per materialised panel; the loader's RibbonBeforeUpdate bookkeeping (TASK-159/162/163/105) is deleted rather than kept beside it.

Task 4-5 evidence (2026-12-11): in-Revit 50/50 on 2025.5, 2026.5, 2027.3 incl. three new tests; the moved-panel test shows Revit's item-name registry is per panel (built on the new tab under the same names, no 'name already exists'), so ModuleLoader's 'global' comment was corrected. Standard verification 1559/1559 x3, 0 warnings, format clean. leg192 (UIA): add/run/remove PASS on all three years; theme switch over rvt-mcp on 2026 switched the new button's icon with the other 20. Minor call: a clean add/remove applies fully, so by TASK-106's rule no Output notice appears; the per-panel outcome is in the sync report (in-Revit tests) and the log. RC-52 worded to match (the plan said 'the Output notice says what was built').

Review: Direction Checks per Complex task; Production Readiness Pass 1 found one Important (a throw mid-sync left the kept panels' baseline stale, so a rollback planned nothing): fixed with per-action guards and a finally baseline, pinned in-Revit through RibbonBuilder.FaultForTest (fails on a mutation). Pass 2 applied (ApplyButtonAction, BuildNewPanels, ModuleRibbonState.Track/Untrack/MarkShown/MarkHidden, FindItem). TASK-229's second half: BuildAll's closing line now says 'see the warnings and errors above' (conflict skips are Warnings). AC#2 'a missing tab reports RestartRequired': after start-up a missing tab is created (Ribbon_ATabThatDoesNotExistYet_IsCreatedAfterStartup); only a tab or panel Revit refuses is RestartRequired, never 'new panel built'. Final, on 7ecc20d: 1558 headless x3, 0 warnings, format clean; in-Revit 51/51 on 2025.5/2026.5/2027.3; leg192 PASS on all three years (2025's one [ERR] is the GammaModule fixture the gate refuses by design). Drafts placed: TASK-305..310.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Ribbon hot reload now works panel by panel against what was built (absorbs TASK-229). A Revit-free RibbonSyncPlanner diffs the declared ribbon against ModuleRibbonState.Materialised (what each panel was built from) and decides every hide, show, restore and build; SyncModuleButtons only carries the plan out, each action guarded, the kept panels baselined in a finally. Reload, Reload Modules, Enable, a retry, an update and its rollback all go through it: a new panel is built on the spot, a removed one hidden and shown again when declared again, Enable after an edit hides removed buttons and builds new ones, and a panel Revit refuses is RestartRequired, never 'built'. The loader's seam is HidePanels + SyncRibbon; RebuildModule and RibbonBeforeUpdate are gone. Theme tracking is by object, not name. Found in Revit: the item-name registry is per panel (a moved panel is built on its new tab under the same names); ribbon.md corrected. Verified: standard verification on 2025/2026/2027 (1558 each), in-Revit 51/51 on each year, UIA smoke leg192 (RC-52) on each year, theme switch on 2026. Follow-ups: TASK-305..310 (TASK-308 should-v1: the loader's reload paths do not catch a sync that throws).
<!-- SECTION:FINAL_SUMMARY:END -->
