---
id: TASK-261
title: >-
  Module template: a release.yml that publishes the RadKitPack zips as a GitHub
  release
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T23:35:36Z'
updated_date: '2026-12-10T12:51:05Z'
labels:
  - should-v1
milestone: m-13
dependencies: []
priority: low
ordinal: 30650
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-035. The template's CI packs {id}-{version}-revit{year}.zip per year and uploads them as artefacts; publishing them as a GitHub release for the GitHub source (TASK-123/TASK-167 asset contract) was left out of TASK-035 to keep the template's release story to one place once the asset contract is settled. 05 §2.3 lists release.yml as proposed.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The template generates .github/workflows/release.yml: on a tag {id}/v{version} it builds and runs the headless tests on every year, packs only that module for each year in its range, and publishes a GitHub release titled '{id} {version}' with the zips, notes from the tag annotation, prerelease only when the version has a prerelease part
- [x] #2 The workflow fails before building on a malformed tag, an id no module.huml carries, or a version that differs from that module.huml's, naming the cause
- [x] #3 Test-ModuleTemplate runs the generated release.yml's find and pack steps: a good tag gives the expected zips on every year; an unknown id and a version mismatch each fail with their message
- [ ] #4 AGENTS.md and README describe the tag and the workflow; RC-42 publishes its test release through the template's release.yml (the publish step's first real run)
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
1. release.yml in content/radkit-family/.github/workflows: pack job (matrix years: checkout, setup-dotnet, Find the module [env TAG, YEAR; writes GITHUB_OUTPUT], locked restore, build, headless tests, Pack the module [if in range], upload) and release job (needs pack; fetch the annotated tag; download zips; gh release create --verify-tag --notes-from-tag, --prerelease iff '-' in version).
2. Test-ModuleTemplate: Get-WorkflowStep(file, step) generalising Get-PackStep; run Find (good tag, unknown id, version mismatch, malformed) and Pack per year with env vars; expect zips.
3. AGENTS.md Package and release + README; RC-42 step 1 uses the template's release.yml; templates.md line.
4. Standard verification + Test-ModuleTemplate all years; inline self-review; learning capture.
Stacked on feat/task-183-template-agents (same files); PR to master once #93 merges.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (TASK-035 finishing): m-13 beside TASK-035, should-v1, Low. The generated CI uploads the zips as artifacts; a release.yml would turn a tag into a GitHub release that RAD·kit's github-repo source reads.

Re-placed at 30650, after must-v1 TASK-183 (Must before Should within a band).

Verification: Test-ModuleTemplate 70/70 on 2025/2026/2027 (release leg: family's Export packed for 2027 only, skipped 2025/2026; standalone packed both its years; refusals for a malformed tag, an unknown id and a version mismatch). The bash publish step was run once against a stub gh: release flags, --prerelease for 1.2.0-beta.1, error with no zips. Standard verification 962 per year, 0 warnings, format clean. Self-review inline against templates.md. AC#4's real publish is RC-42 step 1 (row added to the RC task table). Learning: one templates.md line (release.yml's find/pack scripts read env vars only). Note left on TASK-167 for the template's '30 releases' line.

Found at PR #94's CI (in scope: it blocks the green CI this task needs): the module-template job failed with NuGet 'Access to the path xunit.v3.msbuildtasks.dll / Microsoft.Testing.Platform.MSBuild.dll is denied' on radkit-local-2 (PR #95's job too). Cause: MSBuild task DLLs loaded by reused nodes from an earlier run's private packages folder, in a work folder CI reused every run ($RUNNER_TEMP\module-template). Fix: Test-ModuleTemplate sets MSBUILDDISABLENODEREUSE=1 (restored after); CI passes a work folder per run and attempt. Not 'dotnet build-server shutdown': both runners run as NetworkService and it would stop the other job's nodes. Local run 70/70.

2026-12-10 (TASK-123): RC-42's public test release was uploaded with gh, not through this template's release.yml: a generated repository restores RadKit.Revit.SDK from NuGet, which is not published yet, and putting the SDK package in the public test repository was not part of what the owner approved. AC#4's first real publish therefore waits for the SDK on NuGet (TASK-148); primeBeri/radkit-update-test is ready for it.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The module template now generates .github/workflows/release.yml. Pushing an annotated tag {id}/v{version} checks it against a module.huml (id and version) before building, builds and runs the headless tests on every year as CI does, packs that module for each year in its range, and publishes a GitHub release '{id} {version}' with the zips and the tag's message as notes (a prerelease version gives a prerelease, which RAD·kit ignores). The tag uses '/' because a module id may contain '-' but never a path separator.

Test-ModuleTemplate runs the generated find and pack steps (range skip, zips) and three refusals; the publish step was checked against a stub gh and gets its first real run in RC-42. AGENTS.md and README describe the tag.

Verification: Test-ModuleTemplate 70/70 on every year; standard verification 962 per year, 0 warnings, format clean.
<!-- SECTION:FINAL_SUMMARY:END -->
