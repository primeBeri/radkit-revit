---
id: TASK-256
title: >-
  SemVersion: equal versions must hash alike, or leading zeros must be refused
  (decide before 1.0)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T22:25:24Z'
updated_date: '2026-12-10T01:36:08Z'
labels:
  - should-v1
milestone: m-4
dependencies: []
priority: low
type: bug
ordinal: 30815
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-164 (Pass 2, item 7; pre-existing). Equals delegates to CompareTo, so '1.0.0-rc.01' equals '1.0.0-rc.1'. But GetHashCode (src/Shared/SemVersion.cs) hashes the raw Prerelease, so the two hash differently. This was already so with the old long.Parse compare. Nothing puts a SemVersion in a hash set today. There are two fixes:
- (a) Hash the normalised identifiers.
- (b) Have TryParse refuse leading zeros in numeric identifiers (SemVer 2.0 §9). This changes accepted input in the Bootstrap's linked copy, which is frozen in 1.x, and the compatibility.md Version order row. Decide before 1.0.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Versions that compare equal hash alike: numeric prerelease identifiers with leading zeros (1.0.0-rc.01 and 1.0.0-rc.1), short forms (1.2 and 1.2.0) and differing build metadata (headless test seen failing first)
- [x] #2 TryParse accepts exactly what it accepted before (no change to the Bootstrap's frozen input or compatibility.md's Version order row)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Decision: option (a), hash the normalised identifiers. Option (b) would change accepted input in a 1.x-frozen surface and could make the updater skip a module whose version has a leading-zero identifier, for no user benefit; (a) fixes the Equals/GetHashCode contract with no behaviour change. 1. SemVersionTests: equal pairs hash alike (red). 2. GetHashCode combines Major/Minor/Patch with each prerelease identifier, numeric ones with leading zeros trimmed (as CompareNumeric does). 3. Standard verification; inline review.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Decision (minor call): option (a). (b) would change accepted input in the Bootstrap's 1.x-frozen copy and compatibility.md's Version order row, and could make the updater skip a module whose version has a leading-zero identifier, with no user benefit. Verification: SemVersionTests red (3 hash rows) then green; standard verification 966 per year, 0 warnings, format clean (the Bootstrap's net8 build included). Inline self-review: GetHashCode hashes exactly what CompareTo compares (core numbers, identifiers with numeric ones trimmed of leading zeros; build metadata is already stripped at parse). Test-count floor 966. Learning: nothing to record (the doc comment states the invariant).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
SemVersion.GetHashCode now hashes what CompareTo compares: numeric prerelease identifiers by value, without leading zeros. 1.0.0-rc.01 and 1.0.0-rc.1 were equal but hashed differently. Option (a) was chosen over refusing leading zeros at parse time: parsing is unchanged, so the Bootstrap's frozen input and compatibility.md's Version order row stay as they are. Tests: three equality-and-hash rows (seen failing first) and a parse row keeping 'rc.01' as written. Standard verification 966 per year, 0 warnings, format clean; test-count floor 966.
<!-- SECTION:FINAL_SUMMARY:END -->
