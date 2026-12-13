---
id: TASK-327
title: >-
  Clear WPF's binding-engine cache of a module's types before unload, so a
  module window may bind to its own types
status: Done
assignee:
  - '@claude'
created_date: '2026-12-12T16:45:34Z'
updated_date: '2026-12-12T23:35:53Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: medium
ordinal: 33321
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-325 (2026-12-12). A {Binding} whose source is a module-defined type pins the module's ALC for the session: heap dump on Revit 2026 after leg 312-1's unload timed out showed MS.Internal.Data.DataBindEngine (per UI thread, CurrentDataBindEngine) -> AccessorTable -> Dictionary<AccessorTableKey, AccessorInfo> -> RuntimeType (BetaModule.BetaInfoViewModel) -> LoaderAllocator as the only chain. WPF ages entries out only after ~10 later cleanups, each triggered by a new accessor, so it stays in a quiet session. TASK-325 forbids such bindings in the guidance (wpf.md, the template AGENTS.md). Fix: before Unload(), remove the AccessorTable entries whose type's assembly belongs to the module's ALC, by reflection on the UI thread, beside WpfAssemblyCacheScrubber.Release; log once if WPF's internals changed (as Field(..., consequence) does); a canary test (as the scrubber has) fails if the table's shape changes. Prove it: Beta's window regains a {Binding} to a module view model and leg 312-1 passes on 2025, 2026 and 2027; then relax the guidance. Also consider WpfTypeCachePins naming such types when a timeout still happens.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A module window bound to a module INotifyPropertyChanged type unloads in session (leg 312-1 with Beta bound again) on 2025, 2026 and 2027
- [x] #2 A canary test fails if WPF's AccessorTable shape changes, and a changed shape is logged once, never thrown
- [x] #3 The no-binding rule in wpf.md and the template AGENTS.md is lifted or narrowed to what still pins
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
Option (b), owner decision 2026-12-12; self-approved (standing delegation; usage floor ok, 15% left, floor 3.5%).
Task 1 (Complex, TDD; rules: loader.md, testing.md): WpfAssemblyCacheScrubber.Release also clears the calling thread's DataBindEngine _accessorTable and _valueConverterTable entries whose key names a module type (from branch fix/task-327-binding-cache-scrub, without its TypeDescriptor part). Tests (ModuleUnloadCollectionTests): a new HappyFixtureModule FixtureViewModel (INotifyPropertyChanged, string and int properties); canary: bound without Release pins the ALC; with Release it is collected (string and int, OneTime and OneWay), each seen failing first; a limit test: a binding through a module enum property still pins after Release (the guidance's remaining 'no').
Task 2 (Standard): Beta's Refreshed row binds to an INotifyPropertyChanged BetaInfoViewModel; smoke leg 312-1 passes on 2025, 2026, 2027.
Task 3 (Standard): narrow the guidance (wpf.md, loader.md, the template AGENTS.md, AGENTS.md, Radberi-CodeSimplification, the ProductionReadiness agent row): bind only to a module type that implements INotifyPropertyChanged, through properties of non-module types; no other module-type binding. Drop NoSampleModuleOrTemplateBindsInCode and its pattern tests; history entry.
Task 4: CI matrix (standard verification) plus the in-Revit suite; Pass 1 by Radberi-ProductionReadiness; learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Owner decision 2026-12-12: option (b). Ship the first two clean-ups (WPF's binding AccessorTable and its converter cache), which cover a view model that implements INotifyPropertyChanged with text and number properties; allow exactly that in the guidance and keep 'no binding' for anything else (objects that don't report changes, the module's own enums). Confirm with Beta's leg 312-1 on 2025, 2026 and 2027 before merging. The TypeDescriptor clean-up (step 3) is dropped; branch fix/task-327-binding-cache-scrub holds the work.

Pass 1 (Radberi-ProductionReadiness): no Critical; code and thread safety sound (the engine is [ThreadStatic], every unload caller runs on Revit's UI thread, removing table entries cannot break a live binding). Its 16-scenario experiment (a throwaway WPF exe against the branch's Core) found three more patterns that pin after the release even with INotifyPropertyChanged: a module object as Content, items without DisplayMemberPath, DataGrid AutoGenerateColumns; and showed DataContext inheritance, nested INPC paths, TwoWay, ItemsSource with DisplayMemberPath or explicit columns, and DateTimeOffset collect. Fixed: the guidance (wpf.md, loader.md, template AGENTS.md, the scrubber remarks) now says 'every object on the path implements INPC and the bound property's type is not the module's', lists those pins, and keeps windows on the UI thread; limit tests for a non-INPC source and for Content (with a shown-window baseline that collects); a NamesAny theory; each release part in its own try, logged at Warning; Beta logs what its bound Count row shows and leg 312-1 matches it; DateTimeOffset in Beta. AC#2's 'logged once' is once per unload, as for the scrubber's other WPF fields (Field logs each missing field when called). Out of scope, drafted: naming TypeDescriptor-held types when an unload times out.

Verification: headless 1865 (dev-default year), format clean; in-Revit 62/62 on 2025, 2026, 2027; smoke leg 312-1 PASS on 2025, 2026, 2027 (2026-12-12 23:30), with the new check that Beta's bound Count row shows 2 after the click. Pass 2 applied S1-S5 (query for the key scan, constants grouped, symmetric Beta rows, LoadBareFixture and UnloadAndTrack helpers); S6 and S7 declined (two occurrences; a file-wide style change). Learning capture: the rule change is in wpf.md and its history entry (no further rule). Drafts: DRAFT-002 -> TASK-335 (Mop-up, post-v1, low).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Option (b) of the owner's 2026-12-12 decision. Before a module unloads, WpfAssemblyCacheScrubber now also clears the UI thread's WPF binding-engine caches (DataBindEngine's accessor and value-converter tables) of the module's types, so a module window may bind to a module view model that implements INotifyPropertyChanged through properties whose types are not the module's, and still update or reload in session. Beta's info window binds its Refreshed and Count rows to such a view model, and smoke leg 312-1 (now checking the bound row's text) passes on 2025, 2026 and 2027. The guidance (wpf.md, loader.md, the module template's AGENTS.md, AGENTS.md, the simplification skill, the review agent) states exactly that boundary, with ItemsSource through DisplayMemberPath or explicit columns, and names what still pins through .NET's TypeDescriptor, which (b) leaves alone: a source without INotifyPropertyChanged, a module enum property, a module object as Content or as an item without DisplayMemberPath, a DataGrid's generated columns. Headless tests show each side: a canary (the pin without the release), the release (string and int, OneWay and OneTime), limit tests for the enum, a non-INPC source and Content (with a collecting baseline), the WPF field shape and NamesAny. Each WPF release part now runs on its own and logs a failure at Warning. The convention test forbidding any binding in the samples is gone. Follow-up: TASK-335 (name the held type when such an unload times out; post-v1).
<!-- SECTION:FINAL_SUMMARY:END -->
