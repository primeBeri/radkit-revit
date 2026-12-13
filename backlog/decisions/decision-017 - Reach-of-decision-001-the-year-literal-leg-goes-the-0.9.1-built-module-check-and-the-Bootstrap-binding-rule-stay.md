---
id: decision-017
title: >-
  Reach of decision-001: the year-literal leg goes; the 0.9.1-built module check
  and the Bootstrap binding rule stay
date: '2026-12-07T08:59:46Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
decision-001 dropped the 0.9.x upgrade legs because nothing installed needs preserving. Preparing P0b raised how far that reaches (P0b questions 3 and 4, answered "as recommended" on 2026-12-07).
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
- V1-03's year-literal side-by-side leg is dropped. The owner fixes the dev machine's `config.huml` by hand (`{year}` in `modules-directory`), and TASK-111 removes the legacy disabled-modules fallback with no migration window.
- TASK-131 AC#5 stays: AlphaModule built against the nuget.org RadKit.Revit.SDK 0.9.1 package loads Active on the 1.0 release candidate on Revit 2025 and 2026. It is a cheap backward-compatibility check of the SDK, not an upgrade leg.
- N-10 keeps the Bootstrap binding rule as a criterion: Core never binds a Bootstrap type newer than the hosting Bootstrap's. The hazard is not specific to 0.9.1: any later 1.x Core self-updated onto the 1.0 Bootstrap has it.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- decision-001 stands, as amended here.
- TASK-131 AC#5 covers 2025 and 2026 only: there is no SDK 0.9.1 package for 2027.
- N-10 grows by one criterion; N-55 and TASK-117 follow the binding rule.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- Drop the 0.9.1-built module check and the binding rule with the rest of decision-001's legs.
- Keep the year-literal leg, which needs TASK-111's widened start-up warning.
<!-- SECTION:ALTERNATIVES:END -->

