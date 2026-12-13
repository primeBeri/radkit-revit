---
id: TASK-12
title: Phase A — Reusable Core UI components for modules (IRadKitUiService)
status: Done
assignee: []
created_date: '2026-06-20 23:01'
updated_date: '2026-06-21 21:02'
labels: []
milestone: m-8
dependencies: []
priority: high
ordinal: 14000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Deliver PyRevit forms.* equivalents as Core-built themed WPF dialogs that modules invoke through an SDK interface across the ALC boundary via IRadKitServiceProvider.GetService<T>().

SDK (new src/RadKit.Revit.SDK/Ui/): IRadKitUiService (SelectFromList<T>, Confirm, Alert, AskForString, AskForOneItem<T>, AskForNumber, BeginProgress), SelectFromListOptions<T> POCO, IProgressScope. WPF types must NOT appear in SDK signatures.

Plumbing: implement GetService<T>() in RadKitServiceProvider via a Core service registry; register the RadKitUiService singleton in ModuleLoader. Widen IRadKitCommandInitializer.Initialize + RadKitCommandBase to also inject IRadKitServiceProvider Services (proxy already holds it).

Core (new src/RadKit.Revit.Core/UI/): RadKitUiService + SelectFromListWindow (fuzzy/regex filter toggle, Check/Uncheck/Toggle-All, custom button text, single/multi-select, opaque-object rows so module-private T never pins the collectible ALC), AskValueWindow, AlertWindow, ProgressWindow + ProgressScope (dispatcher-pump on Step/Report). Typed wrappers SelectViews/SelectViewTemplates/SelectSheets/SelectLevels.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 IRadKitUiService and SelectFromListOptions<T> defined in SDK with no System.Windows.* in any signature
- [x] #2 GetService<IRadKitUiService>() returns the Core implementation from a module command; returns null for unregistered types
- [ ] #3 SelectFromList<T> shows a themed modal dialog with working fuzzy/regex filter toggle, Check/Uncheck/Toggle-All, custom OK button text; returns selected items or null on cancel
- [ ] #4 Module-private POCO works as T with no ALC type-identity exception and does not block hot-reload
- [ ] #5 Alert/Confirm/AskForString/AskForOneItem/AskForNumber and BeginProgress all function and are themed via Rad*Brush
- [x] #6 Core solution builds with no new warnings (TreatWarningsAsErrors)
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Implemented. SDK: `Ui/IRadKitUiService`, `Ui/SelectFromListOptions<T>`, `Ui/IProgressScope` (no WPF in signatures); widened `IRadKitCommandInitializer.Initialize` + added `RadKitCommandBase.Services`. Plumbing: `CoreServices` registry, `RadKitServiceProvider.GetService<T>` delegates to it, registered `RadKitUiService` in `App.OnStartup`, proxy passes `services` to `Initialize`. Core UI: `RadKitUiService` + `SelectFromListWindow` (fuzzy/regex toggle, Check/Uncheck/Toggle-All, custom button, single/multi, opaque-object rows), `AlertWindow`, `AskValueWindow`, `ProgressWindow`+`ProgressScope` (dispatcher pump), `DialogChrome`, `FuzzyFilter`, `SelectionListModel`. AskForOneItem reuses SelectFromList in single-select mode. Solution builds 0 warnings; 16 new unit tests pass (FuzzyFilter, SelectionListModel, CoreServices). AC#3/#4/#5 require manual verification in Revit 2026 (dialog rendering, module-private T, live dialogs) — pending.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
