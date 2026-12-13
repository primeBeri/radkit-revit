---
id: TASK-169
title: Freeze and document asset naming; warn visibly on misnamed assets
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:56Z'
updated_date: '2026-12-09T00:56:23Z'
labels:
  - must-v1
milestone: m-4
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: task
ordinal: 21000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The asset-name rules are how every source finds module and Core zips, so they are a 1.x compatibility surface (V1-27) and an author rule (V1-40). A misnamed zip is ignored almost silently today (Debug at `FileSystemSource.cs:63`, nothing at `GitHubReleasesSource.cs:214-215`).

- **Tier (after decisions):** must-v1 · V1-27, V1-40 · Size S · Phase P1 (AC#4), P3 (AC#1-3) · Owner legs: none
- **Depends on:** none to start (AC#4). AC#1-2 write into TASK-131 AC#1's document, and TASK-131's listing then names these rules (D-02); AC#3 is one sentence inside TASK-085
- **Decisions applied:** none
- **Source:** 06 §3 N-38 (04 T-15, DS-06)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 TASK-131's compatibility document lists both asset rules, naming `UpdateAssetNameTests` and `CoreBundleAssetNameTests` as their enforcement
- [x] #2 Those tests' failure messages name the 1.x compatibility promise
- [x] #3 The author publishing guide (TASK-085) says `{id}` and `{version}` must equal the `module.huml` values
- [x] #4 A `.zip` on a source that parses under neither rule gives one Information-level warning per check, naming the file (today Debug at `FileSystemSource.cs:63` and silent at `GitHubReleasesSource.cs:214-215`)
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
1. AC#4 (Standard, TDD): a .zip that parses under neither asset rule logs one Information line per check, naming the file and both rules: FileSystemSource (Debug -> Information) and GitHubReleasesSource (silent -> Information), both in the module listing only (UpdateCatalogue.CheckAsync calls it once per source per check). Headless tests capture Serilog events through one shared sink, filtered by a per-test source name (parallel-safe).
2. AC#1-2 (Standard): compatibility.md "Asset names" section naming UpdateAssetNameTests and CoreBundleAssetNameTests; their assertions carry a failure message naming the 1.x promise.
3. AC#3 (Trivial): module-naming.md states {id}/{version} must equal module.huml; TASK-085 AC#6 (which already carries TASK-169 AC#3 into the publishing guide) names the rule exactly.
4. Validation: standard verification (R25/R26/R27 + format); Revit 2026 smoke: misnamed zip in a path source, Update Modules, read the log for one Information line.
5. Inline self-review (3 Standard/Trivial tasks) against updater.md and testing.md.
6. Learning capture (may be empty).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
AC#4: both sources log UpdateAssetName.UnrecognisedZipMessage at Information from ListAvailableAsync only (UpdateCatalogue.CheckAsync calls it once per source per check); ListCoreBundlesAsync stays silent. Template braces are doubled (Serilog holes); the tests assert the rendered rule text. Headless tests capture events through LogCapture (one sink installed for good, filtered by a per-test Source name: parallel-safe).
AC#3 (decision): the publishing guide is TASK-085's deliverable (its AC#6 already carries this AC), so the sentence went into the existing author doc module-naming.md (naming-table row + "One name is enforced") and a TASK-085 note asks the guide to reuse it.
Smoke (Revit 2026.5, developer-mode off, i.e. the users' Information level): a misnamed zip in the configured path source C:\Temp\RadKitStore gave exactly one [INF] line at the startup check, naming the file and both rules; "Update check: All 4 module(s) and RAD·kit Core are up to date." followed. Other years not launched: the change is the Revit-free Updates layer, identical per year and headless-tested on R25/R26/R27.
Verification: R25/R26/R27 697/697, 0 warnings, format clean. Learning capture: nothing passes the admission test (the brace escape is pinned by the tests).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Freezes the two update-asset name rules for 1.x and makes a misnamed asset visible.

- A `.zip` on a `path` or GitHub source that parses under neither `{id}-{version}-revit{year}.zip` nor `RADkit.bundle-{version}.zip` now gives one Information line per check, naming the file and both rules (was Debug, which users' logs drop, on `path`, and nothing on GitHub). Shared `UpdateAssetName.IsUnrecognisedZip` + `UnrecognisedZipMessage`.
- `docs/conventions/compatibility.md` gains an Asset names section naming `UpdateAssetNameTests` and `CoreBundleAssetNameTests`; their failure messages now state the 1.x promise.
- `module-naming.md` states the one enforced name, with `{id}`/`{version}` equal to `module.huml`; TASK-085's publishing guide carries it (note added there).

Verification: standard verification on R25/R26/R27 (697/697, 0 warnings, format clean); Revit 2026 smoke with a misnamed zip in a path source: one Information line at the startup check.
<!-- SECTION:FINAL_SUMMARY:END -->
