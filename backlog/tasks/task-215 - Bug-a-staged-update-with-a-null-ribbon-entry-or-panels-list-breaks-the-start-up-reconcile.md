---
id: TASK-215
title: >-
  Bug: a staged update with a null ribbon entry or panels list breaks the
  start-up reconcile
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T23:26:25Z'
updated_date: '2026-12-09T12:18:03Z'
labels:
  - must-v1
milestone: m-4
dependencies: []
priority: high
type: bug
ordinal: 30120
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-145 (Pass 1, out of scope). A literal 'panels: null' (or a null ribbon entry) makes ModuleManifest.Validate() throw NullReferenceException in AddBlankRibbonNameErrors / AddDuplicateRibbonNameErrors / ValidateRibbon. Since TASK-145 the scan catches it (module Error: 'Unexpected failure loading module: Object reference not set…', pinned by ModuleLoaderTests.LoadAll_ModuleThrowsOutsideTheGuardedSteps…), but the message is not actionable, and UpdateStaging's Validate() call is not wrapped. Fix: treat null lists as empty or report 'ribbon entry N: panels is null'.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 ModuleManifest.Validate() reports a null ribbon entry or a null panels/buttons list as a validation error naming the entry, never throws (headless test per null shape)
- [x] #2 UpdateStaging quarantines a staged update when reading or validating its manifest throws, with the exception message as the reason; Reconcile carries on with the other staged updates (headless test: one bad and one good update staged, the good one Applied and later confirmed)
- [x] #3 In-session CheckStaged/BeginApplyStagedNow report the same problem instead of throwing
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. ModuleManifest.Validate(): a null ribbon, ribbon entry, panels list, panel, buttons list, button, stacked or items list is a validation error naming where it is; Validate never throws. ValidateRibbon (public) skips nulls. Headless tests deserialise real HUML for each null shape (ModuleManifestValidationTests). The catch-all test (LoadAll_ModuleThrowsOutsideTheGuardedSteps…) used panels: null as its trigger, so it gets another unguarded failure.
2. UpdateStaging.ReadValidManifest: any exception from reading or validating the manifest becomes the problem text, so staging refuses, Reconcile quarantines and carries on, and CheckStaged/BeginApplyStagedNow report it. Tests: one bad and one good staged, the good one Applied and later confirmed; CheckStaged and BeginApplyStagedNow on the bad one.
3. Validation: standard verification (R25/26/27, format). No Revit tier: the change is headless-reachable manifest and staging code. Then an inline self-review against huml-schema.md, updater.md and testing.md (2 Standard tasks), and learning capture.
Rules: .claude/rules/huml-schema.md, huml.md, updater.md, testing.md. Skills: Radberi-TDD.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Found 2026-12-08 while writing the TASK-162 smoke steps: UpdateStaging.ReadValidManifest calls manifest.Validate() outside its try/catch, so a STAGED update with 'panels: null' throws out of Reconcile. Modules still load (LoadModules needs only EnsureModulesDirectory), but ResolveStartupUpdates is skipped: updates applied earlier in the pass stay unconfirmed and the next start rolls them back and quarantines them; later ones never apply; the bad one is never quarantined, so it repeats every start. Breaks V1-06 (corrupt staged update). Fix: treat null lists as empty in Validate(), and quarantine on any exception from ReadValidManifest.

2026-12-09 (Claude): implemented as planned. The learning capture is the reflection guard test (Validate_EveryListPropertyOfEveryRibbonObject_WhenNull_IsAnError), not a rule: its failure message names the fix. Drafts: DRAFT-002 was promoted to TASK-242 (should-v1, m-19 Bug Fixes, ordinal 33460, low). Docs: none name these errors; huml-schema.md's 'follow Validate's pattern' still holds.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A staged update whose module.huml had a literal `panels: null` (or a null ribbon entry, panel, button, stacked or items list) made `ModuleManifest.Validate()` throw a NullReferenceException. The module scan reported it as "Unexpected failure: Object reference not set". The start-up reconcile did not catch it at all:
- updates applied earlier in the pass stayed unconfirmed and were rolled back at the next start;
- later updates never applied;
- the bad update stayed staged, so it failed again at every start (V1-06).

**What changed**
- `ModuleManifest.Validate()` reports each null ribbon shape as an error naming where it is, for example `ribbon entry 1 (tab 'Probe'): 'panels' is null`. It then skips the ribbon checks that walk those lists, so it never throws. `ValidateRibbon()` returns without warnings on a null shape: `Validate` already reports it. No public API changed.
- `UpdateStaging.ReadValidManifest` turns any exception from `Validate()` into the update's reason, as defence in depth. Staging refuses the update, Reconcile quarantines it and carries on, and `CheckStaged`/`BeginApplyStagedNow` report it.

**Tests (TDD)**
- Each null shape has a test for both methods: 22 were red, with the NullReferenceException, before the fix.
- A HUML round-trip of `panels: null`.
- Reconcile with one bad and one good update staged: the bad one is quarantined with the reason and the good one is applied and confirmed. `CheckStaged` and `BeginApplyStagedNow` report the bad one.
  - Against the old `Validate`, all three threw.
  - The wrap was proved on its own: with the old `Validate` it let nothing escape.
- A reflection guard nulls every `List<>` property of every ribbon object, so the next list a ribbon type gains can't make `Validate` throw. Its failure message names the fix, and a mutation check proved it fails when the walk misses a list.
- The scan's catch-all test used `panels: null` as its trigger. It now uses a module.huml that is just `null`, a separate, smaller gap filed as TASK-242.

**Verification**
- Standard verification on R25, R26 and R27: 843/843, format, CI guards, the coverage ratchet, and the TRX floors raised to 843.
- No Revit tier: the change is headless-reachable manifest and staging code.
- Inline self-review against huml-schema.md, updater.md and testing.md.

**Follow-ups**
- TASK-242 (should-v1, Bug Fixes): a module.huml of just `null` should read "Failed to parse".
<!-- SECTION:FINAL_SUMMARY:END -->
