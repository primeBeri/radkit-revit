---
id: decision-020
title: >-
  Release-candidate test matrix: the latest point release on every year, the
  floor rotating
date: '2026-12-07T09:00:04Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
decision-010 sets a stated floor per Revit year, and N-26 tested the floor and the latest point release of each year: up to six Revit builds per release candidate on three years. Answered "as recommended" on 2026-12-07 (P0b question 10).
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
- Each release candidate runs N-26's checklist on the latest point release of 2025, 2026 and 2027, plus the floor build of one year, rotating between candidates.
- Every year's floor is run at least once before 1.0.0, in the rotation or in a smoke window. A year whose floor was not run is marked untested in the release notes (N-27 AC#4).
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- Three or four Revit runs per candidate instead of six.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- The floor and the latest build on all three years for every candidate (six runs).
- The latest build only, with every floor marked untested.
<!-- SECTION:ALTERNATIVES:END -->

