---
id: TASK-350.08
title: >-
  pyRevit Tools for RAD·kit: rename, panel order, Info button, pyRevit's Wipe
  order and the Shift-click mark
status: Done
assignee:
  - '@claude'
created_date: '2026-12-18T11:40:00Z'
updated_date: '2026-12-18T14:24:45Z'
labels:
  - pyrevit
  - ui
  - should-v1
milestone: m-24
dependencies: []
parent_task_id: TASK-350
priority: medium
type: enhancement
ordinal: 41742
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner notes, 2026-12-18. The module's panel should say what it is: the tools ported from pyRevit, not pyRevit's Python runtime. pyRevit marks a command that has a Shift-click behaviour by appending ' ●' (U+25CF) to its button text (pyRevitLoader UIManagerConstants.ConfigScriptTitlePostfix; typed by hand in bundle.yaml for tools that read config_mode, e.g. 'Remove Empty Tags ●', 'Tab Coloring ●', 'Pick Elements by Parameter Value ●'); RAD·kit users coming from pyRevit look for the same mark. pyRevit's Wipe pulldown order (Wipe.pulldown/bundle.yaml layout, develop f87a021): Deep Purge, Wipe Model Components, Wipe Attached Constraints, Wipe Selected Families, Wipe Site Designer Line Styles, Wipe Unpurgable Viewport Types, Wipe Data Schema, Wipe Collab Cache, Wipe SubCategories, Wipe Unused Filters, Wipe Unused View Templates, Wipe Empty Elevation Tags, Wipe Empty Tags, Wipe Arrowheads Types, Wipe All Project Parameters, Wipe AVF, Wipe External Services. RAD·kit's Unused Views is not in pyRevit's Wipe. Info text, owner's draft: 'Ported subset of useful tools from pyRevit to demonstrate RAD·kit's capabilities and how they relate to pyRevit. pyRevit is a fantastic RAD tool for Revit and a main part of the inspiration for RAD·kit. Please support the product and team' (with a link to pyRevit). Repository: ../radkit-module-pyrevit-tools, local commits only, never pushed. The Settings button is TASK-350's Settings-window subtask; this task places it.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The module and its panel are named 'pyRevit Tools for RAD·kit' (module.huml name, panel name, README, gap analysis, RAD·kit docs and TASK-350's AC#1); the module id radberi.pyrevit-ports.tools is unchanged
- [x] #2 The panel reads, left to right: Settings, Spy, Tab Colouring, Pick, Wipe, Info
- [x] #3 Wipe's items are in pyRevit's order, with RAD·kit-only items placed and named in the gap analysis
- [x] #4 Every command with a Shift-click behaviour shows ' ●' after its button text, as pyRevit does, and no other does (a headless manifest test pins the list)
- [x] #5 Info, at the far right, shows the explainer, the module and Core versions, and links to pyRevit and its support page
- [x] #6 Revit smoke on every year: the panel builds in the new order, and the Info dialog opens
- [x] #7 docs/conventions/command-authoring.md › Modifier keys recommends the same ' ●' mark for any module command with a Shift-click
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
> **Execution:** This plan is implemented via `Radberi-PlanExecute`.

TASK-350.08 — pyRevit Tools for RAD·kit: rename, panel order, Info button, pyRevit's Wipe order, the Shift-click mark.
Repository: ../radkit-module-pyrevit-tools, branch feat/task-350.08-panel from feat/task-394-output-keys (a664dda); local
commits only, never pushed. RAD·kit side (AC#7, AC#1's RAD·kit docs, TASK-350 AC#1): a branch in a RAD·kit worktree.

**Task 1:** Manifest: name, panel order, Wipe order, the ● mark
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:** module.huml `name` and panel name → "pyRevit Tools for RAD·kit"; id unchanged. Panel, left to right:
Settings (push, the existing TabColouringSettingsCommand until TASK-350.10's window), Spy (pulldown), Tab Colouring (push,
TabColouringCommand; the Toggles pulldown goes), Pick (split), Wipe (pulldown), Info (push, new). Wipe items in pyRevit's
order (task description); Wipe Unused Views, RAD·kit-only, last after a separator. ' ●' appended to the text of the four
commands that read Shift: Pick, Pick by Parameter Value, Tab Colouring, Wipe Empty Tags. Headless tests in
ManifestCommandsTests (regex over module.huml, as the file does): panel order; Wipe order; the ● list equals the commands
whose source reads `Context.ModifierKeys` (scan the .cs files). Rules: huml.md (auto-loads).
**Acceptance Criteria:**
- Tests seen failing, then passing: order, Wipe order, ● set
- Module id unchanged; manifest loads (in-Revit smoke)

**Task 2:** Info command
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:** `InfoCommand` (RadKitCommandBase): Ui.Choose with the owner's explainer, the module's version
(Services.GetManifest().Version) and RAD·kit's (the loaded SDK assembly's informational version, which ships with Core),
choices "pyRevit's website", "Support pyRevit", "Close"; a link choice opens the URL in the browser. Text and URLs in a
pure `InfoText` (headless test). Icon: an existing Material icon PNG pair (info) via the Icon Helper. output: toast default.
**Acceptance Criteria:**
- InfoText headless tests (versions in the text, both URLs https)
- The dialog opens in Revit on every year

**Task 3:** Names in docs and code
**Complexity:** Trivial
**Description:** README, docs/gap-analysis.md (name; Wipe order; Unused Views as RAD·kit-only), ToolsModuleEntry.cs and
TabColouringCommand.cs strings. RAD·kit: TASK-350 AC#1 text, any RAD·kit doc naming the module; command-authoring.md ›
Modifier keys recommends ' ●' (AC#7).

**Task 4:** Validation — module headless suite on R25/R26/R27; build every year (deploys); Revit smoke every year: the
panel's order read through rvt-mcp (ribbon items), the ● texts, Info opens (UIA) and closes. RAD·kit docs PR: CI.

**Task 5:** End-of-plan review — four tasks, all Standard/Trivial: inline self-review against huml.md, commands.md.

**Task 6:** Learning capture (may be empty).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Plan self-approved 2026-12-18 under the owner's order (350.08, .11, .09, .10, .12). Decisions: Settings opens Tab Colouring's settings until TASK-350.10's window replaces it; Info uses Ui.Choose (no custom WPF) and gives RAD·kit's version as the loaded SDK's (no SDK change before the freeze); Wipe Unused Views, RAD·kit-only, goes last after a separator.

2026-12-18: pyRevit repo commit 7644f6f (local, not pushed) on feat/task-350.08-panel: module.huml rebuilt (name, panel, order, Wipe in pyRevit's order with Unused Views last after a separator, ● marks, Info), ManifestLayoutTests (4) and InfoTextTests seen red then green; README and gap analysis renamed and updated; log and Output strings renamed. Module suite 248/248 on R25, R26 and R27, builds 0 warnings. 2026 smoke (rvt-mcp ribbon read): panel 'pyRevit Tools for RAD·kit' reads Settings, Spy, Tab Colouring ●, Pick, Wipe, Info; Wipe items in pyRevit's order, one separator, Unused Views last; ● on Tab Colouring, Pick, Pick by Parameter Value, Empty Tags only. RAD·kit side: TASK-350 AC#1 renamed; command-authoring.md › Modifier keys recommends the ' ●' mark (branch docs/task-350.08-shift-click-mark).

Revit smoke (scratch panel35008.ps1, UIA only) on 2025.5, 2026.5 and 2027.3: panel 'pyRevit Tools for RAD·kit' reads Settings, Spy, Tab Colouring ●, Pick ●, Wipe, Info; Info opens 'pyRevit Tools for RAD·kit' with the explainer, 'pyRevit Tools for RAD·kit 0.1.0', 'RAD·kit 0.9.1', the website and Support choices, and closes from its Close choice; log issues 0 on each year. Self-review against huml.md and commands.md: clean; every ● tooltip names its Shift-click. Learning capture: Get-SmokeRibbonPanel's comment now says a ribbon item's UIA id is Core's proxy slot, not the manifest name (the smoke's first order check compared ids and failed on that).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The pyRevit port is now **pyRevit Tools for RAD·kit**, and its panel follows pyRevit's own layout.

- **Panel, left to right:** Settings (Tab Colouring's settings until TASK-350.10's window), Spy, Tab Colouring (its own button; the Toggles pulldown is gone), Pick, Wipe, Info.
- **Wipe** is in pyRevit's order with no separators. Unused Views, RAD·kit's own, comes last after a separator.
- **Shift-click mark:** a ● after the button text marks each command with a Shift-click action, as pyRevit's dot does: Tab Colouring, Pick, Pick by Parameter Value, Empty Tags. A headless test pins the marked set to the commands that read `Context.ModifierKeys`.
- **Info** (Ui.Choose) shows the owner's explainer, the module's version and RAD·kit's, and links to pyRevit's website and the support page pyRevit's own Support button opens.
- **Module id** `radberi.pyrevit-ports.tools` is unchanged.

**pyRevit repository** (local, commit 7644f6f): module.huml, InfoCommand and InfoText, ManifestLayoutTests and InfoTextTests, README and gap analysis, log strings.

**RAD·kit:**
- command-authoring.md › Modifier keys recommends the ' ●' mark plus a tooltip line, kept in step by a manifest test.
- TASK-350's AC#1 names the new panel.
- Get-SmokeRibbonPanel's comment says a ribbon item's UIA id is Core's proxy slot.

**Verification:**
- Module suite 248/248 on R25, R26 and R27; builds with 0 warnings.
- Revit smoke on 2025.5, 2026.5 and 2027.3: panel order and texts by UIA, and Info opens and closes; 0 log issues.
- 2026 ribbon read by rvt-mcp: the Wipe and Pick items, separators and marks.
- RAD·kit side is docs and a script comment only: CI on the PR.

**Follow-ups:** none new. Icons are TASK-350.09's; the Settings window is TASK-350.10's.
<!-- SECTION:FINAL_SUMMARY:END -->
