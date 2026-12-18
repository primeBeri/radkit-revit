---
id: TASK-350.02
title: 'pyRevit port: all Pick commands'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-15T12:08:01Z'
updated_date: '2026-12-18T11:32:21Z'
labels:
  - pyrevit
  - must-v1
milestone: m-24
dependencies:
  - TASK-351
  - TASK-129
parent_task_id: TASK-350
priority: medium
type: feature
ordinal: 41720
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Part of the bundled pyRevit subset. Selection › Pick holds simple, useful selection tools, several of which behave differently when Shift-clicked; the owner chose them to exercise that through the SDK change this task depends on.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Every command in pyRevit's Selection › Pick group exists in the module, with its Shift-click behaviour
- [x] #2 Selection logic has headless tests; a smoke on every year covers a plain click and a Shift-click
- [x] #3 The gap analysis lists each command and any gap it exposed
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
Self-approved under the standing delegation (2026-12-17). Local branch feat/task-350.02-pick in radkit-module-pyrevit-tools, stacked on chore/task-129-template-move; never pushed.
1. Pure core Pick/PickRules.cs with headless tests (TDD): detail/model/category predicates, parameter value any/all match, favourite category resolution and defaults, Shift-click decisions, PickSettings.
2. PickSession (ISelectionFilter over a predicate + PickElementsByRectangle; Esc leaves the selection alone) and four commands: Pick (Shift: choose favourites, saved via module settings), Pick Detail Elements, Pick Model Elements, Pick by Parameter Value (Shift: match every value). Split button 'Pick' in module.huml.
3. Gap analysis and README.
4. Validation: three-year builds and tests; Revit smoke on every year up to the pick prompt (PostCommand, UIA dialogs, Esc); the rectangle drag (plain and Shift-click) to MANUAL-CHECKS.
5. ProductionReadiness Pass 1. 6. Learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Blocked (Claude, 2026-12-17): the module builds against nuget.org's RadKit.Revit.SDK 0.9.1 (8 November), which predates TASK-351: CommandModifierKeys and IRevitCommandContext.ModifierKeys are not in it. Master's SDK has them but targets .NET 10, so consuming it needs TASK-129's template move (AC#5), which the owner sequenced after rc.1. Now depends on TASK-129. Owner decision pending (MANUAL-CHECKS 2026-12-17 item 2): A wait for rc.1, or B move early against a local pack (0.9.1-local.1, made; nothing published).

2026-12-17, owner decision (MANUAL-CHECKS item 2, answer B): move early, locally. TASK-129's template move (.NET 10, the Radberi rename, 2027) goes ahead now against a local SDK pack, 0.9.1-local.1 in %LOCALAPPDATA%\RadKit\local-feed (nothing published), so TASK-350.02 (Pick) and TASK-350.05 (Tab Colouring) can be ported; the version switches to the real rc.1 when it exists. The pyRevit repository is committed locally only, never pushed (owner works locally; Claude publishes).

2026-12-17 (Claude): Tasks 1-4 done on local branch feat/task-350.02-pick (631dfa6 rules + 25 headless tests seen red then green; a3b90c1 four commands, PickSession, split button 'Pick'; 0b28fc5 gap analysis + README; 7b694b2 log wording, found in the smoke).
- Builds: R25/R26/R27 0 warnings; 148/148 headless on each; format clean; the manifest guard fails on a misspelt Pick command.
- Revit smoke on 2025.5, 2026.5 and 2027.3. Each command was posted from the split button: Pick's chooser was driven by UIA (Grids / Doors / Walls); Revit's rectangle pick was reached; Esc cancelled it with the selection unchanged; Pick by Parameter Value's source pick was cancelled the same way. Start-up was clean (5 modules, 21 steps); the only issues were missing icons (58). Every close was clean.
- Rectangle drag and Shift-click legs: MANUAL-CHECKS item 3, on one year (2026). The other years already show the command reaching Revit's pick, and TASK-351's smoke proved Shift-click detection on all three years.

Review (Claude, 2026-12-17): ProductionReadiness Pass 1 found 0 Critical, 1 Important and 8 Minor.
- Fixed in 129e617: I1, a null favourite-categories or null name threw on both Pick paths, including the Shift-click repair (cleaned with a warning, test seen red then green); M2, parameters with no storage are left out, as pyRevit; M4, the guard covers any TableView; M5, ErrorMessage set; M6, Warning(ex, …); M3 and M8, gap-analysis clauses; M9, a test for exact doubles.
- Kept: M7 (the outcome logged as text, by choice). Deferred: an in-Revit test of Read, Parameters and BuiltIn (the module-wide in-Revit gap).
- Re-review: PASS.
- Pass 2 (476 product lines): applied in 631c4a4 only what a test, the compiler or docs pin (OfType<string>, using System, two re-wraps, a test lambda). Skipped 4 suggestions on untested Revit-bound code, each of small value, so the three-year smoke stays valid.
- Final: 149/149 headless on R25/R26/R27, 0 warnings, format clean; deployed on every year.
- Not judged here: module unload after these commands. Every session tonight ran rvt-mcp scripts (TASK-154), so this goes to TASK-350.01's reload leg.
- AC#2 waits on MANUAL-CHECKS item 3 (drag and Shift-click, 2026).
- Learning capture: one sentence in revit-manual-test-checklist step 4a (Esc to a pending pick; the log line is the evidence).

2026-12-18 (Claude, found under TASK-350.01): the Pick commands read Context.ModifierKeys (SDK, TASK-351; still in PublicAPI.Unshipped) while module.huml said min-core-version 0.9.0, so on a Core 0.9.0 a Pick click would fail with MissingMethodException instead of the module being turned away at load. Raised to 0.9.1 on feat/task-350.01-wipe-revit-tests, where Wipe Empty Tags' Shift-click now needs it too. RADKIT004 did not warn because the SDK added the member within 0.9.x; at rc.1 (1.0) it will.

Deferred here from TASK-350.01 (2026-12-18): the reload/unload leg for the pyRevit module, run in a Revit session where rvt-mcp has run no script (TASK-154), covers the Wipe commands too.

Unload leg (Claude, 2026-12-18 ~01:00): smoke leg 346-1 (Module Management's Reload all, driven through Revit's UI; no rvt-mcp in the session, per TASK-154) PASS on 2025.5, 2026.5 and 2027.3, 17 checks each. The pyRevit module was deployed in every year's Modules folder, so Reload all reloaded it too: each log has 'pyRevit for RAD·kit unloaded', then 'Module loaded: radberi.pyrevit-ports.tools v0.1.0'. After the start, the only warnings are the known missing icons: no unload timeout, no Error, no 'restart Revit', so the module's ALC was released. This covers the Pick and Wipe commands' unload (TASK-350.01's deferred leg).

2026-12-18, owner (MANUAL-CHECKS item 2): Pass on Revit 2026 with a real mouse, every step: Pick Model Elements, Pick Detail Elements, Pick with Walls, Shift-click Pick's favourites (Doors only, then Pick shows only Doors), Pick by Parameter Value plain and Shift-click (type and base level). The run restarted from step 1 after TASK-392 (PR #122) fixed the Core crash its first run hit at step 5. AC#2: headless rules tests (149/149 on R25/R26/R27), Claude's plain-click smoke on 2025.5/2026.5/2027.3, Shift-click detection on every year (TASK-351) and the owner's real Shift-click on 2026.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Ports pyRevit's Selection › Pick group to the pyRevit for RAD·kit module (local repository, branch feat/task-350.02-pick, stacked under TASK-129's template move; never pushed): Pick (category list, Shift-click edits the favourite categories), Pick Model Elements, Pick Detail Elements, and Pick by Parameter Value (Shift-click matches every chosen parameter). Pick's rules are pure and tested headless (25 tests, red then green). Review: ProductionReadiness Pass 1 (0 Critical, 1 Important fixed: null favourites), Pass 2 applied where a test pins it. Verified: 149/149 headless on R25/R26/R27, 0 warnings, format clean; Revit smoke on 2025.5, 2026.5 and 2027.3 (each command reaches Revit's rectangle pick, Esc leaves the selection alone); unload via smoke leg 346-1 on every year; the owner's real-mouse run on 2026 passed every step. Found on the way: TASK-392 (Core: a ticked list check box ended Revit when filtered out; fixed in PR #122). Gaps are in the module's gap analysis.
<!-- SECTION:FINAL_SUMMARY:END -->
