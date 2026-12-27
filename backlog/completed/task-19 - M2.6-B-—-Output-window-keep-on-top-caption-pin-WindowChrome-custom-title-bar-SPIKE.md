---
id: TASK-19
title: >-
  M2.6-B — Output window keep-on-top caption pin (WindowChrome custom title bar)
  [SPIKE]
status: Done
assignee: []
created_date: '2026-06-21 09:10'
updated_date: '2026-06-21 21:03'
labels: []
milestone: m-9
dependencies:
  - TASK-16
priority: medium
ordinal: 21000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
SPIKE FIRST. Give OutputWindow a custom title bar via System.Windows.Shell.WindowChrome (keep Window base; NO window-scope WPF-UI merge — FluentWindow would re-trigger the Log-pane ComboBox crash, see .claude/rules/wpf.md). Themed title-bar Grid at the very top: title left; right = Material.Icons.WPF pin ToggleButton (bound to Topmost) + hand-rolled minimise/maximise/close (WindowState/Close). Mark interactive controls WindowChrome.IsHitTestVisibleInChrome=true; theme via Rad*Brush. Remove the temporary 'Keep on top' button from the Output bottom toolbar. FALLBACK if WindowChrome misbehaves in Revit's owned-window host: right-aligned pin ToggleButton in the existing hand-rolled tab strip with default OS chrome (same 'applies to both tabs', lower risk).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Pin toggle sits beside min/max/close and toggles Window.Topmost, reflecting state
- [ ] #2 Min/max/close behave correctly; window drags/resizes normally in the Revit host
- [ ] #3 Applies to both Output and Log tabs; bottom-toolbar Keep-on-top button removed
- [ ] #4 Theming correct in light + dark
- [ ] #5 If WindowChrome unstable, tab-strip pin fallback delivered instead (documented)
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Implemented the WindowChrome route (code complete, builds 0 warnings). OutputWindow now sets WindowStyle=None + ResizeMode=CanResize + WindowChrome (CaptionHeight 32) and draws a themed title bar: title + Keep-on-top pin ToggleButton (bound to Topmost) + min/max/close Buttons, each IsHitTestVisibleInChrome, with code-built caption templates (hover→RadBorderBrush, close hover→red, pin checked→RadAccentBrush). Maximised state insets root by 7px and swaps the maximise glyph. Bottom-toolbar 'Keep on top' button removed. NOT FluentWindow (would crash Log-pane ComboBoxes). ALL ACs are behavioural and UNVERIFIED — this is the milestone's spike: custom non-client chrome in Revit's owned-window host must be checked manually (drag/resize/min/max/close/snap, pin toggles Topmost, theming in light+dark). If it misbehaves, swap to the documented fallback: a tab-strip pin ToggleButton with default OS chrome (revert WindowStyle/WindowChrome).
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
