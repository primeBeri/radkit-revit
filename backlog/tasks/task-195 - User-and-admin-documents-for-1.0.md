---
id: TASK-195
title: User and admin documents for 1.0
status: To Do
assignee: []
created_date: '2026-12-07T09:11:46Z'
updated_date: '2026-12-09T22:57:33Z'
labels:
  - must-v1
milestone: m-22
dependencies:
  - TASK-253
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: docs
ordinal: 40200
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-39, with the documentation legs of V1-02, V1-37 and V1-46: users and BIM managers need to install, update, distribute, remove and recover RAD·kit from the documents alone, checked on a clean VM. 1.0 ships unsigned (decision-003), so the documents must explain Revit's unsigned add-in prompt.

- **Tier (after decisions):** must-v1 · V1-39 (plus the doc legs of V1-02, V1-37, V1-46) · Size M · Phase P3 (AC#6 in P4) · Owner legs: AC#6
- **Depends on:** TASK-042, N-09. Optional links: N-19 and N-49 (D-09), N-38
- **Decisions applied:** decision-001 (no upgrade-from-0.9.x section, no V1-43 leg; TASK-111 dependency dropped); decision-003 (no signed-Bootstrap text; AC#7 explains the unsigned prompt and ‘Always Load’; TASK-114 dependency dropped); decision-004 (2025, 2026 and 2027); decision-007 (all-user set-up through the overlay); decision-010 (the floor per year)
- **Source:** 06 §3 N-48 (02 G-13; 04 E-06, DS-18, R10, T-09, T-17; 01 P-H08, P-D10, P-E07, G-1; 05 S-12)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The README links `installation.md`, `core-config.md` and every user and admin document (`README.md:68-74`)
- [ ] #2 `installation.md` covers install, replacing with a newer bundle, uninstall, About as the authoritative version after a Core self-update (V1-02), per-year removal of a module for 2025, 2026 and 2027 (V1-46), recovery by reinstalling the bundle (V1-44), and the supported floor per year (decision-010); the stale ‘Once RV1-F lands’ (`:66-67`) is removed
- [ ] #3 A BIM-manager distribution guide covers a flat, top-level share; both asset rules and the sidecar fields; copy-then-rename publishing and admin-only write on shares; doubled backslashes for UNC paths in HUML; a UNC mirror where many users share one IP; adding the release repository as a source; the per-year self-update scope (N-09 AC#5); and misnamed-asset visibility (until N-38 lands)
- [ ] #4 ‘Disable self-updates’ (`installation.md:55-56`) is replaced by the real mechanism (an empty sources list, or N-19's policy); all-user set-up through the `%PROGRAMDATA%` overlay is documented if N-19 ships, otherwise it is marked unsupported for 1.0
- [ ] #5 It carries TASK-042's trust section, and links SECURITY.md once N-49 exists
- [ ] #6 A read-through on a clean VM confirms every path and claim against 1.0, on 2025, 2026 and 2027
- [ ] #7 The unsigned add-in prompt is explained: what Revit shows at the first start, the ‘Always Load’ choice, and whether the prompt returns after a bundle reinstall or a Core self-update (as verified in N-26)
- [ ] #8 installation.md keeps the per-year Core self-update statement (decision-026, TASK-253): Update Modules updates only the running year's Core, each year offers its own, and About shows each year's version
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
From TASK-155 (2026-12-08): docs/installation.md's opening, folder tree and start step now name 2025.5+, 2026.5+ and 2027; the rest of the rewrite (floors, upgrade and uninstall per year) stays here.
<!-- SECTION:NOTES:END -->
