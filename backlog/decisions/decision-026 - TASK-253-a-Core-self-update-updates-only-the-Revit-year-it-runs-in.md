---
id: decision-026
title: 'TASK-253: a Core self-update updates only the Revit year it runs in'
date: '2026-12-09T22:57:12Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
One RAD·kit bundle carries a Core for every supported year, in Contents/{year}/. Update Modules in Revit {year} stages only that year's Core; the other years keep theirs until Update Modules runs in them. TASK-164 (AC#5) asked whether one update should stage every installed year.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
Option B, the owner's choice on 2026-12-09: a Core self-update applies to the running Revit year only, and each year offers its own update. The user and admin documents say so.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
No new code. Each year's own Bootstrap guards its own install and its own staging root, matching the year-scoped design of staging, configuration and modules. A user with several years runs Update Modules in each; About shows each year's version. A cross-year update would be a new feature, post-1.0.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
A. Stage every installed year from the one bundle. Rejected: Core would read each other year's installed version and minimum Bootstrap, and write into staging roots another running Revit may hold (TASK-172's lock is per year).
<!-- SECTION:ALTERNATIVES:END -->

