---
id: TASK-026
title: Cover the module loader end-to-end with integration tests
status: Done
assignee:
  - primeBeri
created_date: '2026-06-21T21:06:00Z'
updated_date: '2026-12-13T00:35:54Z'
labels: []
milestone: m-11
dependencies:
  - TASK-025
modified_files:
  - src/RadKit.Revit.Core/RadKit.Revit.Core.csproj
  - >-
    src/RadKit.Revit.SDK.IntegrationTests/RadKit.Revit.SDK.IntegrationTests.csproj
  - src/RadKit.Revit.SDK.IntegrationTests/LoaderIntegrationTests.cs
  - >-
    src/RadKit.Revit.SDK.IntegrationTests/Fixtures/HappyFixtureModule/HappyFixtureModule.csproj
  - >-
    src/RadKit.Revit.SDK.IntegrationTests/Fixtures/HappyFixtureModule/HappyEntry.cs
  - >-
    src/RadKit.Revit.SDK.IntegrationTests/Fixtures/HappyFixtureModule/module.huml
  - >-
    src/RadKit.Revit.SDK.IntegrationTests/Fixtures/ThrowingFixtureModule/ThrowingFixtureModule.csproj
  - >-
    src/RadKit.Revit.SDK.IntegrationTests/Fixtures/ThrowingFixtureModule/ThrowingEntry.cs
  - >-
    src/RadKit.Revit.SDK.IntegrationTests/Fixtures/ThrowingFixtureModule/module.huml
  - tools/run-integration-tests.ps1
  - docs/conventions/integration-testing.md
  - .claude/rules/testing.md
  - RadKit.Revit.sln
priority: high
ordinal: 28000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** Discovery, shadow-copy, ALC load, `OnLoad`/`OnRevitStartup` dispatch and hot-reload are the framework's core and have no automated coverage. The M03 seam/state work makes the *logic* unit-testable, but the real ALC + ribbon path needs an in-Revit test — these are complementary layers, not duplicates.

**Outcome:** Integration tests that load a real sample module and assert its full lifecycle, including hot-reload and error isolation.

**Handoff context:** Depends on the ricaun.RevitTest harness being in place. Use a real compiled sample module fixture.

**Estimate:** ~2 ideal-dev-days.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Loading a real sample module from a directory reaches Active state with its manifest parsed
- [x] #2 A shadow copy is created and the module assembly loads into a collectible ALC
- [x] #3 Hot-reload (unload + reload) succeeds and the ALC is collected with no leak
- [x] #4 A module whose OnLoad/OnRevitStartup throws lands in Error state without taking down the host
- [x] #5 Disable then enable round-trips the module correctly
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
## Approach

Drive the **real** `ModuleLoader` (real shadow-copy + collectible ALC + ribbon path) inside the live Revit harness from TASK-025, against **dedicated compiled fixture modules** in a temp directory. This complements the M03 headless unit tests (which fake the ALC via `IModuleActivator`) — here nothing is faked.

### Prerequisites / wiring
1. **Expose Core internals to the integration project.** `ModuleLoader`, `ReloadModule`/`DisableModule`/`EnableModule`, `ModuleRecordState` are `internal`. Add `[InternalsVisibleTo("RadKit.Revit.SDK.IntegrationTests")]` to Core (it already grants it to `RadKit.Revit.SDK.Tests`).
2. **Integration project gains a `ProjectReference` to `RadKit.Revit.Core`** (currently it references only RevitAPI/RevitAPIUI). Needed to call the loader.

### Fixture modules (real compiled DLLs + module.huml, unique GUIDs)
Create small fixture module projects under `src/RadKit.Revit.SDK.IntegrationTests/Fixtures/`:
- **HappyFixtureModule** — `OnLoad`/`OnRevitStartup` succeed; one ribbon button (exercises the real ribbon path on reload); subscribes/unsubscribes an event symmetrically so the ALC is leak-free.
- **ThrowingFixtureModule** — throws in `OnLoad` (and a variant/flag for `OnRevitStartup`) for error-isolation.
Each emits a deployable dir (`module.huml` + DLL). MSBuild copies the built fixture dirs to the test output; at test time a helper assembles a **temp modules directory** from them. **Unique GUIDs** so they never collide with the user's installed modules or the production add-in loaded in the same Revit (see Risks).

### Tests (one fixture-driven flow per AC)
A `LoaderIntegrationTests` class; `[OneTimeSetUp]` captures `UIApplication`; each test news up its **own** `ModuleLoader`, points it at a fresh temp dir, and asserts on `SnapshotModules()` state. Hard `try/finally` cleanup (`CommandRegistry.UnregisterModule` + `LoadContext.Unload()`, delete temp + shadow copies, restore disabled-modules file) — the loader.md leak/registry-cleanup rule.
- **AC #1** load HappyFixture from a dir → state `Active`, `Manifest` parsed (id/guid/version).
- **AC #2** assert `record.ShadowCopyPath` exists under the shadow-copy root and the assembly loaded into a collectible ALC (`record.LoadContext`).
- **AC #3** `ReloadModule(guid)` → back to `Active`; assert the prior ALC was collected (capture a `WeakReference` to the old `LoadContext` before reload, force GC, assert not alive) — proves no leak.
- **AC #4** load ThrowingFixture alongside HappyFixture → throwing one ends `Error` (with `ErrorMessage`/`Error`), happy one still reaches `Active` (host not taken down).
- **AC #5** `DisableModule(guid)` → `Disabled` + GUID persisted in DisabledModulesStore; `EnableModule(guid)` → `Active` again; restore the store file in `finally`.

### Docs / rules (in this task, not deferred)
- Extend `docs/conventions/integration-testing.md` with a "loader integration tests + fixtures" section.
- Capture gotchas in `.claude/rules/loader.md` / `testing.md`: InternalsVisibleTo for the integration project; the production-add-in-also-loaded type-identity/CommandRegistry concern + unique-GUID mitigation; in-Revit ALC-collection assertion technique; DisabledModulesStore global-state handling.

### Verification
`pwsh tools/run-integration-tests.ps1` → all loader tests green in viewer Revit; headless unit suite unaffected.

## Key risks (resolve in execution)
1. **Two Core.dll copies in the test Revit.** The production RAD·kit add-in loads in the harness's Revit *and* the test references Core. `CommandRegistry` is AppDomain-backed (process-global string keys) → potential cross-talk between the add-in's loader state and the test's. Mitigation: unique fixture GUIDs + always clean registry entries in `finally`; if needed, assert isolation by GUID. Pin this down first.
2. **In-Revit ALC GC assertion (AC #3)** can be flaky (Revit/JIT references). Use the loader's own `WeakReference` + `GC.Collect`/`WaitForPendingFinalizers` pattern; if Revit pins it, fall back to asserting `ReloadModule` reaches `Active` (the loader marks `Error` if the ALC didn't unload, so green ⇒ collected).
3. **DisabledModulesStore writes real `%APPDATA%`** (no seam until TASK-043). Unique GUIDs make leftover entries harmless; restore the file in `finally`.
4. **Ribbon side effects** (panels can't be removed) — acceptable in the throwaway viewer instance; keep fixture ribbons minimal (deeper ribbon assertions are TASK-027).

## Fixture-build plumbing is the main unknown
Getting the fixture module DLLs + module.huml reliably built and laid out as loadable module dirs in the test output is the fiddliest part; budget most of the ~2-day estimate there.

## Decisions (user, 2026-06-22)
- **Fixtures:** dedicated minimal Happy + Throwing fixture modules under `Fixtures/` with unique GUIDs (not reusing Alpha/Beta) — clean throwing case, leak-free reload, isolated from the production add-in loaded in the same Revit.
- **Status:** plan approved as the plan-of-record; implementation NOT yet started (left In Progress for review). Resume by building fixtures → wiring (InternalsVisibleTo + Core ProjectReference) → tests → docs/rules → verify in viewer Revit.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Implementation built and compiling. Added: InternalsVisibleTo(IntegrationTests) to Core; Core ProjectReference + 2 fixture ProjectReferences (ReferenceOutputAssembly=false) + StageFixtureModules target + Fixtures/** glob-exclude in the integration csproj; HappyFixtureModule (loads clean, leak-free event subscribe/unsubscribe) and ThrowingFixtureModule (OnLoad throws, Revit-free) under Fixtures/; LoaderIntegrationTests with one flow per AC (#1 Active+manifest, #2 shadow copy+collectible ALC, #3 reload+old-ALC-collected via WeakReference, #4 throwing→Error while happy stays Active, #5 disable→enable round-trip) + finally cleanup (UnregisterModule + Unload + temp delete + disabled-store scrub). Fixtures added to sln. Build 0 errors; all 7 tests discovered; fixtures staged to bin/Fixtures/<name>/. Hit + fixed CS0579 duplicate-assembly-attributes (nested fixture projects swept into parent glob — excluded Fixtures/**). In-Revit run pending (watching for the two-Core type-identity risk).

GREEN: all 7 integration tests pass in viewer Revit (5 loader + 2 smoke, ~50s); headless unit suite unaffected (75/75). AC#3 fix: weak-ref + reload in a NoInlining helper (no strong test-side root) PLUS a test-side GC.Collect/WaitForPendingFinalizers loop (the loader's bounded 10-iter pass isn't always enough; GC on the Revit UI thread is safe — the loader does it too). Two-Core risk did NOT occur: runtime binds the test to the already-loaded production add-in Core (same identity), so single ModuleLoader/CommandRegistry.

Environment blocker found: Revit 2025+ blocks startup on the unsigned-add-in 'publisher could not be verified' dialog — an unattended run hangs to the 10-min ricaun timeout (ALL tests report 'Timeout' = session-wide block, not assertion failure). Attempted auto-trust via CodeSigning\<ClientId>=1 registry writes — confirmed by the user it does NOT suppress the prompt; removed that script. Interim: click 'Always Load' once per run. Proper fix is Authenticode-signing Core (user-raised) — candidate M-Docs follow-up (DoD #2, pending user go-ahead). DoD #3 N/A: fixture module.huml files use existing manifest schema, no new fields/Huml.Net patterns.

DoD #2 satisfied: code-signing follow-up logged as TASK-046 (M-Docs). Marking Done.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## TASK-026 — Module loader end-to-end integration tests (M04)

`LoaderIntegrationTests` drives the **real** `ModuleLoader` inside a live viewer Revit — real shadow-copy, real collectible ALC, real hot-reload and disable/enable — the complement to M03's headless tests, which fake the ALC. **7/7 green** (5 loader + 2 carried-over smoke); headless unit suite unaffected (**75/75**).

### Coverage (one fixture-driven flow per AC)
- **#1** load a real module → `Active`, manifest parsed.
- **#2** shadow copy created under `%TEMP%\RadKit\ShadowCopy\` + module loaded into a collectible ALC.
- **#3** `ReloadModule` → re-`Active` with a fresh ALC, and the **old ALC is GC-collected** (no leak).
- **#4** a fixture whose `OnLoad` throws → `Error`, while the sibling module stays `Active` (host survives).
- **#5** `DisableModule` → `Disabled` (+persisted) → `EnableModule` → `Active`.

### How it's built
- `[InternalsVisibleTo("RadKit.Revit.SDK.IntegrationTests")]` on Core + a Core `ProjectReference`.
- Two real compiled fixture modules (`HappyFixtureModule`, `ThrowingFixtureModule`) under `Fixtures/` with unique GUIDs, built `ReferenceOutputAssembly=false` and staged into the test output by an MSBuild target; a runtime helper assembles them into a temp modules dir. `Fixtures/**` excluded from the parent glob (CS0579).
- Every test cleans the shared `CommandRegistry` + unloads ALCs (and scrubs the `DisabledModulesStore`) in `finally`.

### Notable findings (captured in `.claude/rules/testing.md`)
- **Two `Core.dll` copies resolve to one** — runtime binds to the already-loaded production add-in Core (same identity); the feared type-identity/cross-talk did not occur.
- **AC #3 ALC-collection** needs (a) no strong test-side root to the old ALC (weak-ref + reload in a `NoInlining` helper) and (b) a test-driven GC loop; `State==Active` alone does **not** prove collection (`LoadModule` overwrites the `Error` `UnloadModule` would set).
- **Unsigned-add-in prompt** blocks unattended runs (all-`Timeout` = session-wide block). Registry `CodeSigning` trust does **not** suppress it; interim is a one-time "Always Load" click, proper fix is signing the Core DLL.

### Follow-ups
- Authenticode-signing `RadKit.Revit.Core.dll` to remove the manual click (proposed M-Docs task).
- `DisabledModulesStore` path/store seam (already tracked as TASK-043).
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
