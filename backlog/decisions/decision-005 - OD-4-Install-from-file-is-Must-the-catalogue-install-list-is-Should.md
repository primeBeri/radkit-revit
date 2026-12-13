---
id: decision-005
title: 'OD-4: Install from file is Must; the catalogue install list is Should'
date: '2026-12-06T23:47:33Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
V1-17: users currently copy a module they do not have into the Modules folder by hand.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
Option (b): "Install from file…" in Module Management is Must (N-13, with identity checks). Listing modules that configured sources offer but that are not installed is Should (N-18).
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- N-13 stays in m-4 stream (iii). N-18 stays Should. TASK-085's first-install guide covers install from file.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- (a) A catalogue-driven install list as Must.
- (c) Documented manual copy only.
<!-- SECTION:ALTERNATIVES:END -->

