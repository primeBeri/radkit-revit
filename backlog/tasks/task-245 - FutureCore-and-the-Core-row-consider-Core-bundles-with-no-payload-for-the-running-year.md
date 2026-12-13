---
id: TASK-245
title: >-
  FutureCore and the Core row consider Core bundles with no payload for the
  running year
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T13:09:25Z'
updated_date: '2026-12-11T14:20:39Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 33490
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-159 (Production Readiness, out of scope). UpdateChecker.FindCoreUpdate does not filter Core bundles by year, so FutureCore can mark modules 'after the Core restart' for a bundle that has no Contents/{year} payload, and StageFromBundleZip later refuses it. Pre-existing for the Core row itself. Expected: only bundles that carry the running year are offered or counted as the future Core (the bundle listing may need the year list, e.g. from a sidecar).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Only Core bundles carrying the running year's payload are offered or counted as the future Core
- [x] #2 Headless test with a bundle for another year only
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
> **Execution:** via `Radberi-PlanExecute`. Worktree RadKit-s104, branch fix/task-245-core-bundle-years.

**Finding at planning:**
- A Core bundle's name (`RADkit.bundle-{version}.zip`) carries no years; only its `Contents/{year}/` folders do.
- A Core that drops a year is a newer release read by an older Core, so the signal must be one that today's Core already understands. A naming convention added now would not reach the installed base.

**Minor call** (recorded here, no public surface):
- The path source reads each bundle zip's central directory at listing time.
- For every source, a staging refusal for "no payload for this year" is remembered in that year's staging root, so the version stops being offered.
- GitHub cannot be read without downloading the bundle, so a GitHub bundle that lacks the year is offered at most once. Range reads of the central directory were considered: much more code for a rare case.

**Task 1:** Bundle years and the unsupported record
**Complexity:** Complex (the updater surface)
**Skills:** Radberi-TDD
**Description:**
- `CoreBundleEntry.RevitYears` (null means unknown).
- `FileSystemSource` fills it from the zip's entries: `[root/]Contents/{yyyy}/`. A corrupt zip leaves it unknown; the entry is kept, as a broken sidecar's is.
- `CoreUpdateStager`, when no `Contents/{year}/` payload exists: `CoreUpdateHistory.RecordUnsupported`, under the lock it already holds, never failing the refusal. It writes `core.unsupported-versions`.
- `ReadFailed` also returns those versions, as `FailedCore { NoPayload = true }`, which is `NotOffered` at once.
- `UpdateCatalogue.CheckAsync` drops bundles whose `RevitYears` lacks the running year, and every not-offered version, before `FutureCore` and the planner.
- The planner adds a note naming the version and the year (`SourceCheck.UnsupportedCores`).
- Rules: updater-core.md, updater-sources.md, updater.md.
**Acceptance Criteria:**
- A headless test with a bundle for another year only: no Core row, the bundle not counted as the future Core (a module needing it is not listed), and a note.
- The path source reads the years, including under a root folder; a corrupt zip gives unknown.
- A staging refusal for no payload records the version, which the next check does not offer.

**Task 2:** Docs and the rule
**Complexity:** Trivial
**Description:** updater-core.md names `core.unsupported-versions` beside the other two Core-owned files. Update the docs where Core updates are described.

**Task 3:** Validation
- Standard verification on every year.
- No Revit smoke: headless logic only; the staging path is already covered headless.

**Task 4:** End-of-plan review. Task 1 is Complex, so Pass 1 is the `Radberi-ProductionReadiness` agent.

**Task 5:** Learning capture (may be empty).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Review: Pass 1 (1 Important, 6 Minor) fixed and re-reviewed; Pass 2 applied in full. Smoke on 2025/2026/2027 passed (start-up check with a 2025+2026-only bundle renamed 9.9.9). Draft: the release years-marker asset (follow-up).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## Summary

A Core bundle that has no payload for the running Revit year is no longer offered to that year. It no longer counts as the "future Core" either, so it can't hold modules back until a Core restart that would never come. The bundle's name carries no years; only its `Contents/{year}/` folders do. So the evidence comes from what today's Core can see:

- **Path sources:** the listing reads the years from each bundle zip's central directory, never its payload.
  - It reads only bundles above the running Core, which is normally 0 to 2 zips.
  - A zip that is corrupt, locked (still being copied in), gone or denied leaves its years unknown. It never fails the source's listing, so the share's module updates still come through.
- **Any source, at staging:** when the stager finds no `Contents/{year}/` payload, it records the version in `core.unsupported-versions`, in that year's Staging folder, before refusing as it did before. That version is then no longer offered.
  - A failed write of the record is logged; the refusal still happens.
  - A damaged download fails earlier, when the zip is opened, so it is never recorded.
- **One rule:** `CoreBundleAssetName.TryGetPayloadEntry` is the single payload matcher for the stager and the year scan. It accepts `Contents/{year}/` bare or under one leading folder, and skips folder entries. A bundle is therefore offered for exactly the years it can be staged for.
- **Each bundle is judged on its own evidence** (`UpdateCatalogue.CheckAsync`), before `FutureCore` and the planner:
  - A copy whose zip lacks the year is dropped.
  - A record applies only to copies whose years are unknown.
  - So a share copy that shows the year is still offered when GitHub's copy was recorded, and a stale share copy never hides GitHub's.
- **The planner notes** a version only when nothing newer is offered or staged, and only when no copy of it is left:
  - Read from the zip: "RAD·kit Core 9.9.9 is not offered: its bundle has no payload for Revit 2027, so it does not support this year."
  - Recorded at staging: the same, plus the file to delete to try it again once a corrected bundle is published.

Docs: `docs/installation.md` (Core releases that don't support a year), `updater-core.md` (the record file) and `updater-sources.md`. The source rule now names a path source's per-file reads (the sidecar and a bundle's years) as allowed catches, next to the GitHub cached fallback.

## Minor calls

- **A GitHub bundle that lacks the year is offered once.** Its zip can't be read without downloading it. The first staging attempt records it, and it isn't offered again. Range reads of the central directory were considered and rejected: much more code for a rare case. TASK-321 proposes a release marker asset instead.
- **The reviewer's nit 2 was left as is:** a version could get both the "failed twice" note and a "no payload" note. Both would be true, and the case needs two different copies to disagree.

## Review

Production Readiness Pass 1 raised one Important finding, which is fixed: an unreadable bundle failed the whole path source. It also raised six Minor points, all fixed:
- read only bundles above the running Core;
- one payload matcher, since the scan and the stager disagreed on a leading `/` and on folder entries;
- judge each bundle by its own evidence;
- split the note, so only the recorded case names a file;
- four missing tests (note suppression, a record write failure, `Failures == 1`, an unreadable bundle).

The re-review confirmed every fix. Pass 2 (over 200 lines) gave eight suggestions, all applied:
- sets in the Core block;
- one note helper (text unchanged);
- an early-return matcher;
- inlined history wrappers;
- a test for a bundle still being copied in.

## Drafts

- **DRAFT-002 → TASK-321** (Ideas, post-v1, 93410, low): a `RADkit.bundle-{version}.years` asset in each release, so a GitHub check knows a bundle's years without downloading it. It needs `pack-bundle.ps1`, `release.yml` and the GitHub source to change, and it is not needed for 1.0: the staging record covers the case.

## Verification

- **Standard verification, 2025 / 2026 / 2027:** 0 warnings, 1732/1732 headless tests each, AlphaModule and BetaModule clean, format clean.
- **Revit smoke, every year** (this branch deployed): a copy of a bundle carrying only 2025 and 2026 was put in the configured path source as 9.9.9.
  - 2025 and 2026 offer the Core.
  - 2027 logs "RAD·kit Core 9.9.9 is not offered: its bundle has no payload for Revit 2027, so it does not support this year." and "All 4 module(s) and RAD·kit Core are up to date."
  - No record was written and nothing was staged. The throttle stamps were restored and the bundle removed.
- **The staging-record path** (a bundle whose zip is unreadable at listing time, then refused at staging) is covered headless. It was not driven through Update Modules in Revit.
<!-- SECTION:FINAL_SUMMARY:END -->
