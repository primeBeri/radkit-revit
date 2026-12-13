---
id: TASK-196
title: CHANGELOG.md and SECURITY.md
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:48Z'
updated_date: '2026-12-13T12:19:45Z'
labels:
  - should-v1
milestone: m-22
dependencies:
  - TASK-042
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: docs
ordinal: 40800
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-35: there is no CHANGELOG or SECURITY.md. decision-001 shrinks the migration notes to one line, because 0.9.x was a preview with no installed base.

- **Tier (after decisions):** should-v1 · V1-35 · Size S · Phase P3 · Owner legs: the owner chooses the reporting route
- **Depends on:** TASK-042. No Must task depends on this one (02 C-05)
- **Decisions applied:** decision-001 (AC#1's migration notes become one line)
- **Source:** 06 §3 N-49 (02 G-24; 01 P-H09)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 CHANGELOG.md has a 1.0 section whose migration note says that 0.9.x was a preview and that modules are rebuilt against SDK 1.0
- [x] #2 SECURITY.md gives a reporting route and points to TASK-042's trust section
- [x] #3 The release body links both
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. CHANGELOG.md (Keep a Changelog) with a 1.0.0 section: what 1.0 is, and decision-001's one-line migration note (0.9.x was a preview; rebuild modules against SDK 1.0). 2. SECURITY.md: supported versions, the reporting route (GitHub private vulnerability reporting, which the owner enables; never a public issue), what to include, scope (third-party modules go to their authors), and what is by design per the trust model (TASK-042). 3. AC#3 enforced: Get-ReleaseInfo.ps1 refuses to publish notes that do not link CHANGELOG.md and SECURITY.md, with a Test-CiGuards.ps1 case (red first); notes README says so. 4. README and installation.md link both (TASK-195 AC#5's note).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
From TASK-195: once SECURITY.md exists, link it from README's Documentation list and from docs/installation.md beside the trust-model link (TASK-195 AC#5).

AC#1: CHANGELOG.md (Keep a Changelog) 1.0.0 section, unreleased, with decision-001's migration line, the supported-versions line and 1.0 by area. AC#3 enforced rather than remembered: Get-ReleaseInfo.ps1 refuses to publish notes that do not name CHANGELOG.md and SECURITY.md; Test-CiGuards.ps1 case red (exited 0) then green, every other guard case still passes; docs/release/notes/README.md gives the paragraph with full URLs (a release body does not resolve relative links). AC#2: SECURITY.md recommends GitHub private vulnerability reporting (no email, so nothing personal is published); the repository has it switched off (API: enabled=false), so the route is the owner's to choose and switch on: MANUAL-CHECKS. Linked from README and installation.md (TASK-195 AC#5's note). All links and anchors resolve.

Owner enabled GitHub private vulnerability reporting on primeBeri/radkit-revit (2026-12-13; API private-vulnerability-reporting enabled=true), so SECURITY.md's route works.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-13T03:19:16Z

---

Paused at AC#2: the owner chooses the reporting route (recommended: switch on private vulnerability reporting in the repository's settings, as SECURITY.md describes). If another route is chosen, change SECURITY.md's 'Reporting a vulnerability' section and close.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
CHANGELOG.md (1.0.0 section with decision-001's migration note) and SECURITY.md (reporting through GitHub's private vulnerability reporting, scope, and what is by design per the trust model) are in the repository. Release publishing refuses notes that do not link both, a guard self-tested in Test-CiGuards.ps1. The owner enabled private vulnerability reporting on 2026-12-13 (confirmed through the API), so the reporting route works.
<!-- SECTION:FINAL_SUMMARY:END -->
