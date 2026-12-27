---
id: TASK-043
title: >-
  Add an injection seam to DisabledModulesStore so the disabled-on-scan path is
  headless-testable
status: Done
assignee: []
created_date: '2026-06-22 09:30'
updated_date: '2026-07-03 08:29'
labels:
  - testing
  - tech-debt
  - loader
milestone: m-14
dependencies: []
references:
  - plans/route-to-v1/02-code-quality-and-architecture.md
priority: low
ordinal: 45000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** `ModuleLoader.LoadModule` skips loading a module whose GUID is in the disabled set (`disabledGuids.Contains(...)` → `ModuleState.Disabled`, Module left null). This branch has no headless test coverage because `DisabledModulesStore` (`Loader/DisabledModulesStore.cs`) reads/writes a single global file at `%APPDATA%\RadKit\Revit\disabled-modules.txt` with no injectable path or seam. A unit test cannot set the disabled set deterministically without polluting the real user file.

**Outcome:** Add a small seam (e.g. an overridable path, or an `IDisabledModulesStore` injected into `ModuleLoader` like `IModuleActivator`) so a headless test can supply a known disabled-GUID set, then add a test asserting a disabled module ends in `Disabled` state with `Module == null` and is never instantiated, while a sibling enabled module reaches `Active`.

**Context:** Deferred from TASK-022 (M03 Testability Foundation). See `.claude/rules/loader.md` for the headless-testable loader surface. Keep the seam internal to `RadKit.Revit.Core` (reached via the existing `InternalsVisibleTo`).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 DisabledModulesStore exposes an injectable seam (overridable path or interface) that does not change production behaviour
- [x] #2 A headless ModuleLoader test asserts a disabled-GUID module ends in Disabled state with Module null and is not instantiated, while a sibling enabled module reaches Active
- [x] #3 The seam is internal to RadKit.Revit.Core (no new SDK-facing contract)
- [x] #4 Characterisation tests cover the store's persistence behaviour: round-trip, missing-file default, malformed-file recovery, unknown-GUID handling (route-to-v1 register QC-19)
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Seam: internal IDisabledModulesStore (Load/Save) + FileDisabledModulesStore default, injected via ModuleLoader's second optional ctor param — production behaviour identical, no SDK contract. ModuleLoader's three call sites (scan, DisableModule, EnableModule) go through the instance. Static DisabledModulesStore kept (integration tests use it directly) with new explicit-path overloads for characterisation tests. Tests: LoadAll_DisabledGuidOnScan_EndsDisabledWithoutInstantiation_SiblingActive (fake store + instantiation-recording activator) and DisabledModulesStoreTests (6 tests: round-trip, dir creation, missing file, malformed lines, duplicate/brace-format dedupe, empty-set overwrite). loader.md updated (the "Not yet testable" paragraph replaced with the seam description; TASK-081 note on year-scoping). Suite 241 green.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
DisabledModulesStore is now injectable into ModuleLoader (IDisabledModulesStore, internal) — the disabled-on-scan branch has deterministic headless coverage, and QC-19's store characterisation tests (round-trip, missing/malformed file, dedupe) are in place. No production behaviour change.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
