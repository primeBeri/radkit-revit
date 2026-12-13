---
id: decision-012
title: 'OD-11: release candidates are GitHub prereleases plus a path source'
date: '2026-12-06T23:47:41Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
RAD·kit's GitHub source ignores prereleases (GitHubReleasesSource.cs:17-18), so a prerelease never reaches GitHub-channel users.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
RCs are published as GitHub prereleases. Testers receive them through a folder or UNC path source. The GitHub-channel legs run against a separate public test repository.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- TASK-128 builds prereleases. N-09 AC#6's GitHub leg and TASK-123 use the public test repository (06 §7.3 #12, D-15).
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- RCs as normal GitHub releases.
<!-- SECTION:ALTERNATIVES:END -->

