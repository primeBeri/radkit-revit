---
id: decision-010
title: >-
  OD-9: the support floor is the .NET 10 runtime, and it tracks Autodesk's .NET
  LTS moves
date: '2026-12-06T23:47:39Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
.NET 8 support ended in November 2026. Revit 2025.5 and 2026.5 run add-ins on .NET 10, and 2027 is natively .NET 10. Autodesk moves supported Revit versions to each new .NET LTS when the previous one expires.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
1.0 supports the Revit builds that run add-ins on .NET 10: 2025.5 and later, 2026.5 and later, and 2027. Going forward, RAD·kit's floor follows the .NET LTS that Autodesk moves supported Revit versions onto; each move is reviewed as a release decision.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- N-27 states the floor per year. N-26 tests the floor and the latest build of each year.
- The README and the release notes state the floor and the policy.
- Whether the SDK and Core target net8.0-windows or net10.0-windows goes to TASK-109's spike and onto the freeze-gate list, because the SDK's TFM is a frozen surface for module authors.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- The floor is each year's API pin (about x.4), which runs on the out-of-support .NET 8.
<!-- SECTION:ALTERNATIVES:END -->

