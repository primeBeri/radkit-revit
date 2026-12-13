---
id: TASK-189
title: Load-time soft-fail for a non-SemVer `version`
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:35Z'
updated_date: '2026-12-13T02:09:55Z'
labels:
  - should-v1
milestone: m-13
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: enhancement
ordinal: 33900
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
A module whose `version` is not SemVer loads, but the updater skips it silently (`UpdateChecker.cs:54-58`), so the author never learns why updates do not arrive (V1-25, V1-08). The build-time checks return to DRAFT-1 (06 appendix A8).

- **Tier (after decisions):** should-v1 · V1-25, V1-08 · Size S · Phase P2 · Owner legs: none
- **Depends on:** none
- **Decisions applied:** none
- **Source:** 06 §3 N-43 (03 CQ-25; 05 G-17)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 At load, a non-SemVer `version` soft-fails with a warning naming the module, instead of being skipped silently by the updater (`UpdateChecker.cs:54-58`) (headless)
- [x] #2 `versioning.md:80-81` and `ModuleManifest.cs:46-48` are corrected
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A module whose version: is not a semantic version still loads, and now says so: at load, one warning naming the module ('Module {id}: version "v1.2" is not a semantic version and cannot be compared: the module loads, but update checks skip it. Use a semantic version such as 1.2.0.'; a missing version gets its own wording). It is read as the update check reads it (SemVersion.TryParse), so it warns exactly when the update check would skip the module; short forms such as 1.2, and 2024-06 (major plus prerelease), pass. ModuleVersionCheck is an internal Core helper, not a new public ModuleManifest method, to keep the SDK's frozen surface unchanged. The warning goes to the log only, not to a Module Management note: notes are carried across Reload Modules (TASK-214), so one would outlive the fix. It is logged with the :l format so the Log tab shows the text without escaped quotes. Docs: the Version doc comment (was 'n/a (cosmetic string)') and versioning.md › Module manifests; huml-schema.md names version in the soft-fail tier. Headless 1889 (the loader test seen failing without the hook first), format clean, CI's matrix.
<!-- SECTION:FINAL_SUMMARY:END -->
