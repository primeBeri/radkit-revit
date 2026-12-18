---
id: TASK-388
title: >-
  integration-testing rule: only an activated document cannot be closed from the
  API
status: To Do
assignee: []
created_date: '2026-12-18T00:25:12Z'
updated_date: '2026-12-18T00:42:49Z'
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
- [ ] #1 Both integration-testing texts say that only a document Revit made active cannot be closed from the API, and that a test closes what OpenDocumentFile opened
- [ ] #2 The runner section says a test that changes a session-wide setting restores it in finally and asserts the restore (Application.SharedParametersFilename reaches Revit.ini)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Also add (learning from TASK-350.01): a test that changes a session-wide setting restores it in finally and asserts the restore. Application.SharedParametersFilename in particular is written to the user's Revit.ini when Revit exits, so a missed restore outlives the test run. The pyRevit module's WipeCommandTests.BindTestProjectParameter is the worked example.
<!-- SECTION:NOTES:END -->
