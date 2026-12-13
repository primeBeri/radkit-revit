---
id: TASK-077
title: >-
  Introduce ButtonBuildContext to end 6–10-parameter threading in RibbonBuilder
  (QC-08)
status: Done
assignee: []
created_date: '2026-07-02 21:22'
updated_date: '2026-07-04 10:23'
labels:
  - route-to-v1
  - refactor
milestone: m-15
dependencies: []
references:
  - plans/route-to-v1/02-code-quality-and-architecture.md
priority: medium
ordinal: 75000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
RibbonBuilder threads the same 5–6 contextual values (moduleGuid, isDark, moduleIconDir, assemblyPath, ribbonState, panelName) through nearly every helper: BuildExhaustedPlaceholder takes 10 params, FinishButton 9, BuildStack 9, BuildPulldownItem 9. TASK-057 added three parameters solely to reach a leaf (per its own doc comment) — a textbook missing abstraction. A readonly record struct context derived once per module/panel makes future changes (and the QC-07 extraction) mechanical.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A ButtonBuildContext (readonly record struct) carries the shared per-build values; helper signatures drop to the context + call-specific args
- [x] #2 Pure mechanical refactor — no behaviour change; headless suite green and the in-Revit ribbon integration tests pass
- [x] #3 Adding a hypothetical new per-build value requires touching only the context and its construction site
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. Add `internal readonly record struct ButtonBuildContext` (`Ribbon/ButtonBuildContext.cs`) carrying the per-build values threaded through every helper: `PanelName`, `ModuleGuid`, `AssemblyPath`, `IsDark`, `ModuleIconDir`, `RibbonState`. Static factory `For(ModuleRecordState record, string panelName, string assemblyPath)` derives ModuleGuid/IsDark/ModuleIconDir/RibbonState exactly as `BuildButton` does today (one derivation per panel instead of per button — same values, theme cannot change mid-build on the UI thread).
2. Rewrite signatures: `BuildButton(panel, button, in ctx)`, `CreateButtonData(button, in ctx, small)`, `BuildExhaustedPlaceholder(poolName, buttonName, text, icon, in ctx, small)` (10→6 params), `FinishButton(item, button, in ctx)` (9→3), `BuildStack(panel, button, in ctx)` (9→3), `BuildPulldownItem(pulldown, item, in ctx)` (9→3). Drop the dead `record` param from FinishButton/BuildPulldownItem (was only threaded, never used). `ResolveAvailability` keeps its narrow signature (also called from RegisterButton, which has no context — revisit in TASK-088).
3. Construction sites: `BuildPanel` (once per panel) and `SyncModuleButtons` Step 7 (per restored/new button key).
4. Pure mechanical refactor — no behaviour change. Build + 258-test suite green; in-Revit ribbon integration tests deferred to the consolidated RV1-B smoke session (logged in doc-002).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
`ButtonBuildContext` (readonly record struct, `Ribbon/ButtonBuildContext.cs`): PanelName, ModuleGuid, AssemblyPath, IsDark, ModuleIconDir, RibbonState; factory `For(record, panelName, assemblyPath)` performs the exact derivations `BuildButton` previously did per button (now once per panel — theme cannot change mid-build on the UI thread, so equivalent). Signatures: BuildButton 5→3, CreateButtonData 7→3, BuildExhaustedPlaceholder 10→6, FinishButton 9→3, BuildStack 9→3, BuildPulldownItem 9→3 params. Dead `record`/`assemblyPath` params dropped from FinishButton/BuildPulldownItem (threaded, never used). `ResolveAvailability` deliberately kept its narrow signature — also called from RegisterButton which has no context (TASK-088 folds that walk onto the shared walker). AC#2's in-Revit leg (ribbon integration tests + manual ribbon smoke) is batched into the consolidated RV1-B session — doc-002. Headless: 258 green; format verify clean.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
ButtonBuildContext (readonly record struct) replaces 5–6 loose params through all six builder helpers (peak 10→6, three 9→3); derived once per panel via For (kept under a catch — review fix); SyncModuleButtons constructs from its own locals. In-Revit leg verified 2026-07-04: integration suite green + full manual ribbon smoke passed (doc-002 items 1–3).
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
