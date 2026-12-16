---
id: TASK-349
title: 'Core ribbon redesign: Output Log, Modules split, About, Links'
status: To Do
assignee: []
created_date: '2026-12-15T12:07:16Z'
updated_date: '2026-12-16T01:23:29Z'
labels:
  - ribbon
  - icons
  - must-v1
milestone: m-23
dependencies:
  - TASK-344
  - TASK-346
  - TASK-348
priority: medium
type: enhancement
ordinal: 41600
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner action (2026-12-15): rework the Core panel, built by hand in `App.CreateCoreRibbonPanel`, into four large buttons. Owner decisions:
- Icons are the closest Material.Icons glyphs to the Material Symbols the owner named. All of them exist in Material.Icons 3.0.2.
- The About button uses the Signal Yellow tile (`docs/assets/radkit-icon.svg`). This is an exception to the assets README's rule that ribbon icons are not logos, and this task amends that rule.

The four buttons:
1. **Output Log:** push button, with today's icon (console).
2. **Modules:** split button, Puzzle. Its face always opens the Modules window. Its items are Reload all (Refresh) and Update all (TrayArrowDown), with the behaviours from TASK-346.
3. **About:** push button, with the Signal Yellow tile.
4. **Links:** pulldown, Link. Its items:
   - RAD·kit Repo (CubeOutline);
   - RAD·kit Help Documentation (FileDocumentOutline): the Pages site's Help section, TASK-348;
   - RAD·kit Developer Documentation (FileDocumentOutline): its Developer section;
   - Report Bugs (Bug): the repository's GitHub Issues;
   - Open Modules Folder and Open Logs Folder (FolderOpen);
   - About HUML (Link): huml.io.

It replaces today's Reload Modules, Update Modules and Open Folders buttons, and covers TASK-115 (a distinct Update Modules icon).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The Core panel shows Output Log, Modules (split), About and Links (pulldown), large, in that order, with the items and icons the description lists, theme-tracked in both themes
- [ ] #2 The Modules split button's face always opens the Modules window (not synchronised to the last item); Reload all and Update all behave as in the Modules window
- [ ] #3 Every Links item opens its target; the documentation items open the Pages site's Help and Developer sections
- [ ] #4 On the Add-Ins fallback panel (TASK-216: no tab left) the same buttons appear
- [ ] #5 The smoke legs, rc-checklist steps and docs that name the old buttons (Reload Modules, Update Modules, Open Folders) are updated, and the legs pass on every year
- [ ] #6 TASK-115 is closed as covered by this task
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
Found at TASK-344 (2026-12-15): Core's about_32.png and reload_32.png are 1x1 px images, so About and Reload show no icon; folder_16.png and modules_16.png are hand-made (not the Icon Helper). TASK-344 regenerated only the Icon Helper's glyphs; this redesign should give these buttons real icons.

From TASK-348 (2026-12-16): the Links menu's two documentation items point at https://primeberi.github.io/radkit-revit/help/ (RAD·kit Help Documentation) and https://primeberi.github.io/radkit-revit/developer/ (RAD·kit Developer Documentation). Both are section index pages (docs/help/index.md, docs/developer/index.md), so the URLs stay put when pages are added.
<!-- SECTION:NOTES:END -->
