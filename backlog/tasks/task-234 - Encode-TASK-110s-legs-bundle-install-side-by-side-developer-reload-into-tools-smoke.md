---
id: TASK-234
title: >-
  Encode TASK-110's legs (bundle install, side by side, developer reload) into
  tools/smoke
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T03:15:06Z'
updated_date: '2026-12-11T12:14:01Z'
labels:
  - should-v1
milestone: m-20
dependencies: []
priority: low
ordinal: 33460
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-110. Legs A, B and C were run from a session scratch script; the method is recorded in TASK-110's notes and in tools/smoke/README.md › Driving Revit unattended. Encoding them as tools/smoke/legs/task-110.ps1 would make RC-10, RC-13 and RC-50 unattended at every RC (decision-020) and in every smoke window.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 tools/smoke/legs/task-110.ps1 runs TASK-110's legs A (bundle), B (default config, side by side) and C (developer reload) unattended on every installed year
- [x] #2 The user's add-in manifest, config.huml and any installed bundle are as before after every leg, and a run that was killed mid-leg is restored by the next run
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
> **Execution:** This plan is implemented via `Radberi-PlanExecute`. Worktree RadKit-s99, branch test/task-234-legs-110.

Encode TASK-110's three legs as `tools/smoke/legs/task-110.ps1`, so RC-10 (bundle), RC-13 (side by side, a default config) and RC-50 (developer reload) run unattended.

**Safety design** (these legs touch real user files, unlike the fixture-only legs):
- A file the leg must change is moved into a holding folder, `%TEMP%\radkit-smoke-held\{year}\…`, with its original path recorded beside it. Today that means `RadKit.addin`, `config.huml`, and an existing `RADkit.bundle`. The leg's `finally` restores it.
- The harness restores anything still held before its first leg (`Restore-SmokeHeld`), so a run that was killed mid-leg never leaves Revit without its add-in or config.
- An existing per-user `RADkit.bundle` makes leg A refuse (a note, not a FAIL): it is never moved.

**Task 1:** Harness support in `RadKitSmoke.psm1`
**Complexity:** Standard
**Description:**
- `Save-SmokeHeld -Path` and `Restore-SmokeHeld` (the holding folder, idempotent), called at run start in `Invoke-RadKitSmoke.ps1`.
- `Start-SmokeRevit -AllowOtherRevit`, for the side-by-side leg only.
- `Invoke-SmokeDevReload`: posts `WM_MOUSEMOVE` nudges until the `Developer Reload` TaskDialog appears, then `TDM_CLICK_BUTTON` with `CommandLink1` (1001).
- README: the held-files section.
- Rules: `build.md` (tools/*.ps1).

**Acceptance Criteria:**
- A killed run is recovered by the next run.
- Every helper is used by a leg.

**Task 2:** `legs/task-110.ps1`
**Complexity:** Standard
**Description:**
- **110-A, bundle:** needs `artifacts\bundle\RADkit.bundle`, from `pack-bundle.ps1` (a note when it's absent).
  - Hold `RadKit.addin`, copy the bundle to `%APPDATA%\Autodesk\ApplicationPlugins`, and run a session.
  - Checks: `Core startup complete`; Core mapped from `RADkit.bundle\Contents\{year}` (the process module list); the year's Modules folder scanned; the Core panel on the RAD·kit tab.
  - Then remove the bundle and restore the add-in.
- **110-B, default config:** hold `config.huml` and run a session.
  - Checks: `config.huml` rewritten with `modules-directory` holding `{year}`, and the log scanning `{year}\Modules`.
  - Then a second year starts beside it (`-AllowOtherRevit`), when one is installed. Both run at once, each writing its own `radkit-{year}-*.log`, each scanning its own Modules folder.
  - Restore the config.
- **110-C, developer reload:** hold `config.huml` and write it with `developer-mode: true`. Install the Happy fixture and start a session.
  - Rewrite the fixture DLL in place twice, accepting the prompt each time.
  - Checks: three `Module loaded` lines for it, no `did not unload within timeout`, and a clean close.
  - Restore the config.

**Acceptance Criteria:**
- Each leg PASSes on 2025, 2026 and 2027 (110-A needs the bundle built).
- The user's add-in, config and bundle are as before after every leg (`Assert-SmokeClean` plus a hash check on the held files).

**Task 3:** Docs: the README's leg index, `rc-checklist.md` (RC-10, RC-13 and RC-50 name the leg), and `revit-manual-test-checklist`'s "scripted legs" line.
**Complexity:** Trivial

**Task 4:** Validation
- Standard verification (no product code changes, but the format check and the build still run).
- The full `Invoke-RadKitSmoke.ps1 -LegFile legs\task-110.ps1` on every year.
- One deliberately killed run, then a rerun that restores.

**Task 5:** Inline self-review against `build.md` and the smoke README's safety section.
**Task 6:** Learning capture (may be empty).
<!-- SECTION:PLAN:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-09T03:16:42Z

---

Triage (TASK-110 finish, Claude): Mop-up, should-v1, low. It saves a scripted re-run of RC-10/13/50 on each RC (decision-020). The working script is kept at the main checkout's artifacts\task-110-legs.ps1 (git-ignored), because the session scratchpad may not survive.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
TASK-110's three manual legs are now encoded as `tools/smoke/legs/task-110.ps1` and run unattended through `Invoke-RadKitSmoke.ps1 -LegFile`.

## Changes
- **110-A, the bundle:** copies the built `RADkit.bundle` (from `pack-bundle.ps1`) into `ApplicationPlugins`, with the dev `RadKit.addin` held aside.
  - Checks that Core runs from `RADkit.bundle\Contents\{year}` (the process's module list).
  - Checks that the year's Modules folder is scanned and the Core panel is on the RAD·kit tab.
  - Checks that afterwards the add-in is back and the bundle gone.
  - Refuses if the user already has a bundle installed; it never moves the user's install.
- **110-B, the default config, side by side:** `config.huml` is held aside.
  - Checks that Core rewrites it with `{year}` in `modules-directory`.
  - Another installed year then starts beside it. Each scans its own Modules folder into its own `radkit-{year}-*.log`, and this year's log has no line of the other's.
  - Checks that afterwards the user's config is byte-identical.
- **110-C, developer reload:** `config.huml` is held and rewritten with `developer-mode: true`, and the Happy fixture installed.
  - Rewrites the fixture DLL twice, and each Developer Reload prompt is accepted.
  - Checks for three `Module loaded` lines, no `did not unload within timeout`, and the user's config unchanged.
- **Harness (`RadKitSmoke.psm1`):**
  - `Save-SmokeHeld` and `Restore-SmokeHeld` keep a user file in `%TEMP%\radkit-smoke-held\{slot}`, with its origin path. `Invoke-RadKitSmoke.ps1` restores anything held at the start of every run (after a killed run) and at the end.
  - `Start-SmokeRevit -AllowOtherRevit` (side by side only).
  - `Invoke-SmokeDevReload`: `WM_MOUSEMOVE` nudges, then `TDM_CLICK_BUTTON` 1001 on the "Developer Reload" TaskDialog.
  - `Wait-SmokeLog`.
- **Docs:**
  - smoke README: the leg table, plus the safety notes on held files.
  - `rc-checklist.md`: RC-03 step 3. RC-10 gets a pre-check note, and RC-13 and RC-50 say what is scripted and what stays manual.
  - `revit-manual-test-checklist`: the scripted-legs line.

## Verification
- **Standard on 2025, 2026 and 2027:** 0 warnings, format clean, headless 1697/1697 on each year.
- **Smoke `-LegFile legs\task-110.ps1` on every year:** 110-A, 110-B, 110-C and the `year` row PASS on 2025, 2026 and 2027.
- **User files:** `config.huml` and each year's `RadKit.addin` were hashed before the work began. They are byte-identical after every run, including the mutation and the killed run.
- **Killed run:** the runner and its Revit were killed while 110-B held `config.huml`, which left Core's regenerated default in place. The next run printed "Restored …config.huml, held aside by an earlier run that did not finish", and the hashes matched again.
- **Mutation:** a copy of 110-C writing `developer-mode: false` FAILed on exactly its two reload checks (0 of 2 prompts; one `Module loaded`).

## Review
- **Inline self-review** against the smoke README's safety section: user files are only moved, never deleted, and an existing bundle is never touched.
- **Pass 2:** looked at by me, since the diff is about 260 lines of script. The "hash, hold, restore, drop if absent" pattern repeats in 110-B and 110-C; I left it inline, because each leg reads top to bottom as its manual recipe.
- **Learning capture:** nothing to record (the README carries the held-file convention).
- **Drafts:** none.
<!-- SECTION:FINAL_SUMMARY:END -->
