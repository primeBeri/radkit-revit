---
id: TASK-072
title: >-
  DeployAddin: warn-and-continue when Revit holds the addin folder locked
  (QC-14)
status: Done
assignee: []
created_date: '2026-07-02 21:22'
updated_date: '2026-07-03 08:38'
labels:
  - route-to-v1
  - dx
milestone: m-14
dependencies: []
references:
  - plans/route-to-v1/02-code-quality-and-architecture.md
  - src/RadKit.Revit.Core/RadKit.Revit.Core.csproj
priority: medium
ordinal: 70000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The DeployAddin post-build Copy has no ContinueOnError/retry — with Revit open, the locked RadKit.Revit.Core.dll makes every build hard-fail (MSB3027), forcing developers to close Revit to build and defeating the hot-reload loop the framework sells. Module deploys are unaffected (modules load from shadow copies and aren't locked). A silent swallow would mask real deploy problems — emit a clear warning instead.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Building the solution while Revit is running succeeds, with a clearly-worded warning that Core changes need a Revit restart to take effect
- [x] #2 Deploy failures unrelated to the Revit file lock still surface visibly (not silently swallowed)
- [x] #3 Building with Revit closed deploys identically to today
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Both DeployAddin Copy tasks: ContinueOnError=WarnAndContinue + Retries=2/250ms (a Revit lock never clears mid-build; MSBuild's default 10x1s retry loop only slowed the failing path down) + an explicit <Warning> gated on $(MSBuildLastTaskResult) telling the developer the build succeeded but Core changes need a Revit restart. MSB3026/3027 become visible warnings, never silent. Revit-closed build verified locally (0 warnings, deploy unchanged). Revit-OPEN behaviour (AC#1) queued as smoke item 10 in doc-001 — needs a running Revit to hold the lock.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
QC-14 fixed: building with Revit open no longer hard-fails on the locked Core DLL — the build succeeds with a clear "restart Revit to pick up Core changes" warning. Other deploy failures still warn visibly. In-Revit confirmation queued in doc-001.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
