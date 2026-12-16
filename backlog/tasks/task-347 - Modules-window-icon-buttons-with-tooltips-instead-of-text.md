---
id: TASK-347
title: 'Modules window: icon buttons with tooltips instead of text'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-15T12:06:56Z'
updated_date: '2026-12-16T11:21:55Z'
labels:
  - ui
  - must-v1
milestone: m-23
dependencies:
  - TASK-344
  - TASK-346
priority: medium
type: enhancement
ordinal: 41400
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner action (2026-12-15): the Modules window's text buttons take too much room. Its rows carry Reload or Retry, Disable or Enable, Open, Update and Remove, and its top bar Sort: Name, Sort: State, Install from file… and Available modules…. Icons with tooltips save the space.

UI Automation finds these buttons by name: screen readers, and smoke legs such as 312-1. A content-less button therefore needs an AutomationProperties.Name (wpf.md).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Every row and top-bar button shows an icon with a tooltip naming its action, and its state, e.g. Update 1.2.0 or Retry
- [x] #2 Each button's AutomationProperties.Name is its action's name, so UI Automation and screen readers find it
- [x] #3 Disabled buttons look disabled in both themes, and icons meet 3:1 contrast against their background in both themes
- [x] #4 The smoke legs that click these buttons are updated and pass on every year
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
# TASK-347: Modules window icon buttons (plan)

> Execution via `Radberi-PlanExecute`. Self-approved under the owner's standing delegation.
> Worktree `RadKit-s347`. Branch `feat/task-347-modules-icon-buttons`, from origin/master 358f197 (TASK-346 merged).

## Decisions (minor calls)

- **One helper, `DialogChrome.SetIcon(button, kind, name, tooltip)`.**
  - It sets Content to a `MaterialIcon` that has no Foreground of its own. The icon therefore inherits the button's text colour: white on an enabled coloured button, `RadDisabledButtonTextBrush` on a disabled one (TASK-324 and TASK-334), and WPF-UI's own colour on Secondary.
  - That makes AC#3 the existing contrast work, now measured on the icon.
  - It also sets ToolTip and `AutomationProperties.Name`.
  - The dialog keeps building its buttons and appearances as now. No per-button dictionary is needed, because the dialog is Pattern A, with the window-scope WPF-UI controls.
- **Names (AC#2)** are the action names: Sort by name, Sort by state, Install from file…, Available modules…, Reload all, Update all…, Update, Reload or Retry, Disable or Enable, Open, Remove.
  - The smoke legs' patterns ('Install from file*', 'Update all*', 'Reload all') still match.
- **Tooltips (AC#1)** start with the action and its state, from `ModuleRowModel`, headless-tested. Examples:
  - "Retry: load this module again, after fixing what its error names";
  - "Update to 1.2.0: open Updates with only this module checked";
  - "Disable: …" and "Enable: …".
- **Icons** (Material, 16 px):
  - Sort: SortAlphabeticalAscending and SortVariant.
  - Install from file: FolderZipOutline.
  - Available modules: CloudDownloadOutline.
  - Reload all: Reload. Update all: Update.
  - Row Update: ArrowUpCircleOutline.
  - Reload: Refresh. Retry: Restart.
  - Disable: PowerPlugOffOutline. Enable: PowerPlugOutline. The mark's pads are where a module plugs in.
  - Open: FolderOpenOutline. Remove: DeleteOutline.
  - Row icon choices live in `ModuleRowModel`; Material.Icons is not a WPF assembly.
- **Out of scope:** `UpdatesWindow.BulkButton` stays as it is.

## Tasks

**Task 1** (Standard; Radberi-TDD): `ModuleRowModel` tooltips and icons.
- Red tests first: each tooltip starts with its action and state; Retry and Reload icons differ; Enable and Disable icons differ.

**Task 2** (Standard; Radberi-TDD): `DialogChrome.SetIcon`, and the dialog using it for all 11 buttons.
- `[StaTheory]` in `ButtonContrastTests`: the icon a `SetIcon` button draws has at least 3:1 against its fill, enabled, for Secondary, Info, Caution, Success and Danger, in Dark and Light.
- When disabled, it stays inside TASK-334's band for the coloured appearances, and below the enabled contrast for Secondary.
- Also asserted: Name, ToolTip, and no local Foreground on the icon.
- Rules: `wpf.md` and `wpf-templates.md`.

**Task 3:** Validation.
- Headless; builds for R25 and R27; format.
- Smoke legs 312-1 and 346-1 on 2025, 2026 and 2027 (AC#4).
- `Save-SmokeRibbonImage`-style PrintWindow captures of the Modules window in both themes, looked at.

**Task 4:** Inline self-review against `wpf.md`.

**Task 5:** Learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Minor calls (owner's standing delegation):
- One helper, DialogChrome.SetIcon. Its glyph (MaterialIcon, 16 px) has no Foreground of its own, so it takes the button's text colour: white when an enabled coloured button, the disabled text (TASK-334) when disabled, WPF-UI's own on Secondary. Its tooltip names the action first. Its AutomationProperties.Name is the action's name and HelpText the tooltip.
- Names keep the old captions: Install from file…, Available modules…, Reload all, Update all…, Update, Reload or Retry, Disable or Enable, Open, Remove; the sort buttons are 'Sort by name' and 'Sort by state'. So legs 312-1 and 346-1 needed no edit: they find buttons by UIA Name.
- Icons:
  - top bar: SortAlphabeticalAscending, SortVariant, FolderZipOutline, CloudDownloadOutline, Reload, Update;
  - rows: ArrowUpCircleOutline (Update), Refresh or Restart (Reload or Retry), PowerPlugOffOutline or PowerPlugOutline (Disable or Enable), FolderOpenOutline, DeleteOutline.
  - The row's choices live in ModuleRowModel, headless-tested.
- The top bar's buttons became WPF-UI buttons (Secondary) so SetIcon serves both bars. The dialog stays Pattern A.
- A Secondary button disabled in the light theme draws WPF-UI's own 2.51:1. Only the transient everything-disabled-during-an-operation state reaches it, as Open and the top bar are otherwise always enabled. Left as is; the test asserts it is fainter than enabled.
- The test-count floor (tools/ci/test-count-floor.psd1) was 1948, because TASK-345 and TASK-346 added tests without raising it; raised to 2018, each year's count.
- installation.md's Modules section says the buttons are icons and names each.

Verification:
- Red-green: the row-model tests failed to compile first. A naive SetIcon whose icon carried RadForegroundBrush failed 10 of the new contrast cases; the inheriting one passes all.
- Glyph contrast enabled is 4.80 to 16.79:1 across appearances and themes; disabled is fainter, at 3.02 to 3.19:1 for the coloured ones.
- Headless 2018/2018 on Release R25, R26 and R27, all builds 0 warnings; format clean; strict docs build clean.
- Smoke 346-1 PASS (13 checks) and 312-1 PASS (11 checks) on 2025, 2026 and 2027 (AC#4).
- PrintWindow captures of Module Management on 2026 in Light and Dark, looked at: icons legible, the top bar on one line, three groups. They are in the main checkout's artifacts\task-347.
- In-Revit tier not needed: no Revit-bound logic changed.
- Review: inline self-review against wpf.md (two Standard tasks).
- Learning capture: nothing. The contrast test's failure message names the fix (no Foreground of its own on the icon).

Owner's look (2026-12-16): Play Disabled for Disable; one Add button with a text menu; an upgrade icon for Update and the ribbon's Update All; Add, Reload and Update on the right. Follow-up: TASK-366.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Module Management's text buttons become icons with tooltips, which frees the room the owner asked for.

- **Every row and top-bar button is an icon.** Rows: Update, Reload or Retry, Disable or Enable, Open, Remove. Top bar: Sort by name, Sort by state, Install from file…, Available modules…, Reload all, Update all….
- Each tooltip names the action and its state first, e.g. "Update to 1.3.0: …" or "Retry: …". Retry and Enable have icons of their own.
- Each button's UI Automation name is its action's name, so screen readers say it and the smoke legs still find it.
- **New `DialogChrome.SetIcon`.** The glyph takes the button's own text colour: white on an enabled coloured button, the theme's disabled text when disabled. A new contrast test measures the glyph actually drawn: at least 3:1 on its fill for every appearance in both themes (4.8:1 or more), and fainter when disabled.
- installation.md names the buttons.
- The CI test-count floor goes up to 2018. It had been left at 1948.

**Tests:** headless 2018/2018 on each year. Smoke legs 346-1 and 312-1 pass on 2025, 2026 and 2027. Captures of the window in Light and Dark were looked at.
<!-- SECTION:FINAL_SUMMARY:END -->
