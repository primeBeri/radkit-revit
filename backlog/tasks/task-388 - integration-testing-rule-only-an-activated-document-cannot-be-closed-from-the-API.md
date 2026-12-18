---
id: TASK-388
title: >-
  integration-testing rule: only an activated document cannot be closed from the
  API
status: Done
assignee:
  - '@claude'
created_date: '2026-12-18T00:25:12Z'
updated_date: '2026-12-18T00:51:03Z'
labels:
  - docs
  - testing
  - should-v1
milestone: m-20
dependencies: []
priority: low
ordinal: 41950
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-350.01 (ProductionReadiness Pass 1). .claude/rules/integration-testing.md:101-102 and docs/conventions/integration-testing.md:169 say the opened document cannot be closed and should be left open. That holds for a document Revit made active; a document opened with Application.OpenDocumentFile closes fine with Close(false), as the pyRevit module's WipeCommandTests do for every test on Revit 2025, 2026 and 2027. Read as written, the rule steers module authors into leaving modified documents open across tests. Fix: scope both texts to an activated document and say to close what OpenDocumentFile opened (SampleModels' remark already says so).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Both integration-testing texts say that only a document Revit made active cannot be closed from the API, and that a test closes what OpenDocumentFile opened
- [x] #2 The runner section says a test that changes a session-wide setting restores it in finally and asserts the restore (Application.SharedParametersFilename reaches Revit.ini)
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
Docs only, Standard. 1) .claude/rules/integration-testing.md:101-102: the no-close rule applies to a document Revit made active; a test closes what OpenDocumentFile opened. 2) docs/conventions/integration-testing.md:169-171: the same scoping, keeping the activation test's reason. 3) Its RevitCommandRunner section: one bullet, a session-wide setting a test changes is restored in finally and the restore asserted (SharedParametersFilename reaches Revit.ini). Sweep the rules, skills, agent and both instruction files for copies. Verification: docs need none beyond the Docs site strict build in CI. Inline self-review.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Also add (learning from TASK-350.01): a test that changes a session-wide setting restores it in finally and asserts the restore. Application.SharedParametersFilename in particular is written to the user's Revit.ini when Revit exits, so a missed restore outlives the test run. The pyRevit module's WipeCommandTests.BindTestProjectParameter is the worked example.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Docs only.
- .claude/rules/integration-testing.md and docs/conventions/integration-testing.md now say that only a document opened with OpenAndActivateDocument cannot be closed from the API (the availability test's case). One opened with Application.OpenDocumentFile closes normally and is closed in finally, as the other tests and the pyRevit module's Wipe tests do.
- The runner guide adds: restore a session-wide setting a test changes, in finally, and assert the restore; Application.SharedParametersFilename reaches the user's Revit.ini on exit.
- The correction is logged in .claude/history/rules/testing.md. A sweep of the rules, skills, agent, AGENTS.md, CLAUDE.md, docs and SDK.Testing found no other copy (docs/conventions/integration-testing.md's 'More to know' already said it correctly).

Verification: docs need none locally; CI's strict docs build. Inline self-review of the diff.
<!-- SECTION:FINAL_SUMMARY:END -->
