---
id: TASK-347
title: 'Modules window: icon buttons with tooltips instead of text'
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-15T12:06:56Z'
updated_date: '2026-12-16T01:26:45Z'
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
- [ ] #1 Every row and top-bar button shows an icon with a tooltip naming its action, and its state, e.g. Update 1.2.0 or Retry
- [ ] #2 Each button's AutomationProperties.Name is its action's name, so UI Automation and screen readers find it
- [ ] #3 Disabled buttons look disabled in both themes, and icons meet 3:1 contrast against their background in both themes
- [ ] #4 The smoke legs that click these buttons are updated and pass on every year
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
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
