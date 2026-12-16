---
id: TASK-346
title: 'Modules window: Reload all and Update all'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-15T12:06:54Z'
updated_date: '2026-12-16T01:12:42Z'
labels:
  - ui
  - must-v1
milestone: m-23
dependencies: []
priority: medium
type: enhancement
ordinal: 41300
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner action (2026-12-15): the Modules window should offer Reload all and Update all, so the two bulk actions sit where modules are managed and not only on the ribbon. Owner decision on Update all: it opens Update Modules with every available update ticked, and the user confirms with Update, so they still see the versions and release notes. Reload all is today's Reload Modules: it unloads every module, rescans the folder and reloads, so it keeps the "save your model first" warning. The Core ribbon redesign reuses both.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Reload all in the Modules window does what the ribbon's Reload Modules does, warns to save first, and refreshes every row when it ends
- [x] #2 Update all opens Update Modules with every available update ticked, Core included when offered; nothing is applied until the user presses Update
- [x] #3 With nothing to update, Update all says so and opens nothing; under updates: "off" it says updates are turned off
- [x] #4 Headless tests cover the ticking (every offer ticked, nothing else changed); a smoke on one year drives both buttons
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
> **Execution:** This plan is implemented via `Radberi-PlanExecute`.

TASK-346: Reload all and Update all in the Modules window. Self-approved under the owner's standing delegation.

Research. The ribbon's Update Modules already ticks every row that can be installed now, Core included
(`UpdateRow.SelectedByDefault = !AfterCoreRestart`; `UpdateSelection(plan)` with no `onlyModule`). `UpdateModulesFlow.Run`
already says when nothing can be updated (`UpdateCheckText.Summary`), when updates are off (`UpdatePolicyText.TurnedOff`)
and when no source is configured. So Update all is `UpdateModulesFlow.Run(app, uiApp)` from the window, as a row's
Update is `Run(..., onlyModule)`. Reload all is `ReloadModulesCommand`'s body: the confirmation ("Save and
synchronise your model…"), `ModuleLoader.ReloadAll`, `RibbonSyncNotice.Publish`, and the failure dialog.

**Task 1:** Reload all and Update all buttons in Module Management
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- New `src/RadKit.Revit.Core/Commands/ReloadAllFlow.cs`: `internal static Result Run(App app, UIApplication uiapp)`
  holding `ReloadModulesCommand.Execute`'s body; the command calls it (wording unchanged).
- `ModuleManagementDialog`: the top bar becomes a `WrapPanel` (six buttons overflow at MinWidth 500); add
  "Reload all" (tooltip: unloads every module, rescans the folder and loads them again) and "Update all…"
  (tooltip: opens Update Modules with every available update ticked). Reload all: `_operationInProgress`
  guard, `App.IsOperationInProgress` held while it runs (as `RunOperation` does), then `ReloadModules()` to
  rebuild every row. Update all: `UpdateOne` becomes `OpenUpdates(Guid? onlyModule)`; null = every offer.
- Headless: AC#4's ticking. Extend `UpdateSelectionTests` with the Update all case: every row the plan offers
  now is checked, Core included, the waiting row is not, and the selection equals `plan.DefaultSelection`.
  Seen failing first where it asserts something new (the `DefaultSelection` equality), else name the existing
  coverage in the notes.
- Rules: `wpf.md`, `wpf-templates.md` (button appearance: never Primary), `commands.md`.
**Acceptance Criteria:**
- The ribbon's Reload Modules behaves exactly as before (same dialogs and wording)
- Both buttons sit in the window's top bar, which wraps at narrow widths
- Reload all asks first, reloads all, and every row shows the new state afterwards
- Update all opens Update Modules with every offer ticked; nothing applies until Update; with nothing to update or
  updates off it says so and opens nothing

**Task 2:** Smoke leg `tools/smoke/legs/task-346.ps1` (one year, 2026)
**Complexity:** Standard
**Skills:** revit-manual-test-checklist
**Description:** Modelled on `task-312.ps1`. Hold the user's `config.huml` (`Save-SmokeHeld`) and write one whose only
source is a temp `path` folder. Leg 346-1: the folder offers Beta at the next patch version for the year
(`beta-module-{next}-revit{year}.zip`); Modules › Update all… opens the Update Modules window with Beta's row ticked
(UIA Toggle state); Cancel; Beta's installed version unchanged. Then Reload all → the "Reload Modules" confirmation →
its Reload Modules link; the log shows every module reloaded; the window is still open and lists Alpha and Beta.
Leg 346-2: an empty source folder; Update all shows the "Update Modules" TaskDialog saying all are up to date; no
Update Modules window. Restore config and Beta in `finally`. README's leg list updated.
**Acceptance Criteria:**
- Both legs PASS on 2026; the user's `config.huml` is byte-identical afterwards; nothing left in Modules or Staging

**Task 3:** Docs
**Complexity:** Trivial
**Skills:** None
**Description:** `docs/installation.md` (a line for Reload all and Update all under the Module Management paragraphs);
`docs/distribution.md` line ~13 if it lists where updates are offered.
**Acceptance Criteria:** the user docs name both buttons and what they do.

**Task 4:** Validation: standard verification via CI; headless locally; build per year (Core change); the
task-346 smoke legs on 2026; in-Revit tier not needed (no new Revit-bound logic beyond the window, which the smoke
drives).
**Task 5:** End-of-plan review: three Standard/Trivial implementation tasks, so an inline self-review against
`wpf.md`, `wpf-templates.md`, `commands.md`. Pass 2 only if the diff passes about 200 lines.
**Task 6:** Learning capture (may be empty).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Minor calls (owner's standing delegation):
- Update all is UpdateModulesFlow.Run with no module named, exactly what the ribbon's Update Modules opens: every row installable now ticked (SelectedByDefault = !AfterCoreRestart), Core included. A row's Update and Update all share OpenUpdates(Guid?). The flow's existing branches give AC#3: nothing installable shows the summary ('… are up to date'); updates: off shows UpdatePolicyText.TurnedOff; no sources says so. None opens the Updates window.
- Reload all is ReloadAllFlow, the ribbon's Reload Modules moved out of its command unchanged (same confirmation wording and failure dialog); the command now calls it. From the window it holds App.IsOperationInProgress as RunOperation does (the dev watcher defers; the loader never reads the flag), then rebuilds every row from a fresh snapshot.
- Button labels: 'Reload all' (it asks to save first) and 'Update all…' (it opens a window). The top bar is a WrapPanel: six buttons overflow at MinWidth 500.
- AC#4's headless test (UpdateSelectionTests.UpdateAll_TicksEveryInstallableOffer_CoreIncluded_AndChangesNothingElse) pins the existing selection contract, so it passed on first run: Update all adds no selection logic to drive red.
- The smoke leg 346-1 is new (tools/smoke/legs/task-346.ps1) and joins RC-03 (step 6 and the task index). Its first run failed one check of 13: a reload all logs 'Module loaded:' lines, not 'Loading modules from'; the check now reads those.
- updates: off is not in the leg: it needs a machine config in %PROGRAMDATA%; the branch is the ribbon's own, and TASK-175's RC-82 covers machine policy.

Verification: headless 1967/1967; format clean; Release R25/R27 builds warning-free (R26 built by the smoke runner); smoke leg 346-1 PASS on 2026 (13 checks: nothing offered, up-to-date dialog and no Updates window; Beta  offered and ticked, cancelled, nothing installed or staged; Reload all confirmed, Alpha and Beta unloaded and loaded, rows back; config.huml back byte for byte; Modules, Staging and quarantine as before). In-Revit tier not needed: no new Revit-bound logic outside the window the leg drives. Review: inline self-review against wpf.md and commands.md (three Standard/Trivial tasks); the C# diff is about 120 lines, so no Pass 2. Learning capture: nothing passes the admission test.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Module Management gets **Reload all** and **Update all…**, so the two bulk actions sit where modules are managed.

- **Reload all** runs the ribbon's Reload Modules, now in a shared ReloadAllFlow: the same "save and synchronise first" confirmation, then every module unloaded, the folder rescanned and loaded again, and the failure dialog only when a module failed. The window holds the operation flag while it runs, then rebuilds every row.
- **Update all…** opens Update Modules as the ribbon does, with every update installable now ticked, RAD·kit Core included. Nothing is applied until Update. When nothing can be updated, or updates are turned off, the flow says so and opens no window. A row's own Update and Update all share one method.
- The window's top bar wraps, so its six buttons stay reachable at the minimum width.

**Tests:** a headless test pins Update all's ticking: every installable offer, Core included, the plan's rows unchanged, a waiting row unticked. The new smoke leg 346-1 drives both buttons in Revit 2026 through a leg-only update source and passes 13/13. Headless 1967/1967; format clean; 2025 and 2027 build warning-free.

**Docs:** installation.md, the smoke README, and RC-03 (step 6 and the task index).
<!-- SECTION:FINAL_SUMMARY:END -->
