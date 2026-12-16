---
id: TASK-356
title: 'Smoke helper: screenshot a ribbon tab in each Revit theme'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-15T20:15:11Z'
updated_date: '2026-12-16T00:20:58Z'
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
- [x] #1 tools/smoke has a helper that saves the ribbon of a given tab as a PNG on a given year, in light or dark, and restores Revit.ini's theme (and its UTF-16 encoding) even when the leg fails
- [x] #2 tools/smoke/README.md shows it, and TASK-345/347/349's visual checks can use it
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
1. RadKitSmoke.psm1: Get-SmokeRevitIni, Set-SmokeRevitTheme (held via Save-SmokeHeld, written in the file's own encoding, [AppFrame] only, FollowSystemColorTheme=0 where present), Get-SmokeImageTheme (mean brightness), Save-SmokeRibbonImage (UIA tab select, PrintWindow, crop, restore after exit). Self-tests in tools/ci/Test-CiGuards.ps1 (red first). 2. tools/smoke/Save-RibbonImage.ps1 and README section. 3. Live: 2025, 2026, 2027 in both themes on the RAD·kit Test tab; Revit.ini byte-identical afterwards. Minor call: restore the whole ini byte for byte (held copy) rather than re-editing the Theme line, so Revit's own exit rewrite is discarded too.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-16 live run (deployed master build; tab 'RAD·kit Test'): OK on 2026 (26.5), 2025 (25.5) and 2027 (27.3), light and dark each; every image showed the theme asked for (by brightness, and by eye); each Revit.ini SHA-256 identical before and after, BOM FF FE. Self-tests: 4 cases in Test-CiGuards.ps1, red before the module functions existed, green after. Found by the images: the deployed AlphaModule on 2025 and 2027 is stale (link_32_D.png from 2026-12-15 12:20, before TASK-344's regeneration, with red marks); a smoke rebuilds samples first, so not a defect: noted for TASK-345's smoke. Learning capture: nothing beyond the README (the encoding and theme facts live beside the helper).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Adds tools/smoke/Save-RibbonImage.ps1 (-Year, -Tab, -OutDirectory, -Theme Light,Dark): saves a ribbon tab as ribbon-{year}-{theme}.png for visual icon checks, without real input (UI Automation selects the tab, PrintWindow captures). RadKitSmoke.psm1 gains Get-SmokeRevitIni, Set-SmokeRevitTheme ([AppFrame] Theme=1 light / 0 dark, FollowSystemColorTheme=0 where present, written in the ini's own UTF-16 encoding, the user's file held aside), Get-SmokeImageTheme (mean brightness) and Save-SmokeRibbonImage (restores the user's Revit.ini byte for byte after Revit exits, pass or fail; a killed run's is restored by the next smoke run). Verified live on 2025, 2026 and 2027 in both themes, Revit.ini byte-identical afterwards; self-tests in Test-CiGuards.ps1. README documents it for TASK-345/347/349.
<!-- SECTION:FINAL_SUMMARY:END -->
