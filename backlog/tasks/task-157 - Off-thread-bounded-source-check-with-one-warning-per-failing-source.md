---
id: TASK-157
title: Off-thread, bounded source check with one warning per failing source
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:34Z'
updated_date: '2026-12-09T16:33:24Z'
labels:
  - must-v1
milestone: m-4
dependencies:
  - TASK-156
  - TASK-158
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: bug
ordinal: 30700
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Update Modules checks its sources with no overall bound, so an unreachable UNC share or a blocked GitHub host can hang Revit (V1-13, V1-15), and a failing source can still be reported as ‘up to date’.

- **Tier (after decisions):** must-v1 (bug) · V1-13, V1-15 · Size L · Phase P2 · Owner legs: AC#1's manual leg
- **Depends on:** N-01, N-03. N-12 AC#1 builds on AC#3 (D-17)
- **Decisions applied:** decision-004 (AC#1's manual leg on 2025, 2026 and 2027)
- **Source:** 06 §3 N-02 (04 T-03, UL-08, DS-03, R3; 02 G-05; 03 CQ-05; 01 P-C08, G-6)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Update Modules runs the source check off the UI thread, behind a cancellable progress window that appears within 1 s; smoke-window leg (N-26's checklist, decision-018), on 2025, 2026 and 2027: with an unreachable UNC share and a blocked GitHub host, Revit stays responsive and the check returns within 10 s
- [x] #2 The whole check has one overall bound (default 10 s, injectable), and a blocked path listing runs on a task that can be abandoned (headless, with a blocking fake listing)
- [x] #3 Each path source is listed once per check and serves both module and Core entries (headless, with a counting seam)
- [x] #4 A failed, timed-out or abandoned source gives exactly one result warning and one log warning, and the result never says ‘up to date’ when any source failed (headless message composer)
- [x] #5 Headless tests cover `UpdateCatalogue.CreateSources` and `GatherAsync`: a throwing source while the other sources still contribute, cancellation, and a count of the sources that answered
- [x] #6 A truncated or unreadable zip gives one per-module failure line, and the installed module and the staging root are untouched (headless)
- [x] #7 The remarks in `IModuleSource.cs:13-18` and `FileSystemSource.cs:33-35` describe the threading and the bound as built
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
**Task 1:** Bounded, concurrent, abandonable check in `UpdateCatalogue.CheckAsync`
**Complexity:** Complex
**Skills:** Radberi-TDD
**Description:** Each source runs on `Task.Run` (a synchronous blocking listing, e.g. a dead UNC share, can be
  abandoned), all at once; one overall bound (`TimeSpan? bound`, default `UpdateCatalogue.DefaultBound` = 10 s) via a
  linked CTS plus `Task.WhenAny(all, Task.Delay(bound, ct))`; caller cancellation throws OCE promptly even while a
  source blocks. Unfinished sources = failed ("did not answer within 10 s"), abandoned (their late result ignored,
  late exceptions observed). `SourceCheck` gains `Failures` (name + reason); `Failed` stays (names). One log warning
  per failed source through an injectable Serilog `ILogger` (default `Log.Logger`). AC#3: `IModuleSource.ListAsync`
  (default interface method = both listings) returning `SourceListing(Modules, CoreBundles)`; `FileSystemSource`
  overrides it to enumerate the folder once (internal ctor seam `Func<string, IEnumerable<string>>` for the zip
  listing, counted in the test). Rules: updater.md, loader.md (headless seams), testing.md.
**Acceptance Criteria:**
- Headless, seen red first: a source that blocks forever is abandoned at the bound while others contribute; caller
  cancellation returns promptly with a blocked source; a throwing source + others contributing; count answered; one
  log warning per failed/timed-out source (collecting sink); `CreateSources` maps github/path, skips invalid
- A path source's folder is listed once per check and serves modules and Core bundles (counting seam)

**Task 2:** Result wording: one result warning per failing source, never "up to date" when any failed
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:** `UpdateCheckText.FailedSources` names each failed source once with its reason; `Summary` keeps
  "up to date" only when none failed. App's startup "Update check: {Summary}" log line drops to Information when the
  only problem is failed sources (each already logged once). Headless in UpdatePlannerTests.
**Acceptance Criteria:**
- Each failed source appears exactly once in Summary; "up to date" absent whenever Failures is non-empty

**Task 3:** Update Modules runs the check off the UI thread behind a cancellable progress window
**Complexity:** Complex
**Skills:** None (Revit-bound UI; rules wpf.md, updater.md, commands.md)
**Description:** `UpdateModulesCommand` shows an indeterminate, cancellable `ProgressWindow` ("Checking update
  sources…") modally (ShowDialog pumps Revit's UI thread); on Loaded it starts `Task.Run(CheckAndPlanAsync)` and the
  continuation closes the window via the dispatcher; Cancel cancels the CTS. Cancelled → "Update check cancelled."
  in the log, Result.Cancelled, no dialog. Owner via RevitWindowOwner if #84 merged, else existing SetOwner pattern.
**Acceptance Criteria:**
- Revit smoke leg on 2025/2026/2027: path source on an unreachable UNC (\\10.255.255.1\radkit) + a github-repo source
  with HTTPS_PROXY to a dead proxy: progress window within 1 s, Revit's frame answers WM_NULL during the check, the
  result dialog within ~11 s naming both sources once; Cancel closes promptly

**Task 4:** Truncated/unreadable zip (AC#6): headless test on `UpdateStaging.StageFromZip` with a truncated and a
  non-zip stream: throws, the installed module and the staging root untouched (fix if not) — Standard, Radberi-TDD
**Task 5:** Remarks in IModuleSource.cs and FileSystemSource.cs describe the threading and bound as built — Trivial
**Task 6:** Validation: standard verification; in-Revit tier 2026; Revit smoke leg (Task 3) on 2025/2026/2027; commit
**Task 7:** End-of-plan review: Radberi-ProductionReadiness Pass 1 (Complex tasks); Pass 2 if >200 lines
**Task 8:** Learning capture (may be empty)
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-09 (Claude):
- Task 1: CheckAsync asks every source at once on the thread pool, under one bound (10 s, injectable), and abandons a listing still running then. Cancelling throws at once. Each failed source gets one warning (an injectable ILogger) and a reason in SourceCheck.FailureReasons. IModuleSource.ListAsync was added; FileSystemSource lists its folder once (a counting seam). Headless tests were seen red first. The Direction Check (Sonnet) found three defects, now fixed: the WhenAll task was unobserved; the Delay timer kept running after an early answer; a source that cancelled itself was reported as 'did not answer'. Its fourth finding was a naming mismatch with the plan, left as it is. Its fifth became DRAFT-002 (two GitHub sources for one repo race on one cache file).
- Task 2: each failed source is named once with its reason, and the summary never says 'up to date' past a failure. App's summary line is a warning only when the modules were not compared.
- Task 3: ModalProgress shows a modal, cancellable progress window owned by Revit's frame. Revit leg (scratch leg157.ps1): path \\10.255.255.1\radkit plus a github-repo source behind HTTPS_PROXY=http://10.255.255.1:3128.
  - 2026: progress window at 0.12 s, 91/91 WM_NULL probes answered during the check, result at 10.29 s, Cancel closed it in 0.11 s.
  - 2027: 0.12 s, 91/91, 10.18 s, 0.11 s.
  - 2025: 0.11 s, 91/91, 10.19 s, 0.32 s.
  - Each source named once, 'the source check was cancelled' logged, exactly one warning per source per check.
- Task 4 (AC#6): a characterisation test. A truncated or non-zip download throws, and the installed module and the staging root are byte-for-byte unchanged. It passed first time: StageFromZip extracts to .tmp-* and renames only on success.
- Task 5 (AC#7): the remarks in IModuleSource, FileSystemSource and UpdateCatalogue describe the bound and the threading.
- Learning: updater.md was 8.7 KB, over its budget. Sources and the update check moved to updater-sources.md with a narrower glob; the stale sync-over-async line was rewritten; history added.

Standard verification (2026-12-09): 891/891 headless tests on R25, R26 and R27; format, CI guards and coverage ratchet pass; the floor is now 891. Merge note: PR #83 (TASK-221) raises the floor to 883 for 3 tests. Whichever of the two merges second must set 894 after its rebase.

Production-readiness review, Pass 1 (2026-12-09): no Critical, 1 Important, 8 Minor.
- Fixed:
  - I-1: one timer for the bound, cancelled synchronously before the dispose; pinned by a 20-run test, which did not reproduce the race headless.
  - M-1: the rule says 'list', not 'call'.
  - M-3: a close during the work becomes a cancel; the window pumps until the work ends; Esc presses Cancel.
  - M-7: the reason text is invariant-culture.
  - M-8: ProgressWindow's doc.
- Accepted:
  - M-4: one bound snapshot, so a source that cancels itself while another blocks is labelled 'did not answer'. A label only; GitHub's 30 s client timeout is past the bound.
  - M-6: AC#6's one-line failure message comes from UpdateModulesCommand's existing per-module catch, which is Revit-bound. The headless test covers the throw and the untouched folders.
- Moved out: M-2 to a draft (stacked blocked workers); M-5 to a note on TASK-167.
- Revit leg extended on 2026: the title-bar close (WM_CLOSE) cancels in 0.11 s, the frame answers, no result dialog, both cancels logged.
- Measured but not a check: a TCP connect to the dead proxy can outlive the cancelled request (SYN_SENT 3 s after the result), because SocketsHttpHandler runs pooled connects under its own ConnectTimeout token (runtime source, HttpConnectionPool).

Final standard verification (2026-12-09, after Pass 2): 892/892 on R25, R26 and R27; format and CI guards pass; the floor is now 892. Merge note: PR #83 adds 3 tests, so whichever merges second sets 895. Drafts triaged: TASK-251 (cache race; should-v1, after TASK-167) and TASK-252 (stacked blocked workers; post-v1).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Update Modules could hang Revit: it checked its sources one after another, on the UI thread, with no overall bound, and a dead UNC share blocks a synchronous folder listing for as long as Windows waits.

Now:
- UpdateCatalogue.CheckAsync asks every source at once, each on the thread pool, under one overall bound (UpdateCatalogue.DefaultBound, 10 s; injectable). A source still listing at the bound, even one blocked in synchronous I/O, is abandoned: its token is cancelled, its late result is dropped, and a late failure is observed. Cancelling the check throws at once.
- Each failed, timed-out or self-cancelled source gets exactly one log warning (an injectable Serilog ILogger) and a reason in SourceCheck.FailureReasons. UpdateCheckText names each failed source once, with its reason, and never says 'up to date' past a failure. App's startup summary line is a warning only when the modules were not compared.
- IModuleSource.ListAsync answers both listings; FileSystemSource lists its folder once per check.
- Update Modules runs the check through ModalProgress: a modal, cancellable progress window owned by Revit's frame, whose message loop keeps Revit responsive. Cancel, Esc or the title-bar close cancels it; the window stays up until the work ends, and an unrequested cancel is reported as a failure.
- Rules: updater.md was over budget, so the sources and update-check rules moved to updater-sources.md (narrower paths); the stale sync-over-async line was rewritten.

Tests:
- Headless, red first: abandonment at the bound, prompt cancellation with a blocked source, one warning per failed source, a self-cancelled source named as such, the bound's token cancelled before return, one folder listing, CreateSources, the wording.
- An AC#6 characterisation test: an unreadable zip leaves the installed module and the staging root untouched.
- Revit leg on 2025, 2026 and 2027: a dead UNC share plus GitHub behind a dead proxy. Progress window at ~0.12 s; every responsiveness probe answered during the check; result at ~10.2 s naming each source once; Cancel and the title-bar close each end it in ~0.1 s.
- Standard verification: 892 tests on each year.

Reviews: a Direction Check (Sonnet) on Tasks 1 and 3, then a production-readiness Pass 1 (I-1, the two-timer bound race; M-3, the window-gone UI wait) and Pass 2. Their fixes are in; deferrals are recorded on the task. Follow-ups: TASK-251, TASK-252, and a note on TASK-167.
<!-- SECTION:FINAL_SUMMARY:END -->
