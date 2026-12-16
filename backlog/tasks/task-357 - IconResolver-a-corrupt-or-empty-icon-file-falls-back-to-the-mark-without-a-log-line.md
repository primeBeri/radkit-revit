---
id: TASK-357
title: >-
  IconResolver: a corrupt or empty icon file falls back to the mark without a
  log line
status: Done
assignee:
  - '@claude'
created_date: '2026-12-16T00:46:35Z'
updated_date: '2026-12-16T07:17:57Z'
labels:
  - bug
  - ribbon
  - post-v1
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 90370
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-345 (Pass 1 review, O1). IconResolver.LoadFromStream swallows a decode failure and returns null, so a module icon file that exists but is corrupt or zero bytes shows the RAD·kit mark with no warning, and is decoded again on every theme switch (misses are never cached). The docs now say a missing file is logged; a corrupt one should be too: log once per file through the same _warnedMissing set, re-armed by ClearModuleCache. Also O2: GetPlaceholder's default branch returns the dark 32 px mark for an unexpected size whatever the theme; no caller passes another size today.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 An icon file that exists but is not a PNG (corrupt, zero bytes) shows the RAD·kit mark and logs one warning naming it, re-armed by ClearModuleCache (headless)
- [x] #2 It is not cached as a miss (icons.md), so a fixed file shows at the next resolve (headless)
- [x] #3 Fallback for an unexpected size returns the large mark of its own theme (O2, headless)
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
Task 1 (Standard, TDD): IconResolver.Resolve warns once per file (the warned set, renamed _warnedFiles) when an existing file fails to decode or open, with the exception attached; Fallback's default follows isDark. Headless StaFact/StaTheory tests (empty and junk bytes, fixed file shows, reload re-reports, unexpected size). Minor call: the task observed misses are decoded again on each theme switch; caching the mark for a broken file was tried and dropped, since icons.md says never cache a miss so a fixed file shows without a reload. Docs: module-manifest.md icon row; icons.md warned-set line. Task 2: validation R25/R26/R27 + format + docs. Review: inline against icons.md. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Validation: R25/R26/R27 0 warnings, headless 2071/2071 each (floor 2071); format clean; strict docs build clean; ModuleManifestReferenceTests pass after the doc edit. Inline self-review against icons.md (which caught the miss-caching; reverted). Smoke: not needed (a valid icon resolves as before; only logging and an unused size branch changed). Learning capture: icons.md's warned-set line updated. No drafts.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A module icon file that exists but is corrupt or empty now logs a warning naming it. Before, the button silently showed the RAD·kit mark.

## What changed
- **The fault.** `IconResolver.LoadFromStream` swallowed a decode failure and returned null, and `Resolve` logged nothing for it. Only a missing file was reported (TASK-345).
- **The fix.**
  - When an existing file can't be decoded or opened, `Resolve` logs once per file: "icon file {FilePath} could not be read as a PNG, so the button shows the RAD·kit mark". The exception is attached when there is one.
  - This uses the same once-per-file set as the missing-file warning, renamed `_warnedFiles`. `ClearModuleCache` re-arms both, so a reload reports a still-broken file again.
- **Minor call: no caching.** The task noted that such a file is decoded again on each theme switch. I tried caching the mark for a broken file, then dropped it: `icons.md` says never cache a miss, so that a file added or fixed in session shows without a reload. A decode of a small file on a theme switch costs little.
- **O2.** `Fallback` for an unexpected size returns the large mark of its own theme. Before, it was always the dark one. No caller passes another size today.
- **Docs and rule.** The `icon` row in `module-manifest.md` says a file that is not a PNG also logs. `icons.md` names the warned set and what it covers.

## Tests
- Headless `[StaTheory]`, with an empty file and with junk bytes: the fallback is returned and one warning names the file.
- A broken file is reported again after a reload, and shows once fixed, without a reload.
- `Fallback` follows the theme for an unexpected size.
- All were red before the change.
<!-- SECTION:FINAL_SUMMARY:END -->
