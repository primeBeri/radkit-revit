---
id: TASK-275
title: >-
  ModuleManifest.Validate accepts ids with characters Windows forbids in file
  names
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T06:38:44Z'
updated_date: '2026-12-10T08:34:10Z'
labels:
  - should-v1
  - sdk
milestone: m-20
dependencies: []
priority: low
ordinal: 31825
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-086 (Pass 1, out of scope). Validate checks Id == Path.GetFileName(Id), which lets through ':', '*', '?', '<', '>', '|' and '"' (e.g. 'ab:c', 'a*b'). The data directory's Directory.CreateDirectory then fails in OnLoad with an IO error instead of a named manifest error. Reject Path.GetInvalidFileNameChars() in Validate, with a test per character class.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Validate rejects an id containing any of Path.GetInvalidFileNameChars(), naming the id, with a test per character class
- [x] #2 Validate rejects an id that is a Windows reserved device name (CON, PRN, AUX, NUL, COM1-9, LPT1-9, any case, alone or before a dot), naming the id, with tests including near-misses that stay valid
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
> **Execution:** This plan is implemented via `Radberi-PlanExecute`. Worktree `RadKit-s56` (a sibling of the main checkout), branch `fix/task-275-id-names`. Self-approved under the owner's delegation.

**Task 1:** `ModuleManifest.Validate` rejects ids Windows cannot use as a folder name
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:** In `src/RadKit.Revit.SDK/ModuleManifest.cs`, the `id` check also rejects an id that:
- contains any of `Path.GetInvalidFileNameChars()`;
- is a reserved device name (CON, PRN, AUX, NUL, COM1–9, LPT1–9, case-insensitive), alone or before a dot.

Measured on .NET 10: `nul` fails `CreateDirectory`, and `CON`/`COM1` create folders Explorer cannot open or delete. The single error message names the id and says why. The tests go in `ModuleManifestValidationTests`, seen failing first:
- one row per character class (`: * ? < > | "` and a control character);
- reserved names, including lower case and with a suffix;
- near-misses that stay valid (`console`, `com10`, `author.con-tools`).

Rules: none specific (`huml-schema.md` covers manifest POCOs).
**Acceptance Criteria:** TASK-275 AC#1 and AC#2.

**Task 2:** Validation. Run the standard verification (all years, samples, format). No Revit tier is needed: manifest validation is headless-tested and its loader call sites are unchanged.

**Task 3:** Inline self-review of `git diff master` against `huml-schema.md` and `loader-gate.md` (three or fewer tasks, all Standard).

**Task 4:** Learning capture (may be empty).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triaged at TASK-086 finish: should-v1 because tightening id validation after the 1.0 freeze would reject modules that load today; placed right after TASK-086 (31800), which added the data directory the id names.

AC#2 added at planning (minor call under the owner's delegation): measured on .NET 10, CreateDirectory fails for 'nul' and creates Explorer-unusable folders for 'CON'/'COM1'. That is the same bug class (the id names a directory) and the same pre-freeze reason, so it goes in this one-line check rather than a second task.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## Summary

`ModuleManifest.Validate` now rejects a module `id` that Windows cannot use as a folder name. The id names the module's shadow-copy and data directories. Such an id used to pass validation and then fail in `OnLoad`, as an IO error, not a manifest error naming the id.

- **Characters:** any of `Path.GetInvalidFileNameChars()` (`< > : " | ? *`, control characters, separators) is rejected, e.g. `ab:c`, `a*b`.
- **Reserved device names (AC#2, added at planning):** `CON`, `PRN`, `AUX`, `NUL`, `COM1`–`9` and `LPT1`–`9`, in any case, alone or before a dot (`con.tools`), are rejected. Measured on .NET 10: `CreateDirectory` throws for `nul`, and creates folders Explorer cannot open or delete for `CON` and `COM1`. Same bug class, and same reason to tighten it before the 1.0 freeze, so it is in the same check.
- **One error message** says what a usable id is and names the id.
- **Docs:** `docs/conventions/module-naming.md` states the rule under the naming table. The naming convention never produces such an id.

**No SDK surface change.** The helper and the name set are private. Staged updates go through the same `Validate`, so an update carrying such an id is refused at staging.

## Test plan

- **Headless, red first:** 15 new tests failed before the fix (8 character classes, 7 reserved names). Five near-misses stay valid (`console`, `com10`, `lpt`, `author.con-tools`, `nul-check`).
- **Standard verification:** R25, R26 and R27 each run 1216 tests (floor 1216), build the samples, and pass format.
- **No Revit tier:** this is pure manifest validation, the loader call sites are unchanged, and the headless tier covers it.
- **Review:** inline self-review against `huml-schema.md` and `loader-gate.md`. `Validate` stays a pure check of manifest shape.

## Drafts

None.
<!-- SECTION:FINAL_SUMMARY:END -->
