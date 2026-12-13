---
id: TASK-173
title: 'Bug: no cross-source shadowing when two sources offer the same id'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:04Z'
updated_date: '2026-12-10T16:34:04Z'
labels:
  - should-v1
milestone: m-4
dependencies:
  - TASK-156
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: bug
ordinal: 32700
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
When two sources offer the same module id with different GUIDs, the chosen entry can fail GUID verification and hide a valid entry from another source, and the conflict is logged only at Debug (V1-31).

- **Tier (after decisions):** should-v1 (bug) · V1-31 · Size M · Phase P2 · Owner legs: none
- **Depends on:** N-01
- **Decisions applied:** none
- **Source:** 06 §3 N-17 (04 T-19, DS-08, R12)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Path entries whose sidecar GUID conflicts with the installed module are dropped before reduction (update-sources decision record `:82-83`; headless)
- [x] #2 When the chosen entry fails GUID verification after download, the next-best entry from another source is tried, or the Output block names the conflicting source
- [x] #3 Headless tests cover the same id with different GUIDs from GitHub (no GUID) and from a path source (sidecar)
- [x] #4 An identity conflict gives one Information-level warning per check, not a Debug note (`UpdateChecker.cs:49-50`; `App.cs:284-285`)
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
> Execution: Radberi-PlanExecute.

**Task 1:** Drop conflicting sidecar entries before reduction (AC#1, AC#3, AC#4)
**Complexity:** Complex (updater surface)
**Skills:** Radberi-TDD
**Description:** UpdateCatalogue.CheckAsync gains `installed` (the snapshot CheckAndPlanAsync already has; null = scan
unfinished, nothing dropped). CatalogueFilter.Partition drops an entry whose Guid (sidecar) differs from the installed
module of the same id (ordinal, case-insensitive) BEFORE HighestPerId, so it cannot shadow another source's entry, and
returns one identity-conflict text per (id, source). SourceCheck carries them (IdentityConflicts); UpdatePlanner.Plan
adds them to Notes (logged at Information once per check by both callers; deduplicated). UpdateChecker.Compare's
conflict branch stays as a backstop with the same wording. Rules: updater-sources.md, updater.md.
**Acceptance Criteria:**
- Headless: GitHub (no GUID) 1.5 + path (wrong sidecar) 2.0 for one id -> the GitHub 1.5 is offered, one conflict note naming the path source
- Headless: path (right sidecar) 1.2 + GitHub 1.3 -> 1.3 chosen (GitHub cannot be pre-checked; post-download names it, Task 2)
- Headless: an entry with a conflicting sidecar in ModulesAwaitingCore is dropped too; installed null drops nothing
- The note is in plan.Notes once per check

**Task 2:** Name the conflicting source when the post-download GUID check fails (AC#2)
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:** PromoteTmpToStaged throws ModuleIdentityMismatchException (an InvalidOperationException, message
unchanged in substance). UpdateModulesFlow.ApplyUpdates catches it and reports UpdateResults.IdentityConflict(id,
source, declared guid): "'{id}' from {source} is a different module (GUID ...) with the same id; nothing was changed.
Remove that source or ask its publisher to rename the module." Headless: the exception type from StageFromZip, the
result text. Minor call: no next-best retry (the AC's alternative), recorded on the task.

**Task 3:** Validation: standard verification. Revit: no new Revit-bound path beyond the catch (the text is headless);
an optional leg with a local path source offering a wrong-GUID AlphaModule via Update Modules is run by me if cheap.
**Task 4:** End-of-plan review: Pass 1 agent (Complex task).
**Task 5:** Learning capture (may be empty); updater.md is near budget: condense before adding.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Minor calls (Claude):
- AC#2: name the source rather than retry the next-best entry (the AC's alternative). A retry would carry every source's entries through the plan, the window's rows and the apply loop. Remembering a failed entry is TASK-289 (Ideas).
- AC#4: already Information in both callers (App.StartUpdateCheck, UpdateModulesFlow log every plan note at Information); the audit's Debug line predates TASK-156. Pinned: one note per (owner id, source) per check, identical to Compare's backstop so Plan's dedupe merges them.
- The owner is the first installed module per id (scan order, ModuleIdentity.FindOwner's rule); a refused duplicate folder lends the id no second GUID. The duplicate itself still being offered updates is TASK-288 (Bug Fixes), which also covers the re-check's residual (a GUID-duplicate first folder).
- Pass 2 skipped: 226 changed lines, but 94 production; the rest is tests and docs.
- Revit leg (b) (the post-download catch) goes to the next smoke window (TASK-146 notes); leg (a) ran here.
Checks: standard verification at a4d930e (1364 tests per year, 0 warnings, samples, format); mutation checks (drop disabled: 3 red; Ordinal lookup: 2 red; last-wins owner: 1 red); Revit leg 173-a on 2025/2026/2027, unattended: PASS. A path source offering alpha-module 9.0.0 with another GUID's sidecar was named once at Information; on 2026 the genuine 1.2.0 was still offered; the store and the year folders were left as before.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## A path entry for another module no longer hides an update from another source (TASK-173, V1-31)

Two sources can offer the same module id. The catalogue kept only the highest version per id before anything compared GUIDs. So a path entry whose sidecar named a *different* module could win, then be rejected as an identity conflict, and the genuine update from GitHub was never offered.

- **Dropped before the reduction:** UpdateCatalogue.CheckAsync takes the installed snapshot (CheckAndPlanAsync passes it). CatalogueFilter.Partition drops an entry whose sidecar GUID is not the id's owner (the first installed module of the id, as the loader decides). It does this before the highest-version step, both for now and after the Core restart. Each source is named once per id in a plan note, logged at Information by the startup check and Update Modules. With no snapshot (an unfinished scan), nothing is dropped.
- **Named after download:** a GitHub entry carries no GUID. When its zip turns out to be another module, staging throws ModuleIdentityMismatchException, and the Update Modules result says which source offers a different module under the id, and what to do.
- **Rule:** updater-sources.md says the sidecar identity drop comes before the reduction.

**Tests:** 7 new or updated headless tests: the shadow case, a matching sidecar, awaiting-Core, one note per check, case-insensitive ids with the installed id's casing, a refused duplicate folder, no snapshot, the exception type and the result line. Mutation-checked. Standard verification: 1364 tests per year on R25/R26/R27, 0 warnings. Revit, unattended, on 2025/2026/2027: a path source offering alpha-module 9.0.0 with another module's GUID is named once at Information; on 2026 the genuine 1.2.0 is still offered.

**Review:** Pass 1 found no Critical or Important issues. Four Minor ones (the owner's GUID only, case pinning, the dedupe key, wording) were fixed, and the re-check passed.

**Follow-ups:** TASK-288 (Bug Fixes, should-v1): updates offered to a refused duplicate folder. TASK-289 (Ideas, post-v1): remember a post-download conflict and fall back. The post-download Revit leg is in TASK-146's next smoke window.
<!-- SECTION:FINAL_SUMMARY:END -->
