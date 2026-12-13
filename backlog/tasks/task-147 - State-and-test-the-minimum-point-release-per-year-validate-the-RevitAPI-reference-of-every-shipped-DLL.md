---
id: TASK-147
title: >-
  State and test the minimum point release per year; validate the RevitAPI
  reference of every shipped DLL
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:15Z'
updated_date: '2026-12-09T09:05:48Z'
labels:
  - must-v1
milestone: m-18
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: chore
ordinal: 21700
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-01 needs a stated, tested floor for each Revit year. decision-010 sets it: the builds that run add-ins on .NET 10 (2025.5 and later, 2026.5 and later, and 2027), tracking Autodesk's .NET LTS moves. Today only Core's RevitAPI reference is checked when the bundle is packed (`pack-bundle.ps1:89-107`).

- **Tier (after decisions):** must-v1 · V1-01 · Size S · Phase P1 · Owner legs: AC#4 (run inside N-26)
- **Depends on:** none (OD-9 is decided by decision-010)
- **Decisions applied:** decision-010 (AC#1 applies the decided floor and policy instead of deciding OD-9; AC#3 states the policy); decision-004 (2027 is covered)
- **Source:** 06 §3 N-27 (02 G-11; 04 E-04 #3; 00 OD-9; 01 P-B10)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The floor per year from decision-010 (2025.5 and later, 2026.5 and later, 2027) and its policy (it follows Autodesk's .NET LTS moves, each move reviewed as a release decision) are written down once in `docs/decisions/`, citing decision-010
- [x] #2 `pack-bundle.ps1` checks the RevitAPI reference of every shipped DLL, not only Core's (`:89-107`), in every year's component including R2027, and fails above that year's stated floor
- [x] #3 The README and the release notes name the floor per year and the LTS-tracking policy, and say that 2025 and 2026 builds before .5 are unsupported (`README.md:5-7`)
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
Plan 2026-12-09 (Claude, owner-delegated overnight run):
1. AC#1: docs/decisions/2026-12-09-minimum-point-release-per-year.md, citing decision-010.
   - The floor per year: 2025.5+, 2026.5+, 2027 (2027.0+).
   - The same floors as RevitAPI AssemblyVersions (25.5.0.0 / 26.5.0.0 / 27.0.0.0). The installed builds show that RevitAPI's AssemblyVersion tracks the point release: 2025.5.10 is 25.5.10.0 and 2026.5 is 26.5.0.0.
   - The LTS-tracking policy, what "unsupported" means below the floor (TASK-165's dialog), and the release-notes wording.
2. AC#2: pack-bundle.ps1 reads the RevitAPI and RevitAPIUI references of every DLL in every year's component. It fails on a wrong major (year cross-contamination) or a version above the year's floor: .NET will not bind a reference newer than the loaded assembly.
3. AC#3: the README names the floor per year and the policy, and says builds before .5 are unsupported. The release notes do not exist yet: TASK-128 owns them, so it gains an AC to carry the decision record's wording.
4. AC#4 runs only at the RCs, and docs/release/rc-checklist.md already builds it in (decision-020 rotation, line 48). It moves to TASK-146, the RC-record task, instead of leaving a third task paused in m-18.
5. Standard verification, plus pack-bundle (the bundle tier) with a negative check that the floor guard fires; inline self-review; PR.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
From TASK-155 (2026-12-08): on 2027 the per-DLL floor check must use RevitAPI 27.0.10, not 27.0.0: Toolkit and Extensions 2027.0.0 (the lowest releases) reference 27.0.10 while the API packages are 2027.0.0 (Directory.Packages.props comment).

AC#4 (N-26 floor coverage) moved to TASK-146 as AC#8: it can only be met at the RCs that TASK-146 records, and rc-checklist.md already builds it into the decision-020 rotation. Moving it avoids a third paused task in m-18 (roadmap-status warns at 3 In Progress). The release-notes half of AC#3 is now TASK-128's new AC, because no release notes exist before that workflow; the wording is fixed in the decision record.

Measured while dry-running the per-DLL check against tonight's Release R25 and R26 Core outputs (10 RevitAPI/RevitAPIUI references per year):
- Core references RevitAPI 25.0.0.0 and 26.0.4.0.
- Nice3point.Revit.Extensions and Nice3point.Revit.Toolkit reference 25.4.60.0 and 26.4.10.0. Those are the highest references in the bundle, so they set its real floor, and the old Core-only check never read them.
- With the floor at 25.5.0.0 / 26.5.0.0, nothing is over. With the floor lowered (24.9 / 26.0), all 10 references are flagged, so the guard fires.
- A Nice3point bump compiled against 2025.6+ or 2026.6+ would now fail pack-bundle instead of failing to load on the floor build.

2026-12-09: the first real bundle run failed the 2027 floor as first set (27.0.0.0). Toolkit and Extensions 2027.0.0 reference RevitAPI 27.0.10.0, which TASK-155 had already recorded in Directory.Packages.props: no release references 27.0.0.0.
- Decision (Claude, a minor call within decision-010's "2027"): 2027's stated floor is RevitAPI 27.0.10.0, 2027's first update, because that is the floor RAD·kit can stand behind.
- Whether 2027.0 itself works rests on Revit's resolver (27.4 references bound on a 27.3 host in TASK-109, with no recorded mechanism). The RC floor run should settle it on a 2027.0 install if one exists.
- I corrected the record's mechanism claim ("will not bind" is now "binds only through Revit's resolver, unexplained").
- I fixed a false "Contents/{year} OK" line that printed after floor errors.

Verified:
- pack-bundle passes all three years (25.5.0.0 / 26.5.0.0 / 27.0.10.0; 10 references each).
- Negative runs: the 2026 floor at 26.0.0.0 gives 3+ errors and exit 1; the 2027 floor at 27.0.0.0 gives 4 errors, exit 1 and no OK line.
- Standard verification R25/R26/R27: 709/709 each, 0 warnings, format exit 0. It ran on the first commit; later commits touch only the script and docs.
- Betterleaks over master..HEAD: no leaks.

DoD: standard verification and the bundle tier ran, and no Revit smoke is needed (no runtime code changed). The docs, build.md and rc-checklist were updated. Self-review: script and docs only, so no load-wall, ALC or SDK surface is touched. Learning capture: the per-DLL check enforces the floor, and its failure message names the decision record, so no new rule; build.md's two copies of the old Core-only statement were swept. Done on merge of PR #57.

2026-12-09, owner (MANUAL-CHECKS section 2, item 5): 'keep'. The 2027 floor stays at 2027's first update (RevitAPI 27.0.10). The rc.3 floor run on a 2027.0 install remains the way to revisit it.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
States the minimum Revit point release per year and makes the bundle enforce it.

- docs/decisions/2026-12-09-minimum-point-release-per-year.md writes the floor down once, citing decision-010:
  - 2025.5+ (RevitAPI 25.5.0.0), 2026.5+ (26.5.0.0), and 2027 from its first update (27.0.10.0);
  - why 2027's floor is the first update: no Nice3point Toolkit or Extensions release references 27.0.0.0;
  - the LTS-tracking policy, what happens below the floor, and the release-notes paragraph.
- tools/pack-bundle.ps1 checks the RevitAPI/RevitAPIUI reference of every DLL in every year's component, not only Core's. It fails on another year's major or above the floor. Today the Nice3point libraries set the real floor (25.4.60, 26.4.10, 27.0.10), and the old Core-only check never read them.
- The README states the supported builds and the policy.
- rc-checklist.md links the record.
- Moved: AC#4 (floor coverage at the RCs) went to TASK-146 as AC#8, and the release-notes wording to TASK-128 as a new AC. Both can only be met there.

Tests:
- Bundle tier: pass, plus negative runs on 2026 and 2027.
- Standard verification R25/R26/R27: 709/709 each, 0 warnings, format clean.
<!-- SECTION:FINAL_SUMMARY:END -->
