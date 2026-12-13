---
id: decision-025
title: 'TASK-150: IRadKitCommandInitializer stays public and is frozen in 1.x'
date: '2026-12-09T09:05:35Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
TASK-150 AC#3 left the visibility of IRadKitCommandInitializer open until N-40's spike (TASK-184 AC#1) showed whether a module repository's in-Revit test harness needs it. The spike (docs/decisions/2026-12-09-in-revit-test-harness-spike.md, 'Evidence for TASK-150 AC#3') drove commands through the interface 4/4 on Revit 2025, 2026 and 2027. With RAD·kit installed, those tests bind the installed SDK, not the package they compiled against, so the harness may use only frozen public surface.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
IRadKitCommandInitializer stays public, with no code change. It joins the frozen 1.x SDK surface (TASK-131). SDK.Testing wraps it with a small command runner for module repositories (TASK-184). Decided by the owner on 2026-12-09 (MANUAL-CHECKS section 2, item 1: 'as recommended').
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- TASK-131's public-API baseline includes the interface; changing it needs a major version.
- TASK-184 builds the harness on it with no InternalsVisibleTo.
- Growing it in 1.x follows TASK-131 AC#7's interface-growth rule (default interface members or extension methods).
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
Make it internal, with InternalsVisibleTo for Core and SDK.Testing. Rejected: a module repository's tests bind the installed SDK, so an internal type reached through InternalsVisibleTo would tie the harness to one SDK build.
<!-- SECTION:ALTERNATIVES:END -->

