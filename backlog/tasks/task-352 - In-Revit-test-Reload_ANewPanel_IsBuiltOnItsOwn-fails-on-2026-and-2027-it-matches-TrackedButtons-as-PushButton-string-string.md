---
id: TASK-352
title: >-
  In-Revit test Reload_ANewPanel_IsBuiltOnItsOwn fails on 2026 and 2027: it
  matches TrackedButtons as (PushButton, string, string)
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-15T15:28:21Z'
updated_date: '2026-12-15T17:44:41Z'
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
- [ ] #1 The test matches TrackedButtons by its declared element type and passes on 2025, 2026 and 2027
- [ ] #2 Why it passed on 2025 is explained in the final summary (a different Revit button type there, or the assertion not reached)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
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
