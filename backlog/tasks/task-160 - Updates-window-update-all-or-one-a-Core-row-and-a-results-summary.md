---
id: TASK-160
title: 'Updates window: update all or one, a Core row and a results summary'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:39Z'
updated_date: '2026-12-09T23:30:32Z'
labels:
  - must-v1
milestone: m-4
dependencies:
  - TASK-157
  - TASK-159
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: feature
ordinal: 30300
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-09 needs the user to update one module, all of them, or Core only, and to see what happened. Today a TaskDialog offers ‘Install all / Cancel’ only (`UpdateModulesCommand.cs:112-122`).

- **Tier (after decisions):** must-v1 · V1-09 (V1-08) · Size L · Phase P2 (the last m-4 code on the r0 critical path) · Owner legs: AC#2
- **Depends on:** N-02, N-04 (N-01 through them). AC#5 builds on N-13 AC#7's `ModuleRowModel`, which lands first in N-13 (D-18): an AC-level edge, not a task dependency, so the critical path does not wait for all of N-13. N-21 AC#2 follows this task (D-17)
- **Decisions applied:** decision-004 (AC#2 on 2025, 2026 and 2027)
- **Source:** 06 §3 N-05 (04 T-05, §4.3, UL-10, UL-17, UL-20; 02 G-02; 01 P-E05, P-C04; TASK-115)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A code-only window replaces the ‘Install all / Cancel’ TaskDialog (`UpdateModulesCommand.cs:112-122`): Core and each module are checkable rows showing the installed and new versions, the source and the module state; all rows are checked by default, and Update applies only the checked rows
- [x] #2 Smoke-window leg, listed in N-26's checklist (decision-018), on 2025, 2026 and 2027: with three updates offered (one for an Error module), selecting one leaves the other two, and Core, at their old versions; repeat with Core only (Core is staged and no module is unloaded), then with the Error module only
- [x] #3 The selection model, built on N-01, is headless-tested for all, none, Core only, one module and an Error module
- [x] #4 The window ends with one result row per item (Updated, Staged for restart, Rolled back, Not applied, or Failed with the reason), and the same lines go to the single Output block
- [x] #5 Single-flight with Module Management and the dev watcher still holds, and a code comment records that `ReloadModulesCommand` relies on serial command execution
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
## Tasks

**Task 1: the selection model (AC#3)**
- Complexity: Standard. Skills: Radberi-TDD.
- `src/RadKit.Revit.Core/Updates/UpdateSelection.cs`, Revit-free and WPF-free, built from an `UpdatePlan`:
  - one item per `InstallableNow` row, Core first, checked by default;
  - `AwaitingCore` rows are listed but can't be checked;
  - operations: `SetAll(bool)`, `Set(item, bool)`, `OnlyCore()`, and a ctor `onlyModule: Guid?`;
  - `Selected` gives the rows to apply;
  - `UnloadsActiveModules` drives the "Save your model first" line.
- Tests in `UpdateSelectionTests`, each seen failing first: all, none, Core only, one module, an Error module, a waiting row that can't be checked, and onlyModule.
- Rules: `updater.md`, `updater-sources.md`.

**Task 2: one result per item (AC#4, model half)**
- Complexity: Complex. Skills: Radberi-TDD.
- `UpdateItemResult(Name, Outcome, Detail)`; `UpdateItemOutcome` is Updated, StagedForRestart, RolledBack, NotApplied or Failed.
- `UpdateResultText.Line(result)` gives the one wording used for both the result row and the Output line.
- `UpdateModulesCommand.ApplyUpdates` returns `IReadOnlyList<UpdateItemResult>`, one per selected item:
  - Core: staged gives StagedForRestart; busy gives NotApplied with the reason; an exception gives Failed with the reason;
  - module: mapped from `ModuleUpdateOutcome`; "no longer installed" gives NotApplied; an exception gives Failed;
  - after a busy stop, every item not reached gives NotApplied ("left as it is").
- It writes exactly those lines to the single Output block. The progress lines ("Downloading…") stay as they are.
- Headless tests cover the outcome mapping and the wording: every outcome, Failed carrying its reason, and NotApplied for the items after a busy stop.
- The apply path is changed only in what it returns and writes, never in its order or its locking.
- Rules: `updater.md`, `output-window.md`.

**Task 3: the Updates window and its wiring (AC#1, AC#4, window half)**
- Complexity: Complex. Skills: Radberi-TDD, wpf rules.
- `src/RadKit.Revit.Core/UI/UpdatesWindow.cs` is code-only, Pattern B (plain CheckBoxes; WPF-UI buttons through `DialogChrome`). Its owner comes from `RevitWindowOwner.Apply`.
- Rows: a check box, the name, the installed version going to the new one, the source, and the module state. Core comes first; waiting rows are greyed, with their reason.
- It shows the notes and the failed sources, plus a select all/none toggle, and Update and Cancel.
- Update calls the apply delegate on the UI thread, inside the command, as `ModuleManagementDialog` does. The window then turns into the results: one row per item, and Close.
- `UpdateModulesFlow.Run(app, uiapp, Guid? onlyModule)` is extracted from `RunUpdateFlow`, and the command calls it with null. With nothing installable, the TaskDialog stays as it is.
- Rules: `wpf.md`, `wpf-templates.md`, `commands.md`, `updater-sources.md`.

**Task 4: single-flight (AC#6)**
- Complexity: Trivial.
- `IsOperationInProgress` stays set for the whole window, check through results; confirm this.
- Add the code comment in `ReloadModulesCommand` saying it relies on serial command execution.

**Task 5: validation**
- Standard verification on 2025, 2026 and 2027.
- Revit leg AC#2 on every year, run by me, driving the window through UI Automation:
  - three updates offered from a path source, one of them for an Error module;
  - select one, and the other two and Core stay old;
  - then Core only: Core is staged and no module is unloaded;
  - then the Error module only.
- The leg is listed in `docs/release/rc-checklist.md` (N-26). Commit.

**Task 6: end-of-plan review**
- Pass 1 by the `Radberi-ProductionReadiness` agent, because there are Complex tasks.
- Pass 2 if the diff is over about 200 lines.

**Task 7: learning capture (may be empty)**
- Apply the admission test, including the sweep.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Minor calls (owner delegation), 2026-12-09:
- AC#5 (the Module Management row offering 'Update available' and an Update action) moves to TASK-168. It builds on ModuleRowModel, which TASK-168 AC#7 introduces 'first' (D-18), but TASK-168 is ordered after this task. This task leaves the entry point UpdateModulesFlow.Run(app, uiapp, onlyModule) and a tested single-module selection.
- Optional AC#7 (TASK-115's icon) is not taken: it needs a human check of the icon in both themes. TASK-115 stays open.

Tasks 1-4 done (39049b0..bd3d5a1): UpdateSelection (headless, 8 tests), UpdateItemResult/UpdateResults (10 tests) with ApplyUpdates returning one result per selected item, UpdatesWindow (Pattern B, code-only) + UpdateModulesFlow.Run(app, uiapp, onlyModule), ReloadModulesCommand comment for AC#6. Standard verification green on 2025/2026/2027 (942 tests each). Check boxes carry AutomationProperties.Name and sync on Checked/Unchecked (UIA Toggle raises no Click). AC#2 leg running per year (scratchpad run160.ps1).

Optional AC#6 (TASK-115's icon and tooltip) removed: skipped to keep this change to the window; TASK-115 stays open on its own. Final evidence on 98cd755: standard verification 943/943 on 2025/2026/2027, 0 warnings, format clean; AC#2 leg 18/18 PASS on each year with the deployed Core at +98cd755 (one session per year: one module, Core only, the Error module only; window rows, disk versions, Staging\core, log and Output checked). Revit smoke for this change: the AC#2 leg is it, run by Claude; no human-only check owed.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Update Modules opens the Updates window in place of the Install all / Cancel TaskDialog: Core first, then each module, as a ticked row with installed → new version, source, state and When (applies at the next Revit start / installs without loading it / greyed: after the Core restart, needs Core x); check all/none; a save-first line that follows the ticks. Update applies only the ticked rows and the window turns into one result per item (Updated, Staged for restart, Rolled back, Not applied, Failed with the reason); the single Output block prints the same lines. Design: UpdateSelection (headless model) and UpdateResults/UpdateItemResult (one wording for row and Output line); UpdateModulesFlow.Run(app, uiapp, onlyModule) is the old command body, called by the ribbon button and, in TASK-168, by Module Management's row action (note on TASK-168: call it outside RunOperation). The window is code-only Pattern B, modal inside the command (API context); IsOperationInProgress is held through Close; ReloadModulesCommand records why it needs no single-flight check. ApplyUpdates always closes its block, publishes the ribbon advisory and gives every item a result; the window re-enables at ContextIdle so queued clicks are dropped. Verification: 943 headless tests on each year (18 new), 0 warnings, format clean; AC#2 leg 18/18 on 2025, 2026 and 2027 through UI Automation. Reviews: Direction Check (2 fixed, 1 push-back accepted), Pass 1 (2 Important + 3 Minor fixed, re-check passed), Pass 2 (5 simplifications applied). Docs: RC-31/RC-32; wpf.md one line (check boxes: Checked/Unchecked, AutomationProperties.Name) with history; manual-test skill. Scope moves: the row action AC to TASK-168; optional TASK-115 icon skipped. Risk: the apply runs on the UI thread, as before; Revit is busy during downloads, unchanged from the old dialog.
<!-- SECTION:FINAL_SUMMARY:END -->
