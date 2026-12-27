---
id: TASK-1.9
title: Add Open Log File button to OutputWindow Log pane
status: Done
assignee: []
created_date: '2026-06-16 23:23'
updated_date: '2026-06-18 20:01'
labels:
  - framework
  - ui
milestone: m-0
dependencies:
  - TASK-1.2
  - TASK-10
modified_files:
  - src/RadKit.Revit.Core/UI/OutputWindow.cs
  - src/RadKit.Revit.Core/Logging/AppLog.cs
parent_task_id: TASK-1
priority: low
ordinal: 9000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Add an **Open Log File** button to the filter bar in the Log pane of `OutputWindow` (`src/RadKit.Revit.Core/UI/OutputWindow.cs`).

Clicking the button opens the current Serilog rolling-log file in the default `.txt` / `.log` application (e.g. Notepad) via `Process.Start` with `UseShellExecute = true`.

**Finding the log file path:**
The log file path is determined by `AppLog.Initialize(CoreConfig)` in `src/RadKit.Revit.Core/Logging/AppLog.cs`. Currently the path is not exposed as a public property; a small addition is needed:
- Add `internal static string? CurrentLogPath { get; private set; }` to `AppLog`.
- Set it after the rolling-file sink is configured: `CurrentLogPath = resolvedPath`.
- The rolling-file sink uses a date-stamped pattern (e.g. `radkit-.log`) — use `Directory.EnumerateFiles(logDir, "radkit-*.log").OrderByDescending(f => f).FirstOrDefault()` if a direct path is not available.

**Button placement:** In the filter bar `StackPanel`, right-aligned (add a `Spacer` or use `HorizontalAlignment` / `DockPanel` to push it to the right).

**Constraints:**
- If `AppLog.CurrentLogPath` is null or the file does not exist, show a `TaskDialog` or `ToolTip` explaining the log file is not yet available.
- Open the log directory (not the file) as a fallback if the specific file is unavailable: `Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = logDir, UseShellExecute = true })`.
- Do not add this button to the Output pane.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 #1 An Open Log File button appears in the Log-pane filter bar
- [x] #2 #2 Clicking it opens the current rolling log file in the system default application
- [x] #3 #3 If the log file does not exist, it opens the log directory in Explorer instead
- [x] #4 #4 AppLog exposes the log file path via an internal property so OutputWindow can read it without parsing config
- [x] #5 #5 The Output pane is unaffected
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-06-17 18:53
---
**Approach update (2026-06-17 — TASK-1.11 GO):** The Open Log File button should be `Wpf.Ui.Controls.Button` with `ControlAppearance.Secondary`, consistent with the WPF-UI port in TASK-10. Do TASK-10 first. Do not use `ControlAppearance.Primary` (accent colour unsupported in Revit host — see `.claude/rules/wpf.md`).
---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Added internal static AppLog.CurrentLogPath property (set after Path.Combine in Initialize's try block — the radkit-.log template path). Restructured the Log pane filter bar into a DockPanel so the Open Log File button right-aligns. Click handler enumerates radkit-*.log files in the log directory, opens the most recently-named file via Process.Start(UseShellExecute=true), and falls back to opening the directory in Explorer when no log file exists. All error paths show a MessageBox.
<!-- SECTION:FINAL_SUMMARY:END -->
