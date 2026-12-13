---
id: decision-008
title: 'OD-7: Huml.Net goes stable before RAD·kit''s freeze gate'
date: '2026-12-06T23:47:37Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
RAD·kit pins Huml.Net 0.2.0-rc.1. The owner maintains Huml.Net.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
Publish a stable Huml.Net release and upgrade RAD·kit to it before the freeze gate (P3), so that TASK-131 AC#3's golden HUML corpus and smoke window 2c run against it. Fallback: if it slips past the freeze gate, ship the pinned rc with a waiver recorded at the rc.1 gate.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- An upgrade after the freeze gate changes the bundle and forces a new release candidate (06 §8.3).
- N-33 becomes: verify the stable upgrade, or record the waiver.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- Ship the pinned rc with a waiver.
- Vendor the library source.
<!-- SECTION:ALTERNATIVES:END -->

