---
id: TASK-235
title: Canonicalise modules-directory once at config load
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T03:57:05Z'
updated_date: '2026-12-11T12:56:14Z'
labels:
  - should-v1
milestone: m-20
dependencies: []
priority: low
ordinal: 33470
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-191 (production-readiness review, 2026-12-09). ConfigLoader expands variables in modules-directory but never normalises it (no Path.GetFullPath). Everything keys off that exact spelling:
- ModuleRecordState.DirectoryPath (EnumerateDirectories keeps the root as written);
- DeveloperModeWatcher's timer keys and record lookups;
- the icon-refresh set.
A forward-slash or doubled-separator value works only while every comparison stays un-normalised on both sides. TASK-191 hit the first place that broke: a GetDirectoryName round-trip skipped every icon refresh. It fixed that site with a like-for-like compare (ModuleChangeRouterTests' forward-slash test). Proposal: canonicalise once in ConfigLoader (GetFullPath), with a headless test.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 modules-directory is canonicalised once at config load (separators, '.'/'..' segments, a trailing separator), with headless tests
- [x] #2 A value GetFullPath rejects never makes the config load throw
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
> **Execution:** via `Radberi-PlanExecute`. Worktree RadKit-s100, branch fix/task-235-canonical-modules-dir.

`modules-directory` is canonicalised once, in `ConfigLoader.ExpandPathTokens`, after the `{year}` and environment-variable expansion. Every consumer then keys off one spelling.

**Task 1:** Canonicalise
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- **The path:** `Path.GetFullPath`, then `Path.TrimEndingDirectorySeparator`, which keeps a root such as `C:\` intact.
- **Never throws:** a path GetFullPath rejects is kept as expanded, so the load still reports what it reports today.
- **Scope:** `log-directory` is left alone (YAGNI): nothing keys off its spelling.
- **Tests:** headless, in `CoreConfigTests`, seen failing first:
  - forward slashes, a doubled separator, `.` / `..` segments and a trailing separator all give one canonical path;
  - a root keeps its separator;
  - an unknown year keeps `{year}` literal.
- **Rules:** huml-schema.md (the config POCO).
**Acceptance Criteria:**
- `C:/Temp//RadKit/./x/../{year}/Modules/` with year 2026 loads as `C:\Temp\RadKit\2026\Modules`.
- No config value makes `Load` throw because of the canonicalisation.

**Task 2:** Docs: `core-config.md`'s `modules-directory` row says the path is canonicalised.
**Complexity:** Trivial

**Task 3:** Validation
- Standard verification on every year.
- Revit smoke on every year: leg308, plus 110-B. 110-B reads the `Loading modules from …\{year}\Modules` line.

**Task 4:** Inline self-review.
**Task 5:** Learning capture (may be empty).
<!-- SECTION:PLAN:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-09T03:57:37Z

---

Promoted from DRAFT-002 at TASK-191's finish (Claude, owner-delegated). should-v1 hardening: a single canonicalisation removes a class of path-spelling bugs before the freeze.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
`modules-directory` is now canonicalised once, at config load, so every consumer keys off one spelling of the folder:
- module records' `DirectoryPath`;
- the developer-mode watcher's timer keys and lookups;
- the icon-refresh set.

## Changes
- **`ConfigLoader.CanonicalDirectory`:**
  - `Path.TrimEndingDirectorySeparator(Path.GetFullPath(path))` gives a full path, backslashes, no `.`, `..` or doubled separator, and no trailing separator except a root's (`C:\` stays `C:\`).
  - A path GetFullPath rejects (an embedded NUL) is kept as written, so the load never throws for a value.
  - `ExpandPathTokens` applies it to `modules-directory` after the `{year}` and environment-variable expansion.
  - `log-directory` is left alone (YAGNI): nothing keys off its spelling.
- **Tests in `CoreConfigTests`, seen failing first against an identity stub:**
  - `Load_ModulesDirectory_IsCanonicalised`, 3 cases: forward slashes with `//`, `.` and `..` and a trailing slash; a trailing backslash; an unknown year keeping `{year}`.
  - `CanonicalDirectory_KeepsARootsSeparator_AndTrimsOtherTrailingOnes`, 3 cases, a UNC path among them.
  - `CanonicalDirectory_APathItCannotResolve_IsKeptAsWritten`.
- **Docs:** `core-config.md`'s `modules-directory` row.

## Verification
- **Standard on 2025, 2026 and 2027:** 0 warnings, format clean, headless 1706/1706 on each year.
- **Revit smoke on every year:**
  - leg308 (Reload Modules, Alpha Reload, Disable and Enable, the ribbon button, the log): 7/7 PASS on 2025, 2026 and 2027.
  - `110-B` (TASK-234's default-config leg, which reads `Loading modules from …\RadKit\Revit\{year}\Modules`): PASS on 2025, 2026 and 2027, with the line reading `Loading modules from C:\Users\…\RadKit\Revit\2026\Modules`..
- **Not run: the in-Revit tier.** It is a headless-tested config value; the loader is unchanged.

## Review
- **Inline self-review** against huml-schema.md: the load still never throws, and the fallbacks are unchanged; the canonical form is applied after them.
- **Learning capture:** nothing to record.
- **Drafts:** none.

## Found by CI
- **The first CI run failed on every year:** `Deserialize_PathsWithEnvVars_ExpandsAfterDeserialization` failed there and passed locally.
- **Cause:** the self-hosted runner's service account has an 8.3 short `%TEMP%` (`C:\WINDOWS\SERVIC~1\NETWOR~1\…`), and `Path.GetFullPath` expands short names. That is the right outcome here (one spelling of a folder), but the test compared against the raw expansion.
- **Fix:** the test now expects `Path.GetFullPath(expanded)` for `modules-directory`; `log-directory` is not canonicalised and keeps the raw check.
- **Reproduced locally:** with `TEMP` set to a short path, the old assertion fails and the new one passes.
<!-- SECTION:FINAL_SUMMARY:END -->
