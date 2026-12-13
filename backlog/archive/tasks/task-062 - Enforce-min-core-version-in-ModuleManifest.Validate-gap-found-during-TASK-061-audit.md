---
id: TASK-062
title: >-
  Enforce min-core-version in ModuleManifest.Validate() (gap found during
  TASK-061 audit)
status: Done
assignee: []
created_date: '2026-07-01 18:03'
updated_date: '2026-07-04 16:41'
labels:
  - huml
  - tech-debt
  - validation
milestone: m-16
dependencies:
  - TASK-078
references:
  - src/RadKit.Revit.SDK/ModuleManifest.cs
  - plans/route-to-v1/03-multi-version-and-deployment.md
priority: low
ordinal: 60000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** While auditing every `module.huml` schema field's failure mode for TASK-061, `MinCoreVersion` was classified as a hard-fail field (a compatibility gate — silently ignoring a mismatch would be actively misleading) but its doc comment had to note: "Not currently enforced by `Validate()` — tracked as a gap, not a deliberate soft-fail choice." Unlike `Guid`/`Id`/`Assembly`/`EntryType`, there is no code anywhere that actually compares `MinCoreVersion` against the running Core's version — the field is deserialized and stored but never checked. A module declaring a `min-core-version` newer than the installed Core currently loads anyway instead of landing in `ModuleState.Error` with a clear "requires Core vX.Y.Z" message.

**Outcome:** Add a real semantic-version comparison in `ModuleManifest.Validate()` (or a new dedicated check called from `ModuleLoader.LoadModule`) between `MinCoreVersion` and the running Core's own version, producing a clear validation error when the module requires a newer Core than is installed. Decide how Core's own version is obtained (assembly version? a constant?) as part of this task — it doesn't currently appear to be surfaced anywhere for this comparison.

**Not in scope for TASK-061** — that task's audit only classified failure modes and fixed enum-typed fields; this is a genuine missing-validation gap uncovered along the way, not a soft-fail/hard-fail reclassification.

Ref: `src/RadKit.Revit.SDK/ModuleManifest.cs`'s `MinCoreVersion` doc comment (added TASK-061) and `Validate()`.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A module whose min-core-version exceeds the running Core's version fails Validate() with a clear message naming both versions
- [x] #2 A module whose min-core-version is satisfied (or omitted/blank) loads normally, unchanged from today
- [x] #3 Existing headless tests for Validate() continue to pass; new tests cover the version-gate itself
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Gate implementation landed with TASK-079 (shared ModuleCompatibilityGate — one traversal for all three compatibility fields; min-core branch: malformed value = hard fail naming the value, satisfied/omitted/blank = pass, unsatisfied = Error naming both versions). Unit coverage already in ModuleCompatibilityGateTests. Remaining scope for this task:
1. Loader-level headless tests (min-core exceeds installed Core → Error naming both versions, activator never invoked; satisfied/omitted → Active).
2. Migrate every real manifest off min-core-version "1.0.0" (Core is 0.9.0): AlphaModule, BetaModule (also fixes its malformed "1.0.0a" which would now hard-fail), integration fixtures Happy/Throwing/RibbonFixtureModule, SDK.Tests TestData *.huml, module-naming.md example.
3. ModuleManifest.cs doc comments: MinCoreVersion "not currently enforced" note → enforced via gate; same for Min/MaxRevitVersion.
4. .claude/rules/huml.md failure-mode table + .claude/rules/loader.md new gate section (DoD).
Placement decision: gate is called from ModuleLoader.LoadModule, NOT inside ModuleManifest.Validate() — the description sanctioned this alternative; Validate() stays environment-free (pure manifest shape), the gate owns manifest-vs-environment checks. AC #1's "fails Validate()" is satisfied in substance: module → Error at load with a message naming both versions, rendered by the Module Management dialog like every other validation failure.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Route-to-V1 register: MV-06. Depends on TASK-078 giving Core a real version + the compare helper — without it there is nothing to compare min-core-version against.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
min-core-version is now enforced at load via the shared `ModuleCompatibilityGate` (Core, `Loader/ModuleCompatibilityGate.cs`), called from `ModuleLoader.LoadModule` after `Validate()` and before shadow copy/assembly load — the description's sanctioned alternative to putting it in `Validate()` itself (which stays environment-free manifest-shape validation). Semantics: unsatisfied → `ModuleState.Error` with a message naming both the required and installed versions; **malformed → Error naming the value** (hard-fail contract from the TASK-061 audit — a gate that cannot be read is never silently ignored); omitted/blank → no gate. Core's version comes from `CoreVersionInfo.Current` (TASK-078). Verified headless: gate unit matrix (`ModuleCompatibilityGateTests`) + loader-level tests (`ModuleLoaderTests`: Error before activation, both versions in ErrorMessage, activator never invoked; satisfied/omitted → Active). All live manifests migrated off `min-core-version: "1.0.0"` (Core is 0.9.0): Alpha/BetaModule (Beta also carried the malformed `"1.0.0a"`), the three integration fixtures, module-naming.md example; deserialization TestData left at "1.0.0" deliberately (pure parse fixtures, never gated). ModuleManifest doc comments updated (gap note removed); huml.md + loader.md rules updated. Commits f22f0da (+ gate impl in the TASK-079 commit) on feat/rv1-c-versioning-gates. Dialog rendering belt-and-braces = smoke items S5/S6 in doc-003. DoD#2: design-spec drift (skip-with-warning vs Error state, spec §602) logged as an M-Docs task.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
