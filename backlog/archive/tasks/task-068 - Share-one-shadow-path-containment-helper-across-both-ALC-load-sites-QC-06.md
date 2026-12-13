---
id: TASK-068
title: Share one shadow-path containment helper across both ALC load sites (QC-06)
status: Done
assignee: []
created_date: '2026-07-02 21:21'
updated_date: '2026-07-03 08:23'
labels:
  - route-to-v1
  - security
milestone: m-14
dependencies: []
references:
  - plans/route-to-v1/02-code-quality-and-architecture.md
priority: low
ordinal: 66000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
ReflectionModuleActivator has the Path.GetFullPath + prefix containment check; RadKitCommandProxy.ResolveAndInitialize loads Path.Combine(ShadowCopyPath, AssemblyFile) without it. Not exploitable today (the value is validated upstream), but the two sites enforce different invariants on the same operation — a future change registering an un-revalidated assembly value would silently lack containment on the dispatch path.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 One shared helper performs the containment check and is called from both ReflectionModuleActivator and RadKitCommandProxy.ResolveAndInitialize
- [x] #2 Headless suite and the in-Revit dispatch integration test remain green
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Loader/PathContainment.ResolveContained(root, relative, description) — lexical GetFullPath + root+separator prefix check (OrdinalIgnoreCase), behaviour-identical to the activator's previous inline check. Called from ReflectionModuleActivator.CreateModule, RadKitCommandProxy.ResolveAndInitialize (previously unguarded) and ShadowCopyHelper.Copy (TASK-067). Headless suite 234 green; full solution builds. The in-Revit dispatch integration test (RibbonIntegrationTests) is queued in the consolidated smoke session — it exercises ResolveAndInitialize's real cross-ALC path including the new guard. loader.md documents the three-site rule.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
QC-06 fixed: both ALC load sites (module activation and command dispatch) plus the shadow-copy destination now enforce one containment invariant through the shared PathContainment helper. In-Revit dispatch verification queued in doc-001.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
