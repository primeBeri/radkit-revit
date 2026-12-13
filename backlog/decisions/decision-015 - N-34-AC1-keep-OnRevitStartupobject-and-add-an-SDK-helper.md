---
id: decision-015
title: 'N-34 AC#1: keep OnRevitStartup(object) and add an SDK helper'
date: '2026-12-06T23:47:44Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
IRadKitModule.OnRevitStartup(object) receives a UIControlledApplication at Revit start-up but a UIApplication on hot reload, so every module must handle both types (IRadKitModule.cs:19-36).
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
Keep the object signature. Document both types, and add an SDK helper (N-35) so authors do not each write the type switch.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- No breaking SDK change. The samples, the template and the module AGENTS.md use the helper. Recorded before TASK-131's API baseline.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- A typed context interface implemented by Core (a breaking change now).
- Two typed methods, OnRevitStartup and OnReload.
<!-- SECTION:ALTERNATIVES:END -->

