---
id: TASK-246
title: CI never runs RadKitPack through the SDK package, only in-repo
status: Done
assignee: []
created_date: '2026-12-09T14:03:36Z'
updated_date: '2026-12-11T14:19:20Z'
labels:
  - should-v1
milestone: m-20
dependencies: []
priority: low
ordinal: 33520
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-182 (Production Readiness M7). Test-ModulePack runs -t:RadKitPack on in-repo AlphaModule (targets imported from source); Test-ConsumerModule packs one year with RadKitPackModule=true. The package path (UsingTask, Exec and the parent restore as an external repo sees them) with a Directory.Packages.props keyed by RevitYear is never exercised, because each CI leg packs one year's SDK. A bundle-job step that packs every year's SDK into a feed and runs RadKitPack on a copied-out consumer would cover it (watch the 30-minute job timeout).
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Already covered by CI, so closed without a change. The module-template job (tools/ci/Test-ModuleTemplate.ps1, every year) packs every year's SDK into a local feed and generates module repositories outside this one, each with a Directory.Packages.props keyed by RevitYear. Two legs then run RadKitPack through the SDK package, which is the path this task found untested:
- the agents leg (TASK-183) runs the generated AGENTS.md's `dotnet build <module>.csproj -t:RadKitPack` as written, for every year in RadKitPackYears in one call (UsingTask, Exec and the parent restore, as an external repository sees them);
- the release leg (TASK-261) runs release.yml's pack step for each year, along with the generated ci.yml's pack step.
<!-- SECTION:FINAL_SUMMARY:END -->
