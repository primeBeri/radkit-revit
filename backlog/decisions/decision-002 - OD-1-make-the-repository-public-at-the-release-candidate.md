---
id: decision-002
title: 'OD-1: make the repository public at the release candidate'
date: '2026-12-06T23:47:30Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
V1-16 (the GitHub channel) and V1-34 (anonymously reachable release, package and project URLs) are Must. The NuGet packages already link to this repository.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
Option (a): primeBeri/radkit-revit becomes public before the rc.1 dispatch.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- TASK-143 (N-62) comes first: its PR check is required, then the history scan runs, and the owner records rewrite or accept for the four commits that hold the username (06 D-23).
- N-28 carries out the switch. The legacy tags are deleted first (OD-8).
- Being public opens SignPath Foundation as the post-1.0 signing route (OD-2).
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- (c) A separate public releases-only repository.
- (b) Stay private and add token authentication to the GitHub source.
<!-- SECTION:ALTERNATIVES:END -->

