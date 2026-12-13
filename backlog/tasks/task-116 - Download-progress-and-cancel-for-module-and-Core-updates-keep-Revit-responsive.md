---
id: TASK-116
title: >-
  Download progress and cancel for module and Core updates (keep Revit
  responsive)
status: Done
assignee:
  - '@claude'
created_date: '2026-07-05T10:37:00Z'
updated_date: '2026-12-11T00:50:10Z'
labels:
  - route-to-v1
  - updater
  - ux
  - should-v1
milestone: m-4
dependencies:
  - TASK-157
  - TASK-158
priority: medium
type: feature
ordinal: 33000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-45 (Should-v1). UpdateModulesCommand downloads the Core bundle (UpdateModulesCommand.cs:148) and each module zip (:179) synchronously on the Revit UI thread. A slow share or a large Core bundle freezes Revit with no feedback and no way to cancel. V1-45 requires progress and cancel. Route downloads through IProgressScope (dispatcher-pumped, with a Cancelled flag; src/RadKit.Revit.SDK/Ui/IProgressScope.cs) or a background download that hands off to the UI thread for the apply. A cancel must leave nothing half-staged: staging extracts to .tmp-* and renames atomically.

Thread safety (corrected by TASK-158): ConfigureAwait(false) only moves continuations to the thread pool; it does not make sync-over-async on the UI thread safe by itself. Nothing a worker runs may wait for the UI thread while the UI thread waits for that worker. Logging and Output writes from workers are safe because OutputState posts them (OutputStateDispatchTests). IProgressScope is not: Core's ProgressScope.Report pumps with a blocking Dispatcher.Invoke (Core/UI/ProgressScope.cs:57) and touches its window, so call it only on the UI thread. A background download reports progress by posting, and its hand-off to the UI thread for the apply is posted too, never Dispatcher.Invoke.

Do the bounded source check (TASK-157, Must-v1, V1-13) first and share its async and progress pattern; the off-UI-thread log and Output writes (TASK-158) come first too.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Module and Core bundle downloads show per-item progress (bytes or a percentage).
- [x] #2 Cancel stops the download, leaves no partial staged item (only .tmp-* folders, swept by the next reconcile) and reports "cancelled" in the Output block.
- [x] #3 Smoke-window leg, listed in TASK-146's checklist (decision-018): a run with a throttled source (slow SMB share or throttling proxy): Revit repaints and stays responsive during the download.
- [x] #4 Stage, swap and apply still run on the UI thread with no dispatcher deadlock; a headless test covers the download/cancel logic.
- [x] #5 The "download runs synchronously" bullet in .claude/rules/updater.md (line 99) is replaced.
- [x] #6 A stalled transfer is cancelled within a stated bound, while a large Core bundle over a slow link completes (headless, with a slow HttpMessageHandler; 04 E-07).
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
1. Headless download core (Updates/UpdateDownloads.DownloadAllAsync): per-item progress (bytes, total when known), cancel, a 30 s stall bound per read (a read racing Task.Delay, so even a FileStream that ignores the token is bounded), no total-time limit; GitHub source returns the response stream (owning client+response, exposing Content-Length) instead of buffering inside the source. Headless tests with a slow HttpMessageHandler and stream doubles (AC#4 logic, AC#6).
2. ModalProgress: a determinate overload with a status line; progress posted with Dispatcher.InvokeAsync, never Invoke.
3. UpdateModulesFlow.ApplyUpdates: lock probe first, then every selected item downloads behind one ModalProgress window, then Core staging and each module's StageFromZip + apply on the UI thread as today. Cancel: nothing staged, every item 'Not applied - the download was cancelled.' in the Output block (AC#2).
4. updater.md sync-download bullet replaced (AC#5); TASK-146 gets the throttled-source smoke leg (AC#3).
5. Standard verification; Pass 1 review; learning capture.
Minor calls: download everything first, then stage (a cancel leaves nothing staged at all); 'cancelled' reported as Not applied with that reason rather than a new outcome.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Verification at c5e4dc6: standard verification green on R25/R26/R27 (1407 tests each, 0 warnings, format clean). Review: Pass 1 found 2 Important (I1 synchronous open escaped the bound, red-checked; I2 size cap) and 7 Minor, all fixed; re-check PASS once the late-cancel test was made to fail without its fix; Pass 2 applied all five simplifications. Minor calls: download everything, then stage (a cancel stages nothing); 'cancelled' is Not applied with a reason, not a new outcome; the lock probe is released during the download (advisory, as before); no task for the GitHub Accept header on asset downloads (harmless) nor for FileSystemSource's synchronous open (bounded by UpdateDownloads now). Drafts from this task: none. AC#1, AC#2 and AC#4 are proven headless only (progress, cancel, bound); the window, the Output text and the absence of a dispatcher deadlock are owed in Revit, blocked until this machine's Autodesk sign-in is renewed: the merge is held for that, as for PR #124. AC#3's leg is listed in TASK-146; its run is in the smoke window.

In Revit 2026 (Claude, 2026-12-11, this branch with master merged, deployed): Update Modules over the GitHub test source through a local CONNECT proxy throttled to 100 KB/s (HTTPS_PROXY for Revit only), the Core row only. Leg A: the progress window showed 'RAD·kit Core 1.0.0-test.1: 0.6 of 12.4 MB (4%)' at +6 s and '1.1 of 12.4 MB (9%)' at +12 s (AC#1); Cancel gave 'Not applied, left as it is: the download was cancelled, so nothing was installed.' in the results and the Output, the log 'Update Modules: the download was cancelled', and Staging gained nothing (AC#2). Leg B at 1 MB/s: 30% at +4 s, then 'Staged for restart', Staging\core and core.staged-version written; Revit closed normally afterwards, no dispatcher deadlock (AC#4). The staged test Core and its record were removed before any restart. The in-Revit NUnit tier was not needed: nothing in it covers this flow. Standard verification on the merged branch: below.

Standard verification with master ce9b12f merged (2026-12-11): 1431 tests on R25/R26/R27, 0 warnings, format clean; AlphaModule and BetaModule build on every year.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:51Z

---

P0b backlog rewrite (2026-12 audit): update (progress and cancel, V1-45; 06 AC#6), m-7 -> m-4. Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Update Modules no longer downloads on Revit's UI thread.

**Downloads:** `UpdateDownloads.DownloadAllAsync` (Updates layer, Revit-free) downloads every selected item before anything is staged, behind a determinate modal progress window that has Cancel. The status reads, for example, "acme.foo 1.2.0 (2 of 3): 1.4 of 3.0 MB (47%)".
- **Stall bound:** every open and every read races a 30 s bound. That includes a path source's synchronous `File.OpenRead` on a share that has gone away, which ignores the token. There is no total-time limit.
- **Size cap:** 512 MB per item, checked against the declared size and against the bytes received. At most 64 MB is reserved up front.
- **Failures and cancel:** a failing item fails alone, and a cancel discards everything.
- **GitHub:** the source streams the body (`HttpDownloadStream`) instead of buffering it inside itself, where `HttpClient.Timeout` never covered it.

**UI thread:** progress reaches the window through one pending `Dispatcher.InvokeAsync` at Background priority. It never uses `Dispatcher.Invoke` and never starves repaint or input. Stage, swap and apply still run on the UI thread, after the downloads. As a result:
- a cancel installs nothing, and Staging gains nothing, not even a `.tmp-*` folder;
- every item reports "Not applied — left as it is: the download was cancelled, so nothing was installed."

**Rules:** `updater.md` and `updater-sources.md` are updated, with a history entry.

**Review:**
- Pass 1 found 2 Important and 7 Minor issues, all fixed. I1 (a synchronous open escaped the bound) was red-checked.
- The re-check passed, after making a test fail without its fix.
- Pass 2: five simplifications applied.

**Minor calls:**
- Download everything first, then stage.
- Cancel is reported as Not applied with a reason, not as a new outcome.
- The staging-lock probe is released during the download (advisory, as before).
- I raised no task for the GitHub `Accept` header on asset downloads, which is harmless.

**Verification:**
- Standard verification on R25, R26 and R27 is green.
- **Owed:** the in-Revit tier (the window, the Output text, no dispatcher deadlock) is blocked until this machine's Autodesk account is signed in again, so the merge is held, as for PR #124. AC#3's throttled-source leg is listed in TASK-146 for the smoke window.
<!-- SECTION:FINAL_SUMMARY:END -->
