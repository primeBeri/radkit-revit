---
id: TASK-206
title: Verify the staged Core's publisher; restrict Core bundles
status: To Do
assignee: []
created_date: '2026-12-07T09:12:08Z'
updated_date: '2026-12-07T09:14:37Z'
labels:
  - post-v1
milestone: m-6
dependencies:
  - TASK-114
references:
  - docs/audit/2026-12/06-roadmap.md
priority: low
type: enhancement
ordinal: 90200
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Any configured source can supply a Core bundle that replaces Core at the next start, checked only for `Core.dll` and its RevitAPI major (TASK-042). Once Core is signed, after 1.0 (decision-003), the stager and the Bootstrap can require the same signer.

- **Tier (after decisions):** post-v1 · no criterion · Size M · Phase 1.1+ · Owner legs: none
- **Depends on:** TASK-114 (post-v1 by decision-003). Its Bootstrap half reaches 1.0 installs only through a bundle reinstall
- **Decisions applied:** decision-003 (stays post-v1)
- **Source:** 06 §3 N-61 (04 T-25, DS-15, R5)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 When the running Core is Authenticode-signed, the stager and the Bootstrap reject a staged Core with a different signer, logging the reason
- [ ] #2 Unsigned dev builds keep working
- [ ] #3 Optional: Core bundles are accepted only from sources marked as Core sources
- [ ] #4 Headless tests use signed and unsigned fixtures
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
