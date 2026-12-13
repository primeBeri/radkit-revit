---
id: TASK-340
title: >-
  Module Management status badges: LimeGreen/OrangeRed text fails 4.5:1 on the
  light theme
status: Done
assignee:
  - '@claude'
created_date: '2026-12-13T02:39:52Z'
updated_date: '2026-12-13T03:03:27Z'
labels:
  - should-v1
  - bug
milestone: m-20
dependencies: []
priority: low
ordinal: 34150
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-200. ModuleManagementDialog.cs:284/289 paint the Loaded/Error badges with Brushes.LimeGreen (#32CD32) and Brushes.OrangeRed (#FF4500): on the light RadBackgroundBrush #F5F5F5 about 2.0:1 and 3.2:1 (dark #2D2D2D: about 7:1 and 4:1). Fix: theme tokens (e.g. RadSuccessTextBrush/RadErrorTextBrush per theme) with a ThemeTextContrastTests row each.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Module Management's Active and Error badges read at 4.5:1 or more on the dialog background in both Revit themes
- [x] #2 The badges follow a theme toggle while the dialog is open (resource references, not literal brushes)
- [x] #3 A headless test pins both colours' contrast in each theme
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
Per-theme RadSuccessTextBrush / RadErrorTextBrush (light #2E7D32 4.7:1, #C62828 5.2:1; dark LimeGreen #32CD32 6.5:1, #FF6B6B 5.0:1 — OrangeRed is also ~4.0:1 on dark); ThemeTextContrastTests rows for each; ModuleManagementDialog.ApplyStateBadge uses SetResourceReference so the badges repaint on a theme toggle.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Red: 4 new ThemeTextContrastTests rows failed ('The theme has no RadSuccessTextBrush/RadErrorTextBrush'); green 8/8; headless 1911/0; format clean; R25/R26/R27 Core 0 warnings. Colours: light #2E7D32 / #C62828; dark keeps LimeGreen #32CD32 and moves Error to #FF6B6B (OrangeRed was ~4.0:1 on dark too). Smoke on 2026.5 (Release R26): opened ModuleManagementDialog non-modally via rvt-mcp; Light: Active badge #2E7D32 through a ResourceReferenceExpression; theme set to Dark: the open dialog repainted Active to #32CD32 on #2D2D2D; theme restored to Light (Revit.ini Theme=1). No module was in Error, so the Error badge was not seen in Revit; it resolves through the same SetResourceReference path and its contrast is pinned headless. Minor call: 2025/2027 not smoked (same embedded dictionary and code; a colour token change).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Module Management's Active and Error badges read at 4.5:1 or more in both Revit themes, and repaint on a theme toggle.

- New per-theme keys RadSuccessTextBrush and RadErrorTextBrush in RadKitTheme_Light/Dark.xaml (light #2E7D32 / #C62828; dark #32CD32 / #FF6B6B). LimeGreen was about 2:1 on light; OrangeRed about 3.2:1 on light and 4.0:1 on dark.
- ModuleManagementDialog.ApplyStateBadge binds both badges with SetResourceReference instead of literal Brushes, as the Disabled badge already did.
- ThemeTextContrastTests pins both keys at 4.5:1 in both themes.
<!-- SECTION:FINAL_SUMMARY:END -->
