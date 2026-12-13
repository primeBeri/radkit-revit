---
id: TASK-177
title: >-
  Harden `sources::`: fully qualified locations, per-instance routing, a current
  example
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:12Z'
updated_date: '2026-12-09T04:15:08Z'
labels:
  - should-v1
milestone: m-4
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: bug
ordinal: 22200
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Path locations are not checked for being fully qualified, downloads are routed by display name so two sources with the same `name:` collide (`UpdateModulesCommand.cs:146,177`), and the documented example still shows `store-url` (V1-31, V1-15).

- **Tier (after decisions):** should-v1 (bug) · V1-31, V1-15 · Size S · Phase P1 (AC#1, AC#3-4), P2 (AC#2) · Owner legs: none
- **Depends on:** none to start. AC#2 follows N-05, which restructures the same apply loop (D-17). Coordinate with TASK-117 on `store-url`
- **Decisions applied:** none
- **Source:** 06 §3 N-21 (04 T-23, DS-13, DS-02, R10)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A path location that is not fully qualified after env-var expansion is skipped, with a warning naming the entry; the check uses `Path.IsPathFullyQualified`, and `%TEMP%\\RadKitStore` still works (`CoreConfigTests.cs:77`)
- [x] #2 Duplicate display names give one start-up warning
- [x] #3 The `core-config.md` example (`:74-84`) shows a `sources::` block with a doubled-backslash UNC path and drops `store-url`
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
Plan 2026-12-09 (Claude, owner-delegated overnight run). AC#2 was split into its own task, placed in P2 after TASK-160 (N-05), because it needs N-05's restructured apply loop; this task covers the P1 ACs. TDD, headless (huml-schema.md: validation lives in UpdateSourceConfig.Validate, and CoreConfig soft-skips):
1. AC#1: Validate() rejects a path location that is not fully qualified after env-var expansion (Path.IsPathFullyQualified). Expanding inside the check matters because fallbacks run before ConfigLoader's expansion; the %TEMP% case stays green.
2. AC#3: after the skips, one warning lists every display name shared by more than one surviving entry.
3. AC#4: the core-config.md example gets a sources:: block (github-repo plus a doubled-backslash UNC path) and drops store-url.
4. Standard verification, inline self-review, PR.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Implemented (TDD; 7 tests seen failing, then green):
- UpdateSourceConfig.Validate expands env vars, then requires Path.IsPathFullyQualified. 'store', 'a\b', '\store' and 'C:store' are rejected, as is an unset %VAR%. C:\Store, UNC paths and %TEMP%\RadKitStore are accepted.
- CoreConfig.Normalize gives one warning naming every display name shared by more than one usable entry. Duplicates are not skipped, and skipped entries don't count.
- The core-config.md example now has a sources:: block (github-repo, plus a doubled-backslash UNC path) and no store-url. TheCoreConfigDocExample_LoadsWithNoProblems_AndKeepsBothSources loads the doc block itself; it failed against the old doc (0 sources) and passes now.

Decisions:
- The old AC#2 (route by instance) became TASK-237 (P2, 30350, depends on TASK-160), because it follows N-05.
- The design spec's store-url example is left to TASK-117.

Learning capture: nothing; the doc test enforces the example.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
update sources are hardened (N-21, P1 part).
- A path location that is not fully qualified after env-var expansion is skipped with a warning naming the entry; %TEMP%\RadKitStore still works.
- Two or more usable sources sharing a display name give one start-up warning naming each, because downloads are still routed by name until TASK-237 (split from this task; it follows TASK-160).
- The core-config.md example shows a sources:: block with a doubled-backslash UNC path and no store-url, and a test loads that example from the doc.
- 13 headless tests.
<!-- SECTION:FINAL_SUMMARY:END -->
