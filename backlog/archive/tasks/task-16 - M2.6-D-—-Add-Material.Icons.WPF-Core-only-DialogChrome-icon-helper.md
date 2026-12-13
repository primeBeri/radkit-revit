---
id: TASK-16
title: M2.6-D — Add Material.Icons.WPF (Core-only) + DialogChrome icon helper
status: Done
assignee: []
created_date: '2026-06-21 09:09'
updated_date: '2026-06-21 21:03'
labels: []
milestone: m-9
dependencies: []
priority: high
ordinal: 18000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Add Material.Icons.WPF (track the Material.Icons 3.0.2 already used by IconHelper) to Directory.Packages.props + RadKit.Revit.Core.csproj as a normal PackageReference (Core-only, runtime included so it deploys with Core; no ALC-whitelist change since modules don't use it). Add a DialogChrome.Icon(MaterialIconKind, size) helper themed via Rad*Brush for reuse by the regex toggle, the pin, and the locate button. Verify the MaterialIcon control renders in Revit's WPF host (manual) — low risk (emits a simple Path).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Material.Icons.WPF referenced centrally + in Core csproj; solution builds 0 warnings
- [x] #2 DialogChrome.Icon helper returns a themed MaterialIcon usable as button content
- [x] #3 Material.Icons.WPF/Material.Icons DLLs deploy to the addins folder with Core
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Added Material.Icons.WPF 3.0.2 to Directory.Packages.props + Core csproj (normal PackageReference, Core-only, deploys with Core). Added DialogChrome.Icon(MaterialIconKind, size) returning a themed MaterialIcon. Solution builds 0 warnings; CopyLocalLockFileAssemblies + DeployRuntimeFiles copy Material.Icons*.dll to the addins folder. MaterialIcon rendering in Revit's WPF host to be confirmed in the manual smoke (low risk).
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
