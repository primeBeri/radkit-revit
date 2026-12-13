---
id: decision-019
title: >-
  Tripwire on decision-004: a worst-case Revit 2027 spike report triggers an
  owner review
date: '2026-12-07T09:00:03Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
Roadmap r1 re-derived the critical path with Revit 2027 (decision-004): about 23 units at best, 24 in the middle case and 29 at worst, against about 21 without 2027. The gap is one unknown: whether 2027's native add-in isolation forces a Core and loader rework (TASK-109 AC#1). Answered "as recommended" on 2026-12-07 (placement question P3).
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
- If TASK-109 reports the worst case (2027's isolation needs a Core and loader rework ahead of N-07, N-25 and N-10, or 2027 cannot be supported without breaking a frozen 1.x surface), the owner reviews decision-004 when the spike ends and before the rework starts, with "2027 in 1.1" (decision-004's first alternative) on the table. The review is recorded as a decision.
- The spike reports AC#1-2 (the isolation verdict and the decision-014 check) first, AC#3 (the target framework) second, AC#4 last, so the review can happen early.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- The trigger is set before any sunk cost. The best and middle cases go ahead without a review.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- Accept the worst-case date now, with no review.
- Re-open decision-004 only if the RC dates slip.
<!-- SECTION:ALTERNATIVES:END -->

