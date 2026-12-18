---
id: TASK-350.05
title: 'pyRevit port: Tab Colouring'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-15T12:08:07Z'
updated_date: '2026-12-18T11:32:29Z'
labels:
  - pyrevit
  - must-v1
milestone: m-24
dependencies:
  - TASK-350.04
  - TASK-129
parent_task_id: TASK-350
priority: medium
type: feature
ordinal: 41750
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Part of the bundled pyRevit subset: Toggles › Tab Colouring, which colours Revit's document tabs one colour per open document. The spike (TASK-350.04, docs/planning/2026-12-16-tab-colouring-spike.md) proved the mechanism from a module ALC on 2025, 2026 and 2027: find the tabs from the main window's WPF root by type name (no UIFramework or AvalonDock reference), give each a Style based on its own, restore the originals on unload; the ALC is collected.

Settings (decision-033, accepted 2026-12-16, option B): the module stores its options with GetSettings<T>/SaveSettings<T> and offers its own 'Tab Colouring Settings…' command beside the toggle. Nothing goes into RAD·kit's own settings.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The toggle colours view tabs by document as pyRevit's does, with its options set where the spike decided
- [x] #2 Turning it off, disabling or unloading the module restores Revit's tabs, and the module still unloads
- [x] #3 Smoke on every year, both themes
- [x] #4 Each open document's tabs get one colour, assigned in tab order and freed when the document closes; tabs are matched by native document identity (getMFCDoc), never by title
- [x] #5 A missing non-public Revit member (getMFCDoc, a UIFramework or AvalonDock type) logs once and turns colouring off, never throwing on a layout pass
- [x] #6 A layout pass whose tab set is unchanged does no restyling work
- [x] #7 The on or off state persists across restarts in the module's settings and is said in the command's tooltip and in the Output window on each press (no toggle button type: TASK-359)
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
Self-approved under the owner's overnight delegation (2026-12-18). Local module repository, branch feat/task-350.05-tab-colouring from f99bc34; port of pyRevit's EventHandling.cs (TabColoringStyle/Theme, DocumentTabEventUtils, HSLColor) and DocumentTabLocator.cs. 1) Pure core (Standard, TDD): settings under one 'tab-colouring' key (Enabled default off, a deviation; TabStyle TopBarLight; FamilyTabStyle BorderLight; pyRevit's ten colours; title filters), the nine styles, tolerant colour parse, HSL lighten and luminance, slot allocation with freeing and reuse, filters first, the unchanged-pass state key. 2) TabColourer (Complex): LayoutUpdated on the main window root, document events, tabs by type name, native ids by reflection (tab path; getMFCDoc), pyRevit's CreateStyle with triggers, originals kept and restored; every handler guarded, a miss logs once and stops (AC#5); started in OnRevitStartup when enabled, stopped in OnUnload. In-Revit test: native document ids on every year. 3) Commands (Standard): the toggle (Output says on/off; Shift-click: List Document Colours / Reset Colours) and Tab Colouring Settings… (a menu through the SDK UI service), in a Toggles pulldown. 4) Gap analysis, README. 5) Builds, headless, format, in-Revit on every year; smoke every year in both themes (session A with rvt-mcp: colours per document, slot freed, themes captured, off restores; session B without rvt-mcp: on at start-up, Disable unloads cleanly). 6) Pass 1, Pass 2 if > 200 lines. 7) Learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Blocked (Claude, 2026-12-17): decision-033's storage, GetSettings<T>/SaveSettings<T>, and RevitHost.WhenReady are not in nuget.org's SDK 0.9.1, which the module builds against; master's SDK has them but targets .NET 10, so consuming it needs TASK-129's template move (AC#5), sequenced after rc.1. Now depends on TASK-129; owner decision pending (MANUAL-CHECKS 2026-12-17 item 2). Port notes from pyRevit's source (EventHandling.cs TabColoringTheme/TabColoringStyle, DocumentTabLocator.cs, tabs.py, the Tab Coloring smartbutton): 9 styles (Top Bar Light-Heavier 1-4 px, Border Light-Heavier 1-4 px, Background Fill 2 px), project default index 0, family default 4; 10 default colours (#F39C12, #2C3E50, Blue, SaddleBrown, Gold, DarkTurquoise, OrangeRed, Aqua, YellowGreen, DeepPink); title-regex filter rules win over order rules; slots freed on close and reused; IsSelected/IsMouseOver triggers lighten by HSL x1.1 (fill) / x0.9 (border); fill foreground black above luminance 127. sort_colorize_docs (TabColoringTheme.SortDocTabs) is never read in pyRevit: list it as a gap, don't port it. The smartbutton's Shift-click (List Document Colors, Reset Theme) goes into the Tab Colouring Settings command (decision-033), so this port needs no Shift-click.

2026-12-17, owner decision (MANUAL-CHECKS item 2, answer B): move early, locally. TASK-129's template move (.NET 10, the Radberi rename, 2027) goes ahead now against a local SDK pack, 0.9.1-local.1 in %LOCALAPPDATA%\RadKit\local-feed (nothing published), so TASK-350.02 (Pick) and TASK-350.05 (Tab Colouring) can be ported; the version switches to the real rc.1 when it exists. The pyRevit repository is committed locally only, never pushed (owner works locally; Claude publishes).

2026-12-18 (local module repo, branch feat/task-350.05-tab-colouring, f99bc34..a363ed7): pure core (TabColouringPlan: pyRevit's 9 styles, 10 colours, HSL maths with its truncating casts, slots, compiled title filters, state key), TabStyles (WPF: pyRevit's CreateStyle with triggers, marker resource so styles never stack, tab reading by type name/reflection), TabRestyler (Revit-free layout pass), TabColourer (Revit shell: LayoutUpdated + document events; failure guard), toggle + Tab Colouring Settings… commands in a Toggles pulldown. Pass 1: 0 Critical, 4 Important (toggle stuck on after a failure; original style captured once — theme switch; Stop not exception-safe / unsubscribing from a layout pass; core loop untested), 11 Minor — all fixed or documented (M10 kept) in a363ed7. Headless 236/236 on R25/R26/R27, 0 warnings, format clean. In-Revit: 21/21 on 2025, 2026 and 2027 before the fixes (the activated document's real tab coloured and restored, native identities); after the fixes the TabColouring fixture 3/3 on 2026, incl. a failed layout pass logging once and restoring the real tabs. Deviation: off until first clicked (pyRevit starts on).

2026-12-18, b8679ba (Pass 2 and re-check follow-ups): headless 237/237 on R25/R26/R27, 0 warnings, format clean; in-Revit 22/22 on 2025, 2026 and 2027. Smoke, every year (2025.5, 2026.5, 2027.3). Session A (rvt-mcp, scratch copies): the ribbon toggle says on and saves enabled: true; two documents take #F39C12 and #2C3E50 in tab order, style depth 2 (no stacking); a live Dark to Light switch keeps both coloured with Revit idle (1.7-3.6 % of one core over 10 s: no layout loop, R5); closing the first document frees slot 0 while the other keeps slot 1; the second click says off, restores Revit's style (thickness 0) and saves enabled: false; Background Fill previewed on 2026 in both themes (legible). Captures in the session scratchpad. Session B (no rvt-mcp, enabled seeded): task-346 leg (Reload all) PASS on each year; the log says Tab Colouring is on at start-up and again after the reload, the module unloads (no 'did not unload'), no non-icon WRN/ERR. The settings file was removed afterwards, as before. Human-only checks (hover and fill legibility, the Settings… flow, Shift-click) are in MANUAL-CHECKS item 5. Kept pyRevit's palette though #2C3E50 barely shows as a top bar on Dark (fidelity; Settings… changes it). Learning capture: nothing passes the admission test (the compiler catches UseWPF dropping System.IO at once).

2026-12-18, owner (MANUAL-CHECKS item 4): Pass on Revit 2026 with a real mouse: top bar colours per model, hover and selected states, Background Fill with readable text in Dark and Light, Border - Medium, a title filter added and removed, List Document Colours, and off restores Revit's tabs. The default palette (pyRevit's ten, the second barely showing as a top bar on Dark) was not questioned, so it stays.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Ported pyRevit's Toggles › Tab Colouring into the local radberi.pyrevit-ports.tools module (branch feat/task-350.05-tab-colouring, abefd75..b8679ba, local commits only). Each open document's tabs share a colour, assigned in tab order from pyRevit's ten colours and freed on close, with title filters first; pyRevit's nine styles (project default Top Bar - Light, family Border - Light) and its HSL hover/selected highlights. Tabs are matched by native document identity (getMFCDoc), found by type name and reflection, never by title. A Revit-free layout pass (TabRestyler) does no work when the tab set is unchanged and builds every style on Revit's own, so styles never stack and a theme switch is followed. A missing private member logs once, puts the tabs back, turns colouring off and saves it as off. The state persists in the module's settings.huml (decision-033) and Output says it on each click; Tab Colouring Settings… edits the styles, colours and filters; Shift-click lists document colours or resets them. Deviation: off until first clicked. Verified: headless 237/237 and 0 warnings on R25/R26/R27, format clean; in-Revit 22/22 on 2025, 2026 and 2027; smoke on every year in both themes (on/off, two documents, slot freed, live theme switch with Revit idle, Reload all with colouring on). Review: Pass 1 0 Critical / 4 Important, all fixed; Pass 2 applied. Owed: MANUAL-CHECKS item 5 (hover, fill legibility, the Settings… flow, by eye). Residual risk, documented: an exception caught inside Revit can pin the module's ALC, so after a member-missing failure or a bad pattern Revit may need a restart to update the module.
<!-- SECTION:FINAL_SUMMARY:END -->
