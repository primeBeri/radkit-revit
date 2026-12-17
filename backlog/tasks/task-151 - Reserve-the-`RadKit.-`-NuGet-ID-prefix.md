---
id: TASK-151
title: Reserve the `RadKit.*` NuGet ID prefix
status: Done
assignee: []
created_date: '2026-12-07T09:10:22Z'
updated_date: '2026-12-17T00:04:10Z'
labels:
  - should-v1
milestone: m-18
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: chore
ordinal: 40700
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-26 asks for the SDK packages to be listed with the `RadKit.*` prefix reserved, which protects the IDs from look-alikes, including the template package `RadKit.Revit.Templates` (decision-013).

- **Tier (after decisions):** should-v1 · V1-26 · Size S · Phase P3 · Owner legs: yes (the nuget.org account)
- **Depends on:** none. It may need N-28 for web presence (the repository goes public, decision-002), and it covers N-40's package if one ships (D-19)
- **Decisions applied:** none (decision-013 confirms the template package ID)
- **Source:** 06 §3 N-31 (02 G-26; 05 P-09, A-16; 01 L-04)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The application for Package ID Prefix Reservation is submitted on nuget.org
- [x] #2 nuget.org shows the SDK, SDK.Testing and template (`RadKit.Revit.Templates`) packages with the prefix-reserved tick
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-12: application steps given to the owner (an email to nuget.org's account team from the primeBeri account, as nuget.org's ID prefix reservation page describes; see MANUAL-CHECKS). The owner has the email ready to send, with the project link noted as going public this month. nuget.org already lists RadKit.Revit.SDK and RadKit.Revit.SDK.Testing 2026.0.9.1 under primeBeri, and no other owner has a RadKit.* package, so the reservation affects nobody else. AC#2 waits for RadKit.Revit.Templates' first publish.

2026-12-12: the owner sent the application to nuget.org (recorded in MANUAL-CHECKS). Waiting on nuget.org's reply; AC#2 then, and for the template package at its first publish.

2026-12-15: nuget.org reserved the prefix RadKit for account primeBeri (owner's email from NuGet support). Checked through nuget.org's search API (verified flag): RadKit.Revit.SDK 2026.0.9.1 and RadKit.Revit.SDK.Testing 2026.0.9.1 show verified: true, owner primeBeri. RadKit.Revit.Templates is not published yet (its first publish is rc.1), so AC#2's last package is checked then. RC-70 step 1 now lists the tick on all three packages, so the check runs with the release.

2026-12-17: closed at the owner's word. Re-checked on nuget.org's search API: RadKit.Revit.SDK and RadKit.Revit.SDK.Testing 2026.0.9.1 show verified: true, owner primeBeri. RadKit.Revit.Templates is still unpublished. The reservation covers the whole RadKit prefix, so it gets the tick at its first publish. RC-70 step 1 checks that at rc.1, so AC#2's last package is verified with the release, not on this task. DoD: no code or docs change; there is nothing to build or review.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
nuget.org reserved the RadKit package-ID prefix for the primeBeri account (2026-12-15), after the owner's application of 2026-12-12. The SDK and SDK.Testing packages show the prefix-reserved tick. The template package, RadKit.Revit.Templates, is first published at rc.1, and RC-70 step 1 checks its tick then.
<!-- SECTION:FINAL_SUMMARY:END -->
