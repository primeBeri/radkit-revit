---
id: TASK-045
title: >-
  Prove the in-Revit-only SDK.Testing fakes (FakeOutputChannel,
  FakeRevitCommandContext) under ricaun before the 1.0 API freeze
status: Done
assignee:
  - '@claude'
created_date: '2026-06-22T14:50:00Z'
updated_date: '2026-12-10T08:51:50Z'
labels:
  - testing
  - sdk
  - route-to-v1
  - should-v1
milestone: m-13
dependencies: []
priority: medium
ordinal: 32000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Why: RadKit.Revit.SDK.Testing ships on nuget.org (TASK-034), and its public API is frozen at 1.0.0 (V1-27). FakeOutputChannel and FakeRevitCommandContext name Revit types, so they work only inside Revit (.claude/rules/testing.md:52; docs/conventions/command-authoring.md:115-118). No in-Revit test constructs either, so a signature defect found after 1.0 could force a breaking change (a behavioural defect can be fixed in a patch). v1 tag: Should-v1 as risk reduction for V1-27; if the owner reads the one-criterion rule (00:174) strictly, Post-v1. The module template's in-Revit test project (TASK-035, V1-21) is the natural consumer. Already done: the tier split is documented (docs/conventions/testing.md, integration-testing.md) and SDK.Testing is packaged. Deferred: a recording IOutputChannel would have to live in the SDK assembly (.claude/rules/testing.md:38-41) and would add SDK surface, so it must land before 1.0.0 or wait for 1.1.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 An in-Revit NUnit test in src/RadKit.Revit.SDK.IntegrationTests runs a RadKitCommandBase command against FakeOutputChannel and asserts on Entries/Lines, including one WriteElementLink entry.
- [x] #2 An in-Revit test drives a command through FakeRevitCommandContext's Set* helpers (active document from the fixture model, selected ids, transaction result) and asserts the outcome.
- [x] #3 Both pass on every supported Revit year via tools/run-integration-tests.ps1, with build numbers and counts recorded in the task.
- [x] #4 The module template's in-Revit sample test (TASK-035) uses the same pattern, or the task records why not.
- [x] #5 command-authoring.md drops the stale "(M04)" reference and links the in-Revit example.
- [x] #6 FakesContractTests cover each interface clause the SDK.Testing fakes implement, and the divergences 03 CQ-26 found (no clamping, MultiSelect ignored, an empty data directory, Committed returned with no document) are fixed before the freeze.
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
> **Execution:** This plan is implemented via `Radberi-PlanExecute`. Worktree `RadKit-s57` (a sibling of the main checkout), branch `feat/task-045-fakes-proof`. Self-approved under the owner's delegation.

**Starting point:** TASK-184's `RevitCommandRunner` and `CommandRunnerIntegrationTests` already cover most of AC#1 and AC#2: output lines, the log, the document, transactions, and the `ElementId` link forwarded on the channel itself. The template's `HelloCommandTests` already uses the runner (AC#4). The gaps are:
- a command that writes an element link through `Output`;
- `SetSelectedIds` and `SetTransactionResult`;
- the per-year runs;
- the stale M04 text;
- AC#6.

**Task 1:** `FakesContractTests` and the CQ-26 divergences (headless)
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:** New `src/RadKit.Revit.SDK.Tests/FakesContractTests.cs`, one test per interface clause each fake implements. Clauses already pinned elsewhere are named rather than duplicated (`FakeOutputChannelTests`, `ModuleSettingsContractTests`, `UiServiceEdgesTests`). The divergences, each seen failing first:
- **`FakeProgressScope`:** `Report` clamps to `[0, Maximum]`, and `Step` advances by one and is clamped, as Core's `ProgressScope` does.
- **`FakeRadKitUiService.SelectFromList`:** with `MultiSelect = false`, `SelectAll` gives at most one item, the first.
- **`FakeRadKitServiceProvider.GetDataDirectory`:** returns a directory that exists, as the contract guarantees. The default is a fresh folder under the temp directory, created on first call; a set `DataDirectory` is created on call.
- **`FakeRevitCommandContext.RunTransaction`:** throws `InvalidOperationException` when `HasActiveDocument` is false, as Core does, instead of returning `Committed`. This is in-Revit only, because the member names Revit types, so its test is in Task 2.

No public signature changes, so PublicAPI is unchanged. Each fake's XML doc states the behaviour. Rules: `testing.md`, `ui-service.md`.
**Acceptance Criteria:** AC#6. The headless tests fail first, then pass. PublicAPI files are unchanged.

**Task 2:** In-Revit proofs
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:** In `CommandRunnerIntegrationTests`:
- **(a)** A `RadKitCommandBase` command writes a line and `Output.WriteElementLink(ElementId, text)` for an element of the sample model. Assert `Entries` and `Lines`, including the link entry's `ElementIdValue` (AC#1).
- **(b)** A command reads `Context.SelectedIds` and calls `RunTransaction`. Drive it through `SetSelectedIds` (ids from the sample model) and `SetTransactionResult(RolledBack)`, and assert that the command reports the count and returns `Cancelled` on the rolled-back status (AC#2).
- **(c)** `RunTransaction` with no document throws (the Task 1 divergence).

Run `tools/run-integration-tests.ps1 -Configuration "Debug R25"`, then `R26` and `R27`, one after the other. Record the build numbers and counts on the task (AC#3). Rule: `integration-testing.md`.
**Acceptance Criteria:** AC#1, AC#2 and AC#3.

**Task 3:** Docs
**Complexity:** Trivial
**Description:**
- `command-authoring.md`: drop "(M04)", say that `FakeRevitCommandContext` constructs headless but its Revit-typed members need Revit, and link the in-Revit examples (`CommandRunnerIntegrationTests`, and the template's `HelloCommandTests`) (AC#5).
- The same in `FakeRevitCommandContext`'s remarks.
- Record AC#4 as met by the template.

**Task 4:** Validation. Run the standard verification (all years, samples, format) and the in-Revit suite on all three years (Task 2).

**Task 5:** End-of-plan review. The plan has three implementation tasks, all Standard or Trivial, so this is an inline self-review against `testing.md`, `integration-testing.md` and `ui-service.md`.

**Task 6:** Learning capture (may be empty).

Added in Task 2 (blocks AC#2; in scope, the task exists to find signature defects before the freeze): FakeRevitCommandContext.SetSelectedIds took IReadOnlyCollection<ElementId>, but the Revit API hands out ICollection<ElementId> (ToElementIds(), Selection.GetElementIds()), which does not convert, so every caller needed .ToList(). It now takes IEnumerable<ElementId> and snapshots a copy: source-compatible for all callers; a *REMOVED* line in Unshipped, which the 1.0.0 major carries.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
TASK-186 changed the premise for FakeOutputChannel: IOutputChannel's implemented member is now WriteElementLink(long), and the ElementId overload is a default member, so FakeOutputChannel is headless. It is covered headless by FakeOutputChannelTests, including a Revit-compiled core calling the long overload through the interface, and records ElementIdValue. FakeRadKitServiceProvider.GetManifest returns a copy; FakeRadKitLogger has MinimumLevel and IsEnabled. AC#1 can therefore run headless (keep one in-Revit case for the ElementId default member: CommandRunnerIntegrationTests.WriteElementLink_AnElementId_ForwardsItsValueToTheLongOverload already exists). The 'Deferred' note in the description (a recording IOutputChannel must live in the SDK assembly) no longer applies. FakeRevitCommandContext is still in-Revit only.

AC#3 record: 44/44 in-Revit on Revit 2025 build 25.5.10.17, 2026 build 26.5.0.55, 2027 build 27.3.0.28 (2026-12-10). AC#4: met by the template's HelloCommandTests (RevitCommandRunner + fakes).
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:43Z

---

P0b backlog rewrite (2026-12 audit): update (in-Revit proofs of the fakes before the freeze; 06 AC#6), m-7 -> m-13. Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-004.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## Summary

The published SDK.Testing fakes are proved before the 1.0 API freeze: in Revit, on every supported year, and against each interface clause they implement (audit 03 CQ-26).

**The fakes keep their contracts.** The new `FakesContractTests` (headless) pin one clause per test. The four divergences CQ-26 found are fixed, each seen failing first:
- `FakeProgressScope`: `Report` and `Step` clamp to `[0, Maximum]`, as Core's progress window does. `StepCount` still counts every call.
- `FakeRadKitUiService.SelectFromList`: with `MultiSelect = false`, scripting `SelectAll` returns one item, not all.
- `FakeRadKitServiceProvider.GetDataDirectory`: returns a directory that exists, as the contract guarantees. The default is a fresh temp folder per fake; a set path is created on call. Previously it returned `""`.
- `FakeRevitCommandContext.RunTransaction`: throws `InvalidOperationException` when no document is active, as RAD·kit's context does. Previously it returned `Committed`, so a command missing its `HasActiveDocument` guard passed its test.

**In Revit (`CommandRunnerIntegrationTests`), adding to TASK-184's runner tests:**
- A `RadKitCommandBase` command writes a line and links an element through `Output.WriteElementLink(ElementId, …)`. The test asserts `Lines` and the link entry's `ElementIdValue` (AC#1).
- A command is driven through the context's `SetSelectedIds` and `SetTransactionResult(RolledBack)`. Its output, transaction name and cancelled result are asserted, plus the no-selection path (AC#2).
- `RunTransaction` throws with no document.

**A signature defect, found and fixed before the freeze.** `FakeRevitCommandContext.SetSelectedIds` took `IReadOnlyCollection<ElementId>`. The Revit API hands out `ICollection<ElementId>` (`ToElementIds()`, `Selection.GetElementIds()`), which does not convert, so every caller needed `.ToList()`. It now takes `IEnumerable<ElementId>` and snapshots a copy. That is source-compatible for every caller. It is a `*REMOVED*` entry in `PublicAPI.Unshipped.txt`, which the 1.0.0 major release carries. This is the only public API change. The other `IReadOnlyList<View>`-style parameters were checked and are fine, since their callers already build typed lists.

**Docs.** `command-authoring.md` drops the stale "(M04)" (AC#5). It now says `FakeRevitCommandContext` constructs headless but its Revit-typed members run only in Revit, and it links the worked in-Revit examples: the template's `HelloCommandTests` and `CommandRunnerIntegrationTests`. The fake's remarks match.

**AC#4** was already met: the module template's in-Revit `HelloCommandTests` uses `RevitCommandRunner` and the fakes (TASK-035/TASK-184).

## Test plan

- **In-Revit suite** (`tools/run-integration-tests.ps1 -Configuration "Debug R2x"`): **44/44** on Revit 2025 build 25.5.10.17, 2026 build 26.5.0.55 and 2027 build 27.3.0.28 (AC#3).
- **Standard verification:** R25, R26 and R27 each run **1234** headless tests (floor 1234), build the samples, and pass format.
- **Review:** inline self-review against `testing.md`, `integration-testing.md` and `ui-service.md`. The fakes stay BCL-only, apart from the in-Revit context.

## Drafts

None.
<!-- SECTION:FINAL_SUMMARY:END -->
