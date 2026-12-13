---
id: TASK-1.4
title: Wire IOutputChannel into proxy system and IRadKitServiceProvider
status: Done
assignee: []
created_date: '2026-06-15 21:45'
updated_date: '2026-06-17 08:03'
labels:
  - framework
  - sdk
milestone: m-0
dependencies: []
modified_files:
  - src/RadKit.Revit.SDK/IRadKitServiceProvider.cs
  - src/RadKit.Revit.Core/Services/RadKitServiceProvider.cs
  - src/RadKit.Revit.Core/Ribbon/CommandRegistry.cs
  - src/RadKit.Revit.Core/Loader/ModuleRecord.cs
  - src/RadKit.Revit.Core/Loader/ModuleLoader.cs
  - src/RadKit.Revit.Core/Commands/RadKitCommandProxy.cs
  - src/modules/BetaModule/BetaWindowCommand.cs
  - src/modules/BetaModule/BetaModule.csproj
  - src/modules/AlphaModule/AlphaModule.csproj
parent_task_id: TASK-1
priority: high
ordinal: 1400
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Connect IOutputChannel to the proxy execution path. Depends on TASK-1.1 (SDK contracts) and TASK-1.2 (OutputWindow / CoreOutputChannel).

**Current execution path:** RadKitCommandProxy → CommandRegistry → module IExternalCommand.Execute()

**Changes needed:**
1. Proxy checks if resolved command is a RadKitCommandBase subclass
2. If so, calls Initialize(outputChannel, logger) with a CoreOutputChannel scoped to (moduleId, commandName) and the module's existing per-module SerilogLogger
3. Then calls Execute() as normal

**IRadKitServiceProvider extension:**
Add `IOutputChannel GetOutputChannel(string commandName)` to the SDK interface. Core's implementation returns a CoreOutputChannel scoped with the module's ID + the given command name. SDK references only IOutputChannel (no Core types).

**Scoping:**
Each command execution gets a channel carrying (moduleId, commandName) metadata. The channel writes to the shared OutputWindow buffer; scoping is metadata on each entry, not a separate buffer.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 RadKitCommandProxy detects RadKitCommandBase subclasses and calls Initialize before Execute
- [x] #2 IOutputChannel passed to Initialize is scoped with correct module ID and command name
- [x] #3 IRadKitLogger passed to Initialize is the existing per-module logger
- [x] #4 Plain IExternalCommand (non-RadKitCommandBase) is invoked unchanged with no errors
- [x] #5 IRadKitServiceProvider SDK interface gains GetOutputChannel(string commandName)
- [x] #6 Core ServiceProvider returns CoreOutputChannel; SDK interface only references IOutputChannel
- [x] #7 Output entries appear in the Output pane attributed to the correct module and command
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## Implementation

### SDK (IRadKitServiceProvider.cs)
Added `IOutputChannel GetOutputChannel(string commandName)` to the public interface with XML docs. References only `IOutputChannel` — no Core types leak into the SDK contract (AC #5, #6).

### Core — RadKitServiceProvider.cs
Added `using RadKit.Revit.Core.Output;` and implemented `GetOutputChannel(commandName)` as `=> new CoreOutputChannel(_manifest.Id, commandName)` — returns a fresh channel scoped to `(moduleId, commandName)` on every call (AC #2, #6).

### Core — CommandRegistry.cs
Added `"RadKit.CommandRegistry.ModuleServices.v1"` AppDomain-backed dictionary keyed by `Guid → IRadKitServiceProvider`, mirroring the existing `ModuleAlcs` pattern. Added `RegisterModuleServices(Guid, IRadKitServiceProvider)`, `TryGetModuleServices(Guid, out IRadKitServiceProvider?)`, and updated `UnregisterModule` to also remove the services entry so hot-reload does not pin stale providers.

### Core — ModuleRecord.cs
Added `public IRadKitServiceProvider? Services { get; set; }` — retains the provider across the module lifecycle so `ModuleLoader` keeps a strong reference and proxy dispatch can retrieve it.

### Core — ModuleLoader.cs
Step 5 (OnLoad) now stores into `record.Services` before passing to `module.OnLoad`. Next to `RegisterModuleAlc`, added `Ribbon.CommandRegistry.RegisterModuleServices(record.Manifest.Guid, record.Services!)`. In `InitiateUnload`, added `record.Services = null` alongside the existing `record.Module = null` / `record.LoadContext = null`.

### Core — RadKitCommandProxy.cs
Added `using RadKit.Revit.SDK;`. After `Activator.CreateInstance`, added injection block:
```csharp
if (instance is IRadKitCommandInitializer initializer
    && CommandRegistry.TryGetModuleServices(entry.ModuleGuid, out var services)
    && services is not null)
{
    initializer.Initialize(
        services.GetOutputChannel(buttonName),
        services.GetLogger());
}
```
Plain `IExternalCommand` commands fail the cast and run unchanged (AC #1, #2, #3, #4).

### BetaWindowCommand.cs (verification)
Converted from `IExternalCommand` to `RadKitCommandBase`. `Run()` calls `Output.WriteHeader(...)`, `Output.WriteLine(...)`, and `Log.Info(...)` before opening the window — demonstrates end-to-end attribution in the Output and Log panes (AC #7).

### Module csproj hygiene
Added `<Private>false</Private>` on the `RadKit.Revit.SDK` `ProjectReference` in both `BetaModule.csproj` and `AlphaModule.csproj` so the SDK DLL is not copied to module output directories. Also added `<MSBuildWarningsAsMessages>MSB3277</MSBuildWarningsAsMessages>` to `AlphaModule.csproj` (BetaModule already had it) to suppress harmless Revit API version-conflict warnings.

### Build result
`dotnet build RadKit.Revit.sln` — **0 errors, 0 warnings**.
`dotnet build BetaModule.csproj` — **0 errors, 0 warnings**.
`dotnet build AlphaModule.csproj` — **0 errors, 0 warnings**.

## Manual verification (in Revit 2026)
1. Open Output window via About command (TASK-1.2 hook).
2. Click BetaModule "Show Window" button → Output pane shows header `Beta — Show Window` and line `Opening BetaModule window…` attributed to `[rad.beta] [Show Window]`; Log pane shows `BetaWindowCommand invoked` (AC #1–#3, #7).
3. Click any AlphaModule command → runs without errors; nothing written to Output pane (AC #4).
4. Hot-reload → subsequent Beta command invocations continue to attribute correctly.
<!-- SECTION:FINAL_SUMMARY:END -->
