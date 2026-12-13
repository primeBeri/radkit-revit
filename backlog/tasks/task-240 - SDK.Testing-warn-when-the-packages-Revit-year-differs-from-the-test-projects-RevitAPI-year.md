---
id: TASK-240
title: >-
  SDK.Testing: warn when the package's Revit year differs from the test
  project's RevitAPI year
status: To Do
assignee: []
created_date: '2026-12-09T09:39:28Z'
updated_date: '2026-12-09T09:39:55Z'
labels:
  - post-v1
milestone: m-21
dependencies: []
type: feature
ordinal: 90150
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-184 (Production Readiness, out of scope). RADKIT003 checks that a module's Nice3point RevitAPI year matches its RevitYear, but only for RadKitModule projects. An in-Revit test project (RadKitInRevitTests=true) can reference RadKit.Revit.SDK.Testing 2026.x while its RevitAPI reference is 2025.x. ricaun then launches 2025, and the SDK.Testing build carries 2026 references. A check like RADKIT003 for RadKitInRevitTests projects would catch it at build time.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
