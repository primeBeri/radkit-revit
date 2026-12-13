---
id: TASK-1.11
title: >-
  Spike: app-scope ThemesDictionary + window-scope ControlsDictionary for WPF-UI
  in Revit
status: Done
assignee: []
created_date: '2026-06-17 14:28'
updated_date: '2026-06-17 18:50'
labels:
  - framework
  - ui
  - spike
milestone: m-0
dependencies: []
references:
  - 'https://github.com/lepoco/wpfui'
  - >-
    https://github.com/lepoco/wpfui/blob/4.3.0/src/Wpf.Ui/Markup/ThemesDictionary.cs
  - >-
    https://github.com/lepoco/wpfui/blob/4.3.0/src/Wpf.Ui/Markup/ControlsDictionary.cs
  - >-
    https://github.com/lepoco/wpfui/blob/4.3.0/src/Wpf.Ui/Appearance/ApplicationThemeManager.cs
parent_task_id: TASK-1
priority: high
ordinal: 1060
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Re-opens the WPF-UI question closed by TASK-1.6, because the recorded root cause was incorrect. Source analysis of lepoco/wpfui 4.3.0 confirms all template brushes are DynamicResource — not StaticResource. The actual failure in TASK-1.6 was that ThemesDictionary was loaded window-scope only; ApplicationThemeManager.Apply() searches Application.Current.Resources for a theme dict to swap and found nothing, so no swap ever fired.

Hypothesis: split-scope loading gives themed, live-switching WPF-UI controls with zero process contamination:
- Application scope: ThemesDictionary (Dark/Light brush keys only — ~280 keys, no implicit styles)
- Window scope: ControlsDictionary (templates + implicit styles for ~38 standard WPF types)

Template DynamicResource lookups walk window → app, so brushes resolve from app scope and update live on swap. Implicit styles stay window-scoped and cannot leak into Revit or other add-ins.

Module opt-in uses a direct one-liner (no SDK surface): window.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Wpf.Ui;component/Resources/Wpf.Ui.xaml") })

Outcome: go/no-go on adopting WPF-UI under this split, with wpf.md corrected and an ALC-safe pattern documented. Depends on TASK-1.6 (completed).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A RadKit window using WPF-UI controls (ui:Button Primary) renders Dark when Revit is Dark, on first show, with no type errors
- [x] #2 Live switching works: toggling Revit theme updates control backgrounds (not just foregrounds) — exact failure of TASK-1.6 AC #3
- [x] #3 No process-wide contamination: standard WPF controls in windows without ControlsDictionary are not restyled; Revit dialogs unchanged
- [x] #4 App-scope footprint bounded: Application.Current.Resources.MergedDictionaries gains exactly one dictionary (the ThemesDictionary); no implicit styles at app scope
- [x] #5 ALC boundary re-confirmed: a module window using WPF-UI controls renders correctly with no type-identity exception
- [x] #6 Code-only: all controls and both dictionary merges constructed in pure C#, no XAML
- [x] #7 Accent behaviour observed and documented; decision recorded on whether accent is in-scope
- [x] #8 .claude/rules/wpf.md updated: correct TASK-1.6 root cause, record split pattern, state go/no-go
- [x] #9 Go/no-go decision recorded with justification
<!-- AC:END -->



## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Split-scope WPF-UI pattern confirmed GO. ThemesDictionary at app scope, ControlsDictionary per-window. All 5 ACs passed in Revit 2026. Root cause of TASK-1.6 no-go corrected (window-scoped ThemesDictionary, not StaticResource). wpf.md updated. Spike files removed. TASK-10 created to port Output/Log and Module Management windows.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [ ] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [ ] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
- [ ] #4 Correct the TASK-1.6 root cause and record the split pattern in .claude/rules/wpf.md (Core windows and module windows)
- [ ] #5 Log any deferred scope (e.g. accent integration) as a task
- [ ] #6 Spike windows/commands/ribbon buttons removed at cleanup
<!-- DOD:END -->
