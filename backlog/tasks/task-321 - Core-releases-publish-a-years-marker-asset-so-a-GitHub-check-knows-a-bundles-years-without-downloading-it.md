---
id: TASK-321
title: >-
  Core releases publish a years marker asset, so a GitHub check knows a bundle's
  years without downloading it
status: To Do
assignee: []
created_date: '2026-12-11T13:42:44Z'
updated_date: '2026-12-11T14:19:51Z'
labels:
  - post-v1
milestone: m-21
dependencies: []
priority: low
ordinal: 93410
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-245 (Production Readiness design challenge). A Core bundle's name carries no years. TASK-245 reads them from the zip for a path source, and for GitHub remembers a staging refusal (core.unsupported-versions), so each release that drops a year costs every GitHub user of that year one full download and one Failed Core row. A separate asset in the same release that does not end in .zip (e.g. RADkit.bundle-{version}.years, listing the years) is ignored by older Cores and read by newer ones from the asset list they already fetch. Needs pack-bundle.ps1 and release.yml to publish it, and GitHubReleasesSource to read it. Avoid SemVer build metadata in the bundle name: GitHub may rename '+', which would hide the bundle from older Cores.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
