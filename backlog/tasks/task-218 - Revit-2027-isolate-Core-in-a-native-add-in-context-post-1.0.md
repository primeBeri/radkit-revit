---
id: TASK-218
title: 'Revit 2027: isolate Core in a native add-in context (post-1.0)'
status: To Do
assignee: []
created_date: '2026-12-08T17:22:09Z'
updated_date: '2026-12-10T03:03:16Z'
labels:
  - revit-2027
  - post-v1
milestone: m-21
dependencies: []
type: spike
ordinal: 92200
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-109's spike (decision-022, docs/decisions/2026-12-08-revit-2027-isolation-and-tfm.md).

1.0 runs in Revit's default add-in context on every year. On 2027 only, Core and its dependencies could move into a native add-in context (ManifestSettings UseRevitContext=False, ContextName=RadKit). Variant D in the record works, measured on 2027.3. It has three parts:
- the Bootstrap loads Core into its own context (TASK-165 makes this 1.0 behaviour);
- ModuleLoadContext sends the contract names (SDK, Nice3point.Revit, Wpf.Ui) to its host context when that context isn't Default;
- one AssemblyLoadContext.Default.Resolving handler in Core serves only those names from the host context.

With variant D:
- modules are Active with one IRadKitModule, and dispatch works;
- every Wpf.Ui pack-URI path works unchanged: the wpf.md module-window pattern, ApplyWpfUiControls and the theme swap;
- Material.Icons, the Serilog sinks and Huml.Net resolve into the add-in context.

Not yet measured while isolated:
- module unload;
- the in-Revit tier: its copy of Core binds by name to the production Core, so while isolated it would bind to an inert second copy. Fix the harness first, or AC#1 passes or fails for harness reasons;
- tools that bind to RAD·kit's types (rvt-mcp probing), and whether PublicAssemblies is needed for them;
- whether the Resolving handler serving Wpf.Ui affects another add-in that asks Default for a Wpf.Ui it doesn't ship.

Delivery: a Core self-update can ship it. The staged payload includes RadKit.addin, and the apply overwrites all but the Bootstrap. That holds only if TASK-117's owned-file apply keeps RadKit.addin updatable.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 In the isolated mode on 2027, the in-Revit suite passes, including the ALC-collection tests, after the harness binds to the isolated Core
- [ ] #2 A module's code-only window that merges the Wpf.Ui pack URI (the wpf.md pattern) opens themed while isolated, with no change to the module
- [ ] #3 The Default.Resolving handler serves only RAD·kit's contract names, and a second add-in in Default that asks for Wpf.Ui is unaffected
- [ ] #4 The .addin generator emits ManifestSettings for 2027 only, behind a recorded decision on the default, and a Core self-update switches it on at the next start
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
From TASK-125's review (2026-12-10): under native add-in isolation Core and RadKit.Revit.SDK live in the RAD·kit context, while ModuleLoadContext delegates the SDK (a contract name) to the Default context. Modules would then fail to bind the SDK, and ModuleCompatibilityGate.LoadedSdkVersion would describe a copy modules never see. Delegate contract names to Core's own context (AssemblyLoadContext.GetLoadContext(typeof(ModuleManifest).Assembly)) when this lands.
<!-- SECTION:NOTES:END -->
