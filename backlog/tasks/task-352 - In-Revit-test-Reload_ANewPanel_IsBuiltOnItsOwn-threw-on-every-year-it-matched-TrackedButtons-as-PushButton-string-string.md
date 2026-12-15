---
id: TASK-352
title: >-
  In-Revit test Reload_ANewPanel_IsBuiltOnItsOwn threw on every year: it matched
  TrackedButtons as (PushButton, string, string)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-15T15:28:21Z'
updated_date: '2026-12-15T17:54:12Z'
labels:
  - must-v1
milestone: m-19
dependencies: []
priority: medium
type: bug
ordinal: 41050
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-351 (in-Revit tier on its branch, 2026-12-15). RibbonIntegrationTests.cs:245 asserts Has.Some.Matches<(PushButton Button, string, string)> on ModuleRibbonRegistry...TrackedButtons, whose element type is (RibbonButton Button, string IconName, string ModuleIconDir) (ModuleRibbonState.cs:58). NUnit throws 'Expected: ValueTuple`3 But was: ValueTuple`3' (PredicateConstraint RequireActual) on 2026 (26.5.0.55) and 2027 (27.3.0.28); 2025 passes. Neither file is changed by TASK-351's branch (only the ResolveAndInitialize call site at :472). Likely fix: match on (RibbonButton Button, string, string). TRX: artifacts/integration/integration-R26-2026-26.5.0.55-20261215T152605.trx in worktree RadKit-s351.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The test matches TrackedButtons by its declared element type and passes on 2025, 2026 and 2027
- [x] #2 Why it passed on 2025 is explained in the final summary (a different Revit button type there, or the assertion not reached)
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
1. (Trivial, Radberi-TDD) Reproduce: in-Revit suite on 2025 and 2026 unchanged; read the failure text and whether 2025 reaches the assertion (AC#2).
2. Fix RibbonIntegrationTests.cs:246: match TrackedButtons' declared element type (RibbonButton, string, string), keeping the assertion's intent (the new panel's button is tracked for the theme). Rule: .claude/rules/integration-testing.md, testing.md.
3. Validation: in-Revit suite on 2025, 2026 and 2027 green; CI 7/7 (headless untouched).
4. Inline self-review (one Trivial task) against integration-testing.md.
5. Learning capture: admission test (a typed NUnit Matches<T> on a tuple list fails when T is a different tuple, not when the predicate is false).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triaged at TASK-351's finish (2026-12-15): promoted to Bug Fixes, must-v1, because a failing in-Revit test spoils every RC record on 2026 and 2027 (rc-checklist's in-Revit step); test-only, so no product risk.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The in-Revit test `Reload_ANewPanel_IsBuiltOnItsOwn_ARemovedOne_IsHidden_AndDeclaredAgain_IsShownAgain` now passes on every year. It had never passed on any year.

**Cause:** TASK-192 (2026-12-11) asserted `ModuleRibbonState.TrackedButtons`, a list of `(RibbonButton, string, string)`, with `Has.Some.Matches<(PushButton Button, string, string)>`. NUnit 3.13 (pinned by ricaun) checks that each item *is* a `T` before it runs the predicate. It throws `ArgumentException: Expected: ValueTuple`3 But was: ValueTuple`3`, so the test errored before testing anything. A second assertion of the same shape, further down, never ran.

**Fix:** both assertions project the tracked buttons to names (`TrackedButtonNames`) and use `Does.Contain`. A type mismatch can't recur, and a failure lists the names. The second assertion now runs too: a panel shown again has its buttons tracked for the theme again, and it passes.

**AC#2, "why it passed on 2025":** it didn't. The red run, with a clean result list, failed on 2025 with the same exception as on 2026. The 2025 "passes" recorded in TASK-192 ("51/51") and TASK-351 ("65/65") came from garbled 2025 reports. In those, the runner lists copies of one result (same testId, same duration) in place of 13 or 14 others, and the counters count the copies, so a failure can vanish. TASK-354 (Bug Fixes, must-v1) will make the integration script detect this and fail loudly. TASK-351's record carries a correction.

**Evidence (2026-12-15):**
- **Red, before the fix:** 64/65 on 2025 and 2026, the only failure this test, with the exception above.
- **Green, 2026 and 2027:** 65/65 with clean lists, this test passed.
- **Green, 2025:** both full runs had garbled lists (52 and 51 distinct names of 65). The first holds this test's own result, *Passed* in 0.24 s, distinct from the red run's 101 ms failure. ricaun discovers tests inside Revit, so `dotnet test --filter` can't run this test alone.

**Learning:** an `integration-testing.md` rule, to project a collection to plain values before asserting and never use a typed `Matches<T>` with a guessed `T`. The story is in `.claude/history/rules/testing.md`.

**Drafts:** DRAFT-002 (the garbled 2025 reports) was promoted to TASK-354, Bug Fixes, must-v1, ordinal 41060.
<!-- SECTION:FINAL_SUMMARY:END -->
