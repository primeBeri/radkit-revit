---
id: decision-011
title: 'OD-10: split RV1-H: diagnostics Should-v1, declarative hooks post-1.0'
date: '2026-12-06T23:47:40Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
Milestone m-3 "RV1-H — Declarative Hooks & Diagnostics (stretch)" mixes support tooling with a hooks design.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
Split it. Diagnostics (Copy Diagnostics, findable logs; V1-36) are Should-v1 in m-3. Declarative hooks move to Post-v1.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- m-3 is renamed and re-described in P0b (a manual description edit, 02 H-13). TASK-6 is split, and TASK-039 is merged per 02. TASK-100 and N-51 stay in m-3.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- Keep m-3 as a stretch goal.
- Move all of it after 1.0.
<!-- SECTION:ALTERNATIVES:END -->

