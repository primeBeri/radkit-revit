---
id: TASK-322
title: >-
  In-Revit harness: refuse saves on every year, as Viewer mode did before Revit
  2027 (new SDK.Testing API: owner decision)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T14:28:58Z'
updated_date: '2026-12-12T20:39:48Z'
labels:
  - should-v1
  - testing
milestone: m-20
dependencies: []
priority: low
ordinal: 33630
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-258. Revit 2027 has no Viewer mode (Autodesk removed it) and ignores /viewer, so an in-Revit run on 2027 takes a licence and a save succeeds. Today read-only tests are the only guard. The harness has no hook of its own (ricaun's adapter injects the UIApplication), so a guard needs new public API in RadKit.Revit.SDK.Testing. For example, a call a test project makes once in a [SetUpFixture] that subscribes Application.DocumentSaving, DocumentSavingAs and DocumentSynchronizingWithCentral and cancels them (all three are cancellable pre-events), failing the test with a message. Owner decision: new public surface before the 1.x freeze, or leave it as documented. The risk is low: SampleModels opens copies in the test project's bin folder.
<!-- SECTION:DESCRIPTION:END -->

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
Guard in RevitCommandRunner.Run by default (cancels DocumentSaving/SavingAs/SynchronizingWithCentral); public RevitSaveGuard (Install/RefusedSaves/Dispose) for non-command code; CommandRunOptions.AllowSaves opt-out; CommandRun.RefusedSaves; the runner names the refusal and AllowSaves when the command throws after one. ricaun.NUnit has no documented assembly-wide hook, so no SetUpFixture default. In-Revit tests on 2026 and 2027 (2027 has no Viewer mode). Docs: integration-testing.md.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Owner decision 2026-12-11: 'fringe, but some protection against saves would be prudent'. Promoted from post-v1 to should-v1: the in-Revit harness should refuse saves on every year (Revit lets an add-in cancel a save), keeping the no-save promise that Viewer mode gave on 2025/2026. Keep the new SDK.Testing surface minimal (opt-out only if a test truly needs to save).

Measured: in Viewer mode (2025, 2026) Document.Save throws Autodesk InvalidOperationException 'Saving is not allowed in the current application mode' before DocumentSaving is raised, so the guard records nothing there; on 2027 the guard refuses Save, Save As, Close(true) and a family document's Save As (all cancellable). Red first on 2027 with the subscriptions removed (the save wrote the copy). Sync with central unverified (no workshared sample).
Verification: in-Revit 62/62 on 2025, 2026 and 2027; standard 1853 on each year, 0 warnings, format clean. Template and bundle tiers not run (template and packaging unchanged; CI's template job builds its tests against the runner).
Review: Pass 1 no Critical, three Important fixed (I1 decision: strings kept as diagnostic text, a record type can come later as an addition; I2 the runner fails on a save it could not refuse; I3 the docs and rules sweep), Minors taken but the NUnit Ignore one (SDK.Testing must not reference NUnit); re-check resolved, its two minors applied; Pass 2 six suggestions applied.
Learning capture: the rules that said a 2027 save succeeds were rewritten in the sweep (integration-testing.md, testing.md, compatibility.md, the TDD skill); nothing else to record.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
SDK.Testing's in-Revit command runner now refuses saves on every Revit year. RevitSaveGuard (new, public, IDisposable) cancels DocumentSaving, DocumentSavingAs and DocumentSynchronizingWithCentral while installed; RevitCommandRunner.Run installs one around every command unless CommandRunOptions.AllowSaves is set, and CommandRun.RefusedSaves lists what it refused (diagnostic text). The runner throws, naming the save and AllowSaves, when the command throws after a refused save or when Revit raises a save it cannot refuse. On 2025 and 2026 Viewer mode refuses the save itself before the event; on 2027, which has no Viewer mode, the guard refuses Save, Save As, a close that saves and a family's Save As (measured). Sync with central is unverified. ricaun's engine documents no assembly-wide hook, so the guard sits in the runner, where SDK.Testing already holds the UIApplication; code under test that is not a command can install a guard itself. Docs: integration-testing.md, testing.md, compatibility.md (SDK.Testing default and public API), the rules and the TDD skill.
<!-- SECTION:FINAL_SUMMARY:END -->
