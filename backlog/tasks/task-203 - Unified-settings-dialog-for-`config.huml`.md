---
id: TASK-203
title: Unified settings dialog for `config.huml`
status: To Do
assignee: []
created_date: '2026-12-07T09:12:02Z'
updated_date: '2026-12-07T09:14:38Z'
labels:
  - post-v1
milestone: m-5
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: low
type: feature
ordinal: 91000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Settings are edited by hand in `config.huml`. Split from TASK-8, which keeps the command palette; the dialog must not retire Module Management (02 m-5 text).

- **Tier (after decisions):** post-v1 · no criterion · Size M · Phase 1.1+ · Owner legs: AC#5
- **Depends on:** none. TASK-059 is repointed from TASK-8 to this task (batch 5)
- **Decisions applied:** decision-004 (AC#5 covers every supported year)
- **Source:** 06 §3 N-56 (02 TASK-8 split)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 It edits modules-directory, developer-mode, log level and log-to-file, output-history-size, check-for-updates and sources
- [ ] #2 Saved files read back through ConfigLoader with the same values, and ConfigLoader's rules reject invalid input (headless)
- [ ] #3 Changes that need a restart say so
- [ ] #4 Module Management stays reachable
- [ ] #5 Manual check on every supported Revit year
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
