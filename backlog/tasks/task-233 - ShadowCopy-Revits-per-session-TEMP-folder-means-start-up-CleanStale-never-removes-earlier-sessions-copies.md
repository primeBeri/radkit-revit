---
id: TASK-233
title: >-
  ShadowCopy: Revit's per-session TEMP folder means start-up CleanStale never
  removes earlier sessions' copies
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T02:54:35Z'
updated_date: '2026-12-11T11:39:09Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: medium
type: bug
ordinal: 33450
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-110 leg A (Release R25 bundle on 2025.5, 2026-12-09).

Every Revit session runs with its own TEMP folder, %TEMP%\{guid}\. That holds for 2025, 2026 and 2027, whether Revit is started by hand, by the smoke harness or by ricaun. Revit does not delete the folder when it exits. ShadowCopyHelper builds ShadowCopyBaseRoot from Path.GetTempPath(), so each session's copies land in %TEMP%\{guid}\RadKit\ShadowCopy\{year}\. Start-up CleanStale(year) looks only in the new session's empty folder, so it never removes anything. loader.md calls it "the backstop", but it has never run against an earlier session's folder.

Measured on the dev machine: 446 Revit sessions since 2026-05-12 left RadKit copies, 42 MB in all. Each session holds one copy per module (the sample modules are about 25 KB each); a module with real dependencies would leave megabytes per session. Seen in the process module list: AlphaModule.dll was mapped from %TEMP%\81afc0fc-…\RadKit\ShadowCopy\2025\alpha-module-…\.

Year scoping still holds (AC#3 of TASK-110 passes). Nothing breaks; only disk use grows.

Fix direction (decide in the plan): anchor the shadow root outside the per-session folder, e.g. %LOCALAPPDATA%\RadKit\Revit\{year}\ShadowCopy, or the user-level TEMP. Keep CleanStale(null) a no-op and TryDeleteCopy's containment check. A one-off sweep of the old %TEMP%\{guid}\RadKit trees is optional. Also update docs that name %TEMP%\RadKit\ShadowCopy\{year}: loader.md, the rc-checklist and the smoke README.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The shadow root is the same path in every Revit session of a year, so start-up CleanStale removes the previous session's copies (headless test on the root resolution, in-Revit or smoke evidence on a second start)
- [x] #2 Docs that name the shadow path are updated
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
> **Execution:** This plan is implemented via `Radberi-PlanExecute`. Worktree RadKit-s97, branch fix/task-233-shadow-root.

Decision: the shadow root moves to the user-level TEMP. When `Path.GetTempPath()` ends in a GUID-named folder (Revit's per-session `%TEMP%\{guid}\`), its parent is used.
- **Rejected: `%LOCALAPPDATA%`.** The headless tests' leaked copies (TASK-208) would move there, out of Disk Cleanup's reach.
- **Unchanged:** `CleanStale(null)` stays a no-op, and `TryDeleteCopy`'s containment check stays.
- **Skipped:** the optional one-off sweep of old `%TEMP%\{guid}\RadKit` trees. Revit leaves those per-session folders behind itself, and the leftovers are pre-1.0 dev machines only.

**Task 1:** `RadKitPaths.UserTemp(tempPath)`, and `ShadowCopyBase` built on it
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- In `src/Shared/RadKitPaths.cs` (linked into Core and the Bootstrap; System only), as a pure function:
  - a GUID-named last segment → its parent;
  - any other path → unchanged;
  - with or without a trailing separator.
- Headless tests in `RadKitPathsTests`.
- Rules: `loader.md`, `loader-gate.md`, `testing.md`.

**Acceptance Criteria:**
- TASK-233 AC#1, headless part: the tests are seen failing first.
- Two Revit sessions' TEMPs resolve to one root.

**Task 2:** Docs, after #148 merges (it edits the same RC-checklist paragraph)
**Complexity:** Trivial
**Description:** `core-config.md`, `rc-checklist.md`, `tools/smoke/README.md`, and the design spec's shadow-path line.

**Task 3:** Validation
- Standard verification on every year.
- In-Revit tier.
- Smoke on every year: start Revit twice in a row. After the first exits, its `{pid}` folder is under `%TEMP%\RadKit\ShadowCopy\{year}`; the second start's `CleanStale` removes it, and the second's own folder is there.

**Task 4:** Inline self-review against `loader.md` and `testing.md`.
**Task 5:** Learning capture (may be empty).
<!-- SECTION:PLAN:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-09T03:14:26Z

---

Two notes. (1) doc-004 (RV1-D) once saw copies in the plain %TEMP%\RadKit\ShadowCopy\2026\ on a normal launch, so the per-session TEMP may have come with a Revit point release. The plan should confirm it on a hand-started Revit of each year before choosing the fix. Every RadKit-holding {guid} folder here dates from 2026-05-12 or later. (2) docs/conventions/core-config.md:34 also names the path.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Shadow copies now live under the user's TEMP, the same folder in every Revit session, so start-up `CleanStale` finally removes the copies earlier sessions left behind. Before, Revit gave each session its own `%TEMP%\{guid}\` and the copies piled up: 446 sessions and 42 MB on the dev machine.

## Changes
- **`RadKitPaths.UserTemp(tempPath)`** (linked source, Core and Bootstrap): a GUID-named last folder (Revit's per-session TEMP) is dropped, and any other path is returned unchanged. `ShadowCopyBase` is built on it: `%TEMP%\RadKit\ShadowCopy` under the user's TEMP.
- **Decision recorded in the plan:**
  - user-level TEMP, not `%LOCALAPPDATA%`: the headless tests' leaked copies (TASK-208) would have moved there, out of Disk Cleanup's reach;
  - `CleanStale(null)` stays a no-op, and `TryDeleteCopy`'s containment check is unchanged;
  - no one-off sweep of the old `%TEMP%\{guid}\RadKit` trees: Revit leaves those per-session folders behind itself, and only pre-1.0 machines have them.
- **Docs:** `core-config.md`, the RC checklist, `tools/smoke/README.md`, and the design spec's shadow-path line.

## Verification
- **Standard on 2025, 2026 and 2027:** 0 warnings, format clean, headless 1697/1697 on each year.
- **In-Revit:** 56/56 on each year. The first run failed one test on every year: `Load_WithTheRunningYear_PassesTheRevitApiGate_AndScopesTheShadowCopyToThatYear` built its expected root by hand from `Path.GetTempPath()`, which inside Revit is the per-session folder. It now asserts that precondition (Revit's TEMP is a GUID folder) and expects the copy under its parent, the in-process evidence for AC#1.
- **Revit smoke on every year** (scratch leg, two starts in a row): 5/5 PASS on 2025, 2026 and 2027, run twice (before and after the rebase).
  1. The first session maps AlphaModule.dll from `%TEMP%\RadKit\ShadowCopy\{year}\{pid1}\`.
  2. After it exits, the folder is still there.
  3. The second start removes it.
  4. The second session maps from its own `{pid2}` folder in the same root.
  5. No shadow-copy warnings in the log.
- **Headless:** `RadKitPathsTests` adds 7 cases, seen failing to compile first:
  - a GUID folder, with or without a trailing separator, is dropped;
  - plain TEMP, a numbered RDP-session TEMP and a drive path are unchanged;
  - two sessions' TEMPs give one root;
  - the base sits under the user's TEMP.

## Review
- **Inline self-review** against `loader.md` (per-pid folders, the age gate and the containment check are unchanged) and `testing.md`.
- **Sweep:** no other product code builds a path from `GetTempPath`.
- **Learning capture:** nothing to record; the path is built in one place and pinned by `RadKitPathsTests`.
- **Drafts:** none.
<!-- SECTION:FINAL_SUMMARY:END -->
