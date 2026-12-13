---
id: TASK-123
title: >-
  Live end-to-end check of the GitHub releases update source on Revit 2025, 2026
  and 2027 (public test repository)
status: Done
assignee:
  - '@claude'
created_date: '2026-11-08T13:17:00Z'
updated_date: '2026-12-10T12:52:55Z'
labels:
  - updater
  - route-to-v1
  - manual
  - must-v1
milestone: m-4
dependencies:
  - TASK-091
  - TASK-167
references:
  - docs/decisions/2026-07-05-update-sources-model.md
priority: high
type: task
ordinal: 31400
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-16 (Must-v1) acceptance. GitHubReleasesSource is pinned headless with canned responses (TASK-091), but no live GitHub run has been possible: the repository is private and has no release (00:33). Correction to the original premise: GitHub exempts a conditional 304 from the primary rate limit only for authorised requests (00 V1-16 cites the REST best-practices page), and this source is unauthenticated (GitHubReleasesSource.cs:20-23). The ETag cache saves bandwidth, not rate limit. Each check currently fetches the list twice (:49, :56); the hardening fix is TASK-167. Record the real request cost rather than assume it.

Where it runs (decision-012): release candidates are GitHub prereleases, which the GitHub source ignores (GitHubReleasesSource.cs:17-18), so the live legs run against a separate public test repository, seeded with AlphaModule's per-year zips (TASK-182) and more than 30 releases. A leg run on this repository waits until it is public (decision-002, TASK-148).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A public GitHub release in the public test repository (decision-012) carries {id}-{version}-revit2025.zip, {id}-{version}-revit2026.zip, {id}-{version}-revit2027.zip and RADkit.bundle-{version}.zip.
- [x] #2 On Revit 2025.5, 2026.5 and 2027 with a github-repo source, the startup check lists the update in the Output window, and Update Modules installs the module update and stages the Core bundle. Results go in the RC record.
- [x] #3 Each check makes exactly one releases request per source (debug log or proxy capture). A repeat check within the hour is answered 304 from the ETag cache, and its rate-limit cost (X-RateLimit-Remaining) is recorded.
- [x] #4 With the unauthenticated limit exhausted (or a 403 simulated), the check falls back to the cached catalogue with one warning.
- [x] #5 A repository with more than 30 releases still offers each module's newest asset.
- [x] #6 Behaviour behind the Windows system proxy is verified, or documented as a limitation in the admin guide (with the UNC-mirror recommendation).
- [x] #7 Asset downloads through browser_download_url succeed via GitHub's redirect with the source's default headers (GitHubReleasesSource.cs:68,86; 04 E-03).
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
1. Repository and release (AC#1). Create public primeBeri/radkit-update-test (README: test releases only, not for use). Pack alpha-module 1.0.1 for 2025/2026/2027 with -t:RadKitPack against master's SDK (0.9.1), then build the Core at Version 1.0.0-alpha.test.1 (a 1.0.0 prerelease: master's Unshipped API needs a major) with the deploy redirected to a scratch AppData, and pack-bundle.ps1 -SkipBuild. Publish one non-prerelease release with the four assets via gh. Deviation from the MANUAL-CHECKS wording: uploaded with gh, not the template's release.yml, because AlphaModule builds against the in-repo SDK and no published SDK package covers 2027; only the zips go public, no source.
2. Per-year leg (AC#2, AC#7), 2025, 2026, 2027 in turn, script live123.ps1 built on run237.ps1 and the uia159/uia160 drivers: config set aside with one github-repo source, throttle stamp aside; start Revit (Load Once); the startup check's Output block lists alpha-module 1.0.1 and Core 1.0.0-alpha.test.1; Update Modules installs alpha 1.0.1 (download via browser_download_url's redirect) and stages the Core; restart: the Bootstrap applies and confirms the Core; close; redeploy master for that year and put config, stamp and cache back.
3. AC#3 on 2026: unauthenticated X-RateLimit-Remaining read (rate_limit endpoint, free) before and after each check; first check 200 and cached, a repeat 304 served from the cache (Debug line with developer-mode for that session), each costing one request.
4. AC#5: publish alpha-module 1.0.2, then 100 asset-less filler releases, so 1.0.2 sits on page 2 of 100-per-page listings; a check offers 1.0.2 (two requests).
5. AC#4: exhaust the unauthenticated limit from this machine, then a check falls back to the cached listing with one warning naming the reset time, and never says up to date.
6. AC#6: verify the source honours a proxy (HTTPS_PROXY to a local logging proxy) and document the system-proxy behaviour and the UNC-mirror recommendation; the true Windows system-proxy leg is the owner's (MANUAL-CHECKS).
7. Records: RC record (doc-008) RC-42 results with build numbers; task notes; drafts for anything found. No product code expected; if a bug is found it becomes a task, not a fix on this branch.
8. Standard verification if anything compiles changes; inline review; learning capture; finish (PR, merge on green).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Blocked (2026-12-10) on an owner decision, MANUAL-CHECKS §2 item 3: may Claude create the public test repository (decision-012), e.g. primeBeri/radkit-update-test, and publish test releases of AlphaModule and test Core bundles there? Its legs are RC-42 in smoke window 2a. TASK-167 (one request per check, fallback, paging) and TASK-261 (the module template's release.yml) are done, so the public repository is the only missing piece. Skipped in order until answered.

Owner answer (MANUAL-CHECKS §2 item 3, 2026-12-10): Yes. Claude may create the public repository primeBeri/radkit-update-test and publish there only test releases of the sample AlphaModule and test Core bundles, through the module template's release.yml. Unblocked; the system-proxy leg (AC#6) still needs the owner.

2026-12-10, Claude. Public test repository primeBeri/radkit-update-test created (README: test fixture, do not install). Release test-1: alpha-module-1.0.1-revit2025/2026/2027.zip (RadKitPack) and RADkit.bundle-1.0.0-test.1.zip (pack-bundle.ps1 over a worktree build at Version 1.0.0-test.1: the API policy needs major 1 while the SDK's Unshipped has *REMOVED* lines). Deviation: uploaded with gh, not the template's release.yml, because a generated repository restores RadKit.Revit.SDK from NuGet, which is not published; TASK-261 AC#4 stays open for it. Every asset was built with DebugType=none after a clean and scanned for identifying strings (0 hits): a normal build embeds the build machine's absolute paths (DRAFT-002).
Legs (scratchpad live123.ps1 / live123b.ps1; RC record window 2a, RC-42.1-6), Revit 25.5.10.17, 26.5.0.55, 27.3.0.28, each year restored afterwards to Core 0.9.1, alpha-module 1.0.0 and the original config:
- AC#2/#7, all three years: Output lists 'RAD·kit Core: 0.9.1 → 1.0.0-test.1 (from primeBeri/radkit-update-test) — applies at the next Revit start' and 'alpha-module: 1.0.0 → 1.0.1'; Update Modules: Core 'Staged for restart', alpha-module 'Updated' and loaded in session; next start 'Core update at start-up: RAD·kit Core 1.0.0-test.1 was installed, replacing 0.9.1' and 'All N module(s) and RAD·kit Core are up to date.' Downloads follow the 302 to release-assets.githubusercontent.com.
- AC#3, all three years: X-RateLimit-Remaining (from /rate_limit, which is free) fell by one per check: start-up check, Update Modules' re-check, next start's check (2025: 50→49→48→47). The re-check within the hour was a 304: the cache file (ETag first line) was not rewritten. An unauthenticated 304 still costs one, as updater-sources.md says.
- AC#5, 2026: test-2 (alpha-module 1.0.2) behind 100 asset-less filler releases (102 in all): 1.0.2 and the Core bundle, both on page 2, are offered; two requests (Link rel=next on api.github.com/repositories/{id}, followed).
- AC#4, 2026: limit used up (remaining 0): one [WRN] 'Update source primeBeri/radkit-update-test: GitHub refused the request (403 rate limit exceeded); using the releases it listed last time. Its rate limit resets at 2026-12-10 13:31 UTC.'; the check lists both updates and says 'Listed from the last answer of …', never up to date. (The script's first filter also matched the [INF] summary line that restates the reason; one warning on reading the log.)
- AC#6, 2026: Revit started with HTTPS_PROXY at a local logging CONNECT proxy: the releases request tunnelled through it (CONNECT api.github.com:443) and the check succeeded. The .NET default proxy reads these variables first and the user's Windows proxy settings otherwise (dotnet docs, HttpClient.DefaultProxy). docs/installation.md gains 'GitHub sources behind a proxy or a shared address': hosts, proxy behaviour, a credentialed proxy unsupported in 1.0, the shared 60/h limit and the UNC-mirror recommendation; trust-model.md links it. The Internet Options leg is in MANUAL-CHECKS for the owner (it changes every app's proxy).

Draft triage: DRAFT-002 promoted to TASK-280 (Bug Fixes, should-v1, bug, ordinal 33490, Medium): the SDK packaging ships in 1.0 and every author publishing from their own machine would leak their user path, so it is fixed before the freeze and before TASK-148 publishes anything.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:52Z

---

P0b backlog rewrite (2026-12 audit): update (live V1-16 acceptance on every supported year; 06 AC#7). Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-012, decision-002, decision-004.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Live end-to-end check of the GitHub releases source against a real public repository, on Revit 2025.5, 2026.5 and 2027.3. No product code changed; every acceptance criterion passed on the shipped code.

What was done:
- Created the public test repository primeBeri/radkit-update-test (README: test fixture, do not install). Release test-1 carries alpha-module 1.0.1 for 2025/2026/2027 and RADkit.bundle-1.0.0-test.1.zip; test-2 carries alpha-module 1.0.2 behind 100 asset-less filler releases. Uploaded with gh: the module template's release.yml needs RadKit.Revit.SDK on NuGet, so TASK-261 AC#4 waits for TASK-148.
- AC#2/#7 (all years): the start-up check lists the module and Core rows in Output; Update Modules updates alpha-module in session and stages the Core; the next start's Bootstrap installs Core 1.0.0-test.1, and the check then says everything is up to date. Downloads follow GitHub's 302 to release-assets.githubusercontent.com.
- AC#3 (all years): one releases request per check (X-RateLimit-Remaining down by one each time); the re-check within the hour is a 304 served from the ETag cache, and still costs one request unauthenticated.
- AC#4 (2026): with the limit used up, the check lists the updates from the cache with one warning naming the source, the 403 and the reset time, and never says up to date.
- AC#5 (2026): releases on page 2 (102 releases) are still offered, in two requests.
- AC#6: the environment proxy is verified (the request tunnelled through a local logging proxy and the check succeeded). docs/installation.md gains 'GitHub sources behind a proxy or a shared address': the hosts to allow, how the .NET default proxy chooses (environment first, then the Windows proxy settings), proxies that ask for credentials unsupported in 1.0, the shared 60-requests-an-hour limit, and the UNC-mirror recommendation. trust-model.md links to it.
- Results are in the RC record, smoke window 2a, RC-42.1–6. Each year was restored afterwards.

Found: every packed module zip and Core bundle embeds the build machine's absolute paths (PDB path, SourceLink map). The public assets here were built without symbols after a clean and scanned clean. The fix is TASK-280.

Verification: standard verification on R25, R26 and R27 (0 warnings, 1240/1240 tests each, samples, format).

Owed: the owner may optionally let Claude run the Windows system-proxy leg (MANUAL-CHECKS §3 item 6); the docs already satisfy AC#6.
<!-- SECTION:FINAL_SUMMARY:END -->
