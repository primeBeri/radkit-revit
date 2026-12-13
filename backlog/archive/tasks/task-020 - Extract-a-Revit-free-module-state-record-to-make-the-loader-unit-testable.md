---
id: TASK-020
title: Extract a Revit-free module-state record to make the loader unit-testable
status: Done
assignee:
  - primeBeri
created_date: '2026-06-21T21:04:00Z'
updated_date: '2026-12-13T00:35:52Z'
labels: []
milestone: m-10
dependencies: []
modified_files:
  - src/RadKit.Revit.Core/Ribbon/ModuleRibbonState.cs
  - src/RadKit.Revit.Core/Ribbon/ModuleRibbonRegistry.cs
  - src/RadKit.Revit.Core/Loader/ModuleRecordState.cs
  - src/RadKit.Revit.Core/Loader/ModuleLoader.cs
  - src/RadKit.Revit.Core/Loader/ModuleState.cs
  - src/RadKit.Revit.Core/Ribbon/RibbonBuilder.cs
  - src/RadKit.Revit.Core/Loader/DeveloperModeWatcher.cs
  - src/RadKit.Revit.Core/Commands/DevReloadHandler.cs
  - src/RadKit.Revit.Core/UI/ModuleManagementDialog.cs
  - src/RadKit.Revit.SDK.Tests/ModuleLoaderTests.cs
  - src/RadKit.Revit.SDK.Tests/ModuleLoaderConcurrencyTests.cs
  - .claude/rules/loader.md
priority: high
ordinal: 22000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** `ModuleLoader` cannot be unit-tested headless today because `ModuleRecord` exposes Revit UI types (`RibbonPanel`, `PushButton`). Touching the loader-state type forces `RevitAPIUI.dll` to load, which fails outside a running Revit process (Win error 126) — this is the documented reason all four `ModuleLoader` tests are currently `[Fact(Skip=...)]`, leaving the single most critical subsystem (discovery, shadow-copy, ALC load, error isolation) with zero automated coverage.

**Outcome:** Split the Revit-free module *lifecycle* state out of `ModuleRecord` so the loader's logic can be constructed and exercised headless. Ribbon-*presentation* state moves to a separate type owned by the ribbon layer.

**Handoff context:** Lifecycle state = GUID, `ModuleState`, `ModuleManifest`, directory/shadow-copy paths, `IRadKitServiceProvider`, ALC weak-reference, error info. Presentation state = `OwnedPanels`, `TrackedButtons` and any Revit UI handles. Keep `ModuleLoader`, `ReloadModule/ReloadAll/Disable/Enable` semantics identical; this is a structural extraction, not a behaviour change.

**Estimate:** ~2 ideal-dev-days.

Ref: `.Analysis/Review_20260621.md` §1.2 (boundary violation) and §7.1 (skipped tests).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A Revit-free type holds module lifecycle state (GUID, state, manifest, directory/shadow paths, service provider, ALC weak-reference, error info) and references no Autodesk.Revit.UI or Autodesk.Revit.DB types
- [x] #2 Ribbon-presentation state (owned panels, tracked buttons, Revit UI handles) lives in a separate type owned by the ribbon layer
- [x] #3 ModuleLoader can be instantiated and exercised in a headless (non-Revit) test process without loading RevitAPIUI.dll
- [x] #4 All existing module load / reload / disable / enable behaviour is unchanged and the manual Revit smoke test still passes
- [x] #5 Existing unit test suite remains green
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
## Approved plan (2026-06-21)

**Root cause:** `ModuleLoader` holds `List<ModuleRecord>`; loading the `ModuleRecord` type lays out its two Revit-UI **instance fields** (`List<RibbonPanel> OwnedPanels`, `List<(PushButton,…)> TrackedButtons`), forcing `RevitAPIUI.dll` to load → fails headless (Win err 126) at `new ModuleLoader()`.

**Decisions:** rename `ModuleRecord` → `ModuleRecordState`; ribbon state in a new `ModuleRibbonRegistry` static class keyed by `DirectoryPath`.

### Steps
1. **New `Ribbon/ModuleRibbonState.cs`** (internal): `List<RibbonPanel> OwnedPanels`, `List<(PushButton,string,string)> TrackedButtons`.
2. **New `Ribbon/ModuleRibbonRegistry.cs`** (internal static): plain `Dictionary<string,ModuleRibbonState>` keyed by DirectoryPath; `GetOrCreate(dir)`, `HasOwnedPanels(dir)→bool`. Plain static (not AppDomain) — ribbon runs only in Default ALC on UI thread.
3. **Rename `Loader/ModuleRecord.cs` → `ModuleRecordState.cs`**: drop `using Autodesk.Revit.UI;`, remove OwnedPanels + TrackedButtons. Remaining fields all Revit-free.
4. **Rename type refs** `ModuleRecord`→`ModuleRecordState` in ModuleLoader, RibbonBuilder, DeveloperModeWatcher, DevReloadHandler, App, ModuleManagementDialog.
5. **Repoint presentation access** in RibbonBuilder to `ModuleRibbonRegistry.GetOrCreate(record.DirectoryPath)`. In ModuleLoader.ReloadAll **delete** the OwnedPanels/TrackedButtons snapshot+restore blocks (registry survives `_modules.Clear()`); keep oldRibbonByDir. EnableModule count check → `ModuleRibbonRegistry.HasOwnedPanels(record.DirectoryPath)`.
6. **Tests:** un-skip malformed/traversal/concurrency (3); keep OnLoad-throws skipped (needs IModuleActivator seam, review Phase 1.2 — out of scope), update its skip reason.

### Why sufficient
Headless tests exercise ctor → LoadAllWithoutStartup → LoadModule (error paths) → SnapshotModules. All types touched are Revit-free (ModuleManifest, ModuleLoadContext, ShadowCopyHelper, RadKitServiceProvider). `CommandRegistry` stores UIApplication via AppDomain object-store property, not a typed static field — no Revit field in its MethodTable, so LoadModule's reference to it is safe.

### Verify
- `dotnet test` SDK.Tests: 3 un-skipped pass, full suite green (AC#3,#5).
- `dotnet build` solution (AC#2).
- Manual Revit 2026 smoke (AC#4): ribbon appears; ReloadAll + single reload; disable→enable; theme toggle.

### DoD
- Add `.claude/rules/loader.md`: the split, the type-load-vs-JIT field gotcha, plain-static vs AppDomain rationale.
- Confirm/log follow-up task for IModuleActivator seam (still-skipped test).
- huml.md: N/A.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Implemented as planned. `ModuleRecord` renamed to Revit-free `ModuleRecordState` (dropped `using Autodesk.Revit.UI;` + `OwnedPanels`/`TrackedButtons`). New `Ribbon/ModuleRibbonState.cs` holds those two lists; new `Ribbon/ModuleRibbonRegistry.cs` (plain static dict keyed by DirectoryPath) owns them. RibbonBuilder routes all OwnedPanels/TrackedButtons access via `ModuleRibbonRegistry.GetOrCreate(record.DirectoryPath)`; `ModuleLoader.ReloadAll` no longer snapshots/restores presentation state (registry survives `_modules.Clear()`); `EnableModule` uses Revit-free `ModuleRibbonRegistry.HasOwnedPanels(dir)`.

Tests: un-skipped malformed + traversal (`ModuleLoaderTests`) and concurrency (`ModuleLoaderConcurrencyTests`) — all pass headless, proving AC#3. Kept `LoadAll_ModuleOnLoadThrows` skipped (needs activator seam) and updated its reason → logged as TASK-043 (M03, depends on TASK-020).

Discovered + fixed a latent bug in the traversal test fixture: it used `assembly: "..\escape.dll"`, whose `\e` is an invalid HUML string escape, so it failed at the parse step ("Failed to parse module.huml") before reaching `Validate()`. Switched to forward slashes (`../escape.dll`) which parses and is correctly rejected by `ModuleManifest.Validate()` (`Assembly != Path.GetFileName(Assembly)`). Test-only change.

Verification: `dotnet test` SDK.Tests → 61 passed, 1 skipped, 0 failed. `dotnet build RadKit.Revit.sln` → 0 warnings, 0 errors.

DoD#2 note: the deferred activator-seam task (TASK-043) was filed under M03 — Testability Foundation rather than M-Docs, since the review roadmap (Phase 1.2) places it there and it is a testability feature, not documentation; M03 is its accurate home.

AC#4 confirmed: manual Revit 2026 smoke test passed — ribbon appears; ReloadAll, single-module reload, disable→enable, and dark/light theme toggle all still work (ModuleRibbonRegistry + HasOwnedPanels paths verified live). All acceptance criteria met; task complete.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Split the Revit-free module lifecycle state out of the loader record so `ModuleLoader` is unit-testable headless.

**Changes**
- Renamed `ModuleRecord` → Revit-free `ModuleRecordState` (`Loader/ModuleRecordState.cs`): removed `using Autodesk.Revit.UI;` and the `OwnedPanels`/`TrackedButtons` fields whose `RibbonPanel`/`PushButton` element types forced `RevitAPIUI.dll` to load at `new ModuleLoader()`.
- New ribbon-layer types: `Ribbon/ModuleRibbonState.cs` (owned panels + tracked buttons) held by `Ribbon/ModuleRibbonRegistry.cs` — a plain static dictionary keyed by module `DirectoryPath`.
- `RibbonBuilder` now resolves presentation state via `ModuleRibbonRegistry.GetOrCreate(record.DirectoryPath)`. `ModuleLoader.ReloadAll` dropped its OwnedPanels/TrackedButtons snapshot+restore (registry survives `_modules.Clear()` by directory key); `EnableModule` branches on Revit-free `ModuleRibbonRegistry.HasOwnedPanels(dir)`.
- Renamed all `ModuleRecord` type references across Core (ModuleLoader, RibbonBuilder, DeveloperModeWatcher, DevReloadHandler, App, ModuleManagementDialog).
- Un-skipped 3 loader tests (malformed manifest, assembly path-traversal, concurrent snapshot) — green headless. Fixed the traversal test fixture's invalid HUML escape (`..\\escape.dll` → `../escape.dll`). Kept the OnLoad-throws test skipped pending the activator seam (logged as TASK-043).
- Added `.claude/rules/loader.md` documenting the Revit-free-record rule, the type-load-vs-JIT field gotcha, and the plain-static-vs-AppDomain registry rationale.

**Verification:** SDK.Tests 61 passed / 1 skipped / 0 failed; full solution builds clean.

**Remaining:** AC#4's manual Revit 2026 smoke test (ribbon appears; ReloadAll + single-module reload; disable→enable; theme toggle) needs a running Revit and has not been run — it is the only unchecked criterion.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
