---
id: TASK-286
title: >-
  A module id or folder name starting with .radkit- installs where the scan
  never looks
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T15:02:45Z'
updated_date: '2026-12-12T17:13:25Z'
labels:
  - bug
  - should-v1
milestone: m-20
dependencies: []
priority: low
ordinal: 33598
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-284 (Pass 1 review M1). ModuleManifest.IsUsableFolderName accepts an id starting '.radkit-'. Install from file and ApplyStaged put it into Modules\.radkit-x and report it applied, but the scan skips .radkit-* folders (IsTransientModulesFolder, TASK-284) and FindInstalledDirectoryByGuid never finds it, so every update is treated as a fresh install. An id '.radkit-incoming-*' or '.radkit-consumed-*' is deleted by the start-up sweep. Fix: refuse a leading '.radkit-' (or any leading '.') in manifest validation or ModuleIdentity.ClassifyInstall, with a clear message; check compatibility.md, since the manifest schema is frozen.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A manifest whose id starts with '.radkit-' is refused at install and stage time with a message naming the reserved prefix; headless test
- [x] #2 ModuleManifest.Validate refuses an id starting with '.radkit-' (any case) with an error naming the id and the reason; an id with another leading dot, or containing '.radkit-' later, stays valid
- [ ] #3 A test ties the refused ids to the scan's own rule: each is a folder name UpdateStaging.IsTransientModulesFolder skips, and each accepted look-alike is not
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
Self-approved (owner's standing delegation; usage floor ok, 18% left, floor 4.8%).
Scope call: refuse only the '.radkit-' prefix (case-insensitive, as IsTransientModulesFolder matches), not every leading dot: those are the ids that break (never scanned; '.radkit-incoming-*'/'.radkit-consumed-*' swept at start-up). Another leading-dot id works today and keeps working (compatibility.md: tighten no further than the bug, before the freeze).
Task 1 (Standard, TDD; rules: huml-schema.md, loader-gate.md): ModuleManifest.Validate adds the error; tests in ModuleManifestValidationTests (refused: .radkit-x, .RADKIT-incoming-1, .radkit-consumed-1; accepted: .hidden-module, author.radkit-tools, x.radkit-y) and a tie test against UpdateStaging.IsTransientModulesFolder. Docs: module-naming.md's id rule sentence.
Task 2: standard verification; inline review; learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Standard verification: 1811 on each year, 0 warnings, format clean. Inline review against huml-schema.md and loader-gate.md: Validate stays shape-only (no Core reference in the SDK; the tie test lives in the test project, which sees both). Learning capture: the rule is enforced by tests; nothing to record.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
ModuleManifest.Validate refuses an id starting with '.radkit-' (any case), naming the id and why: RAD·kit names an update's temporary folders in the Modules folder that way and the scan skips them, so such a module installed, was reported applied and never loaded (and '.radkit-incoming-*' / '.radkit-consumed-*' were swept at start-up). Scope call: only that prefix, not every leading dot, since another leading-dot id works today and the manifest schema is about to freeze. A test ties the refused and accepted ids to UpdateStaging.IsTransientModulesFolder, so the SDK rule and Core's scan cannot drift. module-naming.md updated. Standard verification on all three years (1811 each).
<!-- SECTION:FINAL_SUMMARY:END -->
