---
id: TASK-189
title: Load-time soft-fail for a non-SemVer `version`
status: To Do
assignee: []
created_date: '2026-12-07T09:11:35Z'
updated_date: '2026-12-07T09:14:33Z'
labels:
  - should-v1
milestone: m-13
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: enhancement
ordinal: 33900
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
A module whose `version` is not SemVer loads, but the updater skips it silently (`UpdateChecker.cs:54-58`), so the author never learns why updates do not arrive (V1-25, V1-08). The build-time checks return to DRAFT-1 (06 appendix A8).

- **Tier (after decisions):** should-v1 · V1-25, V1-08 · Size S · Phase P2 · Owner legs: none
- **Depends on:** none
- **Decisions applied:** none
- **Source:** 06 §3 N-43 (03 CQ-25; 05 G-17)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 At load, a non-SemVer `version` soft-fails with a warning naming the module, instead of being skipped silently by the updater (`UpdateChecker.cs:54-58`) (headless)
- [ ] #2 `versioning.md:80-81` and `ModuleManifest.cs:46-48` are corrected
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
