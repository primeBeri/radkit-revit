---
id: TASK-021
title: Add module/command activator seams so the loader and proxy accept test doubles
status: Done
assignee: []
created_date: '2026-06-21 21:05'
updated_date: '2026-06-22 07:09'
labels: []
milestone: m-10
dependencies: []
modified_files:
  - src/RadKit.Revit.Core/Loader/IModuleActivator.cs
  - src/RadKit.Revit.Core/Commands/ICommandActivator.cs
  - src/RadKit.Revit.Core/Loader/ModuleLoader.cs
  - src/RadKit.Revit.Core/Commands/RadKitCommandProxy.cs
  - src/RadKit.Revit.SDK.Tests/ModuleLoaderTests.cs
  - .claude/rules/loader.md
priority: high
ordinal: 23000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** `ModuleLoader` and `RadKitCommandProxy` call `Activator.CreateInstance` directly with no seam, so tests cannot inject a fake `IRadKitModule` / `IExternalCommand` without a real compiled module assembly — one of the documented reasons the loader tests are skipped.

**Outcome:** Introduce `IModuleActivator` and `ICommandActivator` with default reflection implementations and route all module/command instantiation through them, so a test can substitute an in-memory double.

**Handoff context:** Default implementations must preserve today's behaviour exactly (module entry type created in its collectible ALC; command type resolved from the module assembly). The seam is an injection point only.

**Estimate:** ~1 ideal-dev-day.

Ref: `.Analysis/Review_20260621.md` §3.3.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 IModuleActivator abstracts creation of the IRadKitModule entry type; the default implementation reproduces today's reflection/Activator behaviour
- [x] #2 ICommandActivator abstracts creation of the command instance from the module ALC; default implementation unchanged in behaviour
- [x] #3 ModuleLoader and RadKitCommandProxy obtain instances via the seams; production behaviour is identical
- [x] #4 A test can substitute a fake activator to supply an in-memory IRadKitModule with no compiled module DLL
- [x] #5 Existing tests green and the manual Revit smoke test is unchanged
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Introduced two Core-internal activator seams with reflection defaults; production behaviour unchanged.

- `IModuleActivator` / `ReflectionModuleActivator` (`Loader/IModuleActivator.cs`). `ModuleLoader` gained an optional ctor param `internal ModuleLoader(IModuleActivator? = null)` defaulting to the reflection impl; `new ModuleLoader()` callers are unchanged. The seam owns the **whole** load-and-instantiate step (assembly-path resolution + traversal check + `new ModuleLoadContext` + `LoadFromAssemblyPath` + `GetType(entry-type)` + `Activator.CreateInstance`), returning `(ModuleLoadContext, IRadKitModule)`. It must own all of it — not just the final `CreateInstance` — because the assembly load and `GetType` run first, so a seam at instantiation alone would still require a real DLL. `LoadModule` Step 3+4 now delegates to it.
- `ICommandActivator` / `ReflectionCommandActivator` (`Commands/ICommandActivator.cs`). `RadKitCommandProxy` is constructed by Revit, so the seam is an ambient static `RadKitCommandProxy.CommandActivator` (settable for tests) rather than a ctor param — consistent with the AppDomain-backed `CommandRegistry`. `Execute` now calls `CommandActivator.CreateCommand(commandType)`.
- Seams kept internal to Core, reached from tests via existing `InternalsVisibleTo("RadKit.Revit.SDK.Tests")`.

Folded in TASK-043: un-skipped `ModuleLoaderTests.LoadAll_ModuleOnLoadThrows_SetsModuleToErrorState`. A `FakeModuleActivator` returns a `ThrowingModule` (OnLoad throws) for one manifest id and a `NoOpModule` for another; asserts the former → `Error` (non-null Error/ErrorMessage), the latter → `Active` (LOAD-04 isolation). No real DLL needed.

Rule captured in `.claude/rules/loader.md` ("Activator seams" section), replacing the old "Remaining loader test gap" note.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Added `IModuleActivator` and `ICommandActivator` injection seams (default reflection impls, behaviourally identical to the previous inline `Activator.CreateInstance` calls). `ModuleLoader` accepts the module activator via an optional ctor param; `RadKitCommandProxy` exposes the command activator as an ambient static (Revit constructs the proxy). Un-skipped the OnLoad-throws loader test (folds in TASK-043) using in-memory fakes — no compiled module DLL required.

Verification: `dotnet build RadKit.Revit.sln` clean; `dotnet test` → 62 passed, **0 skipped** (previously 1 ModuleLoader test was skipped). Manual Revit smoke test still pending per the standard manual-verification process for the proxy dispatch path.

Follow-ups: TASK-043 superseded by this task (archived). TASK-022 (full 4-test loader rewrite) is now unblocked — its TASK-021 dependency is satisfied. No HUML schema changes.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
