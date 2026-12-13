---
id: TASK-058
title: >-
  Support per-button (command-level) ribbon highlight badges, not just
  module-wide
status: Done
assignee: []
created_date: '2026-07-01 07:23'
updated_date: '2026-07-01 13:23'
labels:
  - ribbon
  - ui
milestone: m-2
dependencies: []
references:
  - src/RadKit.Revit.SDK/ModuleManifest.cs
  - src/RadKit.Revit.SDK/Config/ModuleHighlightMode.cs
  - src/RadKit.Revit.SDK/Config/ButtonConfig.cs
  - src/RadKit.Revit.SDK/Config/PulldownItem.cs
  - src/RadKit.Revit.Core/Ribbon/RibbonBuilder.cs
  - src/RadKit.Revit.Core/Ribbon/AdWindowsBridge.cs
  - .claude/rules/huml.md
modified_files:
  - src/RadKit.Revit.SDK/Config/ButtonConfig.cs
  - src/RadKit.Revit.SDK/Config/PulldownItem.cs
  - src/RadKit.Revit.Core/Ribbon/RibbonBuilder.cs
  - src/RadKit.Revit.Core/Ribbon/AdWindowsBridge.cs
  - src/RadKit.Revit.SDK.Tests/ModuleManifestDeserializationTests.cs
  - src/RadKit.Revit.SDK.Tests/TestData/sample-module.huml
  - .claude/rules/huml.md
  - .claude/rules/wpf.md
priority: medium
ordinal: 42000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** The ribbon "New"/"Updated" highlight badge is currently a single module-wide setting — `module.huml`'s top-level `highlight:` field (`ModuleManifest.Highlight`, `ModuleHighlightMode` enum: `None`/`New`/`UpdateAvailable`) applies the same badge to every top-level button the module owns, via `RibbonBuilder.ApplyModuleHighlight` → `AdWindowsBridge.SetPanelHighlight`. A module author with several buttons can only flag "everything in this module" as new/updated, not individual commands — e.g. adding one new command to an otherwise-mature module currently forces badging every button, or badging none.

**Current state (confirmed by code inspection):** the "Updated" badge already exists (`ModuleHighlightMode.UpdateAvailable`) — this is not about adding a new badge type, it's about granularity. The underlying mechanism, `AdWindowsBridge.ApplyHighlightToItem`, already recurses through a panel's whole `RibbonItem` tree (including stacked rows and pulldown/split dropdown children) — so per-item application is already something the bridge is structurally capable of. The gap is entirely in configuration and call-site wiring: `ButtonConfig` and `PulldownItem` (`src/RadKit.Revit.SDK/Config/`) have no per-button highlight field, and `RibbonBuilder` never invokes the bridge with anything other than one module-wide value across an entire panel.

Note: `AdWindowsBridge` reflects into unsupported `Autodesk.Windows` internals (see TASK-038, which adds a Revit-version guard to the same file) — be aware of that adjacent work when touching this file.

**Outcome:** A button (top-level, in a `stack`, or a pulldown/split-button dropdown item) can independently declare its own highlight badge, overriding the module-level default for just that button.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A top-level push/resource-link button can declare its own `highlight: new` or `highlight: update-available` in module.huml, independent of other buttons in the same module/panel
- [x] #2 A button's own highlight setting takes precedence over the module-level highlight field for that specific button; the module-level field continues to apply as today's default to buttons that don't set their own
- [x] #3 A dropdown item inside a pulldown/split-button menu can independently declare its own highlight the same way
- [x] #4 Explicit `highlight: none` on a button suppresses the badge for that button even when the module-level field is set
- [x] #5 Manual in-Revit verification is documented, since AdWindowsBridge/RibbonBuilder are Autodesk.Revit.UI-bound and not headless-testable per .claude/rules/testing.md
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Add a nullable `Highlight` (`ModuleHighlightMode?`) field to both `ButtonConfig` and `PulldownItem`
— null inherits the module-level default, explicit value (including `None`) overrides for that
button/item only. No custom converter/validation needed (enum fields deserialize natively via the
existing `HumlNamingPolicy.KebabCase`, mirroring `ModuleManifest.Highlight`, not the manually-parsed
`Availability` string). Add `RibbonBuilder.BuildProxyNameToHighlightMap` mirroring the existing
`BuildProxyNameToIconMap` traversal (top-level Push/ResourceLink, Stack children, Pulldown/SplitButton
Items), computing `button.Highlight ?? moduleDefault` for every leaf (no blank-check gate, since
explicit `None` must be distinguishable from "inherit"). Replace `AdWindowsBridge.SetPanelHighlight`/
`ApplyHighlightToItem` with `ApplyPanelHighlight`/`ApplyResolvedHighlight`, which resolve each AW item's
own value via the existing `AdWindowsIdMatchesButtonId` matcher, falling back to the module default for
composite Pulldown/SplitButton parent faces and anything else not individually tracked — preserving
old blanket behaviour for those. `RibbonBuilder.ApplyModuleHighlight` keeps its exact signature (zero
call-site changes across BuildPanel/RebuildModule/SyncModuleButtons) and fast-paths to a no-op when
nothing is highlighted anywhere for the module. Known limitation accepted (per user decision, not
solved): a module with a per-button override but a `None` module-level default can, in a shared-panel
scenario, clear a sibling module's badge for items it doesn't recognise — documented, not fixed.
<!-- SECTION:PLAN:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
**What changed:** `ButtonConfig`/`PulldownItem` gained a nullable `Highlight` (`ModuleHighlightMode?`)
field — `null` inherits the module-level `highlight:` default, an explicit value (including `none`)
overrides it for that specific button or dropdown item. `RibbonBuilder.BuildProxyNameToHighlightMap`
mirrors the existing `BuildProxyNameToIconMap` traversal to build a per-proxy-name effective-highlight
map (top-level Push/ResourceLink, Stack children, Pulldown/SplitButton dropdown Items).
`AdWindowsBridge.SetPanelHighlight`/`ApplyHighlightToItem` were replaced with
`ApplyPanelHighlight`/`ApplyResolvedHighlight`, which resolve each individual AW ribbon item's own
highlight via the existing `AdWindowsIdMatchesButtonId` id-suffix matcher, falling back to the module
default for composite Pulldown/SplitButton parent faces (not individually addressable — different AW
naming scheme, and out of the ACs' scope) and anything else not individually tracked.
`RibbonBuilder.ApplyModuleHighlight` kept its exact signature — zero call-site changes across the 3
existing call sites (`BuildPanel`, `RebuildModule`, `SyncModuleButtons`) — and fast-paths to a no-op
when nothing is highlighted anywhere for a module, preserving the old zero-reflection cost for the
common case.

**Why:** The "New"/"Updated" ribbon badge was module-wide only — a module author could only flag
"everything" or "nothing" as new/updated, not individual commands. The underlying AdWindows mechanism
already recursed per-item; the gap was purely schema + call-site wiring.

**Known limitation (explicit product decision, documented not fixed):** Revit panels can be shared
across modules. A module whose own default is `None` but which has one per-button override can no
longer take the old "skip the whole panel" fast exit, so in a shared-panel scenario it could clear a
sibling module's badge for items it doesn't recognise as its own (proxy-slot names don't embed the
owning module's GUID). Narrow edge case (two modules sharing the same tab+panel); documented in
`.claude/rules/wpf.md` rather than solved here.

**Tests:** New headless xUnit tests in `ModuleManifestDeserializationTests.cs` (5 new, pure HUML
deserialization, no Revit dependency) covering: top-level button explicit `new`, a stack child's
`update-available` (closes a pre-existing gap — no prior test exercised kebab-case mapping for a
multi-word enum member), a stack child with no `highlight` (asserts `null`), a `PulldownItem` explicit
`none`, and a split-button dropdown item's explicit `new`. Full headless suite: 181/181 passing (176
existing + 5 new), no regressions. Full solution build (`RadKit.Revit.sln`, all projects): 0 warnings,
0 errors. `RibbonBuilder`/`AdWindowsBridge` remain `Autodesk.Revit.UI`-bound and not headless-testable —
manual in-Revit verification steps documented in the plan/AC #5 but not exercised in a live Revit
session this pass: add `highlight: "none"`/`"update-available"` overrides to a couple of AlphaModule's
buttons (which already has a module-level `highlight: "new"`), rebuild, load, confirm per-button
overrides render correctly alongside the module default in the same panel, and survive hot-reload.

**Docs:** `.claude/rules/huml.md` — added `highlight` to the `ButtonConfig`/`PulldownItem` field
tables and a new "highlight overrides" subsection (override semantics table, mirroring the existing
`availability` presets style). `.claude/rules/wpf.md` — new "Per-button ribbon highlight badges
(TASK-058)" section covering the nullable-override design rationale, the map/apply mechanism, why
composite parent faces are excluded, and the shared-panel known limitation.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
