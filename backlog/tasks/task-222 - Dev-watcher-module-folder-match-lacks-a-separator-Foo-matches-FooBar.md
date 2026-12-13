---
id: TASK-222
title: 'Dev watcher: module folder match lacks a separator (Foo matches FooBar)'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-08T18:22:35Z'
updated_date: '2026-12-11T07:26:07Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 33350
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-126 Pass 1 review (2026-12-08). The dev-reload watcher matches events with fullPath.StartsWith(record.DirectoryPath) and no trailing separator, so a change under a module folder FooBar also triggers module Foo's reload. Pre-existing; add the separator and a headless test.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A headless test fails when ModuleChangeRouter matches a module folder without the trailing separator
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
Research: the separator check was added by TASK-191 (PR #60, ten hours after this bug was filed), but a mutation removing it survived every router test: the existing sibling-prefix test passes through the longest-match rule because both folders are modules. Add the missing case (only the shorter folder is a module, e.g. the updater's backup folder beside it): Route and RouteRebuild return null. Mutation-check it, standard verification.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (TASK-126 finishing, 2026-12-08): Bug Fixes, should-v1, low; developer-mode hot reload only (a spurious reload of a sibling module whose folder name shares a prefix).

Plan self-approved under the owner's standing delegation (2026-12-11). Mutation (separator clause dropped): the new test fails, the other 11 pass; real code 12/12.

Learning capture: nothing to record (the test is the enforcement). No drafts.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The developer watcher's folder match is now pinned by a test that can actually fail.

## What changed
- **The fix already existed.** TASK-191 (PR #60) added the separator check this bug asked for (`ModuleChangeRouter.IsUnder`), ten hours after the bug was filed.
- **No test pinned it.** With the separator clause deleted, all 11 router tests still passed. The existing sibling-prefix test has both folders as Active modules, so the longest-match rule picks the right one regardless.
- **New test:** `Route_AFileUnderASiblingWithTheSamePrefix_RoutesNowhere_WhenOnlyTheShorterIsAModule`. Only `Alpha` is a module; the file is under `Alpha.backup-…`, which is the updater's own backup folder name. Both `Route` and `RouteRebuild` must return null.
- **No production code changed.**

## Verification
- **Mutation check:** with the separator clause dropped, the new test fails and the other 11 pass. On the real code, 12/12 pass.
- **Standard verification on 2025, 2026 and 2027:** 0 warnings, 1612/1612 headless each, format clean.
- **Not run:** the in-Revit tier and the smoke. This is a headless-only test change.
<!-- SECTION:FINAL_SUMMARY:END -->
