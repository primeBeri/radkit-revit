---
id: TASK-2.2
title: Route command errors and tracebacks into the Output window
status: Done
assignee: []
created_date: '2026-06-15T21:46:00Z'
updated_date: '2026-12-13T00:35:59Z'
labels:
  - framework
milestone: m-1
dependencies: []
modified_files:
  - src/RadKit.Revit.Core/Output/OutputEntryKind.cs
  - src/RadKit.Revit.Core/Output/CoreOutputChannel.cs
  - src/RadKit.Revit.Core/UI/OutputWindow.cs
  - src/RadKit.Revit.Core/Commands/RadKitCommandProxy.cs
parent_task_id: TASK-2
priority: medium
ordinal: 2200
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Improve the developer experience when a command throws an unhandled exception. Requires M1 (Output window) to be complete.

**Current behaviour:** RadKitCommandProxy wraps Execute() in a try/catch. On exception it shows a TaskDialog with a generic message and logs to file. The developer must open the log file to see the stack trace.

**Target behaviour:** The exception is caught by the proxy, a structured traceback is written to the Output window's Output pane (always visible, no file hunting), and a compact error is shown in the ribbon area or a minimal TaskDialog. The Output window auto-opens if it is not already visible.

**Traceback format (Output pane):**
```
[ERROR] ModuleId · CommandName
Exception: System.InvalidOperationException
Message: No active view found.
  at MyNs.MyCommand.Run(ExternalCommandData) in MyCommand.cs:42
  ...
```

**Behaviour details:**
- The Output window opens automatically (or flashes its taskbar button) when an error occurs
- Revit is left in a stable state (transaction rolled back if open, Result.Failed returned)
- The existing TaskDialog error message can be replaced with a shorter "See Output window for details" notice, or removed if the window auto-opens
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Unhandled exceptions in RadKitCommandBase.Run() are caught by the proxy and written to the Output pane
- [x] #2 Traceback in Output pane includes module ID, command name, exception type, message, and full stack trace
- [x] #3 The Output window opens automatically (or becomes visible) when an error traceback is written
- [x] #4 Revit is left in a stable state after a command error (no open transactions, Result.Failed returned)
- [x] #5 The TaskDialog on error is replaced or reduced to a brief 'see Output window' notice
- [x] #6 Exceptions in plain IExternalCommand (non-RadKitCommandBase) still fall back to TaskDialog + log (unchanged path)
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## TASK-2.2 — Route command errors and tracebacks into the Output window

### What was built

Unhandled exceptions in `RadKitCommandBase` commands are now routed immediately to the Output pane as a structured, red monospace traceback. The Output & Log window auto-opens (or switches to the Output tab if already on Log). Revit shows a brief "see Output window" notice instead of the raw exception message. Plain `IExternalCommand` commands keep the existing log + message fallback unchanged.

### Traceback format in the Output pane

```
[ERROR] acme.roomsync · SyncRooms
Exception: System.InvalidOperationException
Message: No active view found.
  at RoomSync.SyncCmd.Run(ExternalCommandData) in SyncCmd.cs:42
  ...
```

Inner exceptions are chained with `--- inner exception ---` delimiters.

### Architecture

Four files changed — no SDK changes, no test changes, no transaction code:

**`OutputEntryKind.cs`** — new `Error` enum member, distinct from `Line`/`Header`/`Separator`.

**`CoreOutputChannel.cs`** — new `WriteError(Exception)` method (Core-only, not on `IOutputChannel`). Formats the header line + chained exception block into a single `OutputEntry(kind: Error)`. Marshalled to the UI dispatcher by `OutputState.AppendOutput`.

**`OutputWindow.cs`** — two changes:
- `AppendOutputEntry` gains a `case OutputEntryKind.Error:` branch: red Consolas `Paragraph`, first line SemiBold, remaining lines as `Run + LineBreak` inlines. Uses the existing `_brushErr` frozen brush.
- `ShowOrActivate(bool showOutputTab = false)` — optional parameter; when `true` and the window is already open, calls `SwitchTab(0)` before `Activate()` so an error always lands the user on the Output tab. Default `false` keeps `ShowOutputWindowCommand` behaviour identical.

**`RadKitCommandProxy.cs`** — three-part change:
1. `CoreOutputChannel? radkitChannel = null;` declared before the `try`.
2. Injection block captures the channel: `radkitChannel = channel as CoreOutputChannel` (non-null only for `IRadKitCommandInitializer` commands, i.e. `RadKitCommandBase`).
3. Catch block branches on `radkitChannel`: RadKit commands → `WriteError(ex)` + `ShowOrActivate(showOutputTab: true)` + brief `ref message`; plain commands → original fallback message (AC #6).

### Verification

- Build: `0 errors, 0 warnings`
- Tests: 17 passed, 6 pre-existing failures (require Revit DLLs outside Revit), 1 skipped — no regressions.
- Manual in-Revit testing required per plan verification steps.
<!-- SECTION:FINAL_SUMMARY:END -->
