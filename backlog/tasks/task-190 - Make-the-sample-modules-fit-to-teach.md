---
id: TASK-190
title: Make the sample modules fit to teach
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:37Z'
updated_date: '2026-12-09T11:01:19Z'
labels:
  - should-v1
milestone: m-13
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: chore
ordinal: 22800
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The sample modules are what authors copy (V1-21, V1-22), yet they carry a 2026-literal link, missing icon PNGs, a non-SemVer version, links that will not resolve for users, and unread attributes.

- **Tier (after decisions):** should-v1 · V1-21, V1-22 · Size S · Phase P1 · Owner legs: none
- **Depends on:** none
- **Decisions applied:** decision-002 (AC#4 reworded: this repository goes public, so only links to repositories that stay private are a problem)
- **Source:** 06 §3 N-45 (03 CQ-49, CQ-25, CQ-46; 05 S-05, S-06, A-12; 01 X-7, P-A27)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 AlphaModule's 2026-literal link (`module.huml:65`) is removed or made year-neutral
- [x] #2 Every icon the samples reference has its PNGs (AlphaModule `warning`, BetaModule `link`)
- [x] #3 BetaModule's `version` is SemVer (`module.huml:6`)
- [x] #4 No sample link points at a repository that will not be public at 1.0
- [x] #5 The samples drop the unread `[Transaction]` and `[Regeneration]` attributes
- [x] #6 One sample gets a headless test project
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
1. (Standard) Manifests. AC#1: Alpha's Modules link points at %APPDATA%\RadKit\Revit\ (no {year} token exists for URLs), with a tooltip saying each year's Modules folder is inside; the button name is kept. AC#3: Beta version 1.0.0, regenerating the golden corpus snapshot; tests that use the historical '1.0.0a' as a malformed value keep it. AC#4: links point at primeBeri/radkit-revit (decision-021), and /wiki becomes /tree/master/docs.
2. (Standard; TDD) AC#2: generate the missing PNGs (Alpha warning, Beta link) with the IconHelper. A headless test in SDK.Tests fails when a sample manifest names an icon without its four PNGs.
3. (Trivial) AC#5: drop [Transaction] and [Regeneration] and their using from the samples.
4. (Standard; TDD) AC#6: src/modules/AlphaModule.Tests, outside the solution like the samples. Its own Directory.Build.props and .targets import the root props, not the module plumbing. xunit.v3 on MTP, referencing AlphaModule and SDK.Testing, with per-year lockfiles; CI restores, builds and tests it in each leg. Tests: the module lifecycle against FakeRadKitServiceProvider, and a Revit-free DemoTriangle core extracted from CreateDemoElementsCommand (the functional-core pattern).
5. Validation: the standard verification, the samples and their tests on each year, and the in-Revit tier on 2026 (the ribbon tests read Alpha's manifest).
6. Inline self-review; learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-09 (Claude):
- AC#1: Alpha's Modules link opens %APPDATA%\RadKit\Revit\ (resource-link URLs expand only environment variables; there is no {year} token). The tooltip says each year's Modules folder is inside it. The button name is kept.
- AC#2: the IconHelper generated Alpha's warning and Beta's link PNGs (checked by eye: a warning glyph). SampleModuleIconTests fails when a sample names an icon without its four PNGs and gives the generate command; seen red first, naming exactly those two.
- AC#3: Beta is 1.0.0. Tests that use '1.0.0a' as a malformed value keep it. Golden corpus: alpha-module.json and beta-module.json regenerated, with only the intended lines changed.
- AC#4: links point at primeBeri/radkit-revit (decision-021, the repository that goes public); /wiki became /tree/master/docs.
- AC#5: [Transaction], [Regeneration] and their using are gone from all five sample commands.
- AC#6: src/modules/AlphaModule.Tests, outside the solution. Its own Directory.Build.props and .targets keep out the module plumbing. It uses xunit.v3 on MTP with compile-only Revit API references and per-year lockfiles. Six tests: the module lifecycle against FakeRadKitServiceProvider and FakeRadKitLogger, plus DemoTriangle, a Revit-free core extracted from CreateDemoElementsCommand (edges, size guard, link label). Seen red first (DemoTriangle missing), then green. CI runs a locked restore and the tests in each leg.
- Verification: the standard verification, 789/789 on R25, R26 and R27, with format, guards and ratchet clean. The samples and their tests as CI runs them: both samples build warning-free and the tests pass 6/6 on each year.
- Revit 2026 (26.5.0.55) leg: both samples loaded, Alpha's HelloCommand (IExternalCommand) and Beta's BetaWindowCommand (RadKitCommandBase) ran without the attributes, and no ERR lines. The owner's Revit 2027 was untouched.
- Not in scope: Beta's pre-existing column-alignment whitespace (CI doesn't format-check the samples).
- Follow-up once PR #76 merges: CONTRIBUTING's lockfile loop should also restore AlphaModule.Tests.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The sample modules are now fit to copy.
- No 2026-only link (Alpha's folder link opens the RAD·kit folder that holds every year).
- Links point at the repository that goes public.
- Beta's version is valid SemVer.
- Every icon the samples name has its PNGs, enforced by SampleModuleIconTests.
- The unread [Transaction]/[Regeneration] attributes are gone; a Revit 2026 leg shows both command shapes still run.
- AlphaModule has its own headless test project (src/modules/AlphaModule.Tests), the way a module repository would write one: the module lifecycle against SDK.Testing's fakes, and a Revit-free DemoTriangle core extracted from the demo command. CI restores and runs it in every leg.

Tests: three new headless guard tests in SDK.Tests (789 per year) and six sample tests, on all three years; the Revit 2026 leg passes.
<!-- SECTION:FINAL_SUMMARY:END -->
