---
id: TASK-248
title: UpdateAssetName mis-parses prerelease tags with a hyphen followed by digits
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T14:03:37Z'
updated_date: '2026-12-11T14:12:16Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 33510
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-182 (Production Readiness, out of scope). UpdateAssetName.TryParse takes the right-most hyphen whose suffix parses as a SemVer, so foo-1.0.0-rc-1-revit2026.zip reads as id 'foo-1.0.0-rc', version '1'. Its doc comment says hyphenated prerelease tags are safe; only dot-separated ones (beta.1) are. RadKitPack now refuses such versions at pack time (RADKIT009); the parser and its comment should say so or handle it.
<!-- SECTION:DESCRIPTION:END -->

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
> **Execution:** via `Radberi-PlanExecute`. Worktree RadKit-s106, branch fix/task-248-asset-name-hyphens (from master
> after PR #156). Self-approved under the owner's standing delegation.

**Finding at planning:**
- `UpdateAssetName.TryParse` takes the right-most hyphen whose suffix parses as a lenient SemVer. So
  `foo-1.0.0-rc-1-revit2026.zip` reads as id `foo-1.0.0-rc`, version `1` (`"1"` ≡ `1.0.0`).
- The doc comments (class and loop), `compatibility.md:191`, the 2026-07-05 sources decision (§ naming, lines 58–60) and
  `UpdateAssetNameTests`' summary all say hyphenated prerelease tags are safe. They are not: only dot-separated ones
  are (`1.2.0-beta.1`).
- RADKIT009 mirrors the parser at pack time, so `RadKitPack` already refuses such a version, naming what sources
  would read.

**Minor call:** say so, and don't change the rule.
- Every installed Core parses names with today's rule. A different split would make new and old Cores read one
  zip differently.
- Changing it would also mean loosening the RADKIT009 mirror, which is shipped in the SDK package.
- The ambiguity is inherent in `{id}-{version}`, because both parts may contain hyphens; the pack check is where
  it is stopped.

**Task 1:** Pin the behaviour and correct the text
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- `UpdateAssetNameTests`:
  - a case pinning `foo-1.0.0-rc-1-revit2026.zip` → id `foo-1.0.0-rc`, version `1.0.0` (the parse the pack
    refuses), named for why;
  - correct the summary, and the comment on the `beta.1` case, which is a dot-separated prerelease.
- `UpdateAssetName.cs`: correct the class comment and the loop comment. Name RADKIT009 as the guard.
- `compatibility.md:191`: correct it the same way.
- The decision record: add a dated correction note. Don't rewrite the decision.
- Rules: `updater-sources.md`.
**Acceptance Criteria:**
- The new test passes against the unchanged parser and states the ambiguity in its name.
- No text in the repository still says a hyphenated prerelease tag is safe.

**Task 2:** Close TASK-247 (already fixed)
**Complexity:** Trivial
**Description:** TASK-275's id check (`ModuleManifest.cs:197`, `id is not ("." or "..")`) refuses `..`, and
`ModuleManifestValidationTests.cs:336` tests it. Close TASK-247 with that evidence.

**Task 3:** Validation: the standard verification. No Revit smoke is needed (comments, docs and a test).
**Task 4:** End-of-plan review: inline self-review (three or fewer Standard/Trivial tasks).
**Task 5:** Learning capture: expected empty.
<!-- SECTION:PLAN:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## Summary

The module asset-name rule, `{id}-{version}-revit{year}.zip`, splits at the right-most hyphen whose suffix parses as a semantic version. A prerelease tag with a hyphen before a digit therefore splits in the wrong place: `foo-1.0.0-rc-1-revit2026.zip` reads as id `foo-1.0.0-rc`, version `1`, because a short version is accepted. The parser's comments, `compatibility.md`, the sources decision and the history all said hyphenated prerelease tags were safe. Only dotted ones are, and a hyphen that no digit follows (`1.2.0-rc-beta`).

**Minor call: correct the text, not the rule.**
- Asset names are frozen for 1.x (`compatibility.md`), and every installed Core splits names this way. A different split would make Cores disagree about one zip.
- RadKitPack's RADKIT009 already mirrors the rule and refuses such a version at pack time. `Test-ConsumerModule.ps1` packs `1.0.0-rc-1` and expects RADKIT009.

**Changes:**
- The `UpdateAssetName` comments and `compatibility.md` say what the rule does with a hyphen in a prerelease tag.
- The 2026-07-05 sources decision has a dated correction note; its text is kept.
- `UpdateAssetNameTests` pins the `rc-1` split, plus a hyphen that no digit follows, which parses correctly.
- **TASK-247 closed:** an id of `..` was already refused by TASK-275's folder-name check, and tested. It is closed with that evidence.

## Verification

- Standard verification on 2025, 2026 and 2027: 0 warnings, 1716/1716 each, AlphaModule and BetaModule clean, format clean.
- No Revit smoke: comments, docs and a test only; the parser's code is unchanged.
- Review: inline self-review (two small tasks). The diff was checked against the plan's acceptance criteria, and the sweep found no other copy of the old claim.
<!-- SECTION:FINAL_SUMMARY:END -->
