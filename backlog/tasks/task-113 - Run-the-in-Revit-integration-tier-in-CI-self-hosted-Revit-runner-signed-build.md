---
id: TASK-113
title: >-
  Run the in-Revit integration tier in CI (self-hosted Revit runner, signed
  build)
status: To Do
assignee: []
created_date: '2026-07-04T21:28:00Z'
updated_date: '2026-12-07T09:14:38Z'
labels:
  - testing
  - ci
  - post-v1
milestone: m-21
dependencies: []
priority: low
type: enhancement
ordinal: 90700
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Hosted runners carry no Revit, so CI (TASK-090) runs only the headless tier (.claude/rules/build.md:78). For 1.0 the owner's local tools/run-integration-tests.ps1 run on each year covers V1-29. Moving the tier into CI needs: (1) a build Revit loads unattended, which means a trusted certificate on the runner (TASK-046's self-signed trust is enough on a self-hosted runner; TASK-114 for public builds); (2) a self-hosted Windows runner with Revit 2025 and 2026 (Viewer mode, an Autodesk-licensed install of about 15 GB); (3) a 2025-format fixture (TASK-110 AC#5 in its proposed text). pyRevit's CI launches signed builds in Revit 2022–2027 to check that no unsigned-add-in dialog appears (docs/ci-cd.md, P-I02). Revisit the choice of adapter with TASK-141.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Runner decision recorded (self-hosted Windows with Revit 2025 and 2026 in Viewer mode, or not pursued), with licence and maintenance cost.
- [ ] #2 A CI job runs the in-Revit suite for both years on master and publishes pass/fail/ignored counts.
- [ ] #3 The job fails on any failed or ignored test and on Revit's unsigned-add-in prompt.
- [ ] #4 The Hosted CI section of .claude/rules/build.md is updated.
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:50Z

---

P0b backlog rewrite (2026-12 audit): update (ACs added; Post-v1 infrastructure; H-03), m-7 -> m-21. Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4.

---
<!-- COMMENTS:END -->
