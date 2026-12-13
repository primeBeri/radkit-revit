---
id: TASK-183
title: Module AGENTS.md shipped in the template, with a scripted command check
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:23Z'
updated_date: '2026-12-10T01:25:10Z'
labels:
  - must-v1
milestone: m-13
dependencies:
  - TASK-182
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: docs
ordinal: 30600
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-22: an agent working in a module repository needs the exact create, build, test, deploy and pack commands and the known gotchas, or it guesses. 05 §3 drafts the file, and a script keeps it true.

- **Tier (after decisions):** must-v1 · V1-22 · Size M · Phase P1-P2 (AC#1), P2-P3 (AC#2-3), P4 (AC#4, an RC leg) · Owner legs: the click in AC#4
- **Depends on:** N-37 (AC#1 lists its pack command). AC#1 also follows N-40 AC#2-3, whose test commands it lists (D-20), and lands before TASK-035 AC#7; AC#2-3 follow TASK-035 (CR-17); AC#4 runs on the RC
- **Decisions applied:** decision-004 (AC#1-2 cover 2025, 2026 and 2027); decision-013 (the template is the `dotnet new` package `RadKit.Revit.Templates`, so the prompt lives with the template source); decision-015 (the file shows the `OnRevitStartup` pattern, with N-35's helper if it has landed)
- **Source:** 06 §3 N-39 (02 G-15; 05 A-08, §3, §1.3; 01 P-A27, P-H10)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The template ships 05 §3's AGENTS.md, which lists the exact create, build, test, deploy and pack commands for 2025, 2026 and 2027 and the `OnRevitStartup` pattern of decision-015 (N-35's helper if it has landed), plus a `CLAUDE.md` holding only `@AGENTS.md`
- [x] #2 A script runs each listed command in a fresh instantiation, for every supported year, and all exit 0; the script runs inside TASK-035's template CI job
- [x] #3 A checklist review (not a CI step) confirms that all 28 gotchas in 05 §1.3 are covered
- [ ] #4 On the RC, an agent run adds a command; the model ID and the prompt are committed with the template source and copied into N-26; the headless suite passes, and a manual 2026 click is recorded in N-26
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
1. AC#3: review G-01..G-28 against the generated AGENTS.md/README (read-only agent); record the table in the notes.
2. AC#1: AGENTS.md gains a Create section (install at the template's version, generate, first restore per year), an explicit deploy command, a test block over every year, a marker on the one block that needs Revit, and lines for the review's gaps.
3. AC#2: Test-ModuleTemplate runs every powershell block of a fresh repository's AGENTS.md verbatim (skipping only the Revit-marked block); each must exit 0; it already runs in CI's module-template job.
4. Standard verification + Test-ModuleTemplate on every year; inline self-review. AC#4 (agent run on the RC) stays open for the RC record.
5. Learning capture; also fix updater-sources.md's paths glob (UpdateModulesFlow.cs, UpdateDownloads.cs).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
AC#3 checklist review (05 §1.3, G-01..G-28) against the generated AGENTS.md, by a read-only reviewer, then closed in AGENTS.md: covered before: G-01, 02, 03, 05, 06, 07, 08 (three years), 10, 12, 13, 14, 15, 18, 19 (RadKitPack now names and lays out the zip; RADKIT009), 24 (SDK.Testing supplies the run settings), 27, 28. Added: G-04 (now: only contract names are shared, decision-024; the gap was the version ceiling for WPF-UI and Toolkit/Extensions, a MUST line), G-09 (nested Directory.Build.props must import its parent), G-11 (never hard-cast OnRevitStartup's argument), G-16 (deploy ignores config.huml; RadKitModulesDir used as given), G-17 (placeholder with no log entry), G-20 (changed by TASK-179: a second folder with the same guid or id loads in Error as a duplicate), G-21 (misspelt type fails the module; stack needs 2-3 children), G-22 (now 256 command/link/availability slots each, ProxySlotPoolSpec.cs:24-37), G-23 (install each year's own zip), G-25 (unpublished SDK: unique prerelease, private NUGET_PACKAGES, feed in nuget.config), G-26 (ribbon changes that need a restart). All 28 covered.

AC#1: the shipped AGENTS.md (05 §3's sections, adapted: Create, Build, Test, Deploy, Package, module.huml fields, Rules, Pre-PR) lists create (install at the template's version, a new repository, a sub-module and its lockfiles), build, test, deploy and pack for every chosen year (2025/2026/2027 by default), the OnRevitStartup pattern of decision-015 (RevitHost.WhenReady + EventTracker; never hard-cast the argument), and CLAUDE.md holds only @AGENTS.md. AC#2: Test-ModuleTemplate runs each of the 7 powershell blocks of a fresh repository's AGENTS.md as written (6 run, the in-Revit block marked and skipped), all exit 0 on 2025/2026/2027; it runs in CI's module-template job. AC#3: see the review note above; all 28 covered. AC#4 open: RC-62 (agent run on the RC, the owner's 2026 click); its model ID and prompt are committed in src/RadKit.Revit.Templates/agent-run.md (not packed). Verification: Test-ModuleTemplate 60/60 on every year; standard verification 962 per year, 0 warnings, format clean. Inline self-review against templates.md. Learning: templates.md line (AGENTS.md blocks are run as written); updater.md/updater-sources.md globs fixed (they missed UpdateModulesFlow.cs and UpdateDownloads.cs).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The module template's AGENTS.md now lists every command an agent needs, and RAD·kit's CI runs them. It gains a Create section (install the template at its own version, a new repository, a sub-module and its lockfiles), an explicit deploy command, and test and deploy blocks over every chosen year; Test-ModuleTemplate runs each powershell block of a fresh repository's AGENTS.md as written, from its root, and fails on any non-zero exit (only the in-Revit block, marked '# Needs Revit', is skipped). A checklist review of 05 §1.3's 28 gotchas added twelve lines for the gaps, worded to today's code (G-22's slot pools are 256 each; G-20 is now a duplicate refusal; G-04's System./Microsoft. claim no longer holds, the real gap was the WPF-UI/Toolkit version ceiling). src/RadKit.Revit.Templates/agent-run.md holds RC-62's model ID and prompt.

Verification: Test-ModuleTemplate 60/60 on 2025/2026/2027; standard verification 962 per year, 0 warnings, format clean.

Open: AC#4, the agent run on the RC and the owner's 2026 click (RC-62). Also in this branch: updater.md and updater-sources.md load for the Update Modules flow and UpdateDownloads (their globs missed them).
<!-- SECTION:FINAL_SUMMARY:END -->
