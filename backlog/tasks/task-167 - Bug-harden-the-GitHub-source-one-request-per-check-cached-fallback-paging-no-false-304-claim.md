---
id: TASK-167
title: >-
  Bug: harden the GitHub source (one request per check, cached fallback, paging,
  no false 304 claim)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:53Z'
updated_date: '2026-12-10T04:08:59Z'
labels:
  - must-v1
milestone: m-4
dependencies:
  - TASK-157
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: bug
ordinal: 31300
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The GitHub source can send more than one releases request per check, has no cached fallback on a rate limit, sees only the first page of releases, and is documented as making free unauthenticated 304 requests, which is not true (V1-16, V1-31).

- **Tier (after decisions):** must-v1 (bug) · V1-16, V1-31 · Size M · Phase P2 · Owner legs: none
- **Depends on:** N-02 (AC#1 builds on N-02 AC#3's single listing per source, the same `UpdateCatalogue` refactor, D-17)
- **Decisions applied:** none
- **Source:** 06 §3 N-12 (04 T-14, DS-04, R7; 02 G-06; 05 R-18)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 One check, covering modules and Core together, sends exactly one releases request per GitHub source (the headless handler counts 1)
- [x] #2 On a 403, a 429 or a network failure with a cached body present, the source serves the cached catalogue and raises one warning naming the source, adding the reset time when `X-RateLimit-Reset` is present (headless)
- [x] #3 With more than 30 releases, `per_page=100` plus `Link`-header paging, up to a fixed bound, still offers each module's newest asset (headless, two pages)
- [x] #4 No text still claims that an unauthenticated 304 is free: not `GitHubReleasesSource.cs:20-23,55`, `rules/updater.md`, the update-sources decision record (`:103-107`) or TASK-123
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
> **Execution:** This plan is implemented via `Radberi-PlanExecute`. Self-approved under the owner's standing delegation.

# TASK-167: harden the GitHub source

Worktree from master after PR #99 merges.

**Research (master, 2026-12-10):**
- `GitHubReleasesSource` does not override `IModuleSource.ListAsync`, so the default calls `ListAvailableAsync`
  and `ListCoreBundlesAsync`, each fetching the releases list. That is two requests per check (AC#1).
- `FetchReleasesJsonAsync` calls `EnsureSuccessStatusCode` on 403/429 and does not catch network failures, so a rate
  limit loses the whole source even with a cached body (AC#2). The cache is written only with an ETag.
- `?per_page=30` with no paging (AC#3).
- 304 claims: `GitHubReleasesSource.cs:22`, `.claude/rules/updater-sources.md:34`,
  `docs/decisions/2026-07-05-update-sources-model.md:107`. TASK-123 already carries the correction in its
  description, but its AC#3 still expects a 304 answer; reword it to record the cost (AC#4).

**Task 1:** One request per check (AC#1)
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:** Override `ListAsync` in `GitHubReleasesSource`: fetch the releases once and parse both module
entries and Core bundles from that one body. Headless: the existing `FakeHandler` counts requests, and a
`UpdateCatalogue.CheckAsync` over the source counts 1. Rules: updater-sources.md.
**Acceptance Criteria:** A headless test, seen failing first, counts exactly one releases request for a check.

**Task 2:** Cached fallback on a rate limit or network failure (AC#2)
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- On 403, 429 or an `HttpRequestException` (not a cancellation), with a cached body present: serve the cached body
  and log one warning naming the source. When `X-RateLimit-Reset` is present, add the reset time (UTC,
  `DateTimeOffset.FromUnixTimeSeconds`).
- With no cache, throw as now, so the check names the source as failed.
- The cache keeps a body even without an ETag (an empty ETag line), and sends `If-None-Match` only when it has
  one.
- An optional `ILogger` ctor parameter is the test seam for the one warning, defaulting to `Log.Logger`.
**Acceptance Criteria:** Headless, seen failing first, all with the cache present: 403 with a reset header, 429, and a
network failure each serve the cache with one warning; the reset time appears for the 403. With no cache, the
source still fails.

**Task 3:** Paging (AC#3)
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- Request `per_page=100`, then follow the `Link` header's `rel="next"` up to a fixed bound (`MaxPages = 5`, so 500
  releases), merging the pages' arrays into one JSON array, which is what is cached.
- The conditional request covers page 1 only: on a 304, serve the cached merged body; on a 200, refetch the
  following pages.
- If a later page fails: with a cache, fall back to it as in Task 2; without one, throw.
**Acceptance Criteria:** Headless, seen failing first: two pages, with a module's newest asset on page 2, offer
that asset; `per_page=100` is in the URL; the bound stops a `Link` chain that never ends.

**Task 4:** The 304 claims (AC#4)
**Complexity:** Trivial
**Description:** Correct the three texts so they say the ETag saves bandwidth, and that unauthenticated 304s still
count against the rate limit. Reword TASK-123's AC#3 to record the request count and the `X-RateLimit-Remaining`
cost, without claiming the 304 is free. Check `.claude/history/` for the old claim and leave its history as
written.

**Task 5:** Validation: standard verification on all three years, format, coverage ratchet. No Revit smoke: the
source is Revit-free and its live run is TASK-123's.
**Task 6:** End-of-plan review: four Standard/Trivial tasks (more than three), so Pass 1 by the agent; Pass 2
above about 200 lines.
**Task 7:** Learning capture; finish (drafts, floor, summary, PR).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
From TASK-157's review (M-5), 2026-12-09: the source check now has one 10 s bound, and GitHubReleasesSource does not override IModuleSource.ListAsync. Each check therefore makes two sequential requests (modules, Core bundles) inside the bound, so a slow but working GitHub (~5 s per request) is named 'did not answer'. Overriding ListAsync to fetch once and parse both is about five lines, and makes 'one request per check' more pressing. See also DRAFT-002: two sources for one repo race on the cache file.

When paging lands (AC#3), update the module template's AGENTS.md line 'RAD·kit reads a repository's latest 30 releases' (src/RadKit.Revit.Templates/content/radkit-family/AGENTS.md, Package and release; TASK-261's release.yml makes one release per module version, so a family repository reaches 30 sooner).

Pass 1 fixes: validate every page (and the cached body) as a JSON array before caching or serving; a listing deadline (DefaultBound - 2 s) inside the check's bound, so a slow GitHub falls back rather than being abandoned, and without a cache it is a named timeout; never fall back once the caller cancelled. Minor call (I3): a cache-served source is reported (SourceListing.FromCache → SourceCheck.ServedFromCache → UpdateCheckText.SourceProblems, renamed from FailedSources) and the check never says 'up to date', as the decision record requires; it still counts as answered for the 6-hour stamp (checking sooner cannot beat the rate limit), recorded in the decision record. Not done: M5 (serving pages 1..k when a later page fails without a cache) — failing the source is the honest default. Atomic cache write noted on TASK-251.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## TASK-167: harden the GitHub source

**Problem.** `GitHubReleasesSource` had four problems:
- It sent two releases requests per check: the default `IModuleSource.ListAsync` called both listing methods.
- When GitHub refused (403/429) or could not be reached, the source failed even with a cached listing.
- It read only the first 30 releases.
- The source, the rule and the decision record claimed that an unauthenticated 304 does not count against the rate limit. GitHub exempts a 304 only for authenticated requests.

**Change.**
- **One request per check:** `ListAsync` is overridden to parse modules and Core bundles from one fetch.
- **Cached fallback:**
  - **When it applies.** A 403, a 429, a 5xx, a 200 that is not a JSON release list (a proxy's or captive portal's page), or no answer within the listing deadline. The deadline is `DefaultBound − 2 s`, inside the check's own bound, so a slow GitHub falls back rather than being abandoned.
  - **What it does.** It serves the cached listing, with one warning naming the source and, from `X-RateLimit-Reset`, when the limit resets; `ResetAt` is logged as a property.
  - **When it never applies.** A 404 (repository gone or private), or once the caller has cancelled (the check's bound or the user).
  - **Without a cache,** the refusal names its status and the reset time, and the deadline is a named timeout.
- **The cache:**
  - It is kept without an ETag too, and `If-None-Match` is sent only when there is one.
  - Every page is validated before it is cached, and a cached body that is not a release list is ignored.
- **Paging:** `per_page=100`, following the `Link` header's next page (tolerant `rel` match) up to `MaxPages` (5), on `api.github.com` only. The pages are merged into the one cached listing; the ETag stands for page 1.
- **Honest reporting:**
  - A source served from its cache sets `SourceListing.FromCache`, which `CheckAsync` collects into `SourceCheck.ServedFromCache`.
  - `UpdateCheckText.SourceProblems` (renamed from `FailedSources`) adds "Listed from the last answer of X (…); an update published since may not be listed."
  - The check never says "up to date" while any source was served from its cache.
- **Docs:**
  - The 304 claim is corrected in the source, `rules/updater-sources.md` and the update-sources decision record. TASK-123 already carried the correction.
  - The rule now names the fallback as the one try/catch inside a source.

**Minor calls (recorded on the task):**
- A cache-served source still counts as answered for the 6-hour stamp, because checking sooner cannot beat the rate limit. Recorded in the decision record.
- When a later page fails without a cache, the source fails rather than serving the pages it has read.
- The atomic cache write is noted on TASK-251, which owns the cache-file race.

**Tests.** Headless (count 1066 → 1081):
- one request per check through `CheckAsync`;
- the fallback on 403 with the reset time, on 429 with a cache written without an ETag, on a network failure, on a 5xx, on a non-JSON 200 (cache left unchanged), on a page-2 refusal (cache kept), and on the listing deadline;
- no fallback on a 404 or after the caller cancelled, before or during the request;
- no cache gives a named timeout;
- two pages, an endless `Link` chain stopped at the bound, an off-API link not followed, and a 304 serving the merged multi-page listing;
- the check names a cache-served source and does not say "up to date".

**Test plan, run in this session:**
- Standard verification on 2025, 2026 and 2027: builds warning-clean, headless 1081/1081 on each, format clean.
- The coverage ratchet passed at the first commit (`Updates` gained tests since).
- No Revit tier: the source is Revit-free. The live GitHub run is TASK-123.

**Review.**
- Pass 1 (Radberi-ProductionReadiness) found four Important issues, all fixed:
  - a non-JSON 200 poisoned the cache;
  - the timeout fallback could never fire inside the 10 s bound;
  - a cache-served check could say "up to date";
  - the rule contradicted the code.
- The Minor findings are fixed, except M5 (declined) and the atomic write (TASK-251).
- The re-check passed. Pass 2 applied: culture-proof reset time, a shared `WithReset`, a named `rel` matcher, and tighter tests.

**Drafts:** none.
<!-- SECTION:FINAL_SUMMARY:END -->
