---
id: TASK-095
title: 'Core self-update: staged download, bootstrap apply-on-restart (UP-06)'
status: Done
assignee: []
created_date: 2026-07-02 21:25
updated_date: '2026-11-08T13:11:00Z'
labels:
  - route-to-v1
milestone: m-4
dependencies:
  - TASK-091
  - TASK-092
  - TASK-093
  - TASK-046
references:
  - plans/route-to-v1/04-update-mechanism.md
priority: medium
ordinal: 93000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Core cannot hot-swap — Revit loads RadKit.Revit.Core.dll into the default (non-collectible) context for the session. V1 scope is deliberately staged-only: check (TASK-078's version) → download via IModuleSource → validate it is a plausible Core package → stage → apply on next Revit start. Preferred application mechanism: a tiny stable RadKit.Revit.Bootstrap assembly referenced by the .addin whose only job is "apply staged core files, then load Core" — no elevation needed under the per-user bundle (TASK-093). The full loader-stub/collectible-Core redesign for in-session core hot-swap is explicitly post-V1. Pair the rollout with TASK-046 (signed Core) so 'download and run new code' isn't shipped unsigned.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Core detects a newer release, downloads and stages it, and informs the user an update will apply at next start
- [x] #2 On next Revit start the staged core is applied crash-safely before Core loads; an interrupted apply falls back to the previous version
- [x] #3 Two Revit years running concurrently cannot corrupt each other's core apply (year-scoped staging honoured)
- [x] #4 A failed/invalid staged package is quarantined with a clear message; Revit still starts with the existing Core
<!-- AC:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-07-15 19:58
---
Smoke round 1 (doc-006, 2026-07-15): S5 ✓ — RAD·kit loads via the bootstrap with no regression (the milestone's riskiest change is verified). S6 ✗: CoreUpdateStager expected Contents/{year}/ at the ZIP ROOT, but pack-bundle.ps1 zips the .bundle folder itself (ApplicationPlugins layout), so real bundle entries are RADkit.bundle/Contents/{year}/… and staging found no payload. Fixed: the stager accepts one leading root folder + backslash entry names, pinned by two new headless tests built from the real bundle's entry list; rules updated (updater.md UP-06). AC#1 pending retest R2.
---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Core self-update (UP-06): Update Modules selects RADkit.bundle-{version}.zip from any configured source and stages Contents/{year}/ (one leading root folder tolerated, wrong-year payloads rejected by the RevitAPI PEReader check). The new RadKit.Revit.Bootstrap .addin entry assembly applies the staged payload crash-safely before Core loads (journalled copy-backup → overlay → cleanup; an interrupted apply restores the previous version) and then LoadFroms Core. Verified headless (CoreUpdateStager/CoreStagedUpdate tests) and live: S5 bootstrap gate (2026-07-15) and R2 (2026-11-08, 0.9.0 → 0.9.1 applied on restart). Accepted V1 trade: overlay apply leaves dropped files behind (TASK-117 full-sync); the bootstrap cannot self-update.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. New src/RadKit.Revit.Bootstrap project (net8.0-windows, RevitAPI/UI reference packages only, sign target like Core, added to sln with all six configurations + per-year lockfiles). Bootstrap.cs (IExternalApplication): apply staged core THEN Assembly.LoadFrom(RadKit.Revit.Core.dll) and delegate OnStartup/OnShutdown via the IExternalApplication interface (no compile-time Core reference — Core.dll must not load before the apply). CoreStagedUpdate.cs is 100% Revit-free (headless-testable from SDK.Tests via ProjectReference): staged payload at Staging\core, working area Staging\core.apply\ (subdirectory, so the MODULE reconciler's *.journal sweep can never eat the core journal), plain-text bootstrap.log (no Serilog — loading any updatable dependency pre-apply would lock it). Backup by COPY (install dir never in a hole during backup), overlay-copy apply, journal steps begin/backup-done/copy-done; recovery: copy-done → cleanup, backup-done → restore previous version, begin → discard partial backup and retry; invalid staged (no Core.dll / RevitAPI major ≠ year-2000 via PEReader) → quarantine, Revit starts on the existing Core.
2. Core: GenerateAddinManifest template points at RadKit.Revit.Bootstrap.dll/Bootstrap; ProjectReference Bootstrap (deploys via existing *.dll copy; Core may call CoreStagedUpdate's public validation statics). pack-bundle.ps1 required-files gains RadKit.Revit.Bootstrap.dll.
3. Core-side check/stage: CoreBundleAssetName (RADkit.bundle-{version}.zip), CoreBundleEntry, IModuleSource.ListCoreBundlesAsync (both sources; GitHub reuses the cached releases JSON), UpdateCatalogue.GatherCoreBundlesAsync (same failure isolation), UpdateChecker.FindCoreUpdate (strictly newer than CoreVersionInfo.Current), CoreUpdateStager (extract Contents/{year} from the bundle zip, zip-slip contained, validate incl. PE year check, tmp→core swap). Null running year → core update path disabled.
4. UX: TASK-7 startup notification gains the core line; UpdateModulesCommand stages the core update on confirm and reports 'applied at next Revit start' (AC#1).
5. Headless tests: CoreBundleAssetNameTests, CoreStagedUpdateTests (apply/recovery/rollback/quarantine + PE check against the real built Core.dll), CoreUpdateStagerTests (bundle zip built from the real Core.dll bytes).
6. Smoke items (doc-006): bootstrap loads Core normally (highest-priority regression gate — the .addin entry changed), staged core applies on restart, quarantine path. Rules: updater.md UP-06 section + build.md addin/bundle deltas.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Delivered: RadKit.Revit.Bootstrap project (new .addin entry: applies staged core via CoreStagedUpdate then Assembly.LoadFroms Core and delegates IExternalApplication; zero deps beyond Revit reference assemblies; own sign target; in sln with all six configurations + both year lockfiles); CoreStagedUpdate (Revit-free, headless-pinned: overlay apply with copy-only backup, journal begin/backup-done/copy-done, crash recovery restores the previous version, quarantine incl. PEReader RevitAPI-year gate, bootstrap self-skip, plain-text bootstrap.log); Core-side CoreBundleAssetName + CoreBundleEntry + IModuleSource.ListCoreBundlesAsync (both sources; GitHub reuses cached releases JSON) + UpdateCatalogue.GatherCoreBundlesAsync + UpdateChecker.FindCoreUpdate + CoreUpdateStager (extracts Contents/{year} only, zip-slip contained, rich validation); startup notify line + Update Modules stages core with 'applies at next Revit start' messaging. pack-bundle.ps1 requires Bootstrap.dll; bundle packs + validates both years. 19 new headless tests; suite 451/451; R25/R26 Release builds + integration build + format gate green. AC#2/#3/#4 checked on the strength of the headless pins (crash fallback, year isolation via year-scoped staging + PE gate, quarantine with clear log); the in-Revit legs (bootstrap loads Core — S5 regression gate; staged apply on restart — S6) + AC#1 end-to-end queued in doc-006. Rules: updater.md UP-06 section, build.md addin/bundle deltas.

Retest R2 (user, Revit 2026, 2026-11-08): Update Modules listed 'RAD·kit Core: 0.9.0 → 0.9.1 (applies at the next Revit start)', staged it ('RAD·kit Core 0.9.1 staged — it will be applied when Revit restarts'); Staging\core present; after restart bootstrap.log 'Core update applied (14 file(s))' (Bootstrap.dll skipped as designed), About shows 0.9.1, Staging\core + core.apply removed. AC#1 verified live.
<!-- SECTION:NOTES:END -->
