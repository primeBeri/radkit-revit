---
updated_date: '2026-12-10T14:14:41Z'
id: decision-007
title: >-
  OD-6: organisation-wide sources and policy through a read-only %PROGRAMDATA%
  overlay
date: '2026-12-06T23:47:36Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
V1-19 (Should): a BIM manager needs to set update sources for every user on a machine or across a practice.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
Option (a): a read-only machine-level config file under %PROGRAMDATA%, beneath each user's config.huml. Users cannot override the policy fields.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- N-19 (Should) implements it (TASK-175). Its schema is on the freeze-gate list. N-48 documents all-user set-up (for example deployment by GPO or Intune).
- TASK-175 settled the schema: two keys, `sources` (beneath the user's) and `updates` (`allow`, `notify` or `off`). It fails closed: an unreadable file, an unknown `updates` value, or a file not owned by Administrators or SYSTEM or that another account may change, sets `off`. Install from file and updates already staged are not governed. See docs/conventions/core-config.md, Machine config.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- (b) Default sources shipped inside the bundle.
- (c) Per-user configuration only, with policy in 1.1.
<!-- SECTION:ALTERNATIVES:END -->

