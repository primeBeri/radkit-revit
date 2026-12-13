---
id: TASK-251
title: Two GitHub sources for the same repo race on one release cache file
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T16:13:12Z'
updated_date: '2026-12-10T04:56:03Z'
labels:
  - should-v1
  - bug
milestone: m-4
dependencies:
  - TASK-167
priority: low
type: bug
ordinal: 31310
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-157 (Direction Check). UpdateCatalogue.CreateSources derives the cache path from the repo alone, and TASK-157 made the check run sources concurrently. Two configured sources naming the same repo (different names) now read and write one .releases.cache at once (GitHubReleasesSource read/write swallow IO errors at Debug); a half-written cache with a valid ETag could be served on a 304. Fix with the GitHub hardening (TASK-167): de-duplicate sources by repo in CreateSources, key the cache by source name, or write it atomically (temp + move). Low probability: two sources for one repo is a config mistake.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 No temp file is left beside the cache after a write, whether it succeeded or failed (headless)
- [x] #2 A cache whose body is not a release list is never sent as If-None-Match and never served (headless; pins TASK-167's behaviour)
- [x] #3 A reader holding the cache file open while another source for the same repo writes it keeps reading the old listing whole: the cache is replaced (temp file, then move), never rewritten in place (headless, seen failing on WriteAllText first)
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
> **Execution:** via `Radberi-PlanExecute`. Self-approved under the owner's standing delegation.

# TASK-251: the GitHub release cache is written atomically

**Since TASK-167:**
- `ReadCache` ignores a body that is not a JSON array, so a torn cache is never served, on a 304 or as the fallback. It costs a fresh request instead.
- What is left is the write itself. Two sources naming one repo, or two same-year Revits, can interleave `File.WriteAllText`, which truncates the file and then writes it, so a reader can see it empty or half-written.

**Task 1:** Write the cache atomically
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- **The write.** `GitHubReleasesSource.WriteCache` writes to a unique temp file beside the cache (`{cache}.{guid}.tmp`), then calls `File.Move(tmp, cache, overwrite: true)`. On failure it deletes the temp file and logs at Debug, as now.
- **Scope.** Neither de-duplication by repo nor a per-name cache key: one shared cache per repo is right, since it holds the same listing.
- **Rules:** `updater-sources.md`.

**Acceptance Criteria (to add to the task):**
- **#1** Two sources naming one repo, listing concurrently many times while a reader polls the cache file, never leave the file empty or partial: every read that succeeds holds an ETag line and a JSON array. This is headless, and is seen failing on `WriteAllText` first.
- **#2** No temp file is left beside the cache after a write, whether it succeeded or failed (headless).
- **#3** A cache whose body is not a release list is never sent as `If-None-Match` and never served (headless). TASK-167 already behaves this way; this pins it.

**Task 2:** Validation: standard verification on all three years, and raise the floor.

**Task 3:** Inline self-review. The plan has three or fewer Standard tasks.

**Task 4:** Learning capture. Probably nothing.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (Claude, 2026-12-09, a minor call under the owner's delegation): should-v1, P2, placed right after TASK-167 because the same fix area (the GitHub source's cache) is open there. Two sources for one repo is a config mistake, but a corrupted cache served on a 304 is worth closing with the hardening.

From TASK-167's review: the release cache is now also the fallback (served on 403/429/5xx/no answer), so a torn cache matters more. GitHubReleasesSource.WriteCache uses File.WriteAllText, which can race a second same-year Revit or a second source on the same repo; write to a temp file and File.Move(overwrite: true). ReadCache already ignores a body that is not a JSON array, so a torn body falls back to a fresh request rather than serving garbage.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## TASK-251: the GitHub release cache is written atomically

**Problem.** Two configured sources naming one repo share one `.releases.cache`, and so do two same-year Revits. Since TASK-157 they list concurrently. `File.WriteAllText` truncates the file and then writes it, so a reader could see it empty or half-written. TASK-167 had already made `ReadCache` ignore a body that is not a JSON array, so a torn cache was never served. It still cost a fresh request, and it could have been mistaken for a refused one.

**Change.**
- **The write.** `GitHubReleasesSource.WriteCache` writes to a unique temp file beside the cache (`{cache}.{guid}.tmp`), then `File.Move(…, overwrite: true)`. A reader sees the old listing or the new one.
- **When Windows refuses.** Windows refuses to replace a file someone holds open. That write is skipped at Debug and its temp file removed. The listing is still returned, and the next check writes the cache.
- **Scope.** No de-duplication by repo and no per-name cache key: one cache per repo is right, since both sources hold the same listing.

**Minor calls:**
- A crash between the write and the move leaves one orphaned `.tmp` file, which nothing reads. Accepted.
- AC#1 was reworded to a deterministic test. A concurrency stress test passed against the old code, so it proved nothing. A reader holding the file open shows the difference every time.

**Tests.** Headless (count 1088 → 1091):
- a reader holding the cache keeps the old listing whole while another source writes (seen failing on `WriteAllText`);
- no temp file after a skipped or failed write;
- a torn body with a valid ETag is neither sent as `If-None-Match` nor served.

**Test plan, run in this session:**
- Standard verification on 2025, 2026 and 2027: builds warning-clean, headless 1091/1091 on each, format clean.
- No Revit tier: the change is a Revit-free source.

**Review.** Inline self-review against `rules/updater-sources.md` (a one-task Standard plan); no findings beyond the orphaned-temp-file call above.

**Drafts:** none.
<!-- SECTION:FINAL_SUMMARY:END -->
