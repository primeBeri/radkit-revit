---
id: TASK-132
title: >-
  Spike: generate per-button proxy types on disk to replace the fixed proxy-slot
  pools
status: To Do
assignee: []
created_date: '2026-12-03T18:31:00Z'
labels:
  - spike
  - post-v1
  - ribbon
  - commands
milestone: m-21
dependencies: []
references:
  - src/RadKit.Revit.Core/Commands/ProxyTypePool.cs
  - src/RadKit.Revit.Core/Commands/RadKitProxySlots.cs
  - .claude/rules/commands.md
priority: low
ordinal: 91600
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** Revit binds a ribbon button by `PushButtonData(name, assemblyPath, className)` and instantiates the class from the assembly FILE at that path, and each button needs a unique `IExternalCommand` type (`RadKitCommandProxy` identifies the button from `GetType().FullName`). Phase 3 originally emitted these types with in-memory `Reflection.Emit` (`AssemblyBuilderAccess.Run`) while pointing the button at Core.dll, so Revit could never find them; Phase 4 (commit 3f56c65) replaced that with the pre-compiled pools in `Commands/RadKitProxySlots.cs` (256 command / 64 link / 256 availability). The pools are a global ceiling, need generated code plus `ProxySlotPoolSpec`/`ProxySlotDriftTests`, and leak slots on rename (TASK-056).

Writing the proxy types into a real DLL on disk at ribbon-build time removes the memory-versus-file mismatch. Options: `PersistedAssemblyBuilder` (.NET 9+, so only a net10.0 / Revit 2027 build could use it) or `System.Reflection.Metadata` `ManagedPEBuilder`/`MetadataBuilder` (in the .NET 8 BCL, so one approach for 2025/2026/2027). Avoid Mono.Cecil: another Core dependency in the Default ALC (see docs/decisions/2026-07-04-core-dependency-isolation.md).

Known constraints to answer in the spike: a loaded proxy DLL lives in the Default context and can never be unloaded, so a hot reload that adds buttons needs a new uniquely named DLL (stable assignments for unchanged buttons must still hold); the generated DLL is unsigned while RAD·kit signs its own assemblies; whether Revit accepts a DLL that first appears mid-session through a button path. If the spike succeeds, TASK-056 (raise ceiling / reclaim slots) is superseded. Context: discussion of 2026-12-03 (.NET 10 Revit review).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A prototype generates a proxy DLL (one sealed `RadKitCommandProxy` subclass per button, with `[Transaction]`/`[Regeneration]`) and a button bound to it dispatches correctly in Revit 2026.5 (.NET 10)
- [ ] #2 Revit add-in signature/trust behaviour for an unsigned generated DLL reached only via a button path is observed and recorded
- [ ] #3 A hot reload that adds a button works without restarting Revit, and unchanged buttons keep their binding
- [ ] #4 Generator choice recorded (`ManagedPEBuilder` on net8 vs `PersistedAssemblyBuilder` on net10) with the reason
- [ ] #5 Decision recorded: replace the slot pools (and close or supersede TASK-056), or keep them, with the evidence
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for both Revit years (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
