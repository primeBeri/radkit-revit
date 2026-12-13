---
id: TASK-195
title: User and admin documents for 1.0
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:46Z'
updated_date: '2026-12-13T03:06:51Z'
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
- [x] #1 The README links `installation.md`, `core-config.md` and every user and admin document (`README.md:68-74`)
- [x] #2 `installation.md` covers install, replacing with a newer bundle, uninstall, About as the authoritative version after a Core self-update (V1-02), per-year removal of a module for 2025, 2026 and 2027 (V1-46), recovery by reinstalling the bundle (V1-44), and the supported floor per year (decision-010); the stale ‘Once RV1-F lands’ (`:66-67`) is removed
- [x] #3 A BIM-manager distribution guide covers a flat, top-level share; both asset rules and the sidecar fields; copy-then-rename publishing and admin-only write on shares; doubled backslashes for UNC paths in HUML; a UNC mirror where many users share one IP; adding the release repository as a source; the per-year self-update scope (N-09 AC#5); and misnamed-asset visibility (until N-38 lands)
- [x] #4 ‘Disable self-updates’ (`installation.md:55-56`) is replaced by the real mechanism (an empty sources list, or N-19's policy); all-user set-up through the `%PROGRAMDATA%` overlay is documented if N-19 ships, otherwise it is marked unsupported for 1.0
- [x] #5 It carries TASK-042's trust section, and links SECURITY.md once N-49 exists
- [ ] #6 A read-through on a clean VM confirms every path and claim against 1.0, on 2025, 2026 and 2027
- [x] #7 The unsigned add-in prompt is explained: what Revit shows at the first start, the ‘Always Load’ choice, and whether the prompt returns after a bundle reinstall or a Core self-update (as verified in N-26)
- [x] #8 installation.md keeps the per-year Core self-update statement (decision-026, TASK-253): Update Modules updates only the running year's Core, each year offers its own, and About shows each year's version
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. installation.md: a Requirements section (the floor per year, decision-010, and the Bootstrap's own message below it); the unsigned prompt in full (AC#7: what Revit shows, Always Load vs Load Once, and that Revit records the choice per Revit year under the add-in id, which no reinstall or Core self-update changes; the RC confirms it, TASK-146); which version is installed (About is authoritative after a Core self-update; PackageContents.xml's AppVersion names the bundle last unzipped); recovery by reinstalling the bundle; turning updates off (an empty sources list, check-for-updates, the machine policy). 2. New docs/distribution.md, the BIM-manager guide (AC#3): a flat top-level share, both asset rules and the sidecar, copy-then-rename publishing, admin-only write, doubled backslashes in HUML, a UNC mirror for a shared address, the release repository as a Core source, per-year self-update scope, misnamed-asset visibility (TASK-169 shipped: one Information line per check). 3. README links installation, core-config, distribution, trust model (AC#1). 4. AC#5: the trust section is linked; SECURITY.md waits for TASK-196. AC#6 is the owner's clean-VM read-through at P4.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
From TASK-155 (2026-12-08): docs/installation.md's opening, folder tree and start step now name 2025.5+, 2026.5+ and 2027; the rest of the rewrite (floors, upgrade and uninstall per year) stays here.

Shipped (PR): docs/distribution.md (new, the BIM-manager guide, AC#3) and installation.md: Requirements (floor per year, decision-010, quoting the Bootstrap's RuntimeFloor message), the unsigned prompt (AC#7), Which version is running (About authoritative; PackageContents AppVersion names the bundle last unzipped, as a Core self-update applies one year's Contents only), Recover by reinstalling (a staged Core is applied into the bundle's folder, so a reinstall replaces it; Staging\core named for a pending one). README links installation, distribution, core-config and the trust model (AC#1). AC#2's 'Once RV1-F lands' and AC#4's 'Disable self-updates' were already gone (TASK-295/decision-032 replaced the latter with the machine policy, and the %PROGRAMDATA% overlay is documented since N-19 shipped); the turn-off table in distribution.md collects every mechanism. AC#3's misnamed-asset visibility documents TASK-169 as shipped (one Information line per check). AC#5: trust model linked from both pages; SECURITY.md does not exist yet (TASK-196), so there is nothing to link. AC#7 evidence: on this machine HKCU\Software\Autodesk\Revit\Autodesk Revit 2026\CodeSigning holds RAD·kit's ClientId 3E7A2B1C-… = 1 (value name = the AddInId alone, no path or hash), and 2025/2027, where smokes click Load Once, hold none; the ClientId is fixed across versions and a Core self-update does not touch the manifest, so the prompt does not return. TASK-146's RC leg ('Always Load behaves as N-48 documents') confirms it on the clean VM. Claims checked against code: install-from-file values allow/off (core-config), highest version per id (CatalogueFilter), path source top-level *.zip only (FileSystemSource), a staged Core applied into the install directory (CoreStagedUpdate). Link check: every relative link and anchor resolves.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-13T03:06:51Z

---

Paused at AC#6: the clean-VM read-through on 2025, 2026 and 2027 is the owner's P4 leg (TASK-146's RC run); everything else is in the PR.

---
<!-- COMMENTS:END -->
