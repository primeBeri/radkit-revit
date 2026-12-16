---
id: TASK-366
title: 'Modules window: owner''s icon and layout changes'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-16T11:21:26Z'
updated_date: '2026-12-16T23:46:48Z'
labels:
  - ui
  - icons
  - must-v1
milestone: m-20
dependencies: []
priority: medium
type: enhancement
ordinal: 41450
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner's answer to MANUAL-CHECKS (TASK-347, 2026-12-16):
- Disable: use a 'play disabled' style icon (a play glyph struck through) instead of the current one.
- Add from file and Available modules are too nondescript: replace them with one Add button that opens a text menu: 'Add from zip file' and 'Add from sources'.
- Update: use an 'upgrade' style icon, and use the same icon for the ribbon's Update All so both match.
- Align Add, Reload and Update to the right-hand side of the button row; the sort controls stay on the left.

Note: 'play_disabled' and 'upgrade' are Google Material Symbols names; Material.Icons 3.0.2 (Pictogrammers) has neither, so pick the closest glyph there, as the owner chose for v1 icons (e.g. a composed play-with-slash, or an arrow-up-over-bar such as TrayArrowUp/ArrowCollapseUp), and show the candidates in the captures.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Disable shows a struck-through play icon in both themes
- [x] #2 A single Add button opens a menu with 'Add from zip file' and 'Add from sources', which do what the two old buttons did
- [x] #3 Update in the Modules window and the ribbon's Update All use the same upgrade-style icon, on every year
- [x] #4 Add, Reload and Update sit at the right of the row; the sort controls stay at the left
- [x] #5 Captures in both themes for the owner's look (MANUAL-CHECKS)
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
Self-approved under the owner's delegation (plan366):
1. Enable = Play; Disable = Play with a drawn slash (no play_disabled in Material.Icons 3.0.2). DialogChrome.SetIcon gains struck; the slash binds to the glyph's Foreground.
2. MaterialIconKind.Upload (arrow over a bar, the closest to Google's upgrade) for the top-bar Update all, the row Update and the ribbon's Update all (upload PNGs from the IconHelper).
3. ModuleManagementTopBar.Build: the sorts on the left; Add (a menu: Add from zip file…, Add from sources…), Reload all and Update all on the right. Headless StaFacts.
4. Wording and docs: user-facing pointers and flow titles name Add › Add from zip file… / Add from sources…; the docs are swept.
5. Validation: R25/R26/R27, format, docs; in Revit 2026 both themes (bar, rows, open menu); ribbon on every year; captures for the owner.
6. ProductionReadiness Pass 1. 7. Learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Red first for each task: the toggle icons and the struck slash (8 failing), the top bar and the ribbon icon (5), the wording (2).
In Revit 2026.5 via rvt-mcp, both themes: the bar's layout; every Disable is struck; Add's menu opens 30 px below the button, themed by WPF-UI (dark #2C2C2C with white items, light #F9F9F9 with near-black), with no exception. It repaints on a theme switch with the window open, and while the menu is open. Captures are in artifacts/task-366 (main checkout).
Pass 1 (ProductionReadiness): no Critical findings.
- I-1, the menu in Revit's host: checked as above. Added the in-Revit case WpfUiIntegrationTests.ModuleManagementsAddMenu_Opens_AndLaysOut_UnderWpfUiControls and one line in wpf.md's Pattern A entry.
- I-2, the 312-1 smoke leg: it now searches only Revit's top-level Menu elements; to be run on 2026.
- M-1: the menu is built in Build and assigned at once, so right-click works from the first press.
- M-2: the slash's gap is now 0.75 px, keeping more of the 16 px glyph (minor call; the owner judges the captures).
- M-3: the clip asserts at points, with an explicit tolerance; FillContains' default 0.25 px tolerance counts a point near the band's edge as inside.
- M-4: the menu and item styles are asserted.
- M-5: the core-config and versioning lines are fixed. The Available modules window keeps its title, which describes the list it shows.
- M-6: the helpers are renamed.
- M-7: the new files are added. TASK-365's status note rides along, named in the PR.
Drafts: DRAFT-2 (the top bar stays enabled during a row operation) and DRAFT-3 (the turned-off notice can stack).

Smoke on 2026: 312-1 passes 11/11 after the leg's menu search moved to the owning window (a WPF ContextMenu is under its window in UI Automation); 346-1 passes. 312's year check flags a {guid}.target from TASK-265: TASK-370. Verification: R25/R26 0 warnings, 2134/2134; R27 flaked on DialogScrollBarTests and SelectFromListWindowTests (shared static WPF objects, which predate this task): fixed first as TASK-371, then this branch was rebased. In-Revit R26 75/75. Format 0; docs no issues. Drafts: TASK-368, TASK-369 (Mop-up, post-v1), TASK-370 (Bug Fixes, must-v1).

After the rebase onto TASK-371: Add_OpensAMenu failed in 2 of 5 full R26 runs ('Add's menu did not open'). Its Show creates the process's WPF Application, and the menu needs mouse capture, which a window activated by a parallel test can take. The class now joins WpfApplicationTestGroup (non-parallel), as the repo's other Application-creating tests do. Afterwards: 4 full R26 runs clean; R27 2135/2135.

Owner's look (MANUAL-CHECKS, 2026-12-16): approved the four captures: the struck Disable icon, Add's menu, Update all's icon and the layout ('Love it thanks!'). No redraw needed.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The owner's changes to Module Management (MANUAL-CHECKS, 2026-12-16).

## Change
- **Enable and Disable:** Enable is a play icon, and Disable is the same icon struck through. Material.Icons 3.0.2 has no struck play glyph (`play_disabled` is a Google Material Symbols name), so `DialogChrome.SetIcon(…, struck: true)` draws one, as Material's own "off" icons are drawn:
  - a slash from top left to bottom right;
  - a 0.75 px gap cut from the glyph on each side, so the two read apart at 16 px;
  - the slash binds to the glyph's Foreground, so it takes the button's text colour in every state.
- **One update icon:** `MaterialIconKind.Upload`, an arrow over a bar and the closest glyph to Google's `upgrade`. It is used by the top bar's Update all, each row's Update and the ribbon's Modules › Update all. The ribbon's `upload_*.png` come from the IconHelper and replace `trayarrowdown_*.png`, and a test ties the ribbon's icon to the window's.
- **The top bar** (`ModuleManagementTopBar`, Revit-free and headless-tested):
  - the sorts on the left;
  - Add, Reload all and Update all on the right;
  - Add opens a menu with **Add from zip file…** and **Add from sources…**, which run the two flows the old buttons ran.
- **Wording:** text that points users at those buttons now names Add › Add from zip file… / Add from sources…: the repair hint, the update check's note, the machine-config warning and the flows' dialog titles. The docs, the RC checklist and the CHANGELOG are swept. The Available modules window keeps its title, which describes the list it shows. Log templates keep their names, so the logs stay searchable.
- **Smoke leg 312-1** opens Add's menu and invokes the item. A WPF ContextMenu sits under the window that owns it in UI
  Automation, not at the top level, so the leg searches the Module Management window it already holds.
- **`wpf.md`:** a button's ContextMenu is safe under Pattern A, pinned by an in-Revit test.

## Tests
- **Headless (red first):**
  - the toggle's icons;
  - the slash in the glyph's colour, in both themes, enabled and disabled;
  - the clip's slash, gap and kept glyph;
  - the bar's layout and actions;
  - the menu, opened, styled and wired;
  - the ribbon's icon;
  - the new wording.
- **In Revit:** `WpfUiIntegrationTests.ModuleManagementsAddMenu_Opens_AndLaysOut_UnderWpfUiControls`.
- **Revit 2026.5 through rvt-mcp**, both themes:
  - the layout is as above, and every Disable is struck;
  - the menu opens just below Add, themed by WPF-UI: dark `#2C2C2C` with white items, light `#F9F9F9` with near-black items;
  - it repaints on a theme switch with the window open, and while it is open.
- **Smoke on 2026:**
  - 312-1 passes, 11/11: installing through Add › Add from zip file… updates the module in session.
  - 346-1 passes, with Update all and Reload all in their new place.
  - 312's year check flags a `{guid}.target` that an in-session update has left since TASK-265; filed as TASK-370.

## Review
Pass 1 (Production Readiness) found nothing Critical.
- **Its two gates are closed:**
  - the menu inside Revit's host: the check above plus the in-Revit test;
  - the smoke leg's search: tightened and run.
- **Its minor points are fixed:**
  - the menu is built at once, so right-click works from the first press;
  - the slash's gap is narrower;
  - the clip and menu-style asserts are added;
  - two doc lines are fixed and the helpers renamed.

## Drafts triaged
- **TASK-368** (Mop-up, post-v1, low): the top bar stays clickable while a row operation runs. The handlers' guards
  already stop any harm.
- **TASK-369** (Mop-up, post-v1, low): the turned-off notice can stack when Add from zip file is clicked repeatedly.
- **TASK-370** (Bug Fixes, must-v1, medium): an in-session update leaves `{guid}.target` until the next start. Smoke
  312's year check, which RC-03 expects to pass, flags it. It predates this task (TASK-265, #60).
<!-- SECTION:FINAL_SUMMARY:END -->
