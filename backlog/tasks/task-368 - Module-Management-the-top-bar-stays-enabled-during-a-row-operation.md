---
id: TASK-368
title: 'Module Management: the top bar stays enabled during a row operation'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-16T11:54:37Z'
updated_date: '2026-12-16T18:47:42Z'
labels:
  - ui
  - post-v1
milestone: m-20
dependencies: []
priority: low
type: enhancement
ordinal: 94430
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-366 (Pass 1, out of scope, pre-existing). RunOperation disables only the rows' action panels, never the top bar, so Add, Reload all and Update all stay clickable while a row operation runs (and while a TaskDialog owned by Revit's main window is up). The handlers' _operationInProgress guards stop real harm; the bar should still look unavailable.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 While any Module Management operation runs, the top bar (sorts, Add, Reload all, Update all) is greyed out as well as every row's buttons, and enabled again when it ends
- [x] #2 While Remove's confirmation is up, the window is greyed out too
- [x] #3 A top-bar button disabled by its own rule stays disabled after an operation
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
1. ModuleManagementBusy (UI/): TryEnter/Exit switch IsEnabled on the top bar and the rows' action panels as they are at each call; headless StaFact tests, red first against a stub.
2. ModuleManagementDialog: replace _operationInProgress with the gate at every site (RunOperation, Add from zip file, Add from sources, Update, Update all, Reload all); Remove holds it around its confirmation.
3. Smoke: leg 346-1 gains checks that the bar is greyed while Update all's and Reload all's dialogs are up, and enabled after; run on 2025/2026/2027.
4. Verify R25/R26/R27, format, docs; inline review (wpf.md); floor +4.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Verification: headless R25/R26/R27 2185/2185 before the rebase onto #89, zero warnings; format and docs clean; after the rebase run-tests 2189/2189 (floor 2189). Leg 346-1 PASS on Revit 2025, 2026 and 2027 with 17 checks each, the four new TASK-368 checks among them. AC#2 (Remove's confirmation) is checked by review only: no leg drives Remove. Inline review against wpf.md: no theme or template change; the gate is WPF-only and STA-tested. Learning capture: nothing to record.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Module Management's top bar is now greyed out while an operation runs, as the rows' buttons already were. This covers the operation's own dialogs, which Revit's window owns, so before this change Add, Reload all and Update all stayed clickable behind them.

## Change
- **New `ModuleManagementBusy` (UI/).** It allows one operation at a time.
  - `TryEnter` refuses a second operation, and otherwise greys out the top bar and every row's button panel.
  - `Exit` enables the top bar and the rows as they are at that moment, since an operation may rebuild them.
  - Only the containers are switched, so a button disabled by its own rule (Update all with nothing to update) stays disabled.
- **`ModuleManagementDialog` uses the gate at every site** that held `_operationInProgress`: a row's Reload, Enable and Disable (RunOperation), Add from zip file, Add from sources, Update, Update all and Reload all.
- **Remove holds the gate while its confirmation is up,** then RunOperation takes it again.

## Tests
- `ModuleManagementBusyTests` (headless, StaFact), 4 tests, red first against a stub:
  - entering disables the bar and every row, and exiting enables them;
  - a second enter is refused;
  - exit enables the rows as they are then;
  - a button's own disabled state survives.
- Smoke leg 346-1 gains four checks. While Update all's "up to date" dialog and Reload all's confirmation are up, Sort by name and Reload all are disabled (UI Automation `IsEnabled`); once each closes, both are enabled again.
<!-- SECTION:FINAL_SUMMARY:END -->
