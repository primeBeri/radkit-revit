---
id: decision-004
title: 'OD-3: Revit 2025, 2026 and 2027 in 1.0'
date: '2026-12-06T23:47:32Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
The audit recommended 2027 in 1.1. Revit 2027 runs on .NET 10 and introduces native add-in isolation (TASK-109), which may interact with RAD·kit's collectible module load contexts and the Bootstrap hand-off.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
1.0 supports Revit 2025, 2026 and 2027.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- V1-01 covers three years. V1-42 becomes Must. TASK-109 and N-58 become Must-v1 in a 1.0 milestone, and the "1.1 — Revit 2027" milestone is not created.
- TASK-109's spike moves to the start of P1, ahead of N-25 and N-10, because it is the largest unknown. It covers native add-in isolation against RAD·kit's ALCs, the .NET 10 runtime, and the net8 versus net10 TFM question (OD-9).
- CI, the per-year configurations (Release R27), lockfiles, the bundle and its validation, the in-Revit tier, every smoke window and the RC record all gain 2027. Owner Revit time grows by about half.
- 06's critical path (about 21 units) no longer holds and is re-derived at roadmap r1.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- 2025 and 2026, with 2027 in 1.1 (the audit's recommendation).
- 2026 and 2027 only.
<!-- SECTION:ALTERNATIVES:END -->

