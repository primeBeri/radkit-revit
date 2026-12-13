---
id: decision-016
title: 'N-34 AC#2: forbid cross-module ribbon panel sharing'
date: '2026-12-06T23:47:45Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
module-naming.md:69 says panels merge by name; RibbonConfig.cs:27-28 says a panel belongs to one module; nothing validates either. One module's disable or failed reload can hide another module's buttons (03 CQ-12).
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
A panel belongs to one module. The loader warns and skips a second module's panel of the same name, naming both modules.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- The check sits in N-24 AC#2's Revit-free panel plan. module-naming.md and RibbonConfig.cs are made to agree. Item-level sharing is post-1.0 if needed.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- Allow merging by name, with reference-counted panel ownership.
<!-- SECTION:ALTERNATIVES:END -->

