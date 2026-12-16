---
id: TASK-356
title: 'Smoke helper: screenshot a ribbon tab in each Revit theme'
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-15T20:15:11Z'
updated_date: '2026-12-16T00:12:33Z'
labels:
  - should-v1
  - smoke
milestone: m-20
dependencies: []
priority: low
ordinal: 41080
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-344. AC#4 needed a look at the RAD·kit Test tab in both themes. Done by a scratch script: Start-SmokeRevit, Get-SmokeRibbonPanel to select the tab (UI Automation), PrintWindow(hwnd, PW_RENDERFULLCONTENT) on the main window, crop the ribbon, Stop-SmokeRevit. The theme is Revit.ini 'Theme=' (2026: 1 light, 0 dark), set before launch and restored after exit, because Revit rewrites the ini on exit. Revit.ini is UTF-16 LE with a BOM: read it with StreamReader(detectEncoding) and write it in the same encoding; Set-Content would change its encoding. In PowerShell 7 / .NET 10, compile only the user32 P/Invokes; use System.Drawing from PowerShell (a C# Graphics.GetHdc needs System.Private.Windows.* references). Useful for TASK-345, TASK-347 and TASK-349's visual checks.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 tools/smoke has a helper that saves the ribbon of a given tab as a PNG on a given year, in light or dark, and restores Revit.ini's theme (and its UTF-16 encoding) even when the leg fails
- [ ] #2 tools/smoke/README.md shows it, and TASK-345/347/349's visual checks can use it
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. RadKitSmoke.psm1: Get-SmokeRevitIni, Set-SmokeRevitTheme (held via Save-SmokeHeld, written in the file's own encoding, [AppFrame] only, FollowSystemColorTheme=0 where present), Get-SmokeImageTheme (mean brightness), Save-SmokeRibbonImage (UIA tab select, PrintWindow, crop, restore after exit). Self-tests in tools/ci/Test-CiGuards.ps1 (red first). 2. tools/smoke/Save-RibbonImage.ps1 and README section. 3. Live: 2025, 2026, 2027 in both themes on the RAD·kit Test tab; Revit.ini byte-identical afterwards. Minor call: restore the whole ini byte for byte (held copy) rather than re-editing the Theme line, so Revit's own exit rewrite is discarded too.
<!-- SECTION:PLAN:END -->
