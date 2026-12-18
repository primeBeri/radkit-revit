---
id: TASK-350.10
title: >-
  pyRevit Tools for RAD·kit: a Settings window, with Tab Colouring's colour
  previews and picker
status: To Do
assignee: []
created_date: '2026-12-18T11:40:04Z'
updated_date: '2026-12-18T11:40:17Z'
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
- [ ] #1 A Settings button at the far left of the panel opens one module settings window, with a section per settings group (Tab Colouring first) that later tools can add to
- [ ] #2 Tab Colouring's section offers pyRevit's options: project and family tab style, order colours, title filters (regex, with a bad pattern flagged before saving), and a reset to pyRevit's colours
- [ ] #3 Colours show as swatches and are chosen in a WPF colour picker (with a hex box); live preview tabs show the chosen styles and colours before they are applied
- [ ] #4 Saved settings apply to open documents at once and persist in settings.huml, as today; the old Tab Colouring Settings menu is gone
- [ ] #5 Headless tests cover the settings model (validation, regex check, reset); Revit smoke on every year opens the window and applies a change
- [ ] #6 The owner approves the window's look and behaviour
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
