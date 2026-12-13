---
id: TASK-110
title: >-
  Revit 2025 runtime verification: R25 bundle smoke on 2025.5, side by side with
  2026.5, in-Revit tier on 2025.5 and 2026.5 (year-aware)
status: Done
assignee:
  - '@claude'
created_date: '2026-07-04T20:04:00Z'
updated_date: '2026-12-09T03:16:54Z'
labels:
  - route-to-v1
  - testing
  - manual
  - must-v1
milestone: m-18
dependencies: []
references:
  - >-
    backlog/docs/testing/rv1-d-manual-log/doc-004 -
    RV1-D-Manual-Tests-Actions-Log.md
  - .claude/rules/build.md
priority: high
ordinal: 21400
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
RV1-D delivered Revit 2025 on the build side only. The dev machine now has Revit 2025.5 (Revit.exe 25.5.10.17) and 2026.5, so the blocker is gone. The first 2025.5 session (2026-12-06) is not a valid smoke: it ran beside 2026 and scanned the 2026 Modules folder, because the dev %APPDATA%\RadKit\Revit\config.huml still holds the pre-TASK-081 year literal (00 V1-03; the default is now {year}, CoreConfig.cs:62). The owner fixes the dev config by hand before any 2025 run (decision-001: there is no 0.9.x installed base, so no migration or warning is built; docs/roadmap.md, owner step #5).

The committed Fixtures/sample.rvt is 2026-format (TASK-027), and Revit cannot open newer models. Every in-Revit test uses new ModuleLoader() with no year (LoaderIntegrationTests.cs:42 and others), so year-aware behaviour is untested in Revit. This task is the 2025 leg of V1-01/02/03/24/29 and feeds the V1-30 RC record.

Revit 2027 is in 1.0 (decision-004). Its runtime legs (bundle smoke, side by side with 2025 and 2026, the in-Revit tier) belong to the Revit 2027 support task (TASK-154), not this one.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Precondition recorded: the dev config.huml uses {year}, fixed by hand (decision-001), before any 2025 run.
- [x] #2 The Release R25 bundle (pack-bundle.ps1) is installed on 2025.5: Core loads, the ribbon builds and commands dispatch. The Revit build number is recorded.
- [x] #3 Year-scoped state lands under the 2025 subtrees (Modules, ShadowCopy, Staging, disabled-modules list).
- [x] #4 2025.5 and 2026.5 run side by side from a fresh default config: each year scans its own Modules folder (V1-03), and disabling a module in one year does not affect the other.
- [x] #5 A sample model that Revit 2025 can open is committed (a 2025-format sample.rvt usable by both years, or per-year fixtures), and the document-dependent in-Revit tests run, not Ignored, on 2025.
- [x] #6 At least one in-Revit test constructs the loader with the running year and asserts the year-scoped paths and the RevitAPI-major gate.
- [x] #7 tools/run-integration-tests.ps1 -Configuration "Debug R25" and "Debug R26" report 0 failed and 0 ignored on 2025.5 and 2026.5. Build numbers and pass/fail/ignored counts are recorded in the RC record.
- [x] #8 A manual rebuild-and-reload of a module on 2025.5 logs no "did not unload within timeout" warning (V1-24).
- [x] #9 run-integration-tests.ps1 accepts a configuration/year switch
- [x] #10 In-Revit tests that touch the disabled-modules store use a temporary store through the existing seam, never the real %APPDATA% store (03 CQ-08).
- [x] #11 A missing Core tab is a failing precondition in RibbonIntegrationTests, not Assert.Ignore (03 CQ-08).
- [x] #12 tools/run-integration-tests.ps1 emits a TRX and records the Revit build number (03 CQ-08).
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
Slice for owner step #7 (2026-12-07), within the owner-confirmed scope:
1. AC#1: record the precondition. The dev config.huml modules-directory reads {year} (owner, verified 2026-12-07).
2. AC#5: replace Fixtures/sample.rvt with the owner's 2025-format model, built from a blank project with no links. Inspect it for embedded user-profile paths, and re-save from outside the profile if needed.
3. Update the three places that call the model 2026-format: the Ignore message in RibbonIntegrationTests, .claude/rules/integration-testing.md and the run-integration-tests.ps1 header.
4. Verify: standard verification on both years, then the in-Revit tier on Debug R25 (document tests run, not Ignored) and on Debug R26 (the 2025 file opens there).

Slice 2026-12-09 (Claude, owner-delegated overnight run). Covers the remaining ACs except what needs the owner.
1. Code:
   - AC#6: two in-Revit tests that build the loader with the running year. One checks the RevitAPI gate passes and the shadow copy sits under ShadowCopy\{year}. The other checks that year+1 is refused by the DLL's RevitAPI reference, before any copy or ALC.
   - AC#10: the disable/enable test uses a temporary FileDisabledModulesStore through the seam; rules loader.md and integration-testing.md are rewritten to match.
   - AC#11: a missing Core tab is a failing precondition.
   - AC#12: the runner writes a TRX to artifacts\integration named with the year and the Revit build, and prints the build.
2. AC#7: run-integration-tests on Debug R25, R26 and R27, with counts and builds recorded in the RC record (doc-008), after PR #54 lands.
3. Runtime legs, Claude-run without rvt-mcp scripts:
   - AC#2: Release R25 bundle on 2025.5; Core loads, the ribbon builds, About dispatches via UIA.
   - AC#3: year-scoped state under the 2025 subtrees.
   - AC#4: 2025 and 2026 side by side from a fresh default config, with a disable in one year not affecting the other.
   - AC#8: a developer-mode rebuild-and-reload on 2025.5 with no unload-timeout warning.
4. Standard verification; inline self-review against loader.md, integration-testing.md and testing.md; PR.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-07-04 (RV1-E delivery): AC#4 done — tools/run-integration-tests.ps1 now takes -Configuration 'Debug R25' (mirrors run-tests.ps1; the ricaun adapter follows the configuration's RevitAPI pin). ACs #1–#3 need a live Revit 2025 (not on the dev machine) — folded into the batched manual actions in doc-005, including the RV1-E bundle's 2025 component smoke.

AC#1: the dev config.huml modules-directory reads %APPDATA%\RadKit\Revit\{year}\Modules (the owner fixed it by hand on 2026-12-07; read back from line 4 the same day).

AC#5 (2026-12-07): Fixtures/sample.rvt replaced by the owner's model.
- The model: built from a blank project in Revit 2025.5. It has no links and is not workshared. Format 2025, 1.8 MB (was 2026-format, 19 MB).
- Re-saved from a Revit started with TEMP=C:\temp\revit-tmp, into C:\temp. The first save carried the owner's username in the save path and the Temp path; the re-saved file contains no user-profile path and no personal markers.
- In-Revit tier, tools/run-integration-tests.ps1, Viewer mode, Revit 2025 build 20261019_1515 (x64): 12/12 passed, 0 skipped. Availability_GatesPerPreset_AcrossDocumentState opens the model: 3 s.
- Same tier on Revit 2026 build 20260731_1210 (x64): 12/12 passed, 0 skipped. The model test takes 4 s there: the upgrade on open.

Found on the first 2025 run (AC#7's scope): UpdateModule_SwapsInSession_AndCollectsTheOldAlc failed with "Module requires Revit 2026 or newer". All three fixture modules declared min-revit-version: 2026. The load tests never noticed, because they build ModuleLoader without a year (AC#6). UpdateStaging gates on the running year. The fixtures now declare 2025, and the rerun gave the counts above.

AC#7 is not checked yet. The runs show 0 failed and 0 ignored on both years, but the counts and build numbers go in the RC record, which does not exist yet (TASK-146).

Standard verification after both changes: both builds 0 warnings; 490/490 headless tests on 2025 and on 2026; format check clean.

DRAFT-002 captures the question about the old Autodesk-derived model in git history, for the review before going public.

TASK-109 (decision-023): RAD·kit targets net10.0-windows on every year, so Revit builds before 2025.5 and 2026.5 (.NET 8) cannot load it at all, and they fail with Revit's own load error. Measured: a net10 build runs on 2025.5 (25.5.10, .NET 10.0.15) with net8-built modules. State the floor where users see it.

Correction, 2026-12-08, after the TASK-109 review: the Bootstrap stays net8.0-windows on 2025 and 2026, and TASK-165 makes it show a floor message on a pre-.5 build. The rest of RAD·kit is net10. So a pre-.5 build gets RAD·kit's message, not Revit's raw load error, which was inferred anyway: no pre-.5 host was available.

2026-12-09 (Claude, overnight run). Evidence is in doc-008, smoke window 1.

In-Revit tier (AC#7), with TRX files from run-integration-tests.ps1 (AC#12):
- Debug R25 on 2025.5 (build 25.5.10.17), Debug R26 on 2026.5 (26.5.0.55), Debug R27 on 2027.3 (27.3.0.28).
- Each run: 23 total, 23 executed, 23 passed, 0 failed, 0 not executed.
- Each TRX's storage path is that year's bin folder.
- The new year tests (AC#6) also prove that the host and the build year match: a wrong Revit would fail the RevitAPI-major gate.

AC#2/3 (leg A): the Release R25 bundle from pack-bundle.ps1, on the dev machine with the dev add-in moved aside.
- Core loaded from RADkit.bundle\Contents\2025, and "Core startup complete: 19 steps succeeded".
- The RAD·kit tab shows the Core panel (read through UIA). About dispatched: "Version 0.9.1. 4 modules loaded, 1 failed". The failure is the owner's GammaModule, which the min-revit-version gate refused on 2025 as intended.
- The loader scanned %APPDATA%\RadKit\Revit\2025\Modules.
- The process module list shows AlphaModule.dll and BetaModule.dll mapped from ...\RadKit\ShadowCopy\2025\{id}-{ms}\.
- A Disable in Module Management wrote 2025\disabled-modules.txt and left the 2026 list untouched.

AC#4 (leg B): the config was deleted, and Core rewrote it with the default modules-directory ({year}).
- 2025 and 2026 ran at the same time. 2025 scanned 2025\Modules (main log) and 2026 scanned 2026\Modules (radkit-*_001.log, TASK-231).
- Module Management showed Beta Disabled in 2025 and Active in 2026 at the same time.

AC#8 (leg C): developer-mode on 2025.5, in a fresh session where rvt-mcp ran no script.
- Two rebuild-and-reload rounds: the AlphaModule build, then the deployed DLL rewritten. Each prompt was accepted.
- 3 "Module loaded: alpha-module" lines (start-up plus two reloads), 0 "did not unload within timeout", and Revit closed cleanly.

Found while running:
- TASK-233 (Bug Fixes, should-v1, medium): Revit runs each session with its own %TEMP%\{guid}\, which it leaves behind. Shadow copies therefore pile up (446 sessions, 42 MB here), and start-up CleanStale never reaches them.
- DRAFT-002 duplicated TASK-208 (headless tests leaking copies into the plain TEMP root) and is archived, with the 948-directory count added to TASK-208.

Unattended-Revit gotchas are recorded in tools/smoke/README.md: the TaskDialog caption prefix, TDM_CLICK_BUTTON for command links, input nudges for ExternalEvents, the per-session TEMP, and Module Management row geometry.

The leg script was session scratch, not committed. Encoding these legs into the smoke harness is TASK-232's kind of follow-up.

Correction: TASK-232 is the diagnostics dump, not leg encoding. Encoding these legs is DRAFT-002.

DRAFT-002 was promoted to TASK-234 (Mop-up, should-v1, low).
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:48Z

---

P0b backlog rewrite (2026-12 audit): update (2025 leg of V1-01/02/03/24/29; 06 AC#10-12). Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-001, decision-004.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Revit 2025 runtime verification is complete. All 12 ACs are met, and all were run by Claude (the owner delegated this overnight).

Code:
- Two in-Revit tests build the loader with the running year (AC#6):
  - With the running year: the RevitAPI gate passes and the shadow copy sits in that year's subtree.
  - With the following year: the DLL's RevitAPI reference refuses the module before any copy or ALC.
- The disable/enable test injects a temp FileDisabledModulesStore and never touches the user's %APPDATA% list (AC#10). The scrub helper is gone, and loader.md and integration-testing.md now say this.
- A missing RAD·kit tab fails the ribbon tests instead of ignoring them (AC#11).
- run-integration-tests.ps1 writes a TRX to artifacts\integration (named with the configuration, the year and the Revit build) and prints the build (AC#12).

Runtime, recorded in doc-008 (smoke window 1, now complete):
- In-Revit tier on 2025.5, 2026.5 and 2027.3: 23/23 each, 0 failed, 0 not executed (AC#7).
- The Release R25 bundle on 2025.5: Core from Contents\2025 with 19 steps, the ribbon and About; Modules, shadow copies and the disabled list are all 2025-scoped (AC#2, #3).
- 2025 and 2026 side by side from a fresh default config, with the disable state isolated per year (AC#4).
- Two developer-mode reloads on 2025.5 with no unload timeout (AC#8).

Found:
- TASK-233 (Bug Fixes, should-v1, medium): Revit's per-session %TEMP%\{guid}\ means start-up CleanStale never cleans earlier sessions' shadow copies (446 sessions, 42 MB here).
- TASK-234 (Mop-up, should-v1, low): encode these legs into tools/smoke.
- The duplicate of TASK-208 was archived.

Learning: tools/smoke/README.md › Driving Revit unattended covers the TaskDialog caption prefix, TDM_CLICK_BUTTON, input nudges for ExternalEvents, the per-session TEMP and Module Management row geometry.

Verification: standard verification on 2025, 2026 and 2027 (709/709 each, 0 warnings, format clean), plus the in-Revit tier and the runtime legs above. Inline self-review against loader.md, integration-testing.md and testing.md.
<!-- SECTION:FINAL_SUMMARY:END -->
