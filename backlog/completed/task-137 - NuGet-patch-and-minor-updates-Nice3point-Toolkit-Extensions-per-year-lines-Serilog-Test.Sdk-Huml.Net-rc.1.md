---
id: TASK-137
title: >-
  NuGet patch and minor updates: Nice3point Toolkit/Extensions per-year lines,
  Serilog, Test.Sdk, Huml.Net rc.1
status: Done
assignee:
  - '@claude'
created_date: '2026-12-05T15:36:10Z'
updated_date: '2026-12-05T16:18:56Z'
labels: []
milestone: m-20
dependencies: []
references:
  - Directory.Packages.props
  - .claude/skills/huml-dotnet
priority: low
type: chore
ordinal: 131000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
From the 2026-12-05 toolchain dependency check (no vulnerable packages found, transitive included). Within-line updates available: Nice3point.Revit.Toolkit 2025.2.0→2025.2.5 and 2026.1.0→2026.1.5; Nice3point.Revit.Extensions 2025.2.2→2025.2.6 and 2026.1.0→2026.1.6; Serilog 4.3.1→4.4.2; Serilog.Sinks.Debug 3.0.0→3.0.1; Microsoft.NET.Test.Sdk 18.6.0→18.12.0; Huml.Net 0.2.0-beta.2→0.2.0-rc.1. Out of scope: Nice3point.Revit.Api.* stay on the lowest stable line of each year by policy (Directory.Packages.props comment); NUnit stays 3.13.3 (ricaun pin); majors and the xunit v3 move have their own tasks. Risk to check: a newer Toolkit/Extensions may declare a higher minimum Nice3point.Revit.Api dependency than our pinned floor, which would silently raise the API floor or fail restore. Core assemblies load in the default ALC, shared with other add-ins, so a Serilog bump can clash with another add-in shipping an older Serilog.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Toolkit/Extensions bumped per year only if their Api dependency floor does not exceed our pinned Api version; the outcome is recorded either way
- [x] #2 Serilog, Sinks.Debug and Test.Sdk on the listed versions
- [x] #3 Huml.Net on 0.2.0-rc.1 after reading its changelog against the huml-dotnet skill; the skill is updated if behaviour changed
- [x] #4 Per-year lockfiles regenerated; standard verification passes for both years
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for both Revit years (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. Inspect Toolkit/Extensions new versions: NuGet deps (none) and the RevitAPI AssemblyRef version compiled into their DLLs vs the old versions; bump per year only if no higher floor.
2. Bump Serilog 4.4.2, Sinks.Debug 3.0.1, Test.Sdk 18.12.0.
3. Huml.Net rc.1: read changelog vs huml-dotnet skill; bump; update skill if behaviour changed.
4. Regenerate both years' lockfiles (all projects incl. sample modules + fixtures); standard verification both years + bundle tier (Core payload changes).
5. Inline self-review; learning capture; PR stacked on TASK-136 branch.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Api floor check (AC#1): Toolkit/Extensions nuspecs declare NO dependencies, so restore cannot raise the Api pin. Compiled RevitAPI AssemblyRefs: Toolkit 2025.2.0 25.4.20 -> 2025.2.5 25.4.60; 2026.1.0 26.4.0 -> 2026.1.5 26.4.10; Extensions 2025.2.2 25.4.50 -> 2025.2.6 25.4.60; 2026.1.0 26.4.0 -> 2026.1.6 26.4.10. The current pins already referenced the x.4.x line (above our 2025.0.2/2026.0.4 compile pins); the bump stays within it, so no new floor class -> bumped both years. Relevant to TASK-110 (R25 runtime unverified). Huml.Net rc.1: changelog is fix-only (serialiser duplicate-key on override/new properties, a doc fix); no behaviour our deserialise paths rely on changed, huml-dotnet skill needs no edit. Serilog AssemblyVersion 4.3.0.0 -> 4.4.0.0: slightly widens the default-ALC clash window with add-ins shipping an older Serilog (known risk, TASK-082). Verification: standard both years (476/476 each), bundle tier OK, Alpha/Beta modules build both years. Learning capture: one comment line in Directory.Packages.props on where the real Toolkit floor lives.

PR #18 CI green — run 47540082839 (R25, R26, format, bundle).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Patch/minor NuGet updates: Nice3point Toolkit 2025.2.5/2026.1.5 and Extensions 2025.2.6/2026.1.6 (no NuGet Api dependency; compiled RevitAPI refs stay on the x.4.x line the previous pins already used), Serilog 4.4.2, Serilog.Sinks.Debug 3.0.1, Microsoft.NET.Test.Sdk 18.12.0, Huml.Net 0.2.0-rc.1 (fix-only). Both years' lockfiles regenerated. Verified: standard verification both years, bundle tier, sample modules. Risk: Serilog's AssemblyVersion rises to 4.4.0.0 in the shared default ALC.
<!-- SECTION:FINAL_SUMMARY:END -->
