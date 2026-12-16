---
id: TASK-355
title: Move ricaun.RevitTest.TestAdapter to 1.12.1 once it is stable
status: Done
assignee:
  - '@claude'
created_date: '2026-12-15T19:40:36Z'
updated_date: '2026-12-16T00:15:20Z'
labels:
  - should-v1
  - chore
milestone: m-20
dependencies:
  - TASK-354
priority: low
ordinal: 41070
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-354. ricaun.RevitTest.TestAdapter 1.12.0 discovers no tests under a non-en-US Windows language: its console dies of a stack overflow (upstream ricaun-io/ricaun.RevitTest#90; en-GB here). 1.12.1-alpha.1 (2026-12-15) runs the console under InvariantCulture. On 2026-12-15 it passed 6 of 6 runs on this machine (2026 x1, 2027 x1, 2025 x4), every test reported once. 1.11.1 garbled 4 of 6 runs on 2025 the same day, so 1.12.1 also fixes TASK-354's copied results. A prerelease is not pinned on master: wait for the stable 1.12.1. Until then, TASK-354's report check fails any garbled run.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Directory.Packages.props pins ricaun.RevitTest.TestAdapter 1.12.1 (or a later stable), the three per-year IntegrationTests lockfiles are regenerated, and locked restore is clean on 2025/2026/2027
- [x] #2 tools/run-integration-tests.ps1 prints 'In-Revit report OK' on 2026 and 2027 once and on 2025 at least four runs in a row
- [x] #3 The pin's 'Not 1.12.0' comment is removed or rewritten
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. Pin 1.12.1 in the root and template Directory.Packages.props (ModuleTemplateTests ties them), rewrite the 'Not 1.12.0' comment, regenerate the three IntegrationTests lockfiles, locked restore per year. 2. run-integration-tests.ps1: 2026 and 2027 once, 2025 four in a row, each 'In-Revit report OK'. 3. Headless suite, CI 7/7. Minor call: the module template moves with the root pin, since its test requires the same version.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Owner decision (2026-12-15): keep 1.11.1 and wait for the stable 1.12.1; no prerelease pin.

2026-12-16: ricaun 1.12.1 (stable, 2026-12-15 23:44 UTC; release notes: fixes #90 via ricaun.NUnit 1.6.1 and an InvariantCulture console). Pinned in the root and the module template's Directory.Packages.props (ModuleTemplateTests requires them equal; minor call: the template moves too, so generated repositories also stop garbling on 2025). Lockfiles: only ricaun's version and hash changed; locked restore clean on 2025/2026/2027. run-integration-tests.ps1, 6 of 6 'In-Revit report OK: 65 results, 65 distinct tests, every one of 65 expected tests reported': 2026 (26.5.0.55), 2027 (27.3.0.28), then 2025 (25.5.10.17) four in a row; each 'Test Run Successful'. Headless 1966/1966 on 2026. NUnit stays 3.13.3. Learning capture: the history entry for TASK-354 now records the outcome; no new rule (the runner's check already enforces it).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Moves ricaun.RevitTest.TestAdapter from 1.11.1 to the stable 1.12.1, in RAD·kit's and the module template's Directory.Packages.props, with the three in-Revit lockfiles regenerated. 1.12.1 fixes upstream #90 (1.12.0 found no test under a non-en-US Windows) and, as the alpha showed, 2025's garbled reports (TASK-354): 6 of 6 in-Revit runs reported every one of 65 tests exactly once (2026, 2027, then 2025 four times in a row). The pin's comment, the integration-testing sample and the TASK-354 history entry are updated. Also, as housekeeping: TASK-301, 305 and 307 are typed bug so the bug-bar query sees them. Verification: locked restore on 2025/2026/2027; headless 1966/1966; CI.
<!-- SECTION:FINAL_SUMMARY:END -->
