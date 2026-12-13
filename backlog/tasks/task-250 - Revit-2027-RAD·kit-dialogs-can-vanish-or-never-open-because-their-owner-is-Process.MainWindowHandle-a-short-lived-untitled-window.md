---
id: TASK-250
title: >-
  Revit 2027: RAD·kit dialogs can vanish or never open, because their owner is
  Process.MainWindowHandle (a short-lived untitled window)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T15:13:33Z'
updated_date: '2026-12-09T15:47:31Z'
labels:
  - must-v1
  - bug
milestone: m-19
dependencies: []
priority: high
ordinal: 30460
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-221 (2027 smoke legs, 2026-12-09). On Revit 2027.3, Process.GetProcessById(pid).MainWindowHandle returned a top-level window with no title and 4 UIA descendants, not the Revit frame (the process also owns the frame 'Autodesk Revit 2027.3 - ...' and a '{guid}Monitor' window); a screenshot showed the RAD·kit tab present while UIA through that handle found nothing. .NET picks the first visible unowned top-level window, so the result varies by session. Affected: (1) Core sets WPF dialog owners from Process.GetCurrentProcess().MainWindowHandle in ModuleManagementCommand.cs:32, OutputWindow.cs:60 and :93, RadKitUiService.cs:192 - on 2027 a dialog may be owned by the wrong window (z-order, centring, minimise with Revit); UIApplication.MainWindowHandle (Revit API) names the frame. (2) tools/smoke/RadKitSmoke.psm1:405 reads Session.Process.MainWindowHandle for UIA. Not yet seen to misplace a dialog for a user: check on 2027 whether Module Management and the Output window open over Revit and centred.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Every RAD·kit window owner (ModuleManagementCommand, OutputWindow, RadKitUiService and any other WindowInteropHelper.Owner) is Revit's frame on 2025, 2026 and 2027, never Process.MainWindowHandle
- [x] #2 On Revit 2027, RAD·kit > Modules opens Module Management every time across repeated sessions (smoke leg), and the TASK-159 ribbon leg passes on 2027
- [x] #3 tools/smoke/RadKitSmoke.psm1 finds Revit's frame by title, not Process.MainWindowHandle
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
**Task 1:** One owner source
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:** `RevitWindowOwner` (Core/UI): `Handle(UIApplication? app)` returns `app.MainWindowHandle` (Revit API,
  the frame) when an app is at hand; otherwise the handle recorded at start-up from
  `UIControlledApplication.MainWindowHandle` when non-zero; otherwise the current process's visible top-level window
  titled "Autodesk Revit*"; Process.MainWindowHandle only as the last resort. `Apply(Window, UIApplication?)` sets
  WindowInteropHelper.Owner. Call sites: ModuleManagementCommand (its Application), RadKitUiService.SetOwner
  (CommandRegistry.CurrentUiApplication), OutputWindow x2 (App.LastUiApplication or null). Rules: wpf.md, testing.md
  (UIApplication only in method signatures/bodies of a Core type the headless suite never loads).
**Acceptance Criteria:**
- In-Revit test (written first): the owner Core gives a window is uiapp.MainWindowHandle, a visible window titled
  "Autodesk Revit"; the start-up fallback is non-zero and the same frame
- No `Process.GetCurrentProcess().MainWindowHandle` left as an owner in src/ (grep)

**Task 2:** Smoke tooling: RadKitSmoke.psm1 finds the frame by title (the scratch harness fix, upstreamed)
**Complexity:** Trivial

**Task 3:** Validation: standard verification; in-Revit tier 2025/2026/2027; Revit leg on 2027: three sessions,
  Modules opens each time (the probe that failed), and TASK-159's ribbon leg on 2027; commit
**Task 4:** End-of-plan review: inline (≤3 Standard/Trivial tasks)
**Task 5:** Learning capture: likely one line in wpf.md (owner = Revit's frame via RevitWindowOwner, never
  Process.MainWindowHandle) — a design-time trap a test can't catch before it's written
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Evidence (2026-12-09, Claude, Revit 2027.3 smoke session): before pressing RAD·kit > Modules, Process.MainWindowHandle was 0xB50AA6, a visible, unowned, untitled window; the frame 'Autodesk Revit 2027.3 - ...' was 0x1A1100. 10 s after pressing Modules, 0xB50AA6 had been destroyed and no Module Management window existed in the process (EnumWindows); the screenshot shows the RAD·kit tab selected and no dialog; no ERR in the log. A WPF window closes with its owner, so a dialog owned by that transient window disappears with it. Intermittent: .NET's MainWindowHandle is the first visible unowned window in Z-order, so the same leg opened Module Management at 14:53 and in a later attempt. Fix: owners from UIApplication.MainWindowHandle (Revit API, the frame), or the process's top-level window titled 'Autodesk Revit' where no UIApplication is at hand; same for tools/smoke/RadKitSmoke.psm1:405. Triage (Claude, delegated bug call): High, must-v1; taken next, after TASK-221.

2026-12-09 (Claude):
- RevitWindowOwner (Core/UI): UIApplication.MainWindowHandle, else the last command's UIApplication, else the process's visible top-level window titled 'Autodesk Revit', and Process.MainWindowHandle only as the last resort. All four owner sites use it (ModuleManagementCommand, OutputWindow x2, RadKitUiService.SetOwner). This resolves the 2026-12 audit's CQ-56, now known to be a real bug on 2027.
- In-Revit tests (red first: compile): 35/35 on 2026 (26.5), 2027 (27.3) and 2025 (25.5).
- Symptom re-test on 2027 (probe250): three fresh sessions; Modules opened every time and was still open after 5 s, owned by 'Autodesk Revit 2027.3 …'; 0 ERR/FTL.
- TASK-159 ribbon leg on 2027: 9/9 PASS (Disable, update offered as Disabled, Enable, Pong added, Ping gone, 2 changes).
- RadKitSmoke.psm1: Get-SmokeRibbonPanel finds the frame by title; leg 162-1 on 2027 PASS (7 checks).
- Review: inline against wpf.md and testing.md, no findings. Learning: one owner bullet in wpf.md, history in .claude/history/rules/wpf.md.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
On Revit 2027, RAD·kit > Modules sometimes opened nothing. Core gave its windows Process.MainWindowHandle as owner, and .NET's choice for that (the first visible unowned window) was at times a short-lived untitled window on 2027. A WPF window closes with its owner. Revit's own TaskDialogs were unaffected.

New RevitWindowOwner (Core/UI) gives every Core window Revit's frame: UIApplication.MainWindowHandle when a UIApplication is at hand, else the last command's, else the process's visible top-level window titled 'Autodesk Revit'. Process.MainWindowHandle is kept only as a last resort. Module Management, Output & Log and the UI service's dialogs all use it. The smoke module (RadKitSmoke.psm1) reads the ribbon from the frame found by title. wpf.md gains the rule; the history entry gives the evidence. This also resolves the 2026-12 audit's CQ-56.

Tests: in-Revit WindowOwnerIntegrationTests (seen red first): the owner is uiapp.MainWindowHandle, a window titled 'Autodesk Revit'; the title search finds the same frame; Apply sets it. 35/35 on Revit 2025, 2026 and 2027. Re-tested on 2027: Modules opened and stayed open, owned by the frame, in three fresh sessions. The TASK-159 ribbon leg now passes on 2027 (9/9), as does smoke leg 162-1. Standard verification on all three years: 883 tests each, format, CI guards, coverage.
<!-- SECTION:FINAL_SUMMARY:END -->
