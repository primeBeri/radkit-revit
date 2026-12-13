---
updated_date: '2026-12-10T23:59:31Z'
id: decision-032
title: >-
  TASK-175 follow-up: the machine config can block Install from file…; blocked
  by default under notify and off
date: '2026-12-10T23:59:17Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
TASK-175's machine config (decision-007) governs only the configured update sources: under updates: "notify" or "off", Update Modules installs nothing, but Install from file… in Module Management still installs any zip a user chooses. Asked after the TASK-175 manual check whether running Revit as administrator would allow installs under notify (it does not: the policy is the same for every account), the owner chose to block Install from file… too.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->

Owner, 2026-12-10: block Install from file…, with its own setting so administrators can choose it apart from the update sources.
- New machine-config key install-from-file: "allow" or "off". A user's own config cannot set it.
- Absent, it follows updates:: allowed under allow, blocked under notify and off. So setting notify alone blocks it.
- Set, it decides Install from file… on its own, either way (e.g. updates: "off" with install-from-file: "allow" lets IT hand out zips while automatic sources stay closed).
- An unknown value blocks, with a warning naming the file, as updates: does: a policy an administrator wrote is meant to restrict.
- Blocked, the button stays and says so when clicked, naming the file; no file picker opens and nothing is installed.
Implemented by TASK-295.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
This is policy, not enforcement: a user can still unzip a module into their own modules-directory, which RAD·kit cannot prevent; the docs keep pointing to application control (AppLocker, WDAC) for that. Updates a user staged before the policy changed are still applied at the next start, as today. Adds one key to the machine-config schema before the 1.x freeze (docs/conventions/core-config.md).
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
Leave Install from file… ungoverned (TASK-175's behaviour): rejected by the owner. Govern it with updates: alone, no separate key: rejected, because administrators may want zips from IT while automatic sources stay closed, or the reverse.
<!-- SECTION:ALTERNATIVES:END -->

