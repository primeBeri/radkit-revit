---
id: TASK-179
title: Detect duplicate module identity at scan
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:16Z'
updated_date: '2026-12-09T04:11:05Z'
labels:
  - should-v1
milestone: m-4
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: bug
ordinal: 22100
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Two folders with one GUID in one year's Modules folder (a dev deploy named by AssemblyName plus a fresh install named by id) are not detected, although `module-naming.md:19,145` claims GUID de-duplication (V1-17, V1-06, V1-31). Reproduce first: if it loses data, it becomes a must-v1 bug (N-29 AC#5).

- **Tier (after decisions):** should-v1 (bug if reproduced) · V1-17, V1-06, V1-31 · Size S · Phase P1 · Owner legs: none
- **Depends on:** none. N-13 and this task share one identity rule; whichever lands first introduces it
- **Decisions applied:** none
- **Source:** 06 §3 N-23 (03 CQ-16; 05 A-15, G-20, S-08, R-10)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Reproduce first with two folders holding one GUID in one year's Modules folder, and record the observed effect; if it is harmful (data loss, a crash, or a module loading the wrong code or version), type the task `bug` with a tier, Must if it loses data (N-29 AC#5)
- [x] #2 After the scan, records are grouped by GUID and by id, and the extras go to Error naming the duplicate folder (headless)
- [x] #3 N-13 and this task use the same identity rule
- [x] #4 The GUID de-duplication claim at `module-naming.md:19,145` is corrected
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
Plan 2026-12-09 (Claude, owner-delegated overnight run). TDD, headless (loader.md, loader-gate.md, testing.md):
1. AC#1: reproduce headlessly with the real ModuleLoader and the fake activator. Two folders with one GUID; two with one id and different GUIDs. Record what happens (states, OnLoad count, CommandRegistry, FindRecord), then type the task from the evidence.
2. The shared identity rule (AC#3), new, Revit-free: Loader/ModuleIdentity.Conflict(candidate, others). One GUID belongs to one id and one folder; one id belongs to one GUID. It returns a message naming the other folder, or null. TASK-168 (N-13) reuses it for "Install from file", so it gets a note there.
3. AC#2: LoadModule calls it right after the manifest parses and validates, before the gate, the shadow copy and the ALC, against records earlier in the scan order. The first-enumerated folder wins, and the extra goes to Error naming the folder that owns the identity. Doing it before load means the duplicate never registers commands under a shared GUID, and the owner's reload ignores later duplicates.
4. AC#4: correct module-naming.md:19,145.
5. Standard verification, an inline self-review (Standard tasks, 3 or fewer: no agent unless it grows), and the PR.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
From TASK-156 Pass 1: with no duplicate detection, two folders sharing a GUID or id also get two update rows (UpdateChecker.Compare iterates every installed record), and since TASK-156 that includes Error and Disabled records.

AC#1, reproduced headlessly on 2026-12-09 (a temporary probe test with the real ModuleLoader, FakeModuleActivator and FakeDisabledModulesStore).
- Two folders with one GUID ('AlphaModule' and 'rad.alpha', both id rad.alpha): BOTH reach Active, and OnLoad runs for both. Two Active records share the GUID.
- FindRecord(guid), and with it command dispatch, ReloadModule, UpdateModule and DisableModule, all GUID-keyed, act on the first folder only. So the second folder's buttons dispatch into the first folder's ALC: 'a module loading the wrong code or version'. The GUID-keyed disabled store disables both.
- Two folders with one id and different GUIDs ('beta-one', 'beta-two'): both Active, sharing the per-id data folder.
- No data loss shown. Decision: typed bug and kept should-v1 (N-29 AC#5 makes it Must only for data loss).

Implemented:
- Loader/ModuleIdentity.FindConflict (Revit-free): a GUID belongs to one id and one folder, and an id to one GUID. Ownership comes from scan order: the first folder owns, and a duplicate owns nothing.
- LoadModule calls it after validation and before the gate, shadow copy and ALC, against RecordsBefore(record). So the owner keeps its identity through ReloadModule, UpdateModule, Enable and the start-up rollback, all of which act on tracked records.

Decisions:
- An earlier folder that is in Error for another reason (for example the year gate) still owns its identity, so the later folder is refused as a duplicate rather than loading quietly. Ambiguity is shown to the user, who removes one folder.
- The disabled store stays GUID-keyed, so disabling one disables both.

AC#3: TASK-168 got an AC to call the same rule.
Tests: 9 headless tests in ModuleIdentityTests.cs (6 seen failing against a null stub).

Verification at cd7bfaf (rebased on #60): R25/R26/R27 743/743 each, 0 warnings, format 0, betterleaks clean.

Revit 2026 encoded smoke: 5 legs and 42 checks PASS; state restored.

The installed modules on 2025, 2026 and 2027 have no duplicate GUIDs.

Review: inline self-review (one Standard task). Every LoadModule caller acts on a tracked record.

Learning capture: nothing for the rules. The tests pin the behaviour, and TASK-168 carries the reuse AC.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Duplicate module identity is now detected at scan (N-23).
- Reproduced first: two folders with one GUID both reached Active, and GUID-keyed dispatch, reload, update and disable acted on the first only, so the second folder's buttons ran the first folder's code. No data loss, so it is typed bug and stays should-v1.
- New Revit-free ModuleIdentity.FindConflict holds the rule: one GUID to one id and one folder, and one id to one GUID. The first folder in scan order owns, and a duplicate owns nothing. TASK-168 must reuse it.
- LoadModule refuses the duplicate after validation and before the gate, shadow copy and ALC, with an Error naming the owner's folder. Only earlier records count, so reloads keep the owner.
- module-naming.md and the design spec are corrected.
- 9 headless tests; the Revit 2026 smoke passed.
<!-- SECTION:FINAL_SUMMARY:END -->
