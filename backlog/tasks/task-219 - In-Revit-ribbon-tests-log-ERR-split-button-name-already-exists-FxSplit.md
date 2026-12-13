---
id: TASK-219
title: 'In-Revit ribbon tests log ERR: split button name already exists (FxSplit)'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-08T18:14:04Z'
updated_date: '2026-12-09T08:15:52Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: medium
type: bug
ordinal: 22660
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-126/181 smoke log review (2026-12-08). The in-Revit suite logs '[ERR] Failed to build button FxSplit in panel RAD·kit IntegTest' with Autodesk ArgumentException 'The name already exists: a0270000000000000000000000000001_Split_RAD·kit IntegTest_FxSplit' (RibbonPanel.verifyNameExclusive via RibbonBuilder.BuildButton). Seen on 2025 and 2026 runs, and before this branch (16:55 today, master). The tests pass, so either a test builds the same panel twice in one Revit session without removing it, or the builder's reload path re-adds an existing split button. Decide which; a real reload path bug would be user-visible.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The cause is recorded: Ribbon_BuildsPanelAndButton and Ribbon_CompositeButtons each call BuildModuleRibbon for the same fixture GUID and panel in one Revit session, so the second build collides with Revit's append-only name registry on every button. It is not a reload-path bug: the reloads log no error.
- [x] #2 Each in-Revit test that builds a fixture ribbon uses its own GUID and panel, so Ribbon_CompositeButtons asserts on buttons its own build created.
- [x] #3 An in-Revit run on 2025, 2026 and 2027 is green and its RAD·kit log has no 'Failed to build button' or 'The name already exists' line.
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
Triage (TASK-126 finishing, 2026-12-08): Bug Fixes, should-v1, beside TASK-210 (ribbon). The tests pass, but the ERR may hide a real reload-path bug that users would see; first decide whether it is test-only.

2026-12-09 (Claude). Decision: a test artefact, not a reload-path bug (AC#1).

Today's RAD·kit log showed the same sequence in every session: BuildModuleRibbon (Ribbon_BuildsPanelAndButton), reload, a second BuildModuleRibbon for the same GUID and panel (Ribbon_CompositeButtons), reload. Only the second build failed, on every button (Ping, FxSplit, FxStack, the slideout marker, SlideoutPing), each with 'The name already exists'. The reloads logged no error. BuildPanel catches per button, so nothing threw, and Ribbon_CompositeButtons was passing on the first test's buttons.

AC#2: new helper RetargetedRibbonFixture(guid, panel, tab) copies the fixture under its own identity. Ribbon_CompositeButtons uses CompositeGuid and 'RAD·kit IntegComposite'; the TASK-210 late-tab test uses the same helper. AssertDropdownLinkAvailability takes the identity.

AC#3: green on 2026 (26.5), 2025 (25.5) and 2027 (27.3), 24/24 each. Collision lines the run added to the RAD·kit logs: 0 on each year (before: about 8 per run).

Learning capture: integration-testing.md's rule said a second build 'throws'; it is logged, not thrown. Rewritten (one identity per building test, RetargetedRibbonFixture), with the runbook and history. Standard verification R25/R26/R27 759/759, 0 warnings, format clean.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The 'name already exists' errors in in-Revit runs were a test artefact: two tests built the same fixture identity in one Revit session, and the second build failed on every button. It only logged the failures, so the composite test passed on the first test's buttons. Each building test now gets its own GUID and panel (RetargetedRibbonFixture). Runs on 2025, 2026 and 2027 are green with zero collision lines, and the rule that said such a build 'throws' is corrected.
<!-- SECTION:FINAL_SUMMARY:END -->
