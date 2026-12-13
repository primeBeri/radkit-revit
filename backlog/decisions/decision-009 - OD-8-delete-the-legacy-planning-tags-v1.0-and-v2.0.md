---
superseded_by: decision-21
updated_date: '2026-12-07T21:27:03Z'
id: decision-009
title: 'OD-8: delete the legacy planning tags v1.0 and v2.0'
date: '2026-12-06T23:47:38Z'
status: superseded
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
The tags v1.0 and v2.0 mark the May and June 2026 planning milestones. They would collide with product tags such as v1.0.0 and confuse readers of the public repository.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
Delete both tags locally and on the remote before the repository goes public and before rc.1. Products are tagged vMAJOR.MINOR.PATCH.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- TASK-128 AC#6 changes from rename to delete. The release workflow's tag guard need not allow for planning tags. The commits stay; only the labels go.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- Rename to planning/v1.0 and planning/v2.0.
- Keep them.
<!-- SECTION:ALTERNATIVES:END -->

