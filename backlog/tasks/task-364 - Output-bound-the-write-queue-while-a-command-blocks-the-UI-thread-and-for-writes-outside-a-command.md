---
id: TASK-364
title: >-
  Output: bound the write queue while a command blocks the UI thread, and for
  writes outside a command
status: To Do
assignee: []
created_date: '2026-12-16T09:17:36Z'
updated_date: '2026-12-17T00:26:38Z'
labels:
  - post-v1
  - output
milestone: m-20
dependencies: []
priority: low
ordinal: 90355
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-338 (Pass 1 I1 and out-of-scope). TASK-338 counts a worker's write to a full command block at enqueue, but only once the UI thread has applied a drop. (1) A command on Revit's UI thread that waits on workers (Task.WaitAll, Parallel.ForEach, sync-over-async) lets no drain run, so every worker write still queues a closure until it returns. Reviewer's design: publish the open command block as soon as it exists, with its applied entry count, and count queued appends under the same lock; once applied plus queued reaches the cap, count instead of queue, which bounds the queue at about the cap. (2) Writes outside a command go to ad hoc blocks, which roll over by design, so they always queue one closure each. Evidence: OutputState.TryCountDropped/PublishFullBlock; OutputStateDispatchTests TASK-338 section.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Owner decision (2026-12-17, working through the decision tasks together): post-1.0. A locking redesign on every module's output path is too much risk this close to rc.1; the queue empties when the command ends.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-16T16:01:18Z

---

Deferred from the overnight loop (2026-12-16, Claude). It redesigns OutputState's lock-and-volatile protocol on the path every module writes through, has no acceptance criteria, and its part (2) is by design per its own description. Take it in an attended session: write the design and ACs first, then a ProductionReadiness review. Post-v1 and low, so nothing waits on it.

---
<!-- COMMENTS:END -->
