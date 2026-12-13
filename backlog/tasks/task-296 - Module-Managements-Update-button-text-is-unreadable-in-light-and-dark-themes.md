---
id: TASK-296
title: Module Management's Update button text is unreadable in light and dark themes
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T00:14:43Z'
updated_date: '2026-12-12T11:25:35Z'
labels:
  - bug
  - should-v1
milestone: m-19
dependencies: []
priority: medium
ordinal: 95410
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Reported by the owner (2026-12-11). The per-row Update button added by TASK-168 AC#9 (ModuleManagementDialog) uses ControlAppearance.Primary, whose accent palette Revit never seeds, so its text is unreadable against the button in both themes. .claude/rules/wpf.md already forbids Primary; nothing enforced it.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The Update button uses an appearance Revit's host renders legibly (not Primary), in both themes
- [x] #2 A headless test fails on any ControlAppearance.Primary in src, naming the file and line and why
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Seen in Revit 2026 (dark theme), 2026-12-11: the Update button is green with white text, readable (screenshot via PrintWindow of Module Management). Light theme: owner's glance in MANUAL-CHECKS. Standard verification: 1401 tests on each year, 0 warnings, format clean. Draft from it: the detail line's contrast.

Owner check 2026-12-12: PASS. The Update button text is readable in both light and dark themes on Revit 2026. The owner noted the contrast of black text on the mid-green background is weak, and likewise on the red Remove and (less so) the orange Disable buttons; follow-up TASK for white text on coloured buttons.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Module Management's per-row Update button (TASK-168 AC#9) used ControlAppearance.Primary, whose accent palette Revit never seeds, so its text was unreadable in both themes. It now uses Success. WpfAppearanceConventionTests scans src and fails on any Primary outside a comment, naming the file and line, so wpf.md's rule is enforced; the rule names the test and the history records why. Tests: the scan was red on ModuleManagementDialog.cs:372, then green; 1401 on R25/R26/R27.
<!-- SECTION:FINAL_SUMMARY:END -->
