---
id: TASK-252
title: Repeated update checks stack thread-pool workers blocked on a dead share
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T16:27:28Z'
updated_date: '2026-12-16T07:46:58Z'
labels:
  - post-v1
  - bug
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 90500
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-157 (production-readiness review, M-2). A FileSystemSource listing of a hung UNC share blocks a pool worker until Windows gives up (about the SMB session timeout, ~60 s); the check abandons it at 10 s and single-flight ends then, so each further Update Modules click adds another blocked worker per dead share. Past the pool minimum, injection is slow and the bound's own timer can be delayed. Low impact, self-healing. Options: start listings LongRunning (StartNew + Unwrap, and then treat a synchronous OperationCanceledException as cancelled), or a per-source in-flight guard that names a source still blocked from the last check as 'still not answering' without listing it again.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A check that finds the folder's listing still running from an earlier check joins it under its own bound and starts no other, so a dead share holds one blocked worker however often the user checks (headless)
- [x] #2 A joiner gets the listing's answer when the share comes back (headless)
- [x] #3 A finished listing is never reused: the next check lists the folder afresh (headless)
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
Task 1 (Standard, TDD): FileSystemSource.ListZipsAsync with a static in-flight map (folder key, OrdinalIgnoreCase, trailing separators trimmed) of TaskCompletionSource listings; a second caller awaits the running one with WaitAsync(its token), and a listing removes itself when it ends. ListAsync/ListAvailableAsync/ListCoreBundlesAsync become async over it. Chosen over the LongRunning option: that one moves each blocked listing off the pool but still adds one per click (minor call). Headless tests in UpdateCatalogueTests through CheckAsync with fresh sources per check over one folder (a blocking counting listZips seam); red 2/3 before (the third pins no reuse). Docs: IModuleSource contract, updater-sources.md line. Task 2: validation R25/R26/R27 + format. Review: inline against updater-sources.md. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (Claude, 2026-12-09, a minor call): post-v1. Revit stays responsive (the check returns at its bound); only pool workers are held, and they free themselves when Windows gives up on the share. Revisit if repeated checks against a dead share show up in support.

Validation: R25/R26/R27 0 warnings, headless 2070/2070 each before the rebase onto #58; after it 2074/2074 (floor 2074); format clean. Inline self-review against updater-sources.md. Smoke: not needed (a reachable source lists as before; the join only applies while a listing is running). Learning capture: updater-sources.md line. No drafts.

CI R26 failed once on the join test (2 listings, expected 1): on a busy runner the first check's pool thread started after its 200 ms bound, so the later check listed and finished first and the late thread listed afresh. Correct behaviour; the tests now wait for the first listing to start (SpinWait). Re-run 3x on R26 locally, green.

CI R25 then failed the same test at the count: the test released the share straight after starting the later check, so the listing could end before that check's pool thread looked, and it listed afresh (correct). The test now releases only once the later check has joined (its log line, via LogCapture, keyed by the test's unique folder). R25 5x green, full R25 suite 2074/2074.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Repeated update checks no longer pile up blocked threads on a dead file share. A check that finds the share's folder still being listed for an earlier check now waits on that listing and doesn't start another. Each dead share holds at most one blocked worker.

## What changed
- **The fault.** A `path` source listing a hung UNC share blocks a thread-pool worker until Windows gives up, about 60 s. The check abandons it at its 10 s bound and returns, so every further Update Modules click added another blocked worker per dead share. Past the pool minimum, thread injection slows and the bound's own timer can be late.
- **The fix.**
  - `FileSystemSource` keeps each folder's listing in flight in a static map. It is keyed by folder, case-insensitive, with trailing separators trimmed, because the commands build their sources afresh for every check.
  - A later check finds the running listing and awaits it with `WaitAsync` under its own token, so no thread is blocked. If the share comes back, that check gets the answer. If not, the source is named as not answering at the bound, as before.
  - A listing removes itself when it ends, so a finished listing is never served again.
- **Minor call: the join, not long-running listings.** The task offered two options. Running each listing on its own thread (`LongRunning`) keeps blocked listings off the pool, but still adds one per click. The join limits it to one, and lets a later check use the answer.
- **Docs.** The `IModuleSource` contract and `updater-sources.md` describe the join. The source's catch only hands the failure on to the waiting checks.

## Tests
Three headless tests through `UpdateCatalogue.CheckAsync`, each check building a new source over the same folder as the commands do, with a blocking, counting listing:
- **A second check doesn't list the folder again.** It joins, using a differently cased path.
- **A joining check gets the answer** when the share comes back.
- **A finished listing is never reused:** the next check lists afresh.

The first two were red before the change. The third pins that a finished listing is never served again.
<!-- SECTION:FINAL_SUMMARY:END -->
