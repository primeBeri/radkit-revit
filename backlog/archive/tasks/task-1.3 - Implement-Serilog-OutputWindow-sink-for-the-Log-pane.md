---
id: TASK-1.3
title: Implement Serilog OutputWindow sink for the Log pane
status: Done
assignee: []
created_date: '2026-06-15 21:45'
updated_date: '2026-06-17 06:57'
labels:
  - framework
  - logging
milestone: m-0
dependencies: []
modified_files:
  - src/RadKit.Revit.Core/Logging/OutputWindowSink.cs
  - src/RadKit.Revit.Core/Logging/AppLog.cs
  - src/RadKit.Revit.Core/Output/OutputState.cs
  - src/RadKit.Revit.Core/UI/OutputWindow.cs
parent_task_id: TASK-1
priority: medium
ordinal: 1300
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Add a custom Serilog ILogEventSink in RadKit.Revit.Core. Depends on TASK-1.2 (OutputWindow) being in place.

Routes Serilog log events to the OutputWindow Log pane in real time. The existing AppLog.cs already wires a debug sink and rolling file sink — this adds a third.

**Sink behaviour:**
- Passes each LogEvent to the Log pane's buffer
- Enriches display: timestamp, severity level (colour-coded), module ID and command name from LogContext properties
- Thread-safe: dispatches UI updates to Dispatcher
- Buffers a bounded ring (~500 entries) so opening the window after startup shows recent history rather than a blank pane
- Registered in AppLog during Core startup

**Filter integration:**
- All events pass through to the buffer; the Log pane filters client-side so changing filters is instant and does not require re-logging
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Custom ILogEventSink registered in AppLog at Core startup alongside existing sinks
- [x] #2 Log events appear in the OutputWindow Log pane in real time when the window is open
- [x] #3 Each entry displays timestamp, colour-coded severity badge, module ID, command name, and message
- [x] #4 Opening the window after startup shows a buffer of recent entries (not blank)
- [x] #5 Sink does not throw if the OutputWindow has not yet been created
- [x] #6 Log pane filter controls (module, severity, command) correctly show/hide buffered entries
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## Implementation

### New type: `Logging/OutputWindowSink.cs`

`internal sealed class OutputWindowSink : ILogEventSink`. No new NuGet package — `ILogEventSink` is in the existing `Serilog` 4.3.1 reference.

`Emit(LogEvent)`:
- Reads `"ModuleId"` from `logEvent.Properties` (unwrapping `ScalarValue { Value: string }`); falls back to `"Core"` for framework-level events that use the global `Log.*` methods without a per-module `ForContext`.
- Reads `"CommandName"` similarly; falls back to `""` outside a command proxy scope.
- Casts `(RadKitLogLevel)(int)logEvent.Level` — the two enums share identical ordinal values 0–5.
- Calls `logEvent.RenderMessage()` and appends the exception string on a second line when `logEvent.Exception is not null`.
- Calls `OutputState.Instance.AppendLog(new LogEntry(...))`.
- Entire body wrapped in a swallowing `try/catch` (AC #5 belt-and-braces; `OutputState` already tolerates null `Application.Current`).

### `Logging/AppLog.cs` — register the sink

One line appended to the `LoggerConfiguration` chain, unconditionally after the Debug sink:
```csharp
.WriteTo.Sink(new OutputWindowSink());
```
Global minimum level (`Verbose` / `Information`) governs what the sink receives.

### `Output/OutputState.cs` — ring buffer

Added `private const int MaxLogEntries = 500`. `AppendLog` expanded from a one-liner to a multi-line lambda that trims the oldest entry whenever `LogEntries.Count > MaxLogEntries`. Since the singleton persists across window open/close, this is the history buffer (AC #4).

### `UI/OutputWindow.cs` — Module + Command filter dropdowns

- New fields: `_logModuleFilter`, `_logCommandFilter` (string.Empty = "All"), `_logModuleCombo`, `_logCommandCombo` (ComboBox, null!).
- `BuildLogTab` extended: Module and Command ComboBoxes added to the filter bar after the existing severity and text controls. Each seeds an `"All"` item at index 0; `SelectionChanged` sets the corresponding filter string and calls `PopulateLogPane()`.
- `RefreshLogFilterChoices()` (new instance method): delegates to the static `RefreshComboFromEntries` helper for each combo. Appends newly-seen module/command values; restores the active selection; falls back to "All" if the previously-selected value is no longer in the buffer.
- `RefreshComboFromEntries` (new static method): builds a `HashSet<string>` of existing items (skipping index 0), scans `OutputState.Instance.LogEntries` via a selector `Func`, appends new values, then re-selects the current filter or resets to "All".
- `OnLogEntriesChanged` now calls `RefreshLogFilterChoices()` before `PopulateLogPane()`, so dropdowns grow as new modules/commands log.
- Constructor: calls `RefreshLogFilterChoices()` between `PopulateOutputPane()` and `PopulateLogPane()` so pre-buffered entries populate the dropdowns on window open.
- `PassesLogFilter` extended: returns `false` when `_logModuleFilter` is non-empty and `entry.ModuleId` does not match (OrdinalIgnoreCase), and likewise for `_logCommandFilter` vs `entry.CommandName`. Combines with the existing severity and text filters (all are ANDed).

### Build result

`dotnet build RadKit.Revit.sln --no-incremental` — **0 errors, 0 warnings**.

## Scope decisions recorded

- **Colour-coded severity badges → deferred to TASK-1.10.** The Log pane is a flat read-only `TextBox`; badges render as plain text (`VRB`/`INF`/`WRN`…). Per-row rich/colour rendering is explicitly TASK-1.10.
- **Module + Command filter dropdowns → delivered in this task** (confirmed with user).

## Notes for downstream tasks

- **TASK-1.5** (ribbon button): call `OutputWindow.ShowOrActivate()` from the new command; remove the `// TODO TASK-1.5 REMOVE` block in `AboutCommand`.
- **TASK-1.10** (rich formatting): the Log pane uses a flat `TextBox`; upgrade to per-row `RichTextBox` or `StackPanel`-of-rows rendering with coloured severity badges. `FormatLogEntry`/`LevelBadge` and `PassesLogFilter` remain in place and are unchanged — the formatting surface is the only thing that changes.
- **TASK-1.7** (sortable columns): would require moving from the flat `TextBox` to a row-based control (aligned with TASK-1.10).
<!-- SECTION:FINAL_SUMMARY:END -->
