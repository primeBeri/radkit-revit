---
id: TASK-141
title: >-
  Watch: evaluate RevitDevTool.TestAdapter (MTP-native in-Revit runner) as a
  ricaun.RevitTest replacement
status: To Do
assignee: []
created_date: '2026-12-05T15:50:01Z'
updated_date: '2026-12-15T19:40:50Z'
labels:
  - post-v1
milestone: m-21
dependencies:
  - TASK-138
references:
  - https://www.nuget.org/packages/RevitDevTool.TestAdapter
  - src/RadKit.Revit.SDK.IntegrationTests
priority: low
type: spike
ordinal: 92100
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
From the 2026-12-05 MTP review. The in-Revit tier uses ricaun.RevitTest.TestAdapter, a VSTest adapter that pins NUnit to exactly 3.13.3 and gets `/viewer` from a .runsettings file. Once the headless suite is on MTP (TASK-138), this is the only VSTest project left in the repo, kept alive by a cwd-scoped nested global.json. RevitDevTool.TestAdapter (MIT, nuget.org, owner trgiangv) is an MTP-native adapter that runs NUnit, TUnit or MSTest tests inside a live Revit or AutoCAD-family host, uses HostName/HostVersion instead of runsettings, and needs the .NET 10 runtime. On 2026-12-05 it was too young to adopt: 0.3.0 (2026-11-11), first release 2026-08-18, about 1.7K downloads, single maintainer, against about 155K for ricaun. Re-evaluate when TASK-109 (Revit 2027 isolation) starts or when the package matures.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Maturity re-checked (release cadence, downloads, maintainers, issues) and recorded
- [ ] #2 If promising: a throwaway branch runs at least one existing integration test in Revit 2026 via RevitDevTool, including the read-only Viewer-mode launch
- [ ] #3 Decision recorded: adopt (with a follow-up migration task), defer with a re-check trigger, or reject
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for both Revit years (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-15 (TASK-354): ricaun 1.12.0 discovered no tests under en-GB (upstream #90, a stack overflow in satellite-assembly loading); 1.12.1-alpha.1 fixed it, along with 2025's copied results. Bump tracked in TASK-355.
<!-- SECTION:NOTES:END -->
