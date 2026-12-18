---
id: TASK-394
title: >-
  Output: a module chooses per command whether its output opens the Output
  window or shows a toast; a user setting can always open the window
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-18T11:41:01Z'
updated_date: '2026-12-18T14:03:05Z'
labels:
  - ui
  - output
  - should-v1
milestone: m-23
dependencies: []
priority: medium
type: feature
ordinal: 41810
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner notes, 2026-12-18 (1.0, should-v1, at the owner's choice): the Output window popping up is jarring, especially on one monitor. Example: Tab Colouring writes one 'Tab Colouring is on' line and a large window opens that must be dismissed by hand. Cause: CoreOutputChannel.WriteLine/WriteHeader/WriteElementLink each call OutputWindow.EnsureVisibleForOutput (src/RadKit.Revit.Core/Output/CoreOutputChannel.cs:73, 88, 97), so any write opens or restores the window; RadKitCommandProxy also opens it on an unhandled exception (Commands/RadKitCommandProxy.cs:126). The idea: a module author says per command how its output is presented: open the Output window (today's behaviour), or a toast (a small notice that clicking opens the Output window at that command's output), and general success messages need not dominate the screen; the window should come up for an error or for content the user needs to review. A user setting overrides this to always open the window, for users who keep it open to the side. The key goes in module.huml, so it is part of the manifest frozen at 1.0, and the default for modules that don't set it must be settled before the 1.0 baseline (TASK-131). Rules: output-window.md, huml-schema.md, wpf.md, ribbon.md (manifest button config); docs/conventions/compatibility.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 module.huml can set the presentation at module level and per command (button and pulldown item), at least: open the window, or a toast; an unset value inherits the module's, then Core's default, which the owner settles before the 1.0 baseline
- [x] #2 A command that throws, or ends Failed with output, opens the window whatever the setting
- [x] #3 A toast never takes focus from Revit, sits on Revit's frame, names the command and its first line, goes away by itself, and clicking it opens the Output window at that command's output
- [x] #4 Core's settings have a user option to always open the window, which overrides every module
- [x] #5 Headless tests cover the decision (setting x module value x command value x outcome) and the manifest parsing, including a misspelt value (a load warning, then the default)
- [x] #6 The manifest reference, the authoring docs and the samples show the key; the pyRevit Tools module sets it for its commands
- [ ] #7 Revit smoke on every year (a toast, a click through to the output, an error opening the window), and the owner approves the toast's look on one monitor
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
**Task 1:** Manifest key `output` (SDK)
**Complexity:** Complex (SDK contract, frozen at 1.0)
**Skills:** Radberi-TDD, huml-dotnet
**Description:** `OutputPresentation` enum in `RadKit.Revit.SDK.Config` (`Toast = 0`, `Window`), so the lenient
converter's fallback is Core's default. Nullable `Output` on `ModuleManifest` (module level), `ButtonConfig` and
`PulldownItem`, mirroring `highlight` (inherit when null). Failure-mode doc comments as the neighbours have them.
`ManifestSnapshot` copies it. Rules: huml.md, huml-schema.md, loader.md; docs/conventions/compatibility.md.
**Acceptance Criteria:**
- Headless tests: module/button/pulldown-item values parse; unset is null; a misspelt value logs a load warning and
  reads as Toast; an older-shaped manifest without the key loads unchanged.

**Task 2:** The decision, pure and headless
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:** `OutputPresentationPolicy` in Core/Output: (alwaysOpenWindow, module value, command value, outcome,
wrote anything) → None | Toast | Window. Failed / threw → Window always; nothing written → None. Resolve a
command's value from the manifest by button name (push, stacked child, pulldown/split item).
**Acceptance Criteria:**
- Table test over setting × module × command × outcome (AC#5).

**Task 3:** Channels present by the decision
**Complexity:** Complex (Output model, proxy)
**Skills:** Radberi-TDD
**Description:** `CoreOutputChannel` gets a presentation; a Window channel keeps today's EnsureVisibleForOutput on
write; a Toast channel does not open the window on write. The proxy decides at EndCommand (toast for a success or
cancel with output, window for Failed / exception). Ad hoc writes (module service channel, Core's channel): one toast
per ad hoc block, debounced. Core's crash marker and error notices pass Window. `config.huml` key
`always-open-output: false` in CoreConfig (AC#4). Rules: output-window.md, commands.md.
**Acceptance Criteria:**
- Headless: a toast-mode command's write does not open the window; Failed with output and an exception open it;
  the setting forces the window; an ad hoc write from a toast module raises one toast request.

**Task 4:** The toast window
**Complexity:** Complex (new WPF surface on Revit's frame)
**Skills:** Radberi-TDD
**Description:** `OutputToast`, code-built WPF window (wpf.md): no activation (ShowActivated false, WS_EX_NOACTIVATE,
tool window), owned by Revit, bottom-right of Revit's frame inside its monitor's work area; command title + first line;
closes itself after ~6 s, paused while hovered; one at a time (a new one replaces). Click → OutputWindow opens on the
Output tab pinned to that block (OutputViewSelection's pinned mode). Theme brushes from RadKitTheme.
**Acceptance Criteria:**
- StaFact: content, no activation, closes on its timer, click opens the window at the block (seam for the opener).

**Task 5:** Docs, samples, pyRevit Tools
**Complexity:** Standard
**Skills:** None
**Description:** Manifest reference + authoring docs (output key, inheritance, errors always open the window);
config.huml reference (always-open-output); AlphaModule sets `output: "window"` on CreateDemo (element links) and
leaves Hello as the default; templates' module.huml gain a commented example. Decision record via the backlog CLI.
pyRevit Tools (local repo, commit only): Tab Colouring and the Wipe/Pick commands keep the toast default; report-style
commands set window.
**Acceptance Criteria:** AC#6.

**Task 6:** Validation — fast loop; R25/R27 builds; format; CI. Revit smoke on 2025/2026/2027 via UIA + rvt-mcp
reads: a toast after AlphaModule Hello, click-through opens Output at its block, Throw Test opens the window,
always-open-output forces it. MANUAL-CHECKS: the owner judges the toast's look on one monitor (AC#7).
**Task 7:** End-of-plan review — Complex tasks, so Radberi-ProductionReadiness Pass 1; Pass 2 if > 200 lines.
**Task 8:** Learning capture (may be empty), with the sweep.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Owner decisions, 2026-12-18 (AskUserQuestion): a module or button that does not set output: shows a toast for a successful command (errors and Failed open the window whatever is set); writes outside a command follow the module's value; Core's own notices toast, except a crash marker or an error, which open the window. Core has no settings window yet (TASK-203), so AC#4's user option is a config.huml key, always-open-output.

Smoke 2026-12-18 (branch head 64cd74a + docs, Debug R2x deployed), run by Claude with UIA/PrintWindow and one rvt-mcp script per year:
- 2025.5, 2026.5, 2027.3, each: Alpha Hello (nothing written) shows neither toast nor window; Beta 'Just say hello' shows a toast titled 'RAD·kit — BetaBtn', not foreground, WS_EX_NOACTIVATE + WS_EX_TOOLWINDOW, inside Revit's frame bottom-right (2025 on a non-maximised frame); it goes by itself within 8 s, twice; Throw Test opens the window and no toast; CreateDemo (output: window) opens the window and no toast; log has no RAD·kit warnings or errors.
- Click-through, each year: the toast's own MouseLeftButtonUp raised in-process on the live toast (rvt-mcp; WPF ignores posted mouse messages, real input needs the owner's OK) closes it, opens the Output window, IsShowingOutput true, view pinned to the toast's block (Pinned, seq 4); screenshot on 2026 shows the BetaBtn block selected.
- always-open-output: true (2026; config.huml restored byte for byte, hash checked): Beta shows no toast and opens the window.
- Deviation from the plan, Task 1: a misspelt value reads as unset and inherits (module's, then Core's), not straight as Toast; still 'a load warning, then the default' (AC#5). Decision-034 records the defaults.
- pyRevit Tools (local repo, branch feat/task-394-output-keys, a664dda, not pushed): module output: toast; List Elements and Find All Loaded Assemblies output: window; 237/237 headless on R26.
- Owed: the owner's look check on one monitor (MANUAL-CHECKS.md).

Review (Radberi-ProductionReadiness): Pass 1 found 0 Critical, 4 Important, 10 Minor. Fixed: I1 (guarded dispatcher entry points, fall back to the window), I2 (owner only Revit's frame from the API or by title, never the splash; smoked on all three years with a staged update), I3 (Core's refusals and failures end Failed, so they open the window, by the owner's rule; informational notices toast), I4 (placement in device pixels, again on every size or DPI change), M1-M5, M7-M9. Left: M6 (a Failed end does not switch from the Log tab; that was already true of every write) and M10 (UIA Invoke on the toast body). Re-check: all resolved; leftovers F1 (a reused toast follows a moved frame) and F2 (Trace in the drain) fixed. Pass 2: applied P1-P5 and P7, skipped P6 (two uses only). Re-smoke 2026: a reused toast (same window) moved into the new frame's bottom right; click-through pins its block. Out of scope: TASK-398 (Core-wide dispatcher guard, Bug Fixes, should-v1).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A module chooses how a command's output is shown: `output: toast | window` in module.huml, at module level, on a push button or on a dropdown item. An unset value inherits the module's, then Core's default, toast; a misspelt value warns and inherits. A command that throws, or ends Failed having written output, opens the Output window whatever is set; config.huml's `always-open-output` opens it for every command. Writes outside a command follow the module's value; Core's own errors open the window and its notices toast (decision-034).

The toast is a code-built, non-activating window owned by Revit's frame, in its bottom right. It names the command and its first line, as the Output window composes it, and says how many more lines there are. It goes after 6 s (paused on hover); clicking it opens the Output window pinned to that block. One window is reused for each new block. Before the frame is up, as at start-up, a notice waits for it. Every dispatcher entry point is guarded, and a failed toast opens the window instead.

Tests: policy table (21), presenter (10), toast StaFacts (6), toast text (7), manifest parsing incl. a typo, converter, config defaults, Core notice ends. Fast loop 2,375/2,375; R25/R26/R27 0 warnings; format clean. Revit smoke on 2025.5, 2026.5 and 2027.3: toast, no focus, placement, self-dismiss, click-through, Throw and output: window open the window, always-open-output, start-up notice owned by the frame. Owed: the owner's look check on one monitor (AC#7; MANUAL-CHECKS.md). pyRevit Tools sets the key (local commit a664dda).
<!-- SECTION:FINAL_SUMMARY:END -->
