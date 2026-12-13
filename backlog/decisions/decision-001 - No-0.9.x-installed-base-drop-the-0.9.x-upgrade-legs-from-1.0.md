---
id: decision-001
title: 'No 0.9.x installed base: drop the 0.9.x upgrade legs from 1.0'
date: '2026-12-06T23:47:29Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
0.9.1 has only been deployed for testing on the owner's development machine: there is no GitHub release, and the bundle exists only as a CI artefact. The audit's v1.0 definition assumed 0.9.x users to upgrade: V1-43 (Must), the 0.9.1 legs of V1-10, V1-30, V1-35 and V1-39, N-10 AC#6-8, N-26 AC#6, 06 §7.3 #4 (preserve the 0.9.1 fixtures) and TASK-111's widening to legacy config.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
1.0 is the first supported release and 0.9.x was a preview. There is no installed base to upgrade.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- V1-43 (Must) is not applicable: downgraded by this decision (00:167-168).
- Dropped: V1-10's 0.9.1 → RC leg (the rc.N → rc.N+1 leg stays), V1-30's "upgrade from 0.9.1" step, V1-39's upgrade-from-0.9.x document, N-10 AC#6-8, N-26 AC#6, and owner step 06 §7.3 #4.
- V1-35's migration notes shrink to one line: 0.9.x was a preview; rebuild modules against SDK 1.0.
- TASK-111 reverts to its original scope: remove the legacy disabled-modules.txt fallback now, with no migration window.
- The owner fixes this machine's config.huml year literal by hand before any 2025 run (06 §7.3 #5).
- Optional: deprecate the SDK 0.9.x packages on nuget.org at 1.0, pointing to 1.0.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- Keep the plan as written, treating SDK 0.9.1 on nuget.org as an installed base.
- Drop the legs but keep a startup warning when modules-directory points at another year's default folder.
<!-- SECTION:ALTERNATIVES:END -->

