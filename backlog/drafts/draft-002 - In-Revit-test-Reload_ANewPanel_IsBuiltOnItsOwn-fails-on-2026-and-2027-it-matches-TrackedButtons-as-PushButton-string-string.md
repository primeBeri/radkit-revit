---
id: DRAFT-002
title: >-
  In-Revit test Reload_ANewPanel_IsBuiltOnItsOwn fails on 2026 and 2027: it
  matches TrackedButtons as (PushButton, string, string)
status: Draft
assignee: []
created_date: '2026-12-15T15:28:21Z'
labels: []
dependencies: []
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-351 (in-Revit tier on its branch, 2026-12-15). RibbonIntegrationTests.cs:245 asserts Has.Some.Matches<(PushButton Button, string, string)> on ModuleRibbonRegistry...TrackedButtons, whose element type is (RibbonButton Button, string IconName, string ModuleIconDir) (ModuleRibbonState.cs:58). NUnit throws 'Expected: ValueTuple`3 But was: ValueTuple`3' (PredicateConstraint RequireActual) on 2026 (26.5.0.55) and 2027 (27.3.0.28); 2025 passes. Neither file is changed by TASK-351's branch (only the ResolveAndInitialize call site at :472). Likely fix: match on (RibbonButton Button, string, string). TRX: artifacts/integration/integration-R26-2026-26.5.0.55-20261215T152605.trx in worktree RadKit-s351.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
