---
id: TASK-174
title: List and install modules that configured sources offer but are not installed
status: To Do
assignee: []
created_date: '2026-12-07T09:11:06Z'
updated_date: '2026-12-07T09:14:35Z'
labels:
  - should-v1
milestone: m-4
dependencies:
  - TASK-168
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: feature
ordinal: 40500
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-48: a module that exists only on a configured source cannot be discovered from inside Revit (‘Module-Store territory (post-V1)’, `UpdateChecker.cs:16-21`). decision-005 keeps this Should; N-13's install from file is the Must route.

- **Tier (after decisions):** should-v1 · V1-48 · Size M · Phase P3 · Owner legs: none
- **Depends on:** N-13 (OD-4 is decided by decision-005)
- **Decisions applied:** decision-005 (Should confirmed)
- **Source:** 06 §3 N-18 (04 T-20, DS-10; 02 G-22; 01 P-C04, P-C08)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A list shows the modules that the configured sources offer for the running year and that are not installed, with version, source and notes
- [ ] #2 Installing one downloads it and checks the manifest after download (GitHub entries carry no GUID beforehand), then stages a fresh install through N-13's identity checks
- [ ] #3 Two cases are rejected with a message naming the sources: the same id from two sources with different GUIDs, and a GUID that clashes with an installed module
- [ ] #4 Headless tests cover the listing and the identity rules
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
