---
id: TASK-408
title: >-
  Harness: write the owner's 2026-12-27 decisions into the instructions, and fix
  what contradicts them
status: Done
assignee:
  - '@claude'
created_date: '2026-12-27T17:48:50Z'
updated_date: '2026-12-27T18:24:11Z'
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
- [x] #1 Running Backlog.md 2.x in the repository changes no file
- [x] #2 Hand edits to Backlog records are refused by the project settings
- [x] #3 One stop-list and one merge rule are stated in AGENTS.md, and no skill asks for an approval they do not name
- [x] #4 The end-of-plan review is one pass by a read-only agent
- [x] #5 No instruction file, rule or template names only two Revit years, a private repository or code that no longer exists
- [x] #6 The decisions are recorded as a Backlog decision, and the reasons in .claude/history
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. Safety: data-version stamp, deny rules, type the three untyped bugs.
2. Decision record; stop-list, merge rule and harness-edit gate in AGENTS.md; bring the four workflow skills into line.
3. Make the review agent one read-only pass.
4. Correct the stale facts; history entries; sweep for old wording.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Checked on 2026-12-27: 2.1.0's overview and task list on a clone changed no file; the Edit tool was refused on a task file while the CLI still edited it; every skill, agent and rule header parses; AGENTS.md and CLAUDE.md are 199 lines together. Not run: anything on Windows or in Revit (no code changed; ci.yml changed in comments only), and the reworded skills on a real task. The harness edits are the owner's to merge (decision-035).

Independent review of PR #139 (three reviewers, each checked by a second agent): ten findings, all confirmed and fixed. One was important: PlanExecute's blocker row quoted one stop-list item instead of pointing at the list.

Merged by the owner as PR #139 on 2026-12-27. CI's matrix was green on the final commit 7fec0c9: 2375 headless tests on each of 2025, 2026 and 2027, none skipped, plus format, bundle, template, secret scan and docs.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The harness now states one stop-list and one merge rule (AGENTS.md, Who Decides; decision-035), and the skills no longer ask for approvals of their own. The end-of-plan review is one read-only pass. A draft becomes 1.0 work only if it passes the filter. Backlog.md 2.x no longer migrates the repository unasked, and hand edits to its records are refused. The contributor guide, PR template, rules and CI header describe three Revit years and the public repository. No product code changed. The Backlog.md 2.x migration, one combined workflow skill and further trimming are left for later pull requests.
<!-- SECTION:FINAL_SUMMARY:END -->
