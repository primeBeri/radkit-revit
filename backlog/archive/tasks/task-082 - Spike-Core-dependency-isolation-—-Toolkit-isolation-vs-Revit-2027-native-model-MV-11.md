---
id: TASK-082
title: >-
  Spike: Core dependency isolation — Toolkit isolation vs Revit 2027 native
  model (MV-11)
status: Done
assignee: []
created_date: '2026-07-02 21:23'
updated_date: '2026-07-04 20:05'
labels:
  - route-to-v1
  - spike
milestone: m-17
dependencies: []
references:
  - plans/route-to-v1/03-multi-version-and-deployment.md
priority: low
ordinal: 80000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Core's NuGet dependencies (Serilog + sinks, Huml.Net, Material.Icons.WPF, Nice3point.*) deploy beside RadKit.Revit.Core.dll and load into Revit's DEFAULT context — any co-installed add-in shipping a different version of the same library wins/loses the first-load race process-wide (classic Revit DLL-hell). RadKit isolates its modules' deps meticulously but not its own. Nice3point's Toolkit offers add-in isolation RadKit doesn't use; Revit 2027 introduces a native isolation model (PublicAssemblies/ClientIdDependency/ContextNameDependency). Time-boxed spike: assess options, mind the WPF-UI Default-ALC sharing that modules rely on (DelegateToDefaultPrefixes), and recommend — possibly "wait for 2027 native isolation". Decision record only; implementation is a follow-up if warranted.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A written decision record compares: status quo, Toolkit isolation, hand-rolled Core ALC, and waiting for Revit 2027's native model
- [x] #2 The WPF-UI/theme-dictionary Default-ALC sharing constraint is explicitly analysed
- [x] #3 A recommendation with trade-offs is recorded in .claude/rules/ or docs, and follow-up tasks are filed if implementation is warranted
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Decision record: docs/decisions/2026-07-04-core-dependency-isolation.md (+ pointer rule in .claude/rules/loader.md). Recommendation: status quo for V1; adopt Revit 2027's native isolation under PV-12 → filed TASK-109. Key spike finding beyond the register's framing: Toolkit isolation is no longer an option at all — removed in 2026.0.0 AND (assembly-verified in the NuGet cache) absent from the pinned 2025.2.0, which also retires the risk that the R25 build gets silently isolated on Revit 2025. The WPF-UI/SDK Default-ALC type-identity constraint (AC#2) is analysed in the record: it makes any Core-side isolation structurally incompatible without redesigning DelegateToDefaultPrefixes to target Core's context (the rejected option 3). No implementation follow-up warranted; interim policy = keep Core's dependency surface minimal.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Time-boxed spike, decision-record-only as scoped. Compared four options (status quo / Toolkit isolation / hand-rolled Core ALC / Revit 2027 native model) in docs/decisions/2026-07-04-core-dependency-isolation.md. Decided: keep Core's dependencies un-isolated for V1 and adopt Revit 2027's native platform-side isolation at the PV-12 decision point (TASK-109 filed, ~Q4 2026). Toolkit isolation verified dead in both pinned lines (2026.1.0, 2025.2.0) by direct assembly inspection — which also proves the R25 build is not silently isolated. The Default-ALC type-identity contract for SDK/Wpf.Ui is the hard constraint ruling out hand-rolled isolation.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
