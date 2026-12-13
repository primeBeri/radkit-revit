---
updated_date: '2026-12-08T19:08:23Z'
id: decision-022
title: >-
  TASK-109: 1.0 runs in Revit's default add-in context on every year; 2027's
  native isolation is post-1.0
date: '2026-12-08T17:21:27Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
TASK-109 AC#1-2 (V1-42). Revit 2027 adds opt-in native add-in isolation through the .addin's ManifestSettings (UseRevitContext defaults to true). Measured on 2027.3, 2026.5 and 2025.5, all on .NET 10.0.15.

In default mode, RAD·kit runs on 2027 exactly as it does on 2025 and 2026: the in-Revit suite passed 13/13, including both ALC-collection tests.

Isolated mode puts only the Bootstrap into a RADKIT context, and Assembly.LoadFrom sends Core back to Default. Truly isolating Core breaks two things: module SDK identity, and WPF-UI pack-URI loading. Variant D fixes both with no change to modules or to the wpf.md window pattern. Variant D is: the module context delegates the contract names to its host context, and one Default.Resolving handler serves only those names.

Record: docs/decisions/2026-12-08-revit-2027-isolation-and-tfm.md.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
- 1.0's .addin carries no ManifestSettings on any year. Core, the SDK and Wpf.Ui stay in the Default ALC (the 2026-07-04 constraint).
- Core isolation through 2027's native model is TASK-218, after 1.0 (variant D). It can ship through a Core self-update, because the staged payload includes RadKit.addin.
- The Bootstrap becomes isolation-ready in 1.0 (TASK-165).
  - It loads Core into its own load context instead of using Assembly.LoadFrom; that context is Default today.
  - It gets a sibling resolver scoped to its install folder, because LoadFrom's probing goes away.
  - Self-update never replaces the Bootstrap, which is why this can't wait.
- decision-014 (TASK-181) holds on 2027, with two precisions. (Update 2026-12-08: decision-024 supersedes decision-014; the loader no longer reads what Default has loaded, so both precisions below are history.)
  - 'Already loaded' means AssemblyLoadContext.Default.Assemblies, never AppDomain.GetAssemblies(): on 2027 the latter also lists copies held only in Autodesk's add-in contexts.
  - A Default copy, whether from the TPA list or already loaded, is served only if its version is at least the module's reference; otherwise the module's private copy is used.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- decision-019's tripwire is not triggered: the best case, with no Core or loader rework and no broken 1.x surface (the module-window Wpf.Ui pattern was measured unchanged while isolated).
- TASK-154 AC#1 is met by this decision, and TASK-154 shrinks to the delegation re-check and the 2027 tier and smokes.
- On the freeze-gate list: the Bootstrap's load-context change and resolver (TASK-165), on condition that TASK-117's owned-file apply keeps RadKit.addin updatable.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- Adopt native isolation for 2027 in 1.0 (variant D). Rejected for 1.0: one year only; unload, the in-Revit harness and PublicAssemblies are unmeasured while isolated; and it is on the critical path before the freeze.
- Keep Assembly.LoadFrom in the Bootstrap. Rejected: isolation could then never ship without a bundle reinstall.
- Variant C (a contextual-reflection scope at each WPF call site). Rejected in favour of D's single Resolving handler, which also covers module code.
<!-- SECTION:ALTERNATIVES:END -->

