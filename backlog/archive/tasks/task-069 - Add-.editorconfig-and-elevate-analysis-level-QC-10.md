---
id: TASK-069
title: Add .editorconfig and elevate analysis level (QC-10)
status: Done
assignee: []
created_date: '2026-07-02 21:21'
updated_date: '2026-07-03 08:42'
labels:
  - route-to-v1
  - dx
milestone: m-14
dependencies: []
references:
  - plans/route-to-v1/02-code-quality-and-architecture.md
priority: medium
ordinal: 67000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The codebase is already highly consistent (file-scoped namespaces in all files, target-typed new, disciplined records/POCOs) but nothing enforces it — no .editorconfig, no AnalysisLevel/EnforceCodeStyleInBuild, no analyzer packages; TreatWarningsAsErrors only gates compiler warnings. Codify the existing conventions before contributors arrive. Introduce with a curated ruleset — a raw EnforceCodeStyleInBuild under TreatWarningsAsErrors=true will surface an error burst.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A root .editorconfig codifies the existing conventions (file-scoped namespaces, new() preference, naming)
- [x] #2 AnalysisLevel is set in Directory.Build.props and the whole solution builds with zero warnings under TreatWarningsAsErrors
- [x] #3 dotnet format --verify-no-changes passes on a clean checkout (documented as the pre-PR check)
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Curated as the review demanded: only uniformly-true rules are warnings (file-scoped namespaces, usings outside namespace); preferences are suggestions so TreatWarningsAsErrors never bursts; EnforceCodeStyleInBuild deliberately OFF (documented in Directory.Build.props comment — note XML comments cannot contain "--", which bit the first attempt). AnalysisLevel=latest at default mode produced zero new warnings. One-time dotnet format normalisation touched ~75 files (System-first using order + removal of assignment-alignment padding); the generated RadKitProxySlots.cs is marked generated_code=true and was reverted to stay byte-identical to the generator's output (the TASK-075 drift test pins it). dotnet format --verify-no-changes passes and is documented as the pre-PR check in .editorconfig header + Directory.Build.props. Suite 256 green after the sweep.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
QC-10 closed: conventions are codified and enforced at the right strength — .editorconfig (warnings only for uniformly-true rules), AnalysisLevel=latest (zero new warnings), one mechanical format normalisation, and a passing dotnet format --verify-no-changes documented as the pre-PR check.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
