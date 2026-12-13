---
id: decision-006
title: 'OD-5: the generic HTTPS URL source is post-1.0'
date: '2026-12-06T23:47:34Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
The audit brief listed distribution from "a URL/GitHub release". Path, UNC and GitHub releases sources already exist (V1-14 to V1-16). V1-20 is a generic HTTPS index source.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
Post-v1. "URL" in the brief means the GitHub release channel. N-60 adds a generic HTTPS index source in 1.1.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- No new source type and no new config-schema field before the freeze gate. V1-20 stays Post-v1.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- Should-v1, landing before the freeze gate.
- Must-v1.
<!-- SECTION:ALTERNATIVES:END -->

