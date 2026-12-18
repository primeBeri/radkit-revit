---
id: TASK-350.10
title: >-
  pyRevit Tools for RAD·kit: a Settings window, with Tab Colouring's colour
  previews and picker
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-18T11:40:04Z'
updated_date: '2026-12-18T16:02:30Z'
labels:
  - pyrevit
  - ui
  - should-v1
milestone: m-24
dependencies:
  - TASK-350.08
parent_task_id: TASK-350
priority: medium
type: feature
ordinal: 41746
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner notes, 2026-12-18 (in 1.0 at the owner's choice): settings belong in one Settings button at the far left of the panel, for all of the module's settings, not only Tab Colouring; and Tab Colouring's settings should match pyRevit's, with proper colour previews and selectors. Today they are a menu with colours typed as #RRGGBB (gap analysis: 'no colour picker and no drag to reorder'). pyRevit's (pyRevitCore.extension Settings.smartbutton SettingsWindow.xaml ~507-606, settings_ui.py ~860-1025): project and family tab style combos (nine styles); four live preview tabs (Project 1/2, Family 1/2) restyled as the choice changes; 'By Order' colour swatches with + / - / Reset; 'By Filter' swatches with a regex box and an invalid-regex marker; a swatch double-click or + opens a full colour dialog; pure white is refused. RAD·kit allows WPF only (no WinForms ColorDialog), so the picker is WPF. decision-033 B stands: the module owns its settings and its settings command. Rules: RAD·kit .claude/rules/wpf.md, wpf-templates.md, ui-service.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A Settings button at the far left of the panel opens one module settings window, with a section per settings group (Tab Colouring first) that later tools can add to
- [x] #2 Tab Colouring's section offers pyRevit's options: project and family tab style, order colours, title filters (regex, with a bad pattern flagged before saving), and a reset to pyRevit's colours
- [x] #3 Colours show as swatches and are chosen in a WPF colour picker (with a hex box); live preview tabs show the chosen styles and colours before they are applied
- [x] #4 Saved settings apply to open documents at once and persist in settings.huml, as today; the old Tab Colouring Settings menu is gone
- [x] #5 Headless tests cover the settings model (validation, regex check, reset); Revit smoke on every year opens the window and applies a change
- [ ] #6 The owner approves the window's look and behaviour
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
Plan (self-approved under the owner's standing delegation): (1) a Revit- and WPF-free settings draft (pyRevit's operations: add/remove/reset order colours, filters named 'Project n', regex flagged, pure white refused, the four preview looks, ApplyTo) and HSV colour maths, test first; (2) a code-built WPF colour picker (saturation/value square, hue slider, hex box, pyRevit's ten as quick swatches); (3) one module Settings window with sections (Tab Colouring first): pyRevit's layout, two style combos over four live preview tabs styled by TabStyles.Create, By Order and By Filter swatches, Save blocked while a pattern is bad; no bindings, strings in combos, so nothing pins the module; STA headless tests; (4) a SettingsCommand replaces TabColouringSettingsCommand, the old menu code goes, docs; (5) module suite R25-R27, smoke on every year by UIA (open, change, save, settings.huml restored), captures for the owner (AC#6); (6) Production Readiness Pass 1 and Pass 2. pyRevit repo branch feat/task-350.10-settings-window from feat/task-350.09-icons, local only.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Implemented in radkit-module-pyrevit-tools, branch feat/task-350.10-settings-window (from feat/task-350.09-icons; local commits only, never pushed): 97025a8 draft + colour maths, 06e6526 picker, 5b9ae60 window, e70e555 SettingsCommand (old Tab Colouring Settings menu removed), 6887ea1 section frame, 3f42598 review Pass 1 fixes, a7ce74c recheck fixes, fece0a3 Pass 2 simplification.

Verification (final commit fece0a3): module headless suite 343/343 on R25, R26 and R27, 0 warnings, dotnet format clean. Revit smoke by UI Automation + PrintWindow only (no real input), final build, 2025/2026/2027 x Dark/Light: 15/15 each (Settings opens the window with a Tab Colouring section; project style set to Border - Heavy; + opens the picker, cancelled; the filter's change button off with no filter; the order colour's change button opens the picker on the selected colour; Save closes the window; settings.huml holds BorderHeavy with the family style, on/off, Pick's favourite categories and the ten colours kept; no RAD·kit log issue; settings.huml and Revit.ini restored byte for byte). 2026 Light with main-window captures: the open document's tab goes from Top Bar - Heavy to Border - Heavy at Save (AC#4 'at once'). Captures: artifacts/task-350.10 (gitignored).

Review: Production Readiness Pass 1 found no Critical. Fixed: I1 (module modals close on a fault before rethrowing, as Core's DialogChrome.ShowModal), I2 (title-filter patterns pre-checked without throwing: unbalanced brackets/parentheses/comments, trailing backslash, a quantifier following nothing such as *Central*, a quantifier on a quantifier; a theory proves .NET rejects every refused case, so no usable pattern is held back), M1 (only fields edited in the window are saved, never on/off, so other years' changes survive), M3 (theme-merge failure logged with its exception), M4 (selection redraws in place; keyboard change buttons, off with nothing selected), M5 (Enter does not save), M6 (SaveDraft extracted and tested), N1, N2. Accepted: M2 (pre-existing, rare), N3 (new colours start on black, as pyRevit), N4 (WPF-UI merged per window, wpf.md). Pass 2: S1-S6 applied (clarity, behaviour-preserving, covered by the suite); S7 (record for the parts type) and S8 (one allocation) skipped as optional.

Drafts found while: TASK-400 (pre-check stored patterns before new Regex; m-24, should-v1), TASK-401 (ModuleSettingsStore.Load waits out a busy file; Bug Fixes, should-v1; low risk, Load shares read/write/delete and writers move atomically), TASK-402 (SDK helpers for module modals and pattern checks; Ideas, post-v1: SDK surface growth before the freeze). Learning capture: one line in tools/smoke/README.md (a module's WPF window is a UIA descendant; UIA Invoke ignores modality). AC#6 (owner approval) is MANUAL-CHECKS item 3; the task stays In Progress until then.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
pyRevit Tools for RAD·kit gets one Settings window (the panel's first button) with a section per settings group, Tab Colouring first. The section offers pyRevit's options: project and family tab styles with four live preview tabs, order colours and title filters as swatches, each chosen in a code-built colour picker (saturation/value square, hue strip, hex box, pyRevit's ten as quick picks; pure white refused, as pyRevit does), and a reset to pyRevit's colours. A bad regex is flagged as it is typed, without throwing (an exception in a module frame can pin its ALC), and Save waits until it is fixed. Save writes only what was edited, so the button's on/off and other Revit years' changes are kept, and a running Tab Colouring restyles the open tabs at once. The old Tab Colouring Settings menu is gone. The windows are plain code-built WPF windows with no bindings to module types, themed per window with WPF-UI and Core's Rad brushes, and close themselves if a fault escapes their frame. Verified: 343 headless tests on 2025, 2026 and 2027; a UI Automation smoke on every year in both themes; Production Readiness Pass 1 and Pass 2. Owed: the owner's approval of the look and behaviour (AC#6).
<!-- SECTION:FINAL_SUMMARY:END -->
