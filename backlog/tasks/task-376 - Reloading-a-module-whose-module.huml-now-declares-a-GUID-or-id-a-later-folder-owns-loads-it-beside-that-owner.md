---
id: TASK-376
title: >-
  Reloading a module whose module.huml now declares a GUID or id a later folder
  owns loads it beside that owner
status: Done
assignee:
  - '@claude'
created_date: '2026-12-16T19:07:58Z'
updated_date: '2026-12-16T20:10:25Z'
labels:
  - loader
  - post-v1
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 92110
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-304 (Pass 1 review, pre-existing). Reloading an Active module, or retrying an Error owner, after its module.huml was edited to a GUID or id that a later folder owns: the record had a GUID before the load, so LoadModule checks identity against RecordsBefore only, finds no conflict, and the module loads Active beside the later owner under one GUID, with overlapping command registration. The opposite direction of TASK-304's check (a record with no GUID is checked against every other record). Fix idea: on a reload whose parsed GUID or id differs from the record's previous one, check against every other record too.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Reloading a module whose module.huml now declares the GUID or id of a module in a later folder refuses it as a duplicate, and the other module stays the owner (its reload and Disable act on it)
- [x] #2 A reload whose identity is unchanged, or changed to one no other module has, behaves as before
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
Self-approved (standing delegation). Standard, one task: in LoadModule, a load whose record had a GUID and now parses a different GUID or id claims a new identity, like a record with no GUID (TASK-304): checked against every other record, keeping no manifest when refused, the disabled list read after. Headless tests in ModuleLifecycleTests.ByFolder.cs (GUID case, id case, unique change loads), red first. Verify R25/R26/R27, format, docs; in-Revit tier (loader path); inline review against loader.md.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Verification: headless R25/R26/R27 2207/2207 (floor 2207), zero warnings; format and docs clean. In-Revit tier R26 76/76 passed. Legs 304-1 and 304-2 re-run on 2025/2026/2027: PASS. Inline review against loader.md: identity still decided before the gate, shadow copy and ALC; a refused load claiming an identity keeps no manifest (TASK-304's rule), so GUID-keyed state is touched only by the owner. A comment typo from #91 fixed. Learning capture: nothing to record (loader.md's identity line already says find by folder; the tests pin the rule).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Reloading a module whose `module.huml` now declares the GUID or id of a module in a later folder used to load it beside that owner, under one GUID, with overlapping commands. The identity check only looked at earlier folders, so that the owner keeps its identity through an ordinary reload. This change closes the case.

## Change
- **In `LoadModule`, a load that changed the record's GUID or id now claims that identity anew,** like a record with no GUID (TASK-304):
  - it is checked against every other module;
  - refused, it keeps no manifest, so no lookup by GUID or scan order reaches it, and it stays retryable by its folder;
  - the disabled list is read after its identity is settled.
- A reload with an unchanged identity is unchanged: earlier folders only. So is the scan.
- The `ModuleRecordState.Manifest` doc covers the case, and a doubled word from #91 is fixed.

## Tests
- `ModuleLifecycleTests.ByFolder.cs`, red first:
  - a Theory for the GUID and id cases: the edited module is refused with no manifest, while the other module keeps its GUID, reloads, and is the one Disable acts on;
  - a change to an identity no other module has still loads.
<!-- SECTION:FINAL_SUMMARY:END -->
