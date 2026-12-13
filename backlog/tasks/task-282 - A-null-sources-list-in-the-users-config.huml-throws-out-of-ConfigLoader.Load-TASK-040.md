---
id: TASK-282
title: >-
  A null sources list in the user's config.huml throws out of ConfigLoader.Load
  (TASK-040)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T14:14:41Z'
updated_date: '2026-12-12T14:19:25Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: medium
ordinal: 33596
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-175 (Pass 1 review, Out of scope). 'sources: null' in %APPDATA%\RadKit\Revit\config.huml deserialises Sources to null; CoreConfig.Normalize (Sources.Count, CoreConfig.cs ~121) then throws a NullReferenceException outside Load's try, so the LoadConfig start-up step fails and CoreStartup skips module loading. TASK-040 promises a broken config never stops the load. TASK-175 made UpdateSourceConfig.Validate null-safe (repo/location/type: null no longer throw) and guards the machine file's own null list; the user list needs Sources ??= new() before Normalize, with a test.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 'sources: null' (and any null list) in the user's config.huml loads with the list empty and no exception; a headless ConfigLoader test covers it
- [x] #2 'log-directory: null' with 'log-to-file: false' loads with no exception (the same throw, from path expansion); a headless test covers it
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
Self-approved (owner's standing delegation; usage floor ok, 19% left).
1. (Standard, TDD) CoreConfig.Normalize reads a null Sources or LogDirectory (a 'key: null' in the file) as an absent key. Normalize runs before ExpandPathTokens and every other reader. A Theory over sources, log-directory (with log-to-file false) and modules-directory (a guard; already handled) was seen failing first: NullReferenceException and ArgumentNullException.
2. Standard verification on 2025, 2026 and 2027.
3. Inline self-review. Learning capture: none expected.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Scope call (2026-12-12, minor, under the owner's delegation): AC#2 added. 'log-directory: null' with 'log-to-file: false' threw the same way, from ExpandPathTokens outside Load's try. It is the same root cause (HUML's key: null on a non-nullable property), in the same method, and breaks TASK-040's promise in the same way, so it is fixed here rather than drafted. Sources is CoreConfig's only list.

Done 2026-12-12: a Theory over sources, log-directory and modules-directory was seen failing first (NullReferenceException, ArgumentNullException). All 104 config tests pass. Standard verification: 1793/1793 on 2025, 2026 and 2027; format clean. Learning capture: one line in huml-schema.md.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## TASK-282: a key set to null in config.huml no longer stops the load

**Bug (pre-existing, found in TASK-175's review).** HUML's `key: null` sets a property to null, even one C# declares non-nullable with an initialiser. Two such keys in the user's `config.huml` threw outside `ConfigLoader.Load`'s try:
- `sources: null` threw a `NullReferenceException` in `CoreConfig.Normalize`.
- `log-directory: null` with `log-to-file: false`, where the directory isn't required, threw an `ArgumentNullException` in the path expansion.

Either way the `LoadConfig` start-up step failed and no module loaded. TASK-040 promises that a broken config never does that.

**Fix.** `CoreConfig.Normalize` reads a null `Sources` or `LogDirectory` as an absent key: an empty list, or an empty string. `Normalize` runs before the path expansion and every other reader. `modules-directory: null` was already safe, because its required check supplies the default.

**Scope call:** I added the `log-directory` case to the task (AC#2). It has the same root cause, sits in the same method and breaks the same promise. `Sources` is the config's only list.

### Test plan
- New Theory `Load_AKeyTheUserSetToNull_LoadsAsIfItWereAbsent` over `sources`, `log-directory` and `modules-directory` (the last as a guard).
  - The first two were seen failing first, with the two exceptions above.
  - All 104 config tests pass.
- Standard verification on 2025, 2026 and 2027.
- No Revit tier: the change is config parsing, reached headless. No manual checks are owed.
<!-- SECTION:FINAL_SUMMARY:END -->
