---
id: TASK-1
title: Output & Log Viewer — floating window with Output and Log panes
status: Done
assignee: []
created_date: '2026-06-15 21:43'
updated_date: '2026-06-19 06:41'
labels:
  - framework
  - sdk
  - ui
  - logging
milestone: m-0
dependencies: []
priority: high
ordinal: 13000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Implement the floating WPF Output & Log window — the central user-facing surface for command results and developer/support logging throughout RADkit's lifecycle.

The window has two panes:
- **Output pane**: commands write to it explicitly via `IOutputChannel` (user-readable results, progress, summaries)
- **Log pane**: tails the Serilog pipeline, filterable by module / severity / command name (developer/support use)

This milestone also establishes the SDK contracts (`IOutputChannel`, `RadKitCommandBase`) that all subsequent module development depends on. It must land before M2 (Wipe command ports) because those commands need the output surface to report results.

Key design decisions agreed:
- Output and Log are kept separate (different audiences, different formats)
- `RadKitCommandBase` abstract class in SDK pre-wires both as protected `Output` and `Log` properties — zero boilerplate for module devs
- The proxy system injects both before calling `Execute` / `Run`
- `IOutputChannel` is an interface so tests can inject fakes
- Inheriting `RadKitCommandBase` is optional — plain `IExternalCommand` still works
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A floating WPF window can be opened from a new 'Output' button on the RADkit Core ribbon tab
- [ ] #2 The window has two distinct panes: Output (user-facing command results) and Log (Serilog tail)
- [ ] #3 The Log pane can be filtered by module ID, severity level, and command name
- [ ] #4 IOutputChannel interface is defined in RadKit.Revit.SDK with at minimum WriteLine(string), Write(string), and Clear() methods
- [ ] #5 RadKitCommandBase abstract class is defined in RadKit.Revit.SDK with protected Output (IOutputChannel) and Log (IRadKitLogger) properties
- [ ] #6 The proxy system populates Output and Log on any RadKitCommandBase instance before invoking Run()
- [ ] #7 IRadKitServiceProvider exposes a method to resolve IOutputChannel scoped to a given module + command context
- [ ] #8 A plain IExternalCommand (not inheriting RadKitCommandBase) continues to work without modification
- [ ] #9 Output written by one command is visually attributed to its module and command name in the Output pane
- [ ] #10 The window remains open across multiple command executions and accumulates output with a Clear button
<!-- AC:END -->
