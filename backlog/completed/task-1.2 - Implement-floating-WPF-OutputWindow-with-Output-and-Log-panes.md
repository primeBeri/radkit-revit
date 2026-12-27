---
id: TASK-1.2
title: Implement floating WPF OutputWindow with Output and Log panes
status: Done
assignee: []
created_date: '2026-06-15 21:45'
updated_date: '2026-06-16 20:56'
labels:
  - framework
  - ui
milestone: m-0
dependencies: []
modified_files:
  - src/RadKit.Revit.Core/Output/OutputEntryKind.cs
  - src/RadKit.Revit.Core/Output/OutputEntry.cs
  - src/RadKit.Revit.Core/Output/LogEntry.cs
  - src/RadKit.Revit.Core/Output/OutputState.cs
  - src/RadKit.Revit.Core/Output/CoreOutputChannel.cs
  - src/RadKit.Revit.Core/UI/OutputWindow.cs
  - src/RadKit.Revit.Core/Commands/AboutCommand.cs
parent_task_id: TASK-1
priority: high
ordinal: 1200
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Build the WPF window in RadKit.Revit.Core. Depends on TASK-1.1 (IOutputChannel interface) being complete first.

**Window layout:**
- Two tabs or split panes: "Output" and "Log"
- Output pane: scrollable text area; each entry shows [Module] [Command] prefix and message; Clear button
- Log pane: scrollable list; each entry shows timestamp, severity badge, module ID, command name, and message; filter controls at top
- Window title: "RADkit — Output & Log"
- Non-modal floating; remembers last size/position

**Constraints:**
- Code-only WPF (no XAML/InitializeComponent) — consistent with the no-XAML-in-ALC rule, even though Core itself is safe; keeps patterns uniform
- Apply RadKitTheme for consistent dark/light styling
- Do not hold references that prevent module GC on hot-reload — use weak references or explicit unsubscription where subscribing to module-owned events

**IOutputChannel implementation (CoreOutputChannel):**
- Thread-safe writes via Dispatcher.Invoke
- Each write carries (moduleId, commandName, message) metadata for attribution

**Singleton:**
- One window per Revit session, lazy-created on first open
- Calling Show() again brings existing instance to front
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Window opens as a floating non-modal WPF window
- [x] #2 Output pane displays messages with module and command attribution
- [x] #3 Log pane is present and ready to receive entries from the Serilog sink (TASK-1.3)
- [x] #4 Window uses RadKitTheme styling and responds to Revit dark/light theme changes
- [x] #5 Opening the window a second time brings the existing instance to front
- [x] #6 Clear button on Output pane clears output entries without affecting the Log pane
- [x] #7 Window is built code-only (no XAML / InitializeComponent)
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## Implementation

### New types in `RadKit.Revit.Core`

All code-only; no XAML. File-scoped namespaces, explicit usings, full XML docs — consistent with SDK types from TASK-1.1.

**`Output/` layer (model + channel):**

- `OutputEntryKind` — enum with `Line`, `Inline`, `Header`, `Separator` variants.
- `OutputEntry` — `sealed record` holding `(ModuleId, CommandName, Text, Kind)`.
- `LogEntry` — `sealed record` holding `(DateTimeOffset Timestamp, RadKitLogLevel Level, ModuleId, CommandName, Message)`. Uses `DateTimeOffset` per coding conventions.
- `OutputState` — `internal sealed` singleton (`OutputState.Instance`). Exposes `ObservableCollection<OutputEntry> OutputEntries` and `ObservableCollection<LogEntry> LogEntries`. `AppendOutput`, `AppendLog`, and `ClearOutput` marshal to `Application.Current.Dispatcher` via `Invoke`/`CheckAccess` so background-thread callers are safe. `ClearOutput` touches only `OutputEntries` (AC #6).
- `CoreOutputChannel` — `public sealed class` implementing `IOutputChannel`. Constructor takes `(moduleId, commandName)` so each write is attributed. All 5 interface methods map to `OutputState.Instance` calls. Static `CoreOutputChannel.Core` pre-wired for Core-framework writes.

**`UI/OutputWindow.cs`:**

- `internal sealed class OutputWindow : Window`, singleton via `private static OutputWindow? _instance`.
- `ShowOrActivate()` — `Show()` (non-modal) on first open, `Activate()` on subsequent calls (AC #1, #5). Owner set via `WindowInteropHelper.Owner = Process.GetCurrentProcess().MainWindowHandle`.
- `TabControl` with "Output" and "Log" `TabItem`s. Title = `"RAD·kit — Output & Log"`.
- **Output tab:** `DockPanel` — `ScrollViewer` + `StackPanel _outputPanel` filling the top; Clear button docked to bottom (AC #6). `CollectionChanged` handler: `Add` → incremental append + `ScrollToBottom`; `Reset` → `Children.Clear()`. `Header` entries rendered with `RadAccentBrush` + em-dash decorators; `Separator` as a 1px `Border`; `Line` entries with `[Module] [Command]` prefix in Consolas; `Inline` without prefix.
- **Log tab:** Filter bar (severity `ComboBox` + text `TextBox`) docked top; `ScrollViewer` + `StackPanel _logPanel` fills the rest. Any collection change rebuilds through `PassesLogFilter` (level ≥ minimum AND text appears in message/module/command). Each row: `[HH:mm:ss] [LVL] [module] [command] message` in a horizontal `StackPanel`. Severity badge colours use literal brushes (no RadKitTheme severity key — consistent with `ApplyStateBadge`'s G-02 note). Log pane is populated and ready to receive entries from TASK-1.3 (AC #3).
- All theme brushes via `SetResourceReference` against `RadBackgroundBrush`, `RadForegroundBrush`, `RadAccentBrush`, `RadBorderBrush` — no theme-event subscription in the window; `ThemeManager.SwapThemeDict` repopulates `Application.Current.Resources` and DynamicResource references repaint automatically (AC #4).
- Session-only size/position persisted in `private static` fields via `LocationChanged`/`SizeChanged` handlers. Defaults: 700×480.
- `Closed` handler unsubscribes both `CollectionChanged` events and nulls `_instance`.

**Temporary test hook (AboutCommand):**
Added 3-line demo writes + `OutputWindow.ShowOrActivate()` to `AboutCommand.Execute` with a prominent `// TODO TASK-1.5 REMOVE` comment. Provides the AC #1–#7 verification path until the ribbon button (TASK-1.5) exists.

### Build result

`dotnet build RadKit.Revit.sln` — **0 errors, 0 warnings** (matches TASK-1.1's bar).

## Notes for downstream tasks

- **TASK-1.3** (Serilog sink): Add a `ILogEventSink` to `AppLog.Initialize`; sink calls `OutputState.Instance.AppendLog(new LogEntry(...))`. The `LogEntries` collection and Log pane UI are fully in place.
- **TASK-1.4** (proxy wiring): Proxy creates `new CoreOutputChannel(manifest.Id, entry.ButtonName)` per command, casts to `IRadKitCommandInitializer`, calls `Initialize(channel, logger)`. No changes needed in Core output infrastructure.
- **TASK-1.5** (ribbon button): Call `OutputWindow.ShowOrActivate()` from the new command; remove the temporary test block in `AboutCommand`.
<!-- SECTION:FINAL_SUMMARY:END -->
