---
id: TASK-410
title: >-
  One workflow skill in place of plan, execute and finish; remove the improve
  skill
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-27T19:07:15Z'
updated_date: '2026-12-27T19:12:15Z'
field_updated_at:
  content: '2026-12-27T19:12:15.931Z'
labels:
  - should-v1
milestone: m-20
dependencies: []
priority: medium
type: chore
ordinal: 41840
workflow_history:
  - at: '2026-12-27T19:07:16Z'
    status: In Progress
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
One task loads three skills and their attachments, about 27 KB, and they repeat the same rules in several places. Those copies had already drifted apart once (TASK-408). Most plans no longer use the plan template. The improve skill is third-party, is kept as two copies, and no task record uses it. The owner asked for this on 2026-12-27, after the harness review.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 One skill covers a tracked change from picking up the task to the merged pull request, and answers to every phrase that triggered the three old skills
- [ ] #2 Every rule in the three old skills and their attachments is in the new skill, in the one other file that owns it, or in the history as dropped with a reason
- [ ] #3 A change to a high-risk surface is reviewed independently before later steps build on it
- [ ] #4 The histories of the old skills are kept, and no live file points at a removed skill or section
- [ ] #5 The improve skill, its second copy and its lock file are gone
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification green on the final commit; extra tiers and the touched Revit smoke legs run by the agent and named in the final summary; a leg that cannot run now is in the next smoke window's checklist (decision-018); human-only checks are in MANUAL-CHECKS.md
- [ ] #2 Docs, rules and decision records match the change
- [ ] #3 Load wall, ALC unload and SDK compatibility checked
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. Write Radberi-Workflow; move the three histories into it.
2. Widen the ProductionReadiness agent to review one step as well as a branch.
3. Remove the old skills and improve; repoint AGENTS.md, CLAUDE.md, the roadmap and Radberi-BacklogMd.
4. Check rule by rule that nothing was lost, with independent reviewers, and try the skill on sample situations.
<!-- SECTION:PLAN:END -->
