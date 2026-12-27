---
id: TASK-408
title: >-
  Harness: write the owner's 2026-12-27 decisions into the instructions, and fix
  what contradicts them
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-27T17:48:50Z'
labels:
  - should-v1
milestone: m-20
dependencies: []
priority: medium
type: chore
ordinal: 41820
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
A review of the agent harness found that its files disagree with each other and with practice: plans still ask for an approval nobody gives, merging belongs to Claude in one file and the owner in another, and several documents describe two Revit years, a private repository and unsigned CI blockers that no longer apply. Installing Backlog.md 2.x and running any command also migrates this repository without asking. The owner accepted the review's four recommendations on 2026-12-27.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Running Backlog.md 2.x in the repository changes no file
- [ ] #2 Hand edits to Backlog records are refused by the project settings
- [ ] #3 One stop-list and one merge rule are stated in AGENTS.md, and no skill asks for an approval they do not name
- [ ] #4 The end-of-plan review is one pass by a read-only agent
- [ ] #5 No instruction file, rule or template names only two Revit years, a private repository or code that no longer exists
- [ ] #6 The decisions are recorded as a Backlog decision, and the reasons in .claude/history
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. Safety: data-version stamp, deny rules, type the three untyped bugs.
2. Decision record; stop-list, merge rule and harness-edit gate in AGENTS.md; bring the four workflow skills into line.
3. Make the review agent one read-only pass.
4. Correct the stale facts; history entries; sweep for old wording.
<!-- SECTION:PLAN:END -->
