---
id: TASK-033
title: 'Add output-history-size to CoreConfig (default 20, hard cap 1000)'
status: Done
assignee: []
created_date: '2026-06-21 21:07'
updated_date: '2026-06-27 11:22'
labels: []
milestone: m-12
dependencies:
  - TASK-029
modified_files:
  - src/RadKit.Revit.Core/Config/CoreConfig.cs
  - src/RadKit.Revit.Core/Config/ConfigLoader.cs
  - src/RadKit.Revit.Core/Output/OutputState.cs
  - src/RadKit.Revit.Core/App.cs
  - src/RadKit.Revit.SDK.Tests/CoreConfigTests.cs
  - .claude/rules/wpf.md
priority: medium
ordinal: 35000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** Consumers with chatty commands may want more than 20 commands of history; memory/abuse is bounded by a hard ceiling.

**Outcome:** An `output-history-size` field in `config.huml` wired through `CoreConfig` and consumed by `OutputHistory`, clamped to [1, 1000].

**Handoff context:** Mirrors the existing Log-pane 500-row cap precedent. Depends on the OutputHistory model honouring the value.

**Estimate:** ~0.5 ideal-dev-day.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 config.huml supports output-history-size and CoreConfig exposes it with a default of 20
- [x] #2 OutputHistory honours the configured size and clamps it to [1, 1000]
- [x] #3 The auto-generated default config documents the field
- [x] #4 A unit test covers default, custom and over-ceiling-clamp cases
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Exposed the Output history ring size as a core-config field.

**Field:** `CoreConfig.OutputHistorySize` (HUML `output-history-size`, default 20) via the existing kebab-case policy — copies the `LogBufferSize` pattern; no clamp on the POCO (single source of truth is `OutputHistory`, which clamps to [1,1000]). `ConfigLoader.WriteDefaults` now emits a documented `output-history-size: 20` line (AC#3).

**Wiring:** `OutputState.History` is now created lazily (`_history ??= new(_historySize)`) with a `ConfigureHistorySize(int)` hook, because the eager field initializer baked in `DefaultSize` before config could apply (the Serilog sink touches the `OutputState` singleton during startup). `App.OnStartup` calls `OutputState.Instance.ConfigureHistorySize(_config.OutputHistorySize)` right after `ConfigLoader.Load`, before any output. Lazy `??=` needs no lock — `History` is only created/accessed on the UI thread.

**Tests (AC#4):** 137 headless pass. `CoreConfigTests` extended (all-fields + auto-gen doc assertion) plus 3 new: default→20 when key absent, custom→50, over-ceiling 5000→clamped 1000 (clamp via `OutputHistory`; range itself already covered by `OutputHistoryTests.Capacity_IsClampedToRange`).

Rules captured in `.claude/rules/wpf.md` (config-driven size + why History is lazy). `huml.md` unchanged (documents the manifest schema, not config.huml keys; reuses the existing scalar-int pattern). No deferred scope.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
