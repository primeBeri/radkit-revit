---
id: TASK-2.1
title: HUML-declared command availability (IExternalCommandAvailability)
status: Done
assignee: []
created_date: '2026-06-15 21:46'
updated_date: '2026-06-19 07:37'
labels:
  - framework
  - sdk
milestone: m-1
dependencies: []
modified_files:
  - src/RadKit.Revit.SDK/Config/ButtonConfig.cs
  - src/RadKit.Revit.SDK/Config/PulldownItem.cs
  - src/RadKit.Revit.Core/Commands/AvailabilityPreset.cs
  - src/RadKit.Revit.Core/Commands/CommandAvailabilityProxy.cs
  - src/RadKit.Revit.Core/Commands/RadKitProxySlots.cs
  - src/RadKit.Revit.Core/Commands/ProxyTypePool.cs
  - src/RadKit.Revit.Core/Ribbon/CommandRegistry.cs
  - src/RadKit.Revit.Core/Ribbon/RibbonBuilder.cs
  - src/RadKit.Revit.SDK.Tests/TestData/sample-module.huml
  - src/RadKit.Revit.SDK.Tests/ModuleManifestDeserializationTests.cs
  - .claude/rules/huml.md
parent_task_id: TASK-2
priority: high
ordinal: 2100
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Allow module authors to declare when a ribbon button should be enabled, directly in module.huml, without writing any C# availability class.

**Revit model:** Each ribbon button can have an associated IExternalCommandAvailability type. Revit calls IsCommandAvailable(UIApplication, CategorySet) whenever it needs to update button state.

**RADkit model:** Module authors declare an availability preset on a button in module.huml. The ribbon builder registers a generated/pooled availability proxy that evaluates the preset at runtime. No custom C# class required for common cases.

**Availability presets to support (initial set):**
- `always` (default, current behaviour)
- `document-open` — enabled when any document is open
- `active-view` — enabled when there is an active view
- `selection` — enabled when one or more elements are selected
- `no-document` — enabled only when no document is open (rare, for app-level tools)

**HUML schema addition** (on ButtonConfig):
```
availability: "document-open"   # optional; defaults to "always"
```

**SDK addition:**
Add `string? Availability` property to `ButtonConfig` in RadKit.Revit.SDK.

**Core additions:**
- `AvailabilityPreset` enum mapping the string values
- `CommandAvailabilityProxy` (pre-compiled, like the existing command proxy pool) that reads the preset and evaluates it
- RibbonBuilder registers the availability type on PushButtonData during construction
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 ButtonConfig in SDK gains optional Availability property (string, nullable)
- [x] #2 HUML schema supports availability field on push buttons and pulldown items
- [x] #3 RibbonBuilder registers an availability proxy for buttons that declare availability
- [x] #4 document-open preset: button disabled when no document is open
- [x] #5 active-view preset: button disabled when no active graphical view
- [x] #6 selection preset: button disabled when element selection is empty
- [x] #7 no-document preset: button disabled when a document is open
- [x] #8 always preset (or null): always enabled — existing behaviour unchanged
- [x] #9 Existing buttons without an availability field continue to behave as always-enabled
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## TASK-2.1 — HUML-declared command availability

### What was built

Module authors can now declare button availability directly in `module.huml`:

```huml
- ::
  type: "push"
  name: "SyncRooms"
  command: "…SyncRoomsCommand"
  availability: "document-open"   # NEW — optional; defaults to "always"
```

No C# `IExternalCommandAvailability` class required for the five common presets.

### Architecture

Added a third pre-compiled proxy pool track (alongside the existing command and resource-link tracks):

- **`AvailabilityPreset`** enum + `AvailabilityPresetParser.TryParse` — maps `"document-open"` etc. to enum values; returns `false` for unknown strings (caller logs a warning and defaults to always-enabled)
- **`CommandAvailabilityProxy`** base class — implements raw `IExternalCommandAvailability`; reads preset from `CommandRegistry` via `this.GetType().FullName`; evaluates against `app.ActiveUIDocument` in a try/catch that returns `true` on any error
- **256 `RadKitAvail_0000…0255` slot classes** — pre-compiled into Core.dll (appended to `RadKitProxySlots.cs`), same pattern as command slots
- **`ProxyTypePool.AssignAvailabilitySlot`** — stable slot assignment, keyed by `(moduleGuid|panelName|buttonName)`
- **`CommandRegistry.RegisterAvailability / TryGetAvailability`** — AppDomain-backed dictionary; slot names carry no GUID so entries persist across hot-reload (same as URL entries; overwritten on rebuild)
- **`RibbonBuilder.ResolveAvailability`** — parses preset, assigns slot, registers in registry, returns `slot.FullName` (or `null` for Always); called at `BuildButton`, `BuildPulldownItem`, and `RegisterButton` (hot-reload path)

### Presets

| HUML value | Behaviour |
|---|---|
| `"always"` / omitted | Always enabled — no `AvailabilityClassName` set |
| `"document-open"` | `uidoc?.Document is not null` |
| `"active-view"` | `uidoc?.ActiveGraphicalView is not null` |
| `"selection"` | `uidoc.Selection.GetElementIds().Count > 0` |
| `"no-document"` | `uidoc?.Document is null` |

Unknown values → log warning + fall back to always-enabled.

### Verification

- Build: `0 errors, 0 warnings`
- 8/8 manifest deserialisation tests pass, including new assertion `button.Availability == "document-open"`
- Pre-existing 6 test failures (require Revit DLLs outside Revit) unchanged
<!-- SECTION:FINAL_SUMMARY:END -->
