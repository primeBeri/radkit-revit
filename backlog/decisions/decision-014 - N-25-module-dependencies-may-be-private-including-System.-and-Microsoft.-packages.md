---
superseded_by: decision-24
updated_date: '2026-12-08T18:50:39Z'
id: decision-014
title: >-
  N-25: module dependencies may be private, including System.* and Microsoft.*
  packages
date: '2026-12-06T23:47:43Z'
status: superseded
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
ModuleLoadContext sends every System.* and Microsoft.* name to the Default ALC, so a module can never load its own copy of a Microsoft.* NuGet package (03 CQ-04, 06 CR-01).
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
Accept the change. Delegate System.* and Microsoft.* names only when the Default ALC can serve them (on the TPA list or already loaded); otherwise load the module's private copy. The contract assemblies stay unconditional.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- N-25 lands with TASK-126 in P1, checked against Revit 2027's native add-in isolation from TASK-109's spike (OD-3). V1-18's acceptance module may use a private Microsoft.* package.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- Keep the delegation and document the limitation.
<!-- SECTION:ALTERNATIVES:END -->

