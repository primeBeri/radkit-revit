---
id: TASK-325
title: >-
  Does a plain module Window with handlers and bindings to module types still
  pin the module?
status: Done
assignee:
  - '@claude'
created_date: '2026-12-12T12:51:05Z'
updated_date: '2026-12-12T16:53:12Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
ordinal: 33320
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-312. Leg 312-1 proves a plain Window with no event handlers and no data binding lets BetaModule unload in session. WPF's binding engine and TypeDescriptor/PropertyPath caches key on CLR types too, so a plain Window bound to a module view model (INotifyPropertyChanged) or with a Click handler may still pin the ALC, and TASK-312's check (DependencyObjectType's registry only) would not name it. Check: extend leg 312-1 or a fixture with a Click handler and a {Binding} to a module type; if it pins, find the cache with a heap dump and extend the guidance or the check. Source: TASK-312 production-readiness review.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A module window that is a plain Window with a Click handler and a {Binding} to a module INotifyPropertyChanged type is shown, then the module is updated in session on 2025, 2026 and 2027; the result (unloads, or what holds it) is recorded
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
Self-approved (owner's standing delegation; usage floor ok, 19% left, floor 4.9%).
1. (Standard) BetaModule's window gains what the task asks about, permanently, so leg 312-1 checks it on every run: a TextBlock bound ({Binding} via SetBinding, Source = a module INotifyPropertyChanged view model, BetaInfoViewModel) and a Refresh button whose Click handler (a module lambda) changes the bound property, plus Close. Still a plain Window built in code (TASK-312).
2. Run leg 312-1 unchanged on 2025, 2026, 2027 (Invoke-RadKitSmoke.ps1 -LegFile tools\smoke\legs\task-312.ps1, which builds and deploys each year). The leg clicks Refresh before closing, so the handler and the binding both run. Its check 'its unload did not time out' answers AC#1.
3. If it pins: heap dump (dotnet-dump) of the Revit process after the timeout, gcroot from the module's LoaderAllocator to the cache; extend guidance or WpfTypeCachePins. If not: record the result, guidance unchanged (a plain Window may use handlers and bindings).
4. Standard verification; inline review; learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (TASK-312 wrap-up, under the owner's delegation): should-v1 in Bug Fixes. Option C is proven only for a window without handlers or bindings, and module authors will bind; if it pins, the guidance and TASK-312's check are incomplete.

Result 1 (2026-12-12, leg 312-1, Release, worktree on 84fa3f4 + Beta with a Click handler, a Loaded handler and a {Binding} to BetaInfoViewModel : INotifyPropertyChanged): it PINS on 2025, 2026 and 2027. The Click handler ran ('refreshed 2 time(s)' logged); the update was then staged for restart ('ALC for module beta-module did not unload within timeout'); TASK-312's WpfTypeCachePins named no class, so the holder is another cache. Next: a heap dump on 2026 after the timeout, gcroot from a BetaModule object.

Result 2 (heap dump, Revit 2026, taken by the leg right after the unload timed out; dotnet-dump collect --type Heap, 834 MB): no BetaModule object was left; Beta's ModuleLoadContext was in _state Unloading; gcroot on each LoaderAllocator: five had the usual 5 handle roots, Beta's had 228, every extra chain MS.Internal.Data.DataBindEngine -> AccessorTable -> Dictionary<AccessorTableKey, AccessorInfo> -> RuntimeType BetaModule.BetaInfoViewModel -> LoaderAllocator. No handler closure on any chain.
Result 3 (leg 312-1, all years): Beta with the Click and Loaded handlers kept and the binding removed (the value set in code) PASSES on 2025, 2026 and 2027, 11 checks each, 'Beta's Click handler ran' included.
Conclusion: module event handlers are fine; a binding whose source is a module type pins the module for the session (WPF ages AccessorTable entries only as new accessors are added). Guidance extended (template AGENTS.md, wpf.md, loader.md, CodeSimplification skill, ProductionReadiness row, root AGENTS.md); enforced in the samples and template by WpfAppearanceConventionTests.NoSampleModuleOrTemplateBindsInCode (seen failing on a binding). Follow-up TASK-327 (should-v1, m-19, ordinal 33321): clear the module's AccessorTable entries before unload, so bindings become safe.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Answered: module event handlers in a plain Window let the module unload; a WPF binding whose source is a module type does not. Beta's window was given a Click handler, a Loaded handler and a {Binding} to a module INotifyPropertyChanged view model; leg 312-1 (which now clicks Refresh by a posted Enter, never UI Automation) failed on 2025, 2026 and 2027 with an unload timeout, and TASK-312's check named nothing. A heap dump taken by the leg after the timeout traced Beta's LoaderAllocator to MS.Internal.Data.DataBindEngine's AccessorTable, keyed on the view model's type; no handler appeared on any chain. With the binding removed and the handlers kept, leg 312-1 passes on all three years. Guidance extended everywhere the plain-Window rule lives (template AGENTS.md, wpf.md, loader.md, root AGENTS.md, CodeSimplification skill, ProductionReadiness row); WpfAppearanceConventionTests.NoSampleModuleOrTemplateBindsInCode enforces it in the samples and template. Follow-up TASK-327 (should-v1): clear the module's AccessorTable entries before unload so bindings become safe. Standard verification on all three years (1804 each).
<!-- SECTION:FINAL_SUMMARY:END -->
