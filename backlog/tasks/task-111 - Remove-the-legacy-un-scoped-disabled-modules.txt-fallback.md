---
id: TASK-111
title: Remove the legacy un-scoped disabled-modules.txt fallback
status: Done
assignee:
  - '@claude'
created_date: '2026-07-04T20:04:00Z'
updated_date: '2026-12-09T11:05:55Z'
labels:
  - loader
  - config
  - route-to-v1
  - should-v1
milestone: m-18
dependencies: []
references:
  - src/RadKit.Revit.Core/Loader/DisabledModulesStore.cs
  - docs/conventions/core-config.md
priority: medium
type: chore
ordinal: 22900
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Decision-001: 1.0 is the first supported release and there is no 0.9.x installed base, so this task reverts to its original scope: remove the legacy fallback now, with no migration window. The year-literal modules-directory warning that the 2026-12 audit added to this task (docs/audit/2026-12/02-backlog-triage.md; 06-roadmap.md §4) is dropped; the owner fixes the dev machine's config.huml by hand before any 2025 run (docs/roadmap.md, owner step #5).

TASK-081 year-scoped the disabled-modules store (%APPDATA%\RadKit\Revit\{year}\disabled-modules.txt) with a read-fallback to the legacy un-scoped file, so that pre-MV-03 disables survived the upgrade. The fallback never expires: FileDisabledModulesStore.Load reads the legacy file whenever a year has no file of its own (src/RadKit.Revit.Core/Loader/DisabledModulesStore.cs:55-58), so a fresh year picks up years-old disables. Remove the fallback; deleting the legacy file is optional. The documented behaviour lives in docs/conventions/core-config.md and .claude/rules/loader.md; update both.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 FileDisabledModulesStore.Load reads only the year-scoped file; the legacy un-scoped disabled-modules.txt is never read (headless test, seen failing first).
- [x] #2 A year with no year-scoped file starts with no disabled modules, even when the legacy file exists (headless).
- [x] #3 docs/conventions/core-config.md and .claude/rules/loader.md drop the fallback text.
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
1. (Standard; TDD) Remove the fallback: FileDisabledModulesStore(int year) / (string path) reads and writes only the year-scoped file; DefaultPathFor takes a year. Headless tests, seen red first: with only the legacy file present, Load is empty (AC#1, AC#2); with both, Load returns the scoped set.
2. (Minor call) A loader with no year (only bare new ModuleLoader() in tests; App always passes the running year) gets SessionDisabledModulesStore: disables in memory for the loader's lifetime, no file. Otherwise a null year would still read the un-scoped file, and ~25 headless tests would keep depending on the developer's real %APPDATA% state.
3. Docs (AC#3): core-config.md, loader.md, plus the integration tests' two-path constructor calls.
4. Standard verification, plus the in-Revit tier on 2026 (LoaderIntegrationTests construct the store); inline self-review against loader.md; PR; merge on green.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
TASK-149 (bug bar, AC#2): stays a chore, not a bug. Under decision-001 there is no installed base, and 1.0 never writes the legacy un-scoped disabled-modules.txt, so the fallback cannot change a 1.0 user's behaviour: it is dead-code removal, not a fix to shipped behaviour.

2026-12-09 (Claude):
- AC#1/#2: FileDisabledModulesStore takes one path (or a year) and reads and writes only that file. FileStore_ScopedFileMissing_StartsEmpty_EvenWhenTheLegacyFileExists was seen red first (it returned the legacy GUID), then green. FileStore_ReadsAndWritesOnlyTheScopedFile also checks that the legacy file is left untouched.
- Minor call: a null year was a second route to the legacy file, because DefaultPathFor(null) was the un-scoped path. A loader with no year (only a test's bare new ModuleLoader(); App always passes the running year) now gets SessionDisabledModulesStore: in memory, no file. About 25 headless and in-Revit tests that built a bare loader were silently reading the developer's real %APPDATA% file; now they can't. DefaultPathFor takes a non-null year.
- AC#3: core-config.md says a year without its own file starts with every module enabled, and that the legacy file is never read and can be deleted. loader.md's line about tests is rewritten. A sweep of docs/, .claude/, CONTRIBUTING and README (audit and history excluded) found no other copy.
- Verification: standard verification, 788/788 on R25, R26 and R27 (the two fallback tests were replaced by four), with format, guards and ratchet clean. The in-Revit tier on 2026 (26.5.0.55) passed 32/32, including DisableThenEnable on the single-path store.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:49Z

---

P0b backlog rewrite (2026-12 audit): rescope back to the original scope (remove the legacy fallback now), m-7 -> m-18. Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-001.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The legacy un-scoped disabled-modules.txt is never read. FileDisabledModulesStore reads and writes only the running year's file, so a fresh year starts with every module enabled instead of inheriting years-old disables. A loader with no year (tests only) keeps disables in memory, so tests no longer depend on the developer's real %APPDATA% store. core-config.md and loader.md updated.

Tests: four headless store tests (the absent-scoped-file case seen red first); 788 per year; the in-Revit tier passed 32/32 on 2026.
<!-- SECTION:FINAL_SUMMARY:END -->
