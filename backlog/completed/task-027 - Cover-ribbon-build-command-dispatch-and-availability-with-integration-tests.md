---
id: TASK-027
title: Cover ribbon build, command dispatch and availability with integration tests
status: Done
assignee:
  - primeBeri
created_date: '2026-06-21T21:06:00Z'
updated_date: '2026-12-13T00:35:55Z'
labels: []
milestone: m-11
dependencies:
  - TASK-025
modified_files:
  - src/RadKit.Revit.Core/Commands/RadKitCommandProxy.cs
  - src/RadKit.Revit.SDK.IntegrationTests/RibbonIntegrationTests.cs
  - src/RadKit.Revit.SDK.IntegrationTests/IntegrationTestSupport.cs
  - src/RadKit.Revit.SDK.IntegrationTests/LoaderIntegrationTests.cs
  - >-
    src/RadKit.Revit.SDK.IntegrationTests/RadKit.Revit.SDK.IntegrationTests.csproj
  - >-
    src/RadKit.Revit.SDK.IntegrationTests/Fixtures/RibbonFixtureModule/RibbonFixtureModule.csproj
  - >-
    src/RadKit.Revit.SDK.IntegrationTests/Fixtures/RibbonFixtureModule/RibbonEntry.cs
  - >-
    src/RadKit.Revit.SDK.IntegrationTests/Fixtures/RibbonFixtureModule/PingCommand.cs
  - >-
    src/RadKit.Revit.SDK.IntegrationTests/Fixtures/RibbonFixtureModule/module.huml
  - src/RadKit.Revit.SDK.IntegrationTests/Fixtures/sample.rvt
  - docs/conventions/integration-testing.md
  - .claude/rules/testing.md
  - .claude/rules/commands.md
  - RadKit.Revit.sln
priority: medium
ordinal: 29000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** `RibbonBuilder`, `RadKitCommandProxy`, `ProxyTypePool` and the availability presets touch `RevitAPIUI` and are only verified manually today.

**Outcome:** Integration tests that assert ribbon construction, proxy dispatch to the correct module command, and availability gating.

**Handoff context:** Depends on the ricaun.RevitTest harness. Covers the cross-ALC dispatch path (proxy slot → CommandRegistry → module ALC → command instance) end-to-end in a live Revit.

**Estimate:** ~1.5 ideal-dev-days.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Building a module ribbon creates the declared tabs, panels and buttons
- [x] #2 Invoking a proxy dispatches to the correct module IExternalCommand and returns its Result
- [x] #3 A command declaring an availability preset is enabled/disabled according to the preset
- [x] #4 A button keeps its assigned proxy slot stably across a hot-reload
- [x] #5 The tests run in Revit Viewer mode
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
## Approach (approved 2026-06-23)

Extend the in-Revit harness (TASK-025/026) to cover ribbon build, cross-ALC proxy dispatch, availability gating, and proxy-slot stability, in viewer Revit. Full plan: `C:\Users\<user>\.claude\plans\plan-task-27-please-tender-ritchie.md`.

### Constraints that shape the design
- Real `RadKitCommandProxy.Execute` can't be invoked (derefs the unconstructable `ExternalCommandData`, `RadKitCommandProxy.cs:50/67/68`). **Decision: extract a resolution seam.**
- New tabs can't be created post-startup; only `BuildModuleRibbon(record, UIApplication)` is available, which needs an **existing** tab → fixtures target the production Core **"RAD·kit"** tab (`App.cs:199`).
- Revit's button-name registry is append-only → build each fixture ribbon exactly once.
- `CommandAvailabilityProxy.IsCommandAvailable(UIApplication, …)` is directly callable.

### Production change (minimal, behaviour-preserving)
Extract `RadKitCommandProxy.TryResolveCommand(string proxyKey, UIApplication app, out IExternalCommand? command, out string? error)` from `Execute`'s resolve→load-type→instantiate→initialize block; `Execute` keeps its shell and calls it with `commandData.Application`. Pure extract.

### Test infra
New `RibbonIntegrationTests`; extract the TASK-026 helpers (`BuildModulesDir`/`CleanUp`/`MakeConfig`) into a shared `IntegrationTestSupport`. InternalsVisibleTo already exposes the needed internals.

### Fixtures
- `Fixtures/RibbonFixtureModule` (unique GUID): ribbon under tab "RAD·kit", one uniquely-named panel + push button (command + availability preset); `PingCommand : IExternalCommand` that ignores command-data, sets `static Ran`, returns a sentinel `Result`. Staged like TASK-026 fixtures.
- `Fixtures/sample.rvt` (binary) for the document-dependent availability presets — see Open items.

### Tests (one flow per AC, finally-cleanup)
1. AC#1 + AC#4 combined (ribbon built once): `BuildModuleRibbon` → assert panel/buttons via `GetRibbonPanels("RAD·kit")`/`GetItems()` + `ModuleRibbonRegistry.OwnedPanels`; capture `ProxyTypePool.AssignCommandSlot`, `ReloadModule`, assert same slot + button still Visible.
2. AC#2: load fixture, `CommandRegistry.RegisterProxy(key,…)` (no ribbon build), `TryResolveCommand` → assert PingCommand type; `Execute(null,…)` → sentinel Result + `Ran`.
3. AC#3: register preset on a `RadKitAvail_*` slot, call `IsCommandAvailable`. No-doc: Always/NoDocument/DocumentOpen. Open `sample.rvt` read-only → DocumentOpen/NoDocument/ActiveView; select element → Selection; close in finally.
4. AC#5: inherent (viewer suite).

### Docs/rules
Extend `docs/conventions/integration-testing.md`; capture seam + ExternalCommandData + tab/append-only gotchas in `.claude/rules/testing.md` (+ `commands.md`).

### Open items
- `sample.rvt` can't be generated headlessly — will try `NewProjectDocument` in viewer first; if blocked, user must supply a small `sample.rvt`.
- Proxy seam = pure extract; verify headless 75/75 + manual ribbon click.
- Verify `OpenAndActivateDocument`/`ActiveGraphicalView` in viewer mode.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
GREEN: all 10 integration tests pass in viewer Revit (loader 5 + smoke 2 + ribbon/dispatch/availability 3); headless unit suite unaffected (75/75). Production change: extracted RadKitCommandProxy.ResolveAndInitialize (pure refactor) so dispatch resolution is testable without ExternalCommandData.

Findings/decisions during the run:
- AC#1+#4 combined (Revit button-name registry is append-only — build the fixture ribbon once); fixture panel targets the existing 'RAD·kit' tab (no post-startup tab creation).
- AC#2 via the seam + null command-data + sentinel Result.Cancelled.
- AC#3: NewProjectDocument yields only a BACKGROUND doc (never ActiveUIDocument) and viewer blocks save — so the doc-presets open a committed Fixtures/sample.rvt read-only. The active document CANNOT be closed from the API ('active document may not be closed'), so no-doc presets are asserted first, then the model opens and stays open. The sample.rvt had 6 missing links → modal 'unresolved references' dialog hung the run (10-min timeout); added a DialogBoxShowing handler (OverrideResult CommandLink1) to auto-dismiss it.

Fixture note: current sample.rvt is 27MB with 6 missing links — opens slowly (~3m45s). A small link-free model would be much faster and lighter; pending user decision before commit. DoD #3 N/A (fixture module.huml uses existing schema).

Re-ran against the user's replacement sample.rvt (19MB, link-free/clean): all 10 tests pass; the Availability test dropped from ~3m45s to 3s (no missing-refs dialog), total run 33s. DoD #2: nothing material to defer (per user) — the limitations are documented; user will swap in a truly minimal sample model later (informal, not tracked). Marking Done.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## TASK-027 — Ribbon build, command dispatch & availability integration tests (M04)

`RibbonIntegrationTests` covers the `RevitAPIUI`-bound ribbon + cross-ALC dispatch path in a live viewer Revit — the complement to the loader tests. **All 10 integration tests green** (loader 5 + smoke 2 + the 3 new); headless unit suite unaffected (**75/75**).

### Coverage
- **AC #1 + #4** (combined — the button-name registry is append-only) — `BuildModuleRibbon` creates the declared panel + button under the existing "RAD·kit" tab; after `ReloadModule` the button keeps its `ProxyTypePool` slot and stays visible.
- **AC #2** — registers a proxy entry, drives the real cross-ALC resolution via the new `RadKitCommandProxy.ResolveAndInitialize` seam, and invokes the resolved module command (returns its sentinel `Result`).
- **AC #3** — `CommandAvailabilityProxy.IsCommandAvailable` gates correctly per preset: `Always`/`NoDocument`/`DocumentOpen`/`Selection` with no document, then `DocumentOpen`/`NoDocument`/`ActiveView`/`Selection` (with/without a selected element) against an opened sample model.
- **AC #5** — runs in viewer mode.

### Production change (pure refactor)
Extracted `RadKitCommandProxy.ResolveAndInitialize(entry, moduleInfo, UIApplication, out channel)` from `Execute` so dispatch resolution is testable without an (unconstructable) `ExternalCommandData`. Behaviour-identical; headless 75/75 + manual ribbon click are the guard.

### Notable findings (captured in `.claude/rules/testing.md` + `commands.md`, runbook)
- New tabs can't be created post-startup → fixtures target the production "RAD·kit" tab.
- `NewProjectDocument` yields only a background doc (never `ActiveUIDocument`); viewer blocks save → doc-presets open a committed `Fixtures/sample.rvt` read-only.
- The active document **cannot be closed** from the API → assert no-doc presets first, then open + leave open.
- A model with missing links raises a modal dialog that hangs the headless run → a `DialogBoxShowing` handler auto-dismisses it; a link-free model avoids it and opens far faster.

### Follow-up
- `sample.rvt` is currently a 27 MB linked model (slow ~3m45s open). A slim link-free model is recommended.
<!-- SECTION:FINAL_SUMMARY:END -->
