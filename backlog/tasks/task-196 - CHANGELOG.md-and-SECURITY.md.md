---
id: TASK-196
title: CHANGELOG.md and SECURITY.md
status: To Do
assignee: []
created_date: '2026-12-07T09:11:48Z'
updated_date: '2026-12-13T03:06:52Z'
labels:
  - should-v1
milestone: m-22
dependencies:
  - TASK-042
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: docs
ordinal: 40800
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-35: there is no CHANGELOG or SECURITY.md. decision-001 shrinks the migration notes to one line, because 0.9.x was a preview with no installed base.

- **Tier (after decisions):** should-v1 · V1-35 · Size S · Phase P3 · Owner legs: the owner chooses the reporting route
- **Depends on:** TASK-042. No Must task depends on this one (02 C-05)
- **Decisions applied:** decision-001 (AC#1's migration notes become one line)
- **Source:** 06 §3 N-49 (02 G-24; 01 P-H09)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 CHANGELOG.md has a 1.0 section whose migration note says that 0.9.x was a preview and that modules are rebuilt against SDK 1.0
- [ ] #2 SECURITY.md gives a reporting route and points to TASK-042's trust section
- [ ] #3 The release body links both
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
From TASK-195: once SECURITY.md exists, link it from README's Documentation list and from docs/installation.md beside the trust-model link (TASK-195 AC#5).
<!-- SECTION:NOTES:END -->
