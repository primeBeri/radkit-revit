---
id: TASK-1.1
title: Define IOutputChannel interface and RadKitCommandBase in SDK
status: Done
assignee: []
created_date: '2026-06-15 21:44'
updated_date: '2026-06-16 08:01'
labels:
  - framework
  - sdk
milestone: m-0
dependencies: []
modified_files:
  - src/RadKit.Revit.SDK/RadKit.Revit.SDK.csproj
  - src/RadKit.Revit.SDK/IOutputChannel.cs
  - src/RadKit.Revit.SDK/NullOutputChannel.cs
  - src/RadKit.Revit.SDK/NullLogger.cs
  - src/RadKit.Revit.SDK/IRadKitCommandInitializer.cs
  - src/RadKit.Revit.SDK/RadKitCommandBase.cs
parent_task_id: TASK-1
priority: high
ordinal: 1100
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Add the SDK contracts that module developers depend on for output and logging. This is the foundation the rest of M1 is built on — the WPF window and proxy injection both implement/consume these interfaces.

**IOutputChannel** (new interface in RadKit.Revit.SDK):
- `void WriteLine(string message)` — write a line to the Output pane
- `void Write(string message)` — write without newline
- `void Clear()` — clear the output pane
- Optionally: `void WriteHeader(string title)`, `void WriteSeparator()` for formatting (discuss at implementation time)

**RadKitCommandBase** (new abstract class in RadKit.Revit.SDK):
- Implements `IExternalCommand` 
- Exposes `protected IOutputChannel Output { get; private set; }`
- Exposes `protected IRadKitLogger Log { get; private set; }`
- Has `internal void Initialize(IOutputChannel output, IRadKitLogger log)` called by the proxy before execution
- Delegates `Execute(ExternalCommandData, ref string, ElementSet)` to `protected abstract Result Run(ExternalCommandData data)`  — hides the boilerplate ref/out parameters from module devs
- If Output/Log are null at Execute time (e.g., plain Revit invocation outside of RADkit proxy), provide safe no-op fallbacks rather than throwing

Inheriting RadKitCommandBase is optional. Plain `IExternalCommand` implementations continue to work unchanged.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 IOutputChannel interface exists in RadKit.Revit.SDK with WriteLine, Write, and Clear methods
- [x] #2 RadKitCommandBase abstract class exists in RadKit.Revit.SDK implementing IExternalCommand
- [x] #3 RadKitCommandBase exposes protected Output (IOutputChannel) and Log (IRadKitLogger) properties
- [x] #4 RadKitCommandBase.Initialize(IOutputChannel, IRadKitLogger) is callable by the proxy (internal or explicit interface)
- [x] #5 RadKitCommandBase.Run(ExternalCommandData) is the override point for module commands — not Execute
- [x] #6 If Initialize has not been called, Output and Log fall back to no-op/null-safe implementations rather than throwing NullReferenceException
- [x] #7 NullOutputChannel (no-op) and NullLogger (no-op) fallback implementations exist in SDK for testability
- [x] #8 Existing IExternalCommand implementations in AlphaModule and BetaModule compile without modification
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## Implementation

**Retargeted SDK** from `netstandard2.0` → `net8.0-windows` and added `RevitAPI`/`RevitAPIUI` references with `Private=false` (same pattern as modules). Added `MSBuildWarningsAsMessages>MSB3277` to suppress harmless Revit API transitive-reference warnings, consistent with BetaModule.

**New types in `RadKit.Revit.SDK`** (all file-scoped namespace, explicit usings, full XML docs):

- `IOutputChannel` — `WriteLine`, `Write`, `Clear`, plus `WriteHeader` and `WriteSeparator` formatting helpers for per-command attribution.
- `NullOutputChannel` — public sealed singleton no-op; all methods are empty bodies.
- `NullLogger` — public sealed singleton no-op implementing all 8 `IRadKitLogger` methods.
- `IRadKitCommandInitializer` — public infrastructure interface with `Initialize(IOutputChannel, IRadKitLogger)`; intended for Core proxy use only, not module developers.
- `RadKitCommandBase` — abstract base implementing `IExternalCommand` + `IRadKitCommandInitializer` (explicit). `Output` and `Log` default to `Null*` singletons. `Execute` delegates to `abstract Run(ExternalCommandData)` and propagates `ErrorMessage` to Revit on failure. `[Transaction(Manual)]`/`[Regeneration(Manual)]` applied as inheritable defaults.

**Verified:** `dotnet build RadKit.Revit.sln` — **0 errors, 0 warnings** after MSB3277 suppression. AlphaModule and BetaModule compiled unchanged (AC #8 confirmed).

## Note for TASK-1.4

For the proxy's `is IRadKitCommandInitializer` cast to succeed at runtime, `RadKit.Revit.SDK` must share a single type identity across Core and module ALCs. Currently module `.csproj` files have a plain `ProjectReference` with no `Private=false`, meaning the SDK DLL is copied per-module and loaded into each collectible ALC separately. **Fix in TASK-1.4:** set `Private=false` on the SDK `ProjectReference` in each module `.csproj` and add `"RadKit.Revit.SDK"` to `DelegateToDefaultPrefixes` in `ModuleLoadContext.cs`.
<!-- SECTION:FINAL_SUMMARY:END -->
