---
id: TASK-128
title: >-
  Release workflow: guarded, tested and tagged, publishing the SDK packages and
  a GitHub release with the bundle and notes
status: In Progress
assignee:
  - '@claude'
created_date: '2026-11-08T20:35:00Z'
updated_date: '2026-12-10T10:52:41Z'
labels:
  - route-to-v1
  - release
  - must-v1
milestone: m-18
dependencies:
  - TASK-147
  - TASK-194
  - TASK-155
  - TASK-165
references:
  - .github/workflows/release.yml
priority: high
type: chore
ordinal: 31500
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-33 (Must-v1). .github/workflows/release.yml (lines 11-45) is a manual dispatch that packs and pushes the SDK NuGet packages from any ref, runs no tests and creates no tag or GitHub release. The bundle exists only as a CI artefact (ci.yml:91-98). 1.0 needs one guarded workflow that produces the tag v{Version}, the NuGet packages and a GitHub release with RADkit.bundle-{Version}.zip and release notes. NuGet versions are immutable, so the push runs last. Release candidates publish as GitHub prereleases (decision-012; the GitHub source ignores prereleases). The public repository starts with no tags: the legacy planning tags v1.0 and v2.0 stay in the archived private repository (decision-021, which supersedes decision-009). Release notes come from a release-notes file, or from the CHANGELOG section once a CHANGELOG exists; the CHANGELOG itself (V1-35) is Should-v1, and this task must not depend on it. The release goes to this repository, which is public before the rc.1 dispatch (decision-002).

1.0 ships unsigned (decision-003): the workflow publishes an unsigned payload, and signing returns with TASK-114 after 1.0. The template package RadKit.Revit.Templates is packed and published with the SDK packages (decision-013). If the in-Revit test harness (TASK-184) ships as a package, the workflow publishes it too (06 D-19).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Dispatching from any ref other than master fails before pack or publish.
- [x] #2 Locked restore, build (zero warnings), headless tests (0 failed, 0 skipped) and the format check run for every supported Revit year before anything is published.
- [x] #3 The workflow reads Version from Directory.Build.props, fails if tag v{Version} already exists, and creates the tag only after every check passes.
- [x] #4 pack-bundle.ps1 runs, and the payload is published unsigned (decision-003). A GitHub release v{Version} in this repository (decision-002) carries RADkit.bundle-{Version}.zip and the release notes. A version with a prerelease suffix publishes as a GitHub prerelease.
- [x] #5 The NuGet push (Trusted Publishing, .claude/rules/build.md) runs last.
- [x] #6 The public repository holds no tag before the first product tag; the legacy tags v1.0 and v2.0 stay only in the archived private repository (decision-021, which supersedes decision-009).
- [ ] #7 Recorded runs: a branch dispatch fails, and a master dispatch of a release candidate produces the tag, packages and prerelease, all resolving anonymously (V1-34).
- [x] #8 The bundle asset name parses with CoreBundleAssetName, and a stable release is not marked prerelease (04 E-04).
- [x] #9 Immutable releases are switched on for the repository (04 E-04).
- [x] #10 The template package RadKit.Revit.Templates (decision-013) is packed and published with the SDK packages.
- [x] #11 Only master and tags can dispatch the workflow, and its actions are SHA-pinned.
- [x] #12 Every release's notes carry the supported-versions paragraph from docs/decisions/2026-12-09-minimum-point-release-per-year.md (Release-notes text) (from TASK-147 AC#3)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for both Revit years (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
> **Execution:** via `Radberi-PlanExecute`. Self-approved under the owner's standing delegation.

# TASK-128: guarded release workflow

**Shape.** `release.yml` runs on `workflow_dispatch` and takes an input `publish` (boolean, default false). With it off, the run is a dry run that stops after packing. The jobs:

1. `guard`: ref, version, notes, and no existing tag.
2. `checks`: `uses: ./.github/workflows/ci.yml`. This is the whole CI matrix (every year, format, template, bundle, scan), so AC#2 needs no copy.
3. `package`: `pack-sdk.ps1` (the SDK, Testing and Templates for every year) and `pack-bundle.ps1`, then uploads both.
4. `github-release` (publish only): creates the tag and the release in one `gh release create`, targeting the checked SHA. With assets attached, gh creates a draft, uploads, then publishes, which is the sequence immutable releases need.
5. `nuget` (publish only, last): Trusted Publishing.

`github-release` and `nuget` are separate jobs, so a failed push can be re-run on its own.

**Task 1:** Make CI callable
**Complexity:** Standard
**Skills:** None
**Description:**
- Add `workflow_call:` to `ci.yml`'s triggers.
- Change the concurrency group to `ci-${{ github.workflow }}-${{ github.ref }}`. In a called workflow, `github.workflow` is the caller's name, so a release run never cancels, or is cancelled by, master's push CI.
- Rules: `build.md`, `build-release.md`.

**Acceptance Criteria:**
- `ci.yml` is still triggered on push and pull_request, and is callable.
- The secret scan's range resolves on a dispatch event (`AFTER~1..AFTER`).

**Task 2:** `tools/ci/Get-ReleaseInfo.ps1` and its self-tests
**Complexity:** Standard
**Skills:** None
**Description:**
- **Inputs:** `-Ref`, `-PropsPath`, `-NotesDirectory` and `-Publish`.
- **Outputs:** it reads `Version` from Directory.Build.props and writes `version`, `tag` (`v{Version}`), `prerelease` (true when the version has a `-` suffix), `asset` (`RADkit.bundle-{Version}.zip`) and `notes` (`docs/release/notes/{Version}.md`), to `$GITHUB_OUTPUT` when that is set.
- **Exits 1 when:**
  - the ref is not `refs/heads/master`;
  - the version is not SemVer;
  - `-Publish` is set and the notes file is missing or empty.
  A dry run only warns about missing notes.
- **Self-tests:** add cases to `Test-CiGuards.ps1`:
  - master passes;
  - a branch fails;
  - a prerelease and a stable version give the right flag;
  - missing notes fail a publish and pass a dry run.
- **Notes convention:** add `docs/release/notes/README.md` stating it. A CHANGELOG is not required.

**Acceptance Criteria:**
- Every self-test case passes locally, and each bad case is seen to fail.

**Task 3:** The release workflow
**Complexity:** Complex
**Skills:** None
**Description:**
- Rewrite `release.yml` with the job shape above, keeping the file name (the Trusted Publishing policy names it) and the SHA pins (TASK-152).
- Pin upload-artifact v7.0.2 to `cf430e0…` and download-artifact v8.0.2 to `9000827…`.
- Set `permissions: {}` at the top level and grant per job: `contents: write` only on `github-release`, `id-token: write` only on `nuget`.
- Before `gh release create`, re-check that the tag is absent. Pass `--prerelease` and `--latest=false` for a prerelease. A stable version is not marked prerelease.
- `package` gets the throwaway `%APPDATA%` (TASK-254) and asserts that the zip is named as `guard` said.
- Runs on `CI_RUNS_ON`, or `windows-latest` when that is unset.
- Concurrency group `release`, with no cancel.

**Acceptance Criteria:** task ACs 1–5, 8 and 10, read against the YAML line by line.

**Task 4:** The headless test of the asset name
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- In `CoreBundleAssetNameTests`, add one test: the Version in Directory.Build.props, as `RADkit.bundle-{Version}.zip` (the name pack-bundle writes, asserted from the script text), parses with `CoreBundleAssetName` back to that version. Its prerelease flag must agree with `-` in the version.
- Add an InlineData `1.0.0-rc.1` case.

**Acceptance Criteria:** AC#8's parse half is headless.

**Task 5:** Repository state (AC#6, AC#9)
**Complexity:** Trivial
**Description:**
- Record that `git ls-remote --tags` is empty.
- Switch on immutable releases (`PUT repos/{repo}/immutable-releases`).
- Add a note to TASK-148 to switch them on, and Trusted Publishing, in the public seed repository too (decision-021).

**Task 6:** Docs
**Complexity:** Trivial
**Description:**
- In `build-release.md`, rewrite the release.yml lines.
- Point rc-checklist RC-70 at the `publish` input.
- The header comment of `release.yml`.

**Task 7:** Validation
- Standard verification on all three years, plus `Test-CiGuards.ps1`.
- Dispatch `release.yml` on this branch: the guard must fail before pack (AC#1, AC#7 part 1).
- After merge, a dry run on master (`publish=false`): guard, checks and package green, with the packages and the bundle as artefacts.
- The publish dispatch of rc.1 is the RC's own step (RC-70, TASK-146) in the public repository. So AC#7's second half stays open, and the task is paused for the RC, as TASK-149 is.

**Task 8:** End-of-plan review. The plan has a Complex task, so Pass 1 is by the `Radberi-ProductionReadiness` agent.

**Task 9:** Learning capture. May be empty.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
decision-021 (2026-12-07): AC#6 no longer deletes the legacy tags; the public repository is seeded from a snapshot and starts with none.

From TASK-155's review (2026-12-08): (1) since TASK-155 the 2025/2026 SDK and SDK.Testing packages are net10.0-windows, which drops net8 consumers (NU1202) though Version is still 0.9.1: the first publish after it must be at least a minor bump (1.0.0-rc.1 qualifies), and the release notes must say net8 module and test projects retarget to net10.0-windows. (2) The net10 Core cannot load on Revit 2025.0-.4 / 2026.0-.4; until TASK-165's floor message lands the Bootstrap shows only its generic 'Core failed to load' dialog, so TASK-165 is now a dependency.

2026-12-09, from TASK-131: the release procedure needs one post-tag step. Move each project's PublicAPI.Unshipped.txt into PublicAPI.Shipped.txt (SDK and SDK.Testing; drop the *REMOVED* lines with the Shipped lines they name) and set RadKitApiBaselineVersion (Directory.Build.props) to the released version. Otherwise the next patch release fails the API version policy. docs/conventions/compatibility.md, Public API.

Correction to the TASK-131 note above (2026-12-09): skipping the post-tag step no longer goes unnoticed. The API version policy now fails a build whose baseline is older than the last release (X.Y.Z with Z>0 needs a baseline in X.Y; X.Y.0 with Y>0 one in X). Its message names the step. Also worth a release.yml step: fail when RadKitApiBaselineVersion differs from the latest stable SDK version on nuget.org (year stripped). Only stable releases move the baseline, not release candidates.

Incident (2026-12-10): a validation command chain broke before its commit, and the following line still pushed the branch (then identical to master) and dispatched release.yml on it: master's old, unguarded release.yml (pack + push from any ref). GitHub refused to start the job (hosted runner, billing) — run 48471536434, no step ran, nothing packed or pushed. Lessons: a dispatch is only sent after confirming the pushed head carries the guard; and the unguarded workflow on master is exactly what this task replaces. AC#6: git ls-remote --tags origin is empty (0 tags), 2026-12-10. AC#9: immutable releases switched on (GET repos/primeBeri/radkit-revit/immutable-releases → enabled: true).

AC#1 / AC#7 part 1 recorded: run 48471621584 (https://github.com/primeBeri/radkit-revit/actions/runs/48471621584), release.yml at c8aafec dispatched on feat/task-128-release-workflow WITH publish=true: Guard failed at Release info ('A release is dispatched from master only; this run is on refs/heads/feat/task-128-release-workflow. Nothing was packed or published.'); Checks, Package, Tag and GitHub release, Push to NuGet all skipped.

Review Pass 1 (pr128): 1 Critical, 4 Important, 7 Minor; all fixed or decided.
- C1: the old, unguarded release.yml lives on master and 24 other branches. Immediately: release.yml disabled repository-wide (gh workflow disable; a dispatch now gets HTTP 422 on every ref). Minor call: it stays disabled in this private repository except during a dry run I start, since decision-021 publishes from the public one. Branches not deleted (some belong to tasks other sessions have In Progress). In code: a publish fails in guard when the repository is private (decision-021) or NUGET_USER is unset; github-release and nuget run in environment 'release' (deployment policy master-only and the nuget.org policy's Environment are TASK-148's setup, noted there). For the owner (MANUAL-CHECKS): remove this private repository's nuget.org Trusted Publishing policy.
- I1: notes output is repository-relative. I2: Test-PackagesUnpublished.ps1 in the package job (nuget.org flat container; proves the feed answers first); --skip-duplicate only on a re-run attempt. I3: symbols uploaded and pushed. I4: ci.yml's actions SHA-pinned (AC#11); AC#12 enforced: a publish fails without the Supported Revit versions paragraph, README points at the decision.
- M1 env-passed ref and API key; M2 recovery note in the header; M3 NUGET_USER check; M4 SemVer numeric identifiers; M5 whitespace notes self-test; M6 pack-sdk wording and RC-70 says public repository.
- Minor calls: AC#11 'only master and tags' — the guard allows master only, which is stricter; accepted. M7 (AC#2 says the format check runs per year): format is year-independent and runs once, as in the standard verification; accepted.
- Draft created for TASK-131's post-tag step (out of scope).

Re-check (R2), minor call: until the owner removes this private repository's nuget.org policy, release.yml is enabled only for a dry run I start and disabled again straight after it (enabling it re-arms the old file on 24 branches for that window).

Learning capture: one rule line in build-release.md (release.yml stays disabled in this private repository; enable only for a master dry run, then disable). The rest is enforced by Test-CiGuards.ps1's release-guard cases and the AC#8 headless test.

Master dry run recorded: run 48474952949 (https://github.com/primeBeri/radkit-revit/actions/runs/48474952949), release.yml at d3596d2, publish=false. Guard success; Checks (all 7 CI jobs via workflow_call) success; Package success; Tag and GitHub release, Push to NuGet skipped. Artefacts: release-packages = SDK and SDK.Testing for 2025/2026/2027, each .nupkg with its .snupkg, plus RadKit.Revit.Templates (13 files); release-bundle = RADkit.bundle-0.9.1.zip (12.8 MB). Warnings as designed (each would fail a publish): 0.9.1 already on nuget.org; no docs/release/notes/0.9.1.md. The workflow was disabled again straight after (state disabled_manually).

Owner, 2026-12-10 (MANUAL-CHECKS §3 item 00): deleted the RAD·kit-related Trusted Publishing policies on nuget.org. No policy now accepts a push from this private repository; TASK-148 creates the public repository's own policy (Environment release).
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:54Z

---

P0b backlog rewrite (2026-12 audit): update (widened to V1-33: tag, packages, GitHub release; 06 AC#8-11). Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-003, decision-009, decision-002, decision-012, decision-013, decision-004.

---

created: 2026-12-09T03:29:04Z

---

AC added by TASK-147: the release notes do not exist yet, so the floor paragraph rides with the workflow that writes them. Claude, 2026-12-09.

---

created: 2026-12-10T05:02:19Z

---

Paused for the RC at AC#7; resume at RC-70 step 0 (the publish dispatch of rc.1 in the public repository, TASK-148), which records AC#7's second half. Everything else is merged (PR #102) and dry-run on master.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## TASK-128: one guarded release workflow

**Problem.** `release.yml` was a manual dispatch that packed and pushed the SDK packages from any branch. It ran no tests and created no tag and no GitHub release. The bundle existed only as a CI artefact.

**Change.**
- **The workflow.** `release.yml` is dispatched from master. `publish` off (the default) is a dry run. Each job runs only after the one before it passed:
  1. `guard`: `tools/ci/Get-ReleaseInfo.ps1` checks the following, and the job also checks that there is no tag `v{Version}` yet:
     - master only;
     - `Version` from `Directory.Build.props` must be a SemVer release version;
     - for a publish, the notes file `docs/release/notes/{Version}.md` must exist and carry the supported-versions paragraph.

     A publish is also refused from a private repository (decision-021) and without `NUGET_USER`.
  2. `checks`: the whole of `ci.yml`, made callable (`workflow_call`). Its concurrency group now carries the workflow name, so a release never cancels master's CI.
  3. `package`:
     - `pack-sdk.ps1` packs the SDK, Testing and Templates packages for every year, with symbols;
     - `pack-bundle.ps1` builds the bundle, unsigned (decision-003);
     - `Test-PackagesUnpublished.ps1` proves none of the packages is on nuget.org already, since a git tag doesn't prove that.
  4. `github-release` (publish only, in environment `release`): the tag and the release in one `gh release create`, at the checked SHA, with `RADkit.bundle-{Version}.zip` and the notes. A prerelease suffix publishes as a GitHub prerelease (decision-012).
  5. `nuget` (publish only, last, in environment `release`): Trusted Publishing. `--skip-duplicate` is passed only on a re-run attempt.
- **Least privilege per job.** `contents: write` sits on one job and `id-token: write` on one other. Every action in `release.yml` and `ci.yml` is SHA-pinned.
- **Tests.**
  - `Test-CiGuards.ps1` gains 11 release-guard self-tests.
  - A headless test pins that the released bundle name parses back to the `Version` with `CoreBundleAssetName`.
- **Docs.**
  - `docs/release/notes/README.md`.
  - `rules/build-release.md`.
  - RC-70 step 0 (the publish dispatch, in the public repository).
  - The workflow header: the one-time setup and the recovery path.

**Repository state.**
- **AC#6:** no tags on origin.
- **AC#9:** immutable releases are switched on.
- **The old workflow:** the unguarded `release.yml` still on master and 24 other branches is disabled here (`gh workflow disable`). It stays disabled except for a dry run.
- **TASK-148** carries the public repository's setup: immutable releases; the `release` environment (master only) named in the nuget.org policy; `NUGET_USER` as a repository secret.

**Incident.** A broken command chain dispatched master's old, unguarded `release.yml` on a branch identical to master. GitHub refused to start the job (billing on hosted runners), so nothing ran, packed or pushed. That incident is what the review's Critical finding is about, and it is closed as above.

**Minor calls:**
- **AC#11:** only master may dispatch. AC#11 allows master and tags, so this is stricter.
- **AC#2:** the format check is year-independent and runs once.
- **Owner item (MANUAL-CHECKS):** removing this private repository's nuget.org policy closes the old path for good.

**Open: AC#7's second half.** The publish dispatch of rc.1, producing the tag, the packages and the prerelease, is the RC's own step: RC-70 step 0, in the public repository. AC#7's first half is recorded: run 48471621584, dispatched on a branch with publish on, failed at the guard with every later job skipped.

**Test plan, run in this session:**
- Standard verification on 2025, 2026 and 2027: builds warning-clean, headless 1088/1088 on each, format clean.
- `Test-CiGuards.ps1`: 41 PASS. Each new release-guard case was seen failing under a mutation.
- `Test-PackagesUnpublished.ps1` exercised live:
  - the real 0.9.1 packages fail a publish and pass a dry run;
  - unpublished fakes pass;
  - a bad feed URL fails.
- The branch dispatch (above).
- After merge: a master dry run, recorded on the task.

**Review.**
- Pass 1 (Radberi-ProductionReadiness) found:
  - 1 Critical: the old path;
  - 4 Important: a runner-specific notes path; no nuget.org duplicate check; symbols dropped; ci.yml unpinned and AC#12;
  - 7 Minor.

  All are fixed or recorded as decisions.
- The re-check found that the relative-path self-test would fail on hosted runners; fixed.
- Pass 2 applied: that fix, a simpler prerelease flag, split assertions, and a clear error for a nupkg without a nuspec.

**Drafts:** DRAFT-002 covers TASK-131's post-tag step (Unshipped → Shipped, the baseline). Promoted to TASK-270 (m-18, should-v1, ordinal 59500 in P4).
<!-- SECTION:FINAL_SUMMARY:END -->
