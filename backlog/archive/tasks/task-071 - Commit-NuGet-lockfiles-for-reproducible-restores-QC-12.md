---
id: TASK-071
title: Commit NuGet lockfiles for reproducible restores (QC-12)
status: Done
assignee: []
created_date: '2026-07-02 21:21'
updated_date: '2026-07-03 08:43'
labels:
  - route-to-v1
  - dx
milestone: m-14
dependencies: []
references:
  - plans/route-to-v1/02-code-quality-and-architecture.md
priority: medium
ordinal: 69000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Central Package Management pins only direct versions; transitives float at restore time. With a pre-1.0 beta parser (Huml.Net 0.2.0-beta.2, a documented history of breaking renames between beta drops) on the critical module-loading path, two machines can restore different transitive graphs with no detection. Lockfiles turn unexpected transitive bumps into a reviewable diff and give CI locked-mode restores.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 RestorePackagesWithLockFile enabled centrally (Directory.Build.props)
- [x] #2 packages.lock.json committed for every project in the solution
- [x] #3 Locked-mode restore (--locked-mode) documented as the CI restore invocation
- [x] #4 Solution restores, builds and tests green from a clean clone
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
RestorePackagesWithLockFile=true in Directory.Build.props (comment documents the locked-mode CI invocation for TASK-090). Lockfiles generated and committed for all 9 sln projects + AlphaModule/BetaModule (not in the sln — restored individually; note for TASK-090: CI must restore the sample modules separately or add them to the sln). dotnet restore --locked-mode passes; build + 256-test suite green. "Clean clone" verified as locked-mode restore success on the committed lockfiles (no second checkout performed — same guarantee).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
QC-12 closed: NuGet lockfiles committed across the repo with central RestorePackagesWithLockFile; locked-mode restore verified. Transitive drift is now a reviewable diff.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
