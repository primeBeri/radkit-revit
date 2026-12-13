---
id: decision-031
title: >-
  TASK-131: from 1.0.0, the pull request that adds SDK API fails until it bumps
  the minor
date: '2026-12-10T10:52:21Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
TASK-131 tracks every public SDK and SDK.Testing change in PublicAPI.Unshipped.txt, and a version policy fails a Version that can't carry it (an addition in a patch, a removal outside a new major). With master's Version left at the last release (option B), an addition merges green and the failure lands at release time, on whoever sets the next version. The owner was asked in MANUAL-CHECKS §2 item 2.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
Option A (owner, 2026-12-10). Straight after each stable release, in the pull request that moves the API baseline, master's Version goes to the next patch with a -dev tag (after 1.0.0: 1.0.1-dev). The version policy already treats prerelease tags as their release, so a pull request that adds API fails until it also moves Version to the next minor (1.1.0-dev), and one that removes API until it moves to the next major. Nothing changes before 1.0.0: master stays at 0.9.1 until 1.0.0-rc.1.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
The choice of minor vs holding a change back is made with the change, in review. Dev builds and local packs report a prerelease number (1.0.1-dev). No build or policy change is needed: docs/conventions/compatibility.md carries the release step.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
B: leave Version at the last release until release time (today's behaviour before 1.0.0); rejected because the failure lands on the release, away from the change.
<!-- SECTION:ALTERNATIVES:END -->

