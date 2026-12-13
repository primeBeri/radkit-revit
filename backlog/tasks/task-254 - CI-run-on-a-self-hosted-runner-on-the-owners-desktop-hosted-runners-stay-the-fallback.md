---
id: TASK-254
title: >-
  CI: run on a self-hosted runner on the owner's desktop; hosted runners stay
  the fallback
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T19:56:48Z'
updated_date: '2026-12-09T20:48:09Z'
labels:
  - should-v1
milestone: m-18
dependencies: []
priority: high
type: chore
ordinal: 22305
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
GitHub Actions stopped starting jobs on 2026-12-09 ('recent account payments have failed or your spending limit needs to be increased'). December had used about 2,620 billed minutes, over the Free plan's 2,000: 1,306 Windows job-minutes, counted double on a private repository. The owner is the solo developer and works at one desktop, so they chose a self-hosted runner there.

Design:
- Every job's runs-on reads the repository variable CI_RUNS_ON. Unset means windows-latest, so a fresh repository (the public seed, TASK-148) runs on hosted runners, which are free for public repositories.
- The secrets job moves from ubuntu-latest to Windows, using Git Bash and the Windows betterleaks build, so that it can run on the runner.
- The runner is a Windows service running as NETWORK SERVICE, with its own profile. The Core deploy (Addins\{year}) and the module deploy (APPDATA\RadKit) therefore never reach the owner's Revit. The build jobs also redirect APPDATA to the job's temp folder, as a second guard.
- tools/ci/Install-SelfHostedRunner.ps1 is run once, elevated, by the owner. It installs the runner and sets the variable; -Remove undoes both.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Every ci.yml job runs on the runner CI_RUNS_ON names, and on windows-latest when it is unset
- [x] #2 The secret scan runs on Windows: the pinned Windows betterleaks build, with SHA-256 verified; its fixtures pass
- [x] #3 No CI build can write to the runner account's real APPDATA, so none reaches a Revit add-ins folder
- [x] #4 One elevated script installs the runner as a NETWORK SERVICE service and sets CI_RUNS_ON, verifying the runner package's SHA-256; -Remove undoes both
- [x] #5 A PR's CI runs green on the self-hosted runner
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
1. ci.yml: runs-on from vars.CI_RUNS_ON (fallback windows-latest); throwaway APPDATA in the build jobs; secrets job on Windows (Git Bash, windows_x64 betterleaks).
2. tools/ci/Install-SelfHostedRunner.ps1 (elevated, NETWORK SERVICE, SHA-checked runner, sets CI_RUNS_ON; -Remove).
3. build.md rule + history.
4. Owner runs the script elevated; the PR's CI goes green on the runner; then merge.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Concurrency was already on (cancel-in-progress, keyed by ref). The fixtures and a range scan pass locally under Git Bash with betterleaks.exe 1.10.1: its windows_x64 SHA-256 is from the release's checksums.txt, whose linux_x64 line matches the old pin. The script parses, finds the runner's published SHA, and refuses to run unelevated. release.yml is left on windows-latest: it runs only on a tag, and it publishes to NuGet.

CI run 48392323570 on PR #86 passed on the self-hosted runners: all six jobs, all three years, the bundle, the format check, and the secret scan on Windows. During the run nothing in the owner's Addins or %APPDATA%\RadKit folders changed. GitHub ran self-hosted jobs despite the billing block. The owner ran the install script elevated (2026-12-09); radkit-local-1 and radkit-local-2 are online as Automatic services.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
CI runs on two self-hosted runners on the owner's desktop. GitHub-hosted runners remain the fallback.

- **Runner selection:** every ci.yml job reads its runs-on from the repository variable CI_RUNS_ON. Unset means windows-latest, so a fresh repository (the public seed, TASK-148) runs on free hosted runners and never on this machine.
- **Isolation:** the runners are services running as NETWORK SERVICE, and each build job gets a throwaway %APPDATA%. A CI build's Core and module deploys cannot reach the desktop's Revit.
- **Secret scan:** moved from Ubuntu to Windows. It runs in Git Bash, which is put ahead of WSL's bash, and uses the windows_x64 betterleaks zip with its SHA-256 pinned. The required check keeps its name.
- **tools/ci/Install-SelfHostedRunner.ps1:** run elevated, it installs SHA-checked runners and sets the variable. With -Remove it reverses both.
- **Rules:** build.md's CI section is rewritten; the history entry has the reasoning.

**Verification:** PR #86's CI is green on the runners, and nothing was deployed into the owner's profile. The standard verification is that same CI run, since no source changed.

**Not changed:** release.yml stays on hosted runners. It runs only on a tag and publishes to NuGet.
<!-- SECTION:FINAL_SUMMARY:END -->
