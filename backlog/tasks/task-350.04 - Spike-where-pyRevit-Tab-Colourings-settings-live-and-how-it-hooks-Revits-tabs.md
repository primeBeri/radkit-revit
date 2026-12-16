---
id: TASK-350.04
title: >-
  Spike: where pyRevit Tab Colouring's settings live, and how it hooks Revit's
  tabs
status: Done
assignee:
  - '@claude'
created_date: '2026-12-15T12:08:05Z'
updated_date: '2026-12-16T02:08:09Z'
labels:
  - pyrevit
  - must-v1
milestone: m-24
dependencies: []
parent_task_id: TASK-350
priority: medium
type: spike
ordinal: 41740
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Part of the bundled pyRevit subset.

Toggles › Tab Colouring colours Revit's view tabs by document. Its options live in pyRevit's central Settings window. The owner chose it to force a decision on where a module's settings live:
- per command;
- per module family, through the SDK's module settings;
- in a central RAD·kit settings window, which is post-v1 today (m-5).

It also hooks Revit's own tab UI, which bears on unloading a module (ALC pinning: loader.md, wpf.md).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A decision (backlog decision) on where module and command settings live for v1, with the options weighed: per command, the SDK's module settings, a central RAD·kit settings window
- [x] #2 A proof that the colouring can hook Revit's view tabs on every year and be undone when the module unloads, without pinning its ALC
- [x] #3 The implementation task's ACs are updated from the findings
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
Spike, self-approved (owner's standing delegation).
1. Read pyRevit's tab colouring (pyrevitlib/pyrevit/revit/tabs.py; dev/pyRevitLabs.PyRevit.Runtime EventHandling.cs TabColoringTheme and DocumentTabLocator.cs on GitHub): where its settings live and how it hooks the tabs.
2. A throwaway module (src/modules/TabColourSpike, never committed): on WhenReady it finds Revit's document tabs from the main window's WPF root, using no UIFramework or AvalonDock reference (types by name, UIElement.LayoutUpdated), gives each tab a Style based on its own (a coloured top bar), and reads each tab's document identity by reflection. OnUnload unsubscribes and restores the original styles.
3. Prove it on 2025, 2026 and 2027 with the smoke helpers: the tab is coloured (PrintWindow capture); Disable in Module Management restores it, the module goes to Disabled with no 'did not unload' (its ALC collected), and nothing is left. No rvt-mcp in these sessions (TASK-154).
4. AC#1: write the options (per command; the SDK's module settings; a central settings window) with a recommendation as a proposed decision, and put the choice to the owner in MANUAL-CHECKS. It is a product decision.
5. AC#3: create the Tab Colouring implementation task from the findings (the subset's fourth command), with ACs.
6. Findings in docs/planning/2026-12-16-tab-colouring-spike.md, with the spike code.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Spike run 2026-12-16, scripted (scratch: start Revit on a scratch model, PrintWindow, Module Management Disable via UIA, log read, cleanup); no rvt-mcp in those sessions (TASK-154).
- 2025.5 (Dark), 2026.5 (Light), 2027.3 (Dark): main window root UIFramework.MainWindow; the tab under LayoutDocumentPaneGroupControl found by type name, restyled with a 3 px top bar, native document id read by reflection along pyRevit's path. Disable restored the original style ('restored 1 tab style(s)'), row Disabled, no 'did not unload': ALC collected. Spike folder and disabled-list entry removed after each year.
- AC#1: decision-033 (status proposed) holds the three options and the recommendation (the SDK's module settings plus a settings command of the module's own; central window post-v1). It is a product decision: put to the owner in MANUAL-CHECKS.
- AC#3: TASK-350.05 updated (depends on this spike; four new ACs). Minor call: I had created TASK-350.07 for the port before seeing 350.05 already was it; archived as a duplicate.
- Found: no toggle button type or SDK call for a button's state. Draft promoted to TASK-359 in Ideas (a new 1.x contract; not needed for v1).
- Verification: docs and backlog only. Strict docs build clean (docs/planning is excluded from the site). The spike's source is in the findings doc, not committed as a module.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Spike: can a RAD·kit module do pyRevit's Tab Colouring, and where do its settings live?

- Yes, on 2025, 2026 and 2027. From its collectible ALC, with no reference to Revit's UIFramework or AvalonDock, a module finds the document tabs under Revit's main window by type name, gives each a Style based on its own, and puts the originals back in OnUnload; Disable then leaves its ALC collected (no 'did not unload', row Disabled). Checked by PrintWindow captures in both themes and by Core's log, with no rvt-mcp in the sessions.
- Settings: decision-033 (proposed, for the owner) weighs per-command windows, the SDK's module settings and a central RAD·kit settings window, and recommends the SDK's module settings with a settings command of the module's own for v1, leaving a central window post-v1.
- TASK-350.05 (the port) now depends on this spike and has ACs from it: one colour per document matched by native identity, a guard on the non-public members, no work on an unchanged layout pass, the state persisted and said.
- Found: modules cannot show a toggle's on or off state on its button (TASK-359, Ideas).

Findings: docs/planning/2026-12-16-tab-colouring-spike.md. Risk for the port: getMFCDoc and the UIFramework/AvalonDock types are non-public and can change in any Revit update.
<!-- SECTION:FINAL_SUMMARY:END -->
