---
id: decision-027
title: 'TASK-185: entry-type stays required in module.huml for 1.0'
date: '2026-12-10T05:09:20Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
TASK-185 AC#1 (03 CQ-23) asked that entry-type become optional, the loader finding the IRadKitModule implementer by scanning, or that a decision not to be recorded. The same AC made OnRevitStartup, OnRevitShutdown and OnUnload default interface methods, which landed.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
entry-type stays required for 1.0. The module template writes it, and the install-time gate (UpdateStaging's EntryTypeProblem) checks it from metadata without loading the assembly.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
No second code path in the loader, staging and the template, and no rule for an assembly with two implementers. Making the key optional later is a 1.x-compatible change (a new optional default), so nothing is lost by waiting for a module author to ask for it.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
Scan the assembly for the single public IRadKitModule implementer when entry-type is absent: rejected for 1.0, as above.
<!-- SECTION:ALTERNATIVES:END -->

