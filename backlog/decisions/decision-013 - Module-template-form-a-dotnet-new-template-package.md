---
id: decision-013
title: 'Module template form: a dotnet new template package'
date: '2026-12-06T23:47:42Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
TASK-035 / V1-21 (05 §2.1, A-01): module authors need a starting point. The candidates were a dotnet new package and a GitHub template repository.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
A dotnet new package, RadKit.Revit.Templates, with the short names radkit-family and radkit-submodule. Its source lives in this repository; it is packed and published with the SDK, and its version tracks the SDK.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- A fresh module GUID and consistent names on every instance.
- It does not depend on the repository being public.
- RAD·kit's CI instantiates, restores, builds and tests it for every supported year.
- A GitHub template mirror is post-1.0.
- The package ID falls under the RadKit.* prefix reservation (N-31).
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- A GitHub template repository ("Use this template").
<!-- SECTION:ALTERNATIVES:END -->

