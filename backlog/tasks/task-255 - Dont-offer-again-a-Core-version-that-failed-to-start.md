---
id: TASK-255
title: Don't offer again a Core version that failed to start
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T22:23:00Z'
updated_date: '2026-12-10T02:02:19Z'
labels:
  - should-v1
milestone: m-4
dependencies: []
priority: medium
type: feature
ordinal: 30820
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-164 (Pass 1, out of scope). After a restore ('Core X did not start, so Y was restored'), the update check offers X again. Staging it repeats install, fail and restore at every restart. Suggestion: remember a Core version that failed to start, per year, in the staging root. Leave it out of the offer, or say in the offer that it failed before.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The Bootstrap is unchanged (frozen contract): Core keeps the record in its own files in the year's staging root, never a *.journal
- [x] #2 In Revit, on every installed year: a seeded record with no staged payload becomes a remembered failure at start-up, and the startup check's log names the skipped version from a path source that lists it
- [x] #3 Core remembers, per year, each failure of a Core version it staged that did not install or start (the Bootstrap restored, quarantined or refused it), and forgets it once that version or a newer one runs; a pending or deferred staged Core is not counted, nor the failing start's own run (headless, including a round trip through the real Bootstrap)
- [x] #4 The update check (startup and Update Modules) offers a version that failed once with a note that it failed before, and does not offer one that failed twice; a later version is still offered, and when nothing newer is offered or staged, the plan's note names the skipped version and how to try it again (headless)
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
Design (Core only; the Bootstrap is frozen): StageFromBundleZip writes core.staged-version (under its lock). At start-up (ReportBootstrapOutcomes step) Core settles it under the staging lock, zero wait: running > staged, or running == staged with no core.apply dir (confirmed) -> clear; running < staged with the staged payload or core.apply present -> pending, keep; otherwise -> failed: append to core.failed-versions, clear. The failed list drops versions at or below the running Core. CheckAsync drops failed versions from the bundles before FutureCore (so Core and module rows agree); SourceCheck carries the skipped ones; Plan notes one when nothing newer is offered.
1. CoreUpdateHistory (Updates/, Revit-free) + headless tests (TDD). Complex.
2. Wire: stager records; App's ReportBootstrapOutcomes step settles; StartupUpdateCheck/UpdateModulesFlow pass the failed list. Standard.
3. CheckAsync filter + SourceCheck + Plan note + tests. Standard.
4. Standard verification; Revit leg on every year (seeded record; path source with RADkit.bundle-{v}.zip; log note). 
5. Production Readiness Pass 1; updater-core.md line; learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
AC#4 Revit leg (scratch run255.ps1), this branch deployed, on 2025/2026/2027: a seeded core.staged-version 99.0.0 with no staged payload and no core.apply became a remembered failure at start-up ('RAD·kit Core 99.0.0 did not install or start; the update check no longer offers it'), the record was removed, core.failed-versions held 99.0.0, and the startup check against a path source listing RADkit.bundle-99.0.0.zip logged 'Update check: RAD·kit Core 99.0.0 is not offered: it did not install or start in Revit {year} here before...'. Every log line naming 99.0.0 is one of those two (the leg's 'no line offers' check was a case-insensitive false positive on the settle warning; fixed to -cmatch). The 2025 [ERR] is the GammaModule fixture refused by the compatibility gate (min-revit-version 2026), unrelated. Restored on every year: record, failed list, source, config and stamp.

Pass 1 (Radberi-ProductionReadiness): no Critical. I1 (a failure that is not the version's fault, e.g. a crash or a locked file mid-copy, blocked it for good) -> two strikes: a version that failed once is offered with a note; after the second failure it is not offered; installation.md says how to reset (delete core.failed-versions). ACs 1-2 reworded to match. I2 -> installation.md and RC-34 (new expectations; reset before RC-35). M1 failures written before the record is removed (test with a read-only list). M2 settle before the Bootstrap outcomes are written. M3 the stager forgets the record before replacing the staged Core. M4 no lock taken when neither file exists (leaves the abandoned flag to the reconciler). M5 the skip note compares against the staged Core too (test). M6 round trip through the real Bootstrap Apply/ConfirmStart/Apply (theory, both outcomes); layout constants in tests. Out of scope -> DRAFT-002, DRAFT-003. updater-core.md line; TASK-212 noted.

Re-run after the two-strike rework, on every year: a seeded record plus one earlier failure became the second failure, the record settled, the list held 99.0.0 twice, and the startup check noted 99.0.0 not offered in that year (it names core.failed-versions); no line offered it. Pass 2 applied (behaviour-preserving); standard verification 988/988 x3.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## Summary

A Core version that failed to install or start in a Revit year is no longer offered there over and over. Before this, the update check offered it again after every restore, so staging it again repeated the install, the failure and the restore. The Bootstrap is frozen for 1.x and records nothing Core can read, so Core keeps the record itself (`CoreUpdateHistory`, in the year's staging root):

- **`core.staged-version`** — the stager writes it after it moves a validated Core into place, and removes it (under the same lock) before replacing a staged Core.
- **Settling at start-up** — Core reads the record against the version that runs and what the Bootstrap left. It is cleared when that version or a newer one runs and is confirmed. It is kept while the Bootstrap still has work pending (the staged payload or `core.apply`). It becomes one failure when an older Core runs and the Bootstrap left neither: the staged Core was restored, quarantined or refused. This runs before the Bootstrap's outcomes are shown and never throws.
- **`core.failed-versions`** — one line per failure. Failures at or below the running Core are dropped.
- **Two strikes** — one failure may not be the version's fault (a crash, a locked file mid-copy), so a version that failed once is still offered, with a note. After a second failure the check (at startup and in Update Modules) leaves it out, so no module waits for it either. The plan's note names it and how to try again; the note is not shown when a newer Core is offered or staged. Deleting `core.failed-versions` offers it again (installation.md).

## Verification

- Standard verification: R25, R26 and R27 each build with 0 warnings and pass 988/988 headless tests; format is clean. The test-count floor is now 988.
- Headless tests: `CoreUpdateHistoryTests`, plus a round trip through the real Bootstrap (`Apply`, `ConfirmStart`, then `Apply` again) for both outcomes, plus the planner and catalogue tests.
- Revit leg run myself on 2025, 2026 and 2027, with this branch deployed. A seeded record plus one earlier failure became the second failure, the record settled, and the startup check's note named 99.0.0 as not offered in that year. No line offered it. The only log error was on 2025: the GammaModule fixture, refused by the compatibility gate, which is unrelated.

## Review

- Pass 1 (Production Readiness) found nothing Critical. Fixed:
  - I1: two strikes instead of one, with a documented reset.
  - I2: installation.md and RC-34.
  - M1: failures are written before the record is removed.
  - M2: settling runs first.
  - M3: the stager removes the old record before replacing the staged Core.
  - M4: no lock is taken when there is nothing to settle.
  - M5: the skip note also compares against a staged Core.
  - M6: the real-Bootstrap round trip.
- Pass 2 (simplification), applied:
  - the verdict now has one guard per outcome;
  - `CheckAsync` and `ReadFailed` are shorter (`GroupBy` is safe after TASK-256);
  - the doc comments are corrected.
- Rule: updater-core.md now says Core owns both files, and no sweep or prune may remove them. TASK-212 is noted.

## Found while working (triaged)

Both were pre-existing and are Bootstrap-frozen, so each is likely a documentation fix or a guard on the Core side.

- **TASK-262** (m-19, should-v1, Low): with a start-failed or copy-done journal pending, a hand reinstall gets the old backup restored over it.
- **TASK-263** (m-19, should-v1, Low): a confirmed apply whose clean-up keeps failing leaves a backup that a later apply reuses.
<!-- SECTION:FINAL_SUMMARY:END -->
