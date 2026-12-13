---
id: TASK-022
title: Un-skip and rewrite the ModuleLoader tests as headless unit tests
status: Done
assignee: []
created_date: '2026-06-21 21:05'
updated_date: '2026-06-22 09:32'
labels: []
milestone: m-10
dependencies:
  - TASK-020
  - TASK-021
modified_files:
  - src/RadKit.Revit.SDK.Tests/ModuleLoaderTests.cs
  - .claude/rules/loader.md
priority: high
ordinal: 24000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** The four `ModuleLoader` tests (malformed manifest → Error, `OnLoad` throws → Error, assembly path-traversal → Error, concurrent `SnapshotModules`) are the only coverage of the most critical subsystem and are currently `[Fact(Skip=...)]`, so they never run.

**Outcome:** Using the Revit-free module-state type and the activator seams, rewrite these tests to run headless and remove the `Skip`.

**Handoff context:** Depends on the Revit-free state extraction and the activator seams being in place. The `OnLoad`-throws case should use a fake module supplied through `IModuleActivator` rather than a compiled DLL.

**Estimate:** ~1 ideal-dev-day.

Ref: `.Analysis/Review_20260621.md` §7.1.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The malformed-manifest test runs headless and asserts the module ends in Error state with the parse failure captured
- [x] #2 The OnLoad-throws test runs headless (fake module via the activator seam) and asserts Error state
- [x] #3 The assembly path-traversal manifest test runs headless and asserts the escape is rejected to Error state
- [x] #4 The concurrent SnapshotModules test runs headless without throwing
- [x] #5 No ModuleLoader test remains marked Skip and the suite is green in the headless runner
- [x] #6 DispatchRevitStartup error isolation runs headless: a startup-throwing module ends Error while a sibling healthy module stays Active
- [x] #7 FindRecord returns the Active record for a known GUID and null for an unknown GUID or an Errored module
- [x] #8 LoadedCount and FailedCount reflect a mixed scan (1 healthy Active + 1 OnLoad-throwing Error)
- [x] #9 A nonexistent modules directory yields zero records without throwing
- [x] #10 Calling LoadAllWithoutStartup twice resets the module list (no record accumulation)
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
The four originally-named tests were already converted to headless and un-skipped under TASK-020/021 (malformed manifest, OnLoad-throws via IModuleActivator, assembly path-traversal, concurrent SnapshotModules) — all green. AC #1–#5 are therefore already satisfied. This task is being extended to broaden ModuleLoader headless coverage beyond the original four.

Headless-safe surface: LoadAllWithoutStartup -> LoadModule -> DispatchRevitStartup -> FindRecord/SnapshotModules/LoadedCount/FailedCount (Revit-free types + in-memory module via IModuleActivator). Off-limits headless (JIT-load RevitAPIUI via ribbon calls): DisableModule, EnableModule, ReloadModule, ReloadAll — remain manual-in-Revit.

ModuleManifest.Validate() is already exhaustively unit-tested in ModuleManifestValidationTests.cs — do NOT duplicate validation-message assertions at the loader level.

New tests (ModuleLoaderTests.cs):
1. DispatchRevitStartup_ModuleThrows_IsolatesToErrorState — startup-throwing module -> Error, sibling stays Active (covers DispatchRevitStartup + SetError, currently uncovered).
2. FindRecord_ReturnsActiveModule_NullForUnknownOrErrored — documents the '&& State==Active' filter.
3. LoadedCount_AndFailedCount_ReflectMixedScan — 1 healthy + 1 OnLoad-thrower -> 1/1.
4. LoadAll_NonexistentDirectory_NoModulesNoThrow — !Directory.Exists branch.
5. LoadAll_CalledTwice_ResetsModuleList — _modules.Clear() re-scan invariant.

Refactors: generalise FakeModuleActivator to pick the fake per manifest id (add StartupThrowingModule); extract the CommandRegistry-unregister + ALC-Unload cleanup into one helper.

Deferred (DoD #2): disabled-on-scan path not headless-testable — DisabledModulesStore reads global %APPDATA% file with no seam. Logged as M-Docs follow-up.

DoD #1: add 'Headless-testable loader surface' note to .claude/rules/loader.md. DoD #3: no HUML change.
<!-- SECTION:PLAN:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The four originally-named ModuleLoader tests were already headless and un-skipped (delivered under TASK-020/021): malformed manifest → Error, OnLoad-throws via IModuleActivator → Error, assembly path-traversal → Error, concurrent SnapshotModules → no throw. AC #1–#5 confirmed green.

Coverage was then expanded with five new headless tests in ModuleLoaderTests.cs:
- DispatchRevitStartup_ModuleThrows_IsolatesToErrorState (AC #6) — first coverage of DispatchRevitStartup + SetError; startup-thrower → Error, sibling stays Active.
- FindRecord_ReturnsActiveModule_NullForUnknownOrErrored (AC #7) — documents the State==Active filter.
- LoadedCount_AndFailedCount_ReflectMixedScan (AC #8).
- LoadAll_NonexistentDirectory_NoModulesNoThrow (AC #9) — !Directory.Exists branch.
- LoadAll_CalledTwice_ResetsModuleList (AC #10) — _modules.Clear() re-scan invariant.

Supporting refactors: FakeModuleActivator now takes a Func<string,IRadKitModule> factory (picks the fake per manifest id); added StartupThrowingModule; extracted a CleanUp(loader, tempRoot) helper for the CommandRegistry-unregister + ALC-Unload + temp-dir cleanup used by every Active-producing test. No production code changed — tests only.

Results: ModuleLoader tests 9/9 green; full suite 67 passed, 0 skipped.

DoD #1: added a "Headless-testable loader surface" section to .claude/rules/loader.md (safe vs off-limits methods, the JIT subtlety, test-double cleanup, and the no-duplicate-Validate-messages rule). DoD #2: deferred the un-testable disabled-on-scan path (DisabledModulesStore has no injection seam) as TASK-043 on the M-Docs milestone. DoD #3: no HUML schema or Huml.Net usage change — N/A.

Modified: src/RadKit.Revit.SDK.Tests/ModuleLoaderTests.cs, .claude/rules/loader.md.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
