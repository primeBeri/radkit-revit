---
id: TASK-239
title: >-
  In-Revit harness: let RevitCommandRunner test commands that change the model
  (real transactions)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T09:39:28Z'
updated_date: '2026-12-09T15:01:28Z'
labels:
  - should-v1
milestone: m-13
dependencies: []
type: feature
ordinal: 22450
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-184 (Production Readiness, Important 3). FakeRevitCommandContext.RunTransaction records the name and returns Committed. With InvokeTransactionAction=true it runs the action with no Revit Transaction, so any model change throws ModificationOutsideTransactionException. CommandRunOptions.Context takes only that sealed fake, and Core's real RevitCommandContext is internal. So SDK.Testing's harness tests only read-only commands, although Viewer mode allows in-memory edits. Possible fix, additive in 1.x: an option, for example on FakeRevitCommandContext, that wraps the action in new Transaction(doc, name) Start/Commit and returns its status, proven in-Revit on 2025, 2026 and 2027 in Viewer mode. Documented as a limitation in docs/conventions/integration-testing.md ('In-Revit tests in a module repository'). Decide before the SDK freeze (TASK-131) whether it lands for 1.0.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 FakeRevitCommandContext.UseRevitTransactions (default false, so today's behaviour is unchanged): when true, RunTransaction runs the action inside a real Revit Transaction on the active document, as Core's RevitCommandContext does. It commits and returns Commit's status, rolls back and rethrows when the action throws, and throws InvalidOperationException with no active document. It still records the name in TransactionsRun
- [x] #2 In-Revit tests through RevitCommandRunner: a command that creates an element commits it (present afterwards), a throwing action rolls back (absent afterwards, the exception reaches the test), and no document throws. They pass on 2025, 2026 and 2027, each on a copy of SampleModels.Basic closed without saving
- [x] #3 SDK.Testing's PublicAPI.Unshipped.txt records the property; integration-testing.md's limitation becomes how-to, and CommandRunOptions.Context's remark is updated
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
Decision (Claude, under the delegation): it lands for 1.0 as one additive property on SDK.Testing's FakeRevitCommandContext. SDK.Testing is not installed with RAD·kit, so the binding caveat for SDK members does not apply. CommandRunOptions is unchanged: Context = new FakeRevitCommandContext { UseRevitTransactions = true }.
1. (Standard; Radberi-TDD; integration-testing.md, testing.md) In-Revit tests first in CommandRunnerIntegrationTests, then the property and the RunTransaction branch mirroring Core's, then PublicAPI.Unshipped.
2. (Trivial) Docs: integration-testing.md and CommandRunOptions.Context's remark.
3. Validation: the standard verification, and the in-Revit tier on R26 and R25 (tools/run-integration-tests.ps1). R27 waits until the owner's Revit 2027 is closed, because ricaun could attach to it.
4. Inline self-review; learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-09 (Claude):
- Implemented: FakeRevitCommandContext.UseRevitTransactions, plus a private RunRevitTransaction mirroring Core's RevitCommandContext.RunTransaction. The fake keeps no Revit-typed field, so it is still constructible headless.
- In-Revit tests (CommandRunnerIntegrationTests): commit, rollback on a throw, and no document. The sample-copy helper WithSampleCopy is shared with the existing sample-model test.
- Red first: with a no-op property on Revit 2026, exactly the three new tests failed.
- Green: tools/run-integration-tests.ps1, 32/32 on Revit 2026 (26.5.0.55) and 32/32 on Revit 2025 (25.5.10.17). Revit 2027 is pending: the owner's 2027 (pid 12040) is open, and ricaun could attach to it.
- Standard verification: 780/780 on R25, R26 and R27; format, CI guards and coverage ratchet clean.
- Docs: integration-testing.md (the limitation is now a how-to with an example) and CommandRunOptions.Context's remark. PublicAPI.Unshipped records the two accessors.
- Dialog handling: the Load Once loop now targets only the year under test and excludes pid 12040.
- Review: inline, against integration-testing.md and testing.md. The load wall holds: the only new Revit references are in method bodies.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-09T10:47:47Z

---

Paused at AC#2's 2027 leg: run tools/run-integration-tests.ps1 -Configuration 'Debug R27' when the owner's Revit 2027 is closed, then check AC#2 and close.

---

created: 2026-12-09T15:01:28Z

---

Resumed: the owner closed Revit 2027. tools/run-integration-tests.ps1 -Configuration 'Debug R27' on master (2906bfd's parent d419e1c), 32/32 on Revit 2027 (27.3.0.28), including Run_WithRevitTransactions_CommitsTheCommandsChange, _RollsBackWhenTheActionThrows and _AndNoDocument_Throws_WithoutRunningTheAction.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
RevitCommandRunner can now test commands that change the model. FakeRevitCommandContext.UseRevitTransactions (default false, so existing tests are unchanged) runs RunTransaction's action in a real Revit Transaction on the active document, mirroring Core's RevitCommandContext: commit on success, roll back and rethrow on a throw, and a clear error with no document. The fake keeps no Revit-typed field, so it stays constructible headless. In-Revit tests (CommandRunnerIntegrationTests) cover commit, rollback and no-document on a copy of SampleModels.Basic: 32/32 on Revit 2025, 2026 and 2027. integration-testing.md's limitation is now a how-to; PublicAPI.Unshipped records the property. Shipped in PR #75.
<!-- SECTION:FINAL_SUMMARY:END -->
