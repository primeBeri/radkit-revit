---
id: decision-018
title: >-
  A code task is Done without waiting for its manual Revit legs; the smoke
  windows run them
date: '2026-12-07T09:00:01Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
Backlog unblocks a task only when its dependencies are Done. About 18 criteria in the P0b rewrite put a manual Revit leg inside a code task, so dependants would wait for the owner's smoke windows: 2 to 3 units on the critical path (r1 best case about 23 → 25–26). The Definition of Done already asks only that manual steps be listed, and the roadmap's P2 gate says "Done with headless tests; smoke windows 2a and 2b have run". Answered "as recommended" on 2026-12-07 (placement question P1; it replaces P0b question 8).
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
- A code task is Done when it is merged with its headless tests and its manual Revit steps are listed.
- A criterion that is a manual Revit leg is written as a smoke-window leg, and is checked when its steps are in N-26's checklist for the next window.
- Each smoke window runs every leg listed since the previous window and records pass or fail per year in N-26's RC doc. A failing leg becomes a draft ("Found while: smoke window N", naming the task and the leg), triaged like other found work; a release threat goes to the owner at once.
- Tasks whose purpose is the manual run keep their legs: TASK-110's runtime verification, TASK-036's overflow smoke, N-26's RC record, and N-58's 2027 smokes.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- Dependants start on merged code, so the r1 best case stays at about 23 units, and the "ready" list in `tools/roadmap-status.ps1` stays true.
- A defect found in a window arrives later, as a draft. The windows have to run on schedule: they are owner steps in the roadmap.
- `backlog/config.yml`'s first DoD item says the steps are listed in the window's checklist.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- Keep each manual leg inside its task and accept the later date (about 25–26 units at best).
<!-- SECTION:ALTERNATIVES:END -->

