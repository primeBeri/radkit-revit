---
id: TASK-194
title: Ship LICENSE and THIRD-PARTY-NOTICES in the bundle
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:45Z'
updated_date: '2026-12-09T03:46:59Z'
labels:
  - must-v1
milestone: m-22
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: chore
ordinal: 21900
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-38: the bundle redistributes third-party assemblies but copies only dll, json and addin files (`pack-bundle.ps1:46-48`), so neither the MIT licence nor the third-party notices reach users.

- **Tier (after decisions):** must-v1 · V1-38 · Size S · Phase P1 · Owner legs: none
- **Depends on:** none
- **Decisions applied:** decision-004 (every year's component, including R2027 once N-58 adds it)
- **Source:** 06 §3 N-30 (02 G-10; 04 E-04 #2; 01 X-8)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A THIRD-PARTY-NOTICES file lists every third-party assembly in the bundle payload, in every year's component, with its licence
- [x] #2 `pack-bundle.ps1` copies LICENSE and THIRD-PARTY-NOTICES into the bundle and fails if either is missing (today it copies dll, json and addin files only, `:46-48`)
- [x] #3 Unzipping the bundle shows both files, and the nupkgs show MIT
- [x] #4 If a GPL-3.0 module family ships alongside Core, the notices state that the licences are separate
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
Plan 2026-12-09 (Claude, owner-delegated overnight run). One Standard task plus validation:
1. THIRD-PARTY-NOTICES.txt at the repo root lists the 10 third-party DLLs found in every year's component of a fresh bundle (the same set in 2025/2026/2027):
   - Huml.Net, Material.Icons(.WPF), Nice3point.Revit.Extensions/Toolkit, Serilog(+Sinks.Debug/File), Wpf.Ui(.Abstractions).
   - Licences come from each package's nuspec and its upstream LICENSE: MIT x 6 holders, Apache-2.0 (Serilog, no NOTICE files upstream), and the Pictogrammers Free License for the icon data Material.Icons embeds.
   - Full licence texts are included. Versions are left out on purpose, so a pin bump cannot make the file stale.
   - AC#4: modules are not in the bundle, and a GPL-3.0 family is licensed separately from MIT Core.
2. pack-bundle.ps1 copies LICENSE and THIRD-PARTY-NOTICES.txt to the bundle root and fails if either is missing. It also fails if a non-RadKit DLL in any year's component is not named in the notices, so a new dependency cannot ship without one.
3. Validation:
   - the bundle tier, plus a negative run (a DLL dropped from the notices must fail);
   - unzip and see both files;
   - dotnet pack the SDK and read <license type="expression">MIT;
   - standard verification and betterleaks; inline self-review; PR.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Fresh bundle (2026-12-09): the same 10 third-party DLLs in 2025/2026/2027. Licences and copyrights were read from each nuspec and its upstream LICENSE (gh api). Material.Icons embeds Material Design Icons data under the Pictogrammers Free License (icons Apache-2.0), which is listed too. No Serilog repo publishes a NOTICE file.

Decisions:
- THIRD-PARTY-NOTICES.txt is plain text, because bundle users open it in Notepad.
- No versions are listed, so a pin bump cannot make it stale.
- A guard in pack-bundle replaces any rule: an unlisted non-RadKit DLL fails the bundle with a message saying what to add.

Verified:
- The bundle passes; the zip root shows LICENSE and THIRD-PARTY-NOTICES.txt.
- Negative runs: an unlisted Serilog.Sinks.Debug.dll gives 3 errors and exit 1; a missing LICENSE gives exit 1.
- The SDK nupkg nuspec has <license type="expression">MIT</license> (it already came from Directory.Build.props).
- Standard verification R25/R26/R27: 709/709, 0 warnings, format 0. Betterleaks is clean.
- build.md's bundle-validation line is updated.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Ships the MIT LICENSE and a new THIRD-PARTY-NOTICES.txt at the bundle root (V1-38).
- The notices list the ten third-party assemblies every year's component redistributes, with package, licence and copyright: Huml.Net, Material.Icons(.WPF), Nice3point Toolkit and Extensions, Serilog and two sinks, and WPF-UI(.Abstractions). They include the full MIT, Apache-2.0 and Pictogrammers texts, and state that modules (including GPL-3.0 families) are licensed separately.
- pack-bundle.ps1 copies both files and fails if either is missing, or if a third-party DLL is not named in the notices.
- The SDK nupkgs already declare MIT.

Tests: bundle tier with two negative runs; standard verification on all three years.
<!-- SECTION:FINAL_SUMMARY:END -->
