---
id: TASK-090
title: >-
  GitHub Actions CI: restore (locked), build, headless tests, format check
  (QC-13)
status: Done
assignee:
  - Claude (RV1-E delivery)
created_date: '2026-07-02T21:24:00Z'
updated_date: '2026-12-13T00:36:14Z'
labels:
  - route-to-v1
  - dx
milestone: m-18
dependencies:
  - TASK-080
references:
  - plans/route-to-v1/02-code-quality-and-architecture.md
priority: medium
ordinal: 88000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
No CI exists for a project whose README courts community contributions — contributors get no green-check feedback and maintainers merge blind. Blocked until TASK-080 removes the local-Revit build requirement; after it, a standard windows-latest workflow can run the whole headless tier. Include contributor scaffolding: CONTRIBUTING.md (Revit prereq applies only to the integration tier; two-tier test loop; unsigned-add-in dialog note), PR template, basic issue templates. The in-Revit integration tier stays local/manual until signing (TASK-046) makes unattended runs feasible — state that explicitly in CONTRIBUTING.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A workflow on push/PR restores in locked mode, builds the solution (R25 and R26 once MV-02 lands, else current config) and runs the headless suite on a hosted Windows runner
- [x] #2 dotnet format --verify-no-changes gates style (after TASK-069)
- [x] #3 CONTRIBUTING.md, PR template and issue templates exist and reflect the two-tier testing reality
- [x] #4 README shows the CI badge and links CONTRIBUTING
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
## Plan (RV1-E delivery, 2026-07-04)

1. `.github/workflows/ci.yml` — two jobs on push (master) + PR, windows-latest:
   - **build-test** (matrix year=2025/2026 → config "Release R25"/"Release R26"): `dotnet restore RadKit.Revit.sln /p:RevitYear={year} --locked-mode` → `dotnet build -c "{config}" --no-restore` → `dotnet test src/RadKit.Revit.SDK.Tests -c "{config}" --no-build`. Also restore(locked)+build AlphaModule/BetaModule (outside the sln; lockfiles committed) so the samples cannot rot.
   - **format**: restore 2026 locked → `dotnet format RadKit.Revit.sln --verify-no-changes --no-restore`.
   - The DeployAddin target self-skips on CI (Addins\{year} folder doesn't exist); DeployModule writes into the runner's %APPDATA% — harmless.
2. CONTRIBUTING.md — two-tier testing reality, per-year build/lockfile workflow, integration tier stays local/manual until TASK-046 signing, unsigned-add-in dialog note, dotnet format pre-PR gate.
3. `.github/PULL_REQUEST_TEMPLATE.md` + `.github/ISSUE_TEMPLATE/` (bug, feature).
4. README: CI badge + Contributing link.
5. Verify: local dry-run of the exact commands, push, `gh run watch` until green. Remote is primeBeri/radkit-revit (gh: primeBeri, workflow scope present).
<!-- SECTION:PLAN:END -->

## Comments

<!-- COMMENTS:BEGIN -->
author: Claude (RV1-A delivery)
created: 2026-07-03 08:45
---
RV1-A hand-off (TASK-071): NuGet lockfiles are committed for every project and RestorePackagesWithLockFile is central — CI should restore with `dotnet restore RadKit.Revit.sln --locked-mode`. Note AlphaModule/BetaModule are NOT in the solution; restore/build them separately (or add them to the sln) if CI wants their lockfiles enforced. Also: `dotnet format RadKit.Revit.sln --verify-no-changes` passes as of RV1-A (TASK-069) and is the intended format gate.
---

created: 2026-07-04 20:05
---
RV1-D hand-off (TASK-080/089): the CI restore/build matrix is now two-dimensional. Lockfiles are PER YEAR (packages.2025.lock.json / packages.2026.lock.json) and so is the obj/assets split — restore each year explicitly: `dotnet restore RadKit.Revit.sln /p:RevitYear=2025 --locked-mode` and `/p:RevitYear=2026 --locked-mode`, then build `-c "Release R25"` and `-c "Release R26"` with --no-restore. The headless suite runs per year via `pwsh tools/run-tests.ps1 -Configuration "Debug R25"` (default = 2026). No Revit install is needed for any of it (AC#1's 'once MV-02 lands' branch is now the live one). AlphaModule/BetaModule remain outside the sln — restore/build them separately if their lockfiles should be enforced. Full gotcha list: .claude/rules/build.md.
---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Delivered `.github/workflows/ci.yml`: per-year matrix (2025/2026) on windows-latest — locked restore (`/p:RevitYear={year} --locked-mode`), `Release R25`/`R26` solution build, headless suite (351/351 per year), sample-module locked restore/build (they live outside the sln) — plus a separate `dotnet format --verify-no-changes` job. Actions pinned to checkout@v7/setup-dotnet@v5 (Node-20 deprecation). Contributor scaffolding: CONTRIBUTING.md (two-tier testing reality; integration tier stays local/manual until TASK-046 signing; per-year lockfile workflow), PR template, bug/feature issue templates, README CI badge + Contributing section.

Verification: full local dry-run of every CI command, then first hosted run green (run 28719680605, all 3 jobs). Work is on branch `rv1-e` / PR #6 — direct master push denied by session policy, so merging the PR is the user's action (logged in doc-005).

DoD: CI gotchas captured in .claude/rules/build.md ("Hosted CI" section). No new tech debt beyond what's noted there (integration-tier-in-CI stays with TASK-046 scope). No HUML changes.
<!-- SECTION:FINAL_SUMMARY:END -->
