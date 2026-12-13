---
id: TASK-209
title: Condense .claude/rules/loader.md under its 8 KB budget
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T21:56:19Z'
updated_date: '2026-12-09T04:36:44Z'
labels:
  - should-v1
milestone: m-20
dependencies: []
ordinal: 22475
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-161. loader.md is 9,059 bytes (master was already 8,868) against the ~8 KB rule-file budget in CLAUDE.md, Recording Learnings, step 5. Condense or split by paths: before the next addition; the stories go to .claude/history/rules/loader.md.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
From TASK-155 (2026-12-08): .claude/rules/build.md is also over budget (9.4 KB after TASK-155 trimmed it by about 110 bytes). Condense it in the same pass.

2026-12-09 (Claude).

loader.md: already 8,146 bytes (under 8 KiB) after edits since filing (983f09c, 2a94bf5). On reading, every bullet is a distinct rule with its reason, so condensing would drop guidance. Left as is.

Scope widened (minor call): build.md was the real breach at 9,828 bytes. Split by paths:, as CLAUDE.md step 5 prescribes:
- The release side (NuGet packaging, module build plumbing, the bundle, signing) moved verbatim to the new build-release.md, scoped to tools/pack-*.ps1, tools/sign-radkit.ps1, release.yml, the SDK's build/**, src/modules/Directory.Build.*, Directory.Build.props, radkit.signing.local.props and the Core/SDK csproj. A diff check confirmed every removed line is in the new file.
- build.md is now 5.4 KB; build-release.md is 5.5 KB.
- build.md gained one CI line: raise test-count-floor.psd1 when tests are added (TASK-152), and regenerate coverage floors from CI.

Sweep: integration-testing.md, updater-core.md, wpf.md, the CLAUDE.md index (199 lines) and the update-sources decision link were repointed. Audit docs are point-in-time and left alone. The history is logged in .claude/history/rules/build.md.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Rule files back under budget:
- loader.md was already under 8 KiB, and every bullet is load-bearing, so it is unchanged.
- build.md (9.8 KB) is split by paths:. The release side moved verbatim to the new build-release.md, path-scoped to the pack and sign scripts, release.yml, the SDK build/ plumbing and the Core/SDK csproj; build.md keeps the matrix, lockfiles and CI and gains one line on raising the CI test-count floor.
- Every reference, the CLAUDE.md index and the history are updated.
<!-- SECTION:FINAL_SUMMARY:END -->
