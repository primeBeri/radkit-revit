---
id: TASK-10
title: Port Output/Log and Module Management windows to WPF-UI styling
status: Done
assignee: []
created_date: '2026-06-17 18:50'
updated_date: '2026-06-17 22:30'
labels:
  - ui
  - wpf-ui
milestone: m-0
dependencies: []
references:
  - .claude/rules/wpf.md
  - src/RadKit.Revit.Core/UI/OutputWindow.cs
modified_files:
  - src/RadKit.Revit.Core/UI/ModuleManagementDialog.cs
  - src/RadKit.Revit.Core/UI/OutputWindow.cs
  - .claude/rules/wpf.md
priority: medium
ordinal: 4000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Apply WPF-UI styling to the two existing Core UI windows using the confirmed split-scope pattern from TASK-1.11.

## Windows to port

- **OutputWindow** (`src/RadKit.Revit.Core/UI/OutputWindow.cs`) — the Output & Log viewer panel
- **Module Management dialog** — the module list/management UI in Core

## Approach (per `.claude/rules/wpf.md`)

Each window constructor calls `ThemeManager.ApplyWpfUiControls(this)` before any controls are added, then constructs WPF-UI controls in place of plain WPF equivalents where appropriate. Window chrome (`Background`, borders) continues to use `SetResourceReference` against `Rad*Brush` keys for consistency.

Do NOT use `ControlAppearance.Primary` — accent colour is not seeded in Revit's WPF host (see wpf.md limitation). Use `Secondary`, `Info`, `Success`, `Caution`, or `Danger`.

## ThemesDictionary is already in place

`ThemeManager.MergeInitialWpfUiTheme` and `SwapWpfUiThemeDict` are wired in `App.OnStartup` and `OnThemeChanged` since TASK-1.11 — no Core infrastructure changes needed.

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 OutputWindow uses WPF-UI styled controls (buttons, scrollbar, list items)
- [x] #2 Module Management window uses WPF-UI styled controls
- [x] #3 Both windows update correctly on Revit theme toggle (dark ↔ light)
- [x] #4 No visual regressions in the existing Revit ribbon or other dialogs
- [x] #5 No use of `ControlAppearance.Primary`
<!-- SECTION:DESCRIPTION:END -->

<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Applied WPF-UI styling to both Core windows using two distinct patterns to handle the Revit-host ComboBox/TextBox crash constraint.

## ModuleManagementDialog — Pattern A (full window-scope)

Added `ThemeManager.ApplyWpfUiControls(this)` in the constructor before any controls are built. All plain `Button` and `ScrollViewer` elements receive WPF-UI implicit styles automatically. Converted the three per-row action buttons to `Wpf.Ui.Controls.Button` with semantic `Appearance` values: Reload → `Info`, Enable/Disable → `Caution`, Open → `Secondary`. Sort buttons remain as plain `Button` — the implicit style styles them as default/Secondary. State-badge literal brushes (LimeGreen/OrangeRed) left unchanged (content-level colours, no theme key).

## OutputWindow — Pattern B (per-control scoped)

The Log tab contains 3 `ComboBox` + 1 `TextBox` that crash under a window-wide ControlsDictionary merge. Instead:
- Clear button converted to `Wpf.Ui.Controls.Button` (Appearance = Secondary) with the ControlsDictionary merged on the **button's own `Resources`**, confining the implicit style to that element subtree only.
- All four ComboBox/TextBox controls (`levelCombo`, `textBox`, `_logModuleCombo`, `_logCommandCombo`) themed via `SetResourceReference` against `RadForegroundBrush`, `RadBackgroundBrush`, `RadBorderBrush` — they now respond to dark/light toggle. Toggle glyph chrome remains default (accepted Revit-host limitation).

## DoD

- `.claude/rules/wpf.md` updated with a new "When to use window-scope vs per-control ControlsDictionary" section documenting both patterns with code examples.
- No deferred scope; ComboBox/TextBox limitation is permanent and documented.
- No HUML changes.

Build: succeeded, 0 warnings.
<!-- SECTION:FINAL_SUMMARY:END -->
