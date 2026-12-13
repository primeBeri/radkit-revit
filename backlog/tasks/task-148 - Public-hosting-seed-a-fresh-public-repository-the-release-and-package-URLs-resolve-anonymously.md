---
id: TASK-148
title: >-
  Public hosting: seed a fresh public repository; the release and package URLs
  resolve anonymously
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:17Z'
updated_date: '2026-12-13T01:15:16Z'
labels:
  - must-v1
milestone: m-18
dependencies:
  - TASK-143
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: chore
ordinal: 40300
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-34 and V1-16 need the release, its assets, the nuget.org pages and every URL in the nupkg metadata to resolve anonymously. The nupkgs already point at this repository (`Directory.Build.props:67-68`), which is private. decision-002 makes it public before the rc.1 dispatch; decision-021 does that with a fresh public repository seeded from a snapshot, and keeps the private history archived.

- **Tier (after decisions):** must-v1 · V1-34, V1-16 · Size S · Phase P3 (AC#1, AC#3); AC#2 on rc.1 and on 1.0.0 · Owner legs: yes (making the repository public)
- **Depends on:** TASK-143 (N-62) AC#7, the scan of the seed (D-23, as amended by decision-021), and the owner's review of the seed (owner step #8). The legacy tags stay in the archive (decision-021 supersedes decision-009). AC#1 and AC#3 come before TASK-128's rc.1 dispatch; AC#2 is verified on rc.1 together with TASK-128 AC#7 (D-11)
- **Decisions applied:** decision-002 (option (a): the repository goes public; option (c)'s releases repository and URL change are removed); decision-021 (a fresh public repository seeded from a snapshot; supersedes decision-009); decision-003 (no SignPath pull into P1)
- **Source:** 06 §3 N-28 (02 G-12; 00 OD-1; 04 E-04 #4; 05 P-09, A-16, S-03; 01 P-H09)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Before the rc.1 dispatch, after TASK-143 AC#7 and the owner's review of the seed (decision-021): the private repository is renamed and archived; a new public primeBeri/radkit-revit is seeded with one commit of the reviewed files under the owner's GitHub noreply identity, and later commits use the same identity; the NUGET_USER secret, branch protection and automatic deletion of head branches are set, and nuget.org's Trusted Publishing policy is checked against it, so the nupkgs' PackageProjectUrl and RepositoryUrl resolve
- [ ] #2 On rc.1, and again on 1.0.0, an anonymous browser opens the GitHub release and its assets, the nuget.org pages, each `PackageProjectUrl` and `RepositoryUrl` in the nupkgs, and the `PackageContents.xml` CompanyDetails URL (`pack-bundle.ps1:66`)
- [x] #3 Issues, or another stated reporting route, are reachable anonymously
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
decision-021 (2026-12-07): AC#1 now seeds a fresh public repository from a snapshot instead of switching this repository's visibility; the legacy tags stay in the archived private repository.

From TASK-128: the public seed repository needs, before its first release dispatch: immutable releases switched on (Settings → General → Releases, or PUT repos/{owner}/{repo}/immutable-releases); a nuget.org Trusted Publishing policy naming that repository and workflow file release.yml; the NUGET_USER secret; and CI_RUNS_ON left unset (hosted runners) unless a runner is registered there. release.yml's header lists the same steps.

From TASK-128's review (C1): in the public repository also create the environment 'release' with deployment branches = master only, and set Environment = release in its nuget.org Trusted Publishing policy, so nuget.org refuses OIDC tokens from any other ref or any copy of release.yml. release.yml's header lists all four one-time steps.

From TASK-128's re-check (R3): make step 4 an explicit check before the first publish — the 'release' environment exists with deployment branches = master only (GET repos/{repo}/environments/release shows a deployment_branch_policy), and the nuget.org policy names Environment = release. 'environment: release' auto-creates an UNPROTECTED environment on first use if the step is skipped. Keep NUGET_USER a repository secret, not an environment secret (the guard reads it outside the environment).

Owner approval 2026-12-12: 'You may create the public repository.' Still owed before the public push, per AC#1: TASK-143 AC#7's scan of the seed and the owner's review of the seed's file list and scan counts (decision-021). The public repository's CI must not use the self-hosted runners (a public repository's pull requests would run untrusted code on this machine): CI_RUNS_ON must be unset there, so jobs run on GitHub-hosted runners, which are free for public repositories.

Seed prepared 2026-12-12 for the owner's review (owner step #8): export of master 4ccd46e, scan results on TASK-143 AC#7. Put to the owner in MANUAL-CHECKS: (1) seed contents, recommended everything except .screenshots/ (two stale, unreferenced pictures), keeping docs/audit/ and plans/ because 115 and 62 remaining files reference them, plus a CONTRIBUTING line that commit IDs cited before 1.0 refer to the private archive; (2) the old handle, recommended replacing it with Acme examples and primeBeri paths before seeding; (3) go. The new public repository leaves CI_RUNS_ON unset, so its CI runs on GitHub's runners, never the owner's machine.

2026-12-13, the owner's answers (seed A, handle A, go) carried out:
- PRs #193 (Acme example names, the CONTRIBUTING history note, .screenshots/ removed) and #194 (the scan notes) merged on the private master; the final tree ba3bc4e was scanned again (TASK-143 AC#7).
- The private repository was renamed primeBeri/radkit-revit-history, re-described and archived. It stays private; the two self-hosted runners and CI_RUNS_ON stay with it.
- The public primeBeri/radkit-revit was created. Its master is one parentless commit, b82508a, with ba3bc4e's exact tree, and the owner's GitHub noreply address as author and committer. Default branch master, no tags.
- Settings: release.yml disabled at once (TASK-128 re-enables it at rc.1); delete head branches on merge; secret scanning and push protection; NUGET_USER = the nuget.org profile name; master protected (requires 'Secret and personal-data scan', no force pushes, no deletion); environment release, deployable from master only. No CI_RUNS_ON, so CI runs on GitHub's runners.
- Anonymous checks: the repository, its Issues and the raw README return 200; the archive returns 404 (AC#3).
- The local checkout follows the public repository: origin is public, history is the archive; a shared pre-push hook refuses any commit not descending from the seed; the repository's git config commits with the noreply address.
Found: GitHub's squash merges took the PR author's account email, which was the real address on the private repository; merges now pass --author-email with the noreply address, and the account setting is TASK-337.
Left for rc.1: nuget.org's Trusted Publishing policy checked against the new repository (AC#1's last part) and AC#2's anonymous checks.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-13T01:15:16Z

---

Paused for the RC at AC#1's Trusted Publishing check; resume at rc.1 (RC-70 step 0), with AC#2.

---
<!-- COMMENTS:END -->
