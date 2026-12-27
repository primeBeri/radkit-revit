---
id: decision-035
title: >-
  TASK-408: the agent starts on its own plan and merges on green CI; harness
  edits stay with the owner; drafts are filtered before 1.0
date: '2026-12-27T17:49:54Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
The harness still asked for approvals that practice had dropped: 117 of 433 task records say the plan was self-approved, while three skills told the agent to wait for the owner's approval. Merging belonged to the agent in one skill and to the owner in AGENTS.md. Of the tasks finished since the drift controls went live on 2026-12-07, more than half began as work found mid-task, against the roadmap's 20 % mark. A review of the harness put four questions to the owner, who accepted its recommendations on 2026-12-27.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
1. **Plans.** The agent starts on its own plan without approval. It stops and asks only for: a change to what RAD·kit does for its users; work that contradicts a recorded decision; breaking or removing a public SDK member; a release threat; discarding work or anything else that cannot be undone; three failed fixes in a row.
2. **Merging.** The agent merges a pull request when CI is green on its final commit and the review is closed. The owner merges anything that changes what users see, breaks the SDK, or is a release.
3. **Harness edits.** Changes to `AGENTS.md`, `CLAUDE.md`, the skills and the settings need the owner's approval. A learning added to a rule file does not.
4. **Drafts.** A draft becomes 1.0 work only if a 1.0 user would meet the defect, a Must task needs it, or the owner asked for it. The rest go to Ideas, or are archived with a reason.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- The rules are stated once, in `AGENTS.md` › Who Decides; the skills point there.
- Unattended work does not wait: the question is recorded, the task is paused, and the next ready task starts.
- Fewer found defects reach 1.0. A defect left in Ideas is a known one, with its draft's evidence on the task.
- The owner still sees every plan on its task and every merge in the report.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- Keep plan approval: it was already being skipped, so it protected nothing and left the written rule untrue.
- The owner merges everything: green, reviewed changes would wait on the owner's time.
- Let the agent edit the harness freely: it would be changing its own limits.
- Promote every found defect: this is how the unplanned share grew.
<!-- SECTION:ALTERNATIVES:END -->

