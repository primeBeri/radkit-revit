---
id: TASK-410
title: >-
  One workflow skill in place of plan, execute and finish; remove the improve
  skill
status: Done
assignee:
  - '@claude'
created_date: '2026-12-27T19:07:15Z'
updated_date: '2026-12-27T19:28:02Z'
field_updated_at:
  content: '2026-12-27T19:28:02.198Z'
  status: '2026-12-27T19:28:02.198Z'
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
  - at: '2026-12-27T19:13:55Z'
    checked: {ac: [1, 2, 3, 4, 5], dod: [2, 3]}
  - at: '2026-12-27T19:28:02Z'
    from: In Progress
    status: Done
    checked: {dod: [1]}
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
One task loads three skills and their attachments, about 27 KB, and they repeat the same rules in several places. Those copies had already drifted apart once (TASK-408). Most plans no longer use the plan template. The improve skill is third-party, is kept as two copies, and no task record uses it. The owner asked for this on 2026-12-27, after the harness review.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 One skill covers a tracked change from picking up the task to the merged pull request, and answers to every phrase that triggered the three old skills
- [x] #2 Every rule in the three old skills and their attachments is in the new skill, in the one other file that owns it, or in the history as dropped with a reason
- [x] #3 A change to a high-risk surface is reviewed independently before later steps build on it
- [x] #4 The histories of the old skills are kept, and no live file points at a removed skill or section
- [x] #5 The improve skill, its second copy and its lock file are gone
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification green on the final commit; extra tiers and the touched Revit smoke legs run by the agent and named in the final summary; a leg that cannot run now is in the next smoke window's checklist (decision-018); human-only checks are in MANUAL-CHECKS.md
- [x] #2 Docs, rules and decision records match the change
- [x] #3 Load wall, ALC unload and SDK compatibility checked
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. Write Radberi-Workflow; move the three histories into it.
2. Widen the ProductionReadiness agent to review one step as well as a branch.
3. Remove the old skills and improve; repoint AGENTS.md, CLAUDE.md, the roadmap and Radberi-BacklogMd.
4. Check rule by rule that nothing was lost, with independent reviewers, and try the skill on sample situations.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Merged as #141 (585f044) on 2026-12-27. CI on the final commit 5e5892d: green on Revit 2025, 2026 and 2027, 2,375 headless tests passed on each, none skipped.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
One skill, `Radberi-Workflow`, takes a tracked change from the task to the merged pull request. It replaces Radberi-PlanWrite, Radberi-PlanExecute and Radberi-FinishingDevelopmentBranch, with their two attachments: about 27 KB in five files becomes 9 KB in one.

**What works differently**
- **Review goes by what a step touches, not by a "Complex" label.** High-risk surfaces are updater downloads, staging, apply and rollback; the Bootstrap; the module loader; the public SDK and the manifest schema; signing and packaging; and the per-year build. A step there is reviewed before the next one builds on it. A branch with such a step, a ribbon hot-reload change or more than about 200 changed lines is reviewed at the end.
- **The Sonnet Direction Check is gone; its early look is kept.** The ProductionReadiness agent now does it.
- **Traded away:** a plan with a Complex task or more than three steps that meets none of those triggers now gets a self-review where it had the agent.
- **Clean-up after a squash merge** is spelled out: Git calls the commits unmerged, and the old wording would have stopped an unattended run.
- **The plan template is gone.** A plan is a short numbered list on the task.

**Removed:** the third-party `improve` skill (`shadcn/improve`), its second copy and its lock file. `plans/README.md` now says that it is history.

**Kept:** the three old histories, unchanged, in the new skill's `HISTORY.md`, with a record of what was dropped, moved and rejected.

**Checked.** Independent reviewers compared the old skills with the new one rule by rule; ten points were confirmed, then four more on a re-check, and all are fixed. Two agents given only the new instructions worked through 12 sample situations and chose the intended action in each. No product code changed.

**Not checked:** a real task from start to finish.

**Found on the way:** RC-52 in the release checklist names a scripted leg, `leg192`, that is not in the repository. Noted on TASK-146.
<!-- SECTION:FINAL_SUMMARY:END -->
