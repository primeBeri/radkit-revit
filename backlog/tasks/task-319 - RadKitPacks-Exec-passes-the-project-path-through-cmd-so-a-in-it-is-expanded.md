---
id: TASK-319
title: >-
  RadKitPack's Exec passes the project path through cmd, so a % in it is
  expanded
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T13:17:44Z'
updated_date: '2026-12-11T15:01:17Z'
labels:
  - should-v1
  - bug
milestone: m-20
dependencies: []
priority: low
ordinal: 33575
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-280 (Production Readiness, out of scope). RadKitPack's Exec runs "dotnet build \"$(MSBuildProjectFullPath)\" ..." through cmd; a project path holding %NAME% (a folder named like 100%FOO%) is expanded by cmd. TASK-182 moved only the output folder into EnvironmentVariables. Fix: pass the project path the same way (or via MSBuild task instead of Exec). Pre-existing.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## Summary

`RadKitPack` starts each year's build with MSBuild's `Exec`, which runs the command through `cmd`. The project path was written into the command line, so a `%NAME%` pair in a module's folder name (`100%PATH%`) was expanded by `cmd`, and the year's build found no project (MSB3073).

The project path now reaches the child the way the output folder already did (TASK-182): through `Exec`'s `EnvironmentVariables`, quoted as `"%RadKitPackProject%"` in the command. `cmd` expands a variable once and never rescans its value, and the quotes keep `&` and `^` literal.

- `src/RadKit.Revit.SDK/build/RadKit.Revit.SDK.targets`: the `Exec` line and its comment.
- `tools/ci/Test-ModulePack.ps1`: the awkward-folder leg's name now holds `%PATH%` as well as `,` and `=`. This was seen failing first (MSB3073).

## Verification

- `Test-ModulePack.ps1`: every leg PASS, including the folder `AlphaPack, R=D 100%PATH% …`.
- Standard verification on 2025, 2026 and 2027: 1734/1734 each, 0 warnings, format clean.
- `Test-ConsumerModule.ps1` against the SDK packed from each year's build: 17/17 cases PASS on 2025, 2026 and 2027.
- No Revit smoke: build tooling only.
<!-- SECTION:FINAL_SUMMARY:END -->
