---
id: TASK-119
title: Slim the Analyse.Architecture command
status: Done
assignee:
  - '@claude'
created_date: '2026-11-08T11:56:00Z'
updated_date: '2026-12-05T16:35:37Z'
labels: []
milestone: m-20
dependencies: []
type: chore
ordinal: 116000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The project command .claude/commands/Analyse.Architecture.md is ~25 KB; the SpaceHubNG copy was condensed to ~7.7 KB. Found in the 2026-11-08 skills and rules audit. Its body loads in full on every invocation.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Command condensed against the SpaceHubNG version, keeping RAD·kit-specific checks
- [x] #2 Under ~8 KB
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for both Revit years (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
The 25 KB command was a generic web-stack template (EF Core, multitenancy, 'SpaceHub-Core' footer) with almost no RAD·kit content, so 'keeping RAD·kit-specific checks' meant writing them: Project Anchors now cover the Core/SDK/module split, collectible ALCs (loader.md), Revit-host safety, HUML config, the WPF split scope, the headless load wall and two tiers, per-year builds/updater/signing, and conventions; plus CodeGraph-first, inspect-revit-api.ps1, Toolkit DLL-ref check, and Backlog cross-check. 7,162 bytes (was 25,290). Standard verification both years 490/490, format clean.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Analyse.Architecture condensed from 25 KB to 7 KB on the SpaceHubNG structure, with RAD·kit's own invariants as the review anchors in place of the inherited web-stack checks.
<!-- SECTION:FINAL_SUMMARY:END -->
