---
id: TASK-1.6
title: 'Spike: validate WPF-UI window-scoped initialisation in Revit context'
status: Done
assignee: []
created_date: '2026-06-15 22:15'
updated_date: '2026-06-16 06:30'
labels:
  - framework
  - ui
  - spike
milestone: m-0
dependencies: []
references:
  - 'https://github.com/lepoco/wpfui'
modified_files:
  - Directory.Packages.props
  - src/RadKit.Revit.Core/RadKit.Revit.Core.csproj
  - src/RadKit.Revit.Core/Loader/ModuleLoadContext.cs
  - src/RadKit.Revit.Core/Icons/ThemeManager.cs
  - src/modules/BetaModule/BetaModule.csproj
  - src/modules/BetaModule/BetaWindow.cs
  - .claude/rules/wpf.md
parent_task_id: TASK-1
priority: high
ordinal: 1050
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Before committing to WPF-UI (lepoco/wpfui) as the UI toolkit for RADkit's built-in windows, validate that it works correctly inside Revit's WPF hosting context with window-scoped resource loading.

**Why this matters:** Revit owns the WPF `Application` object. Any toolkit that initialises itself by merging into `Application.Current.Resources` will conflict with Revit's own AdWindows/ribbon theming. WPF-UI claims to support window-scoped usage — this spike confirms it in practice.

**Things to verify:**

1. **Window-scoped resource loading** — add `<ui:ThemesDictionary Theme="Dark" />` and `<ui:ControlsDictionary />` to a standalone test Window's `Resources` (not App.Resources). Confirm styles apply correctly without touching `Application.Current.Resources`.

2. **Static state / ThemeService** — check whether `Wpf.Ui.Appearance.ApplicationThemeManager` or `ThemeService` hooks into static/app-level state at initialisation. If so, determine whether this causes conflicts with Revit's theme or other WPF-UI windows.

3. **Dark/light theme switching** — RADkit already subscribes to `UIThemeManager.ThemeChanged`. Confirm WPF-UI windows can be updated when this event fires (swap `ThemesDictionary` resource at runtime, or call the appropriate WPF-UI API per-window).

4. **ALC boundary** — add `Wpf.Ui` to the `ModuleLoadContext` whitelist so modules share Core's loaded copy. Confirm a module window using WPF-UI controls (e.g. a simple `ui:Button`) works without type-identity mismatches across the ALC boundary.

5. **Code-only usage** — confirm WPF-UI controls and styles can be instantiated entirely in C# (no XAML) consistent with RADkit's no-XAML-in-modules rule.

**Deliverable:** A short written finding (comment on this task or a `.claude/rules/wpf.md` entry) stating: confirmed/not-confirmed, any workarounds needed, and the recommended initialisation pattern for Core windows and module windows respectively. The OutputWindow implementation (TASK-1.2) should not begin until this spike is resolved.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 WPF-UI controls render correctly in a test window using only window-scoped resources (no App.Resources merge)
- [x] #2 Confirmed whether ThemeService/ApplicationThemeManager uses problematic static state in Revit context
- [ ] #3 Dark/light theme switching works per-window when triggered by Revit's UIThemeManager.ThemeChanged event
- [x] #4 Wpf.Ui assembly added to ModuleLoadContext whitelist and a module window using a WPF-UI control works correctly
- [x] #5 WPF-UI controls can be instantiated in pure C# without XAML
- [x] #6 Findings and recommended initialisation pattern documented in .claude/rules/wpf.md
- [x] #7 Go/no-go decision recorded: either proceed with WPF-UI or a named alternative with justification
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
**Decision: No-go for WPF-UI (lepoco/wpfui 4.3.0)**

WPF-UI controls hosted inside Revit's WPF application cannot render dark-mode visuals. Despite calling `ApplicationThemeManager.Apply(Dark)` before loading the `ControlsDictionary` and swapping `ThemesDictionary.Theme` on each Revit theme-change event, controls always appear in Light mode. The root cause: WPF-UI control templates resolve background and surface brushes via `StaticResource` (or cache them at template-compile time) against `Application.Current.Resources`, which Revit's WPF host never populates with WPF-UI's dark keys.

**AC results:**
- AC #1: PARTIAL — controls render without type errors, but always in Light mode regardless of Revit theme (→ left unchecked)
- AC #2: CONFIRMED — `ApplicationThemeManager.Apply(theme)` does NOT modify `Application.Current.Resources` (count 2→2→2 end-to-end). App-scope is safe.
- AC #3: NOT MET — `AppThemeChanged` event fires and `ThemesDictionary.Theme` swaps correctly, but no visual change occurs. DynamicResource lookups (e.g. text foreground) respond to window-scoped ThemesDictionary; StaticResource-resolved properties (button/card backgrounds) do not. (→ left unchecked)
- AC #4: CONFIRMED — `Wpf.Ui` in the ALC whitelist worked; BetaModule WPF-UI button rendered with no type-identity exception.
- AC #5: CONFIRMED — all controls instantiated in pure C#, no XAML.
- AC #6: CONFIRMED — findings documented in `.claude/rules/wpf.md` with go/no-go, root cause analysis, and recommended pattern for TASK-1.2.
- AC #7: CONFIRMED — explicit no-go recorded. TASK-1.2 (Output/Log viewer) will use pure WPF with `SetResourceReference` against `Rad*Brush` keys (the proven pattern already used by `BetaWindow` and `ModuleManagementDialog`).

**Cleanup:** All spike code removed — `WpfUiTestWindow.cs`, `WpfUiTestCommand.cs`, spike ribbon button in `App.cs`, `Wpf.Ui.Controls.Button` in `BetaWindow.cs`, `AppThemeChanged` event from `ThemeManager.cs`, `"Wpf.Ui"` from ALC whitelist, `WPF-UI` from `Directory.Packages.props` and both csprojs. Solution builds clean.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [ ] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [ ] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
