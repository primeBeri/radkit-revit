---
id: TASK-278
title: >-
  Install from file: say 'reinstall' or 'downgrade' and confirm, when the zip is
  not newer than what is installed
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T10:52:55Z'
updated_date: '2026-12-16T16:47:45Z'
labels:
  - post-v1
milestone: m-21
dependencies: []
priority: low
type: feature
ordinal: 93300
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner suggestion from the TASK-168 manual check (2026-12-10): installing a zip of the version already installed reinstalls it in place without asking, and the message says 'Updated'. Reinstalling must stay possible: it is the documented repair for a module whose module.huml no longer parses (UpdateChecker's note says to reinstall with Install from file). But a person who picked the wrong zip gets no warning, and nothing distinguishes a repair from an update.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Installing a zip whose version equals the installed one asks to reinstall, naming the module and version, and cancelling changes nothing
- [x] #2 Installing a zip older than the installed version asks to downgrade, naming both versions
- [x] #3 The result message says Reinstalled or Downgraded rather than Updated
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
Task 1 (Standard): InstallFromFileStage compares versions and asks through a confirmReplace callback; ReplaceKind on StagedInstall; Relabel to new Reinstalled/Downgraded outcomes; the flow's TaskDialog; headless tests red then green. Task 2: verification on three years, format, docs; Revit check of the three cases. Review: inline. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Revit 2026 check (a one-off UIA leg with BetaModule, restored afterwards): the same version asked 'Reinstall beta-module 1.0.0?'; No gave 'Not applied — 1.0.0 was left as it is (reinstall not confirmed)'. An older zip asked 'Install an older version of beta-module?' naming 0.0.1 and 1.0.0; No left it. The same version with Yes gave 'beta-module: Reinstalled — 'beta-module' reinstalled, version 1.0.0.'. Verification: R25/R26/R27 2163/2163, zero warnings; format and docs clean. Inline review against updater.md: clean; its Install-from-file line now names the confirmation. Learning capture: that rule line only.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Add from zip file asks before a reinstall or a downgrade, and says what it did.

## Why
A zip of the installed version, or an older one, was applied without asking, and the result said "Updated". Reinstalling must stay possible, since it is the repair for a damaged module. But someone who picked the wrong zip got no warning.

## Change
- `InstallFromFileStage.Stage` compares the zip's version with the installed one (`SemVersion`).
  - The same version asks "Reinstall {id} {version}?".
  - An older one asks "Install an older version of {id}?", naming both versions.
  - The answer comes from a new `confirmReplace` callback. No, or no one to ask, discards the staged copy and changes nothing ("{version} was left as it is (reinstall/downgrade not confirmed)"), as the repair question already did; that shared path is now `NotConfirmed`.
  - A newer version, or a version that doesn't parse, asks nothing, as before.
- `StagedInstall.Kind` (`ReplaceKind`) carries the decision to the apply. `InstallFromFileStage.Relabel` turns an applied update into `Reinstalled` or `Downgraded`, two new `UpdateItemOutcome` members, and rewords the loader's "updated to". A rollback, a staged-for-restart or a failure keeps its own outcome.
- `InstallFromFileFlow` shows the question as a TaskDialog with No as the default.
- `ModuleLoader.UpdateModule`, which Update Modules shares, is unchanged.
- `docs/installation.md` describes the questions; `updater.md`'s Install-from-file line names the confirmation.

## Tests
- `UpdateStagingTests`, 10 new:
  - a newer zip asks nothing;
  - the same or an older version, declined, changes nothing and names the versions;
  - confirmed, it is applied as Reinstall or Downgrade;
  - a reinstall with no one to ask installs nothing;
  - the relabelled result and the summary;
  - a reinstall that rolled back keeps its outcome.
- They failed against a stub first.
<!-- SECTION:FINAL_SUMMARY:END -->
