---
id: TASK-143
title: >-
  CI: secret and personal-data scan on every PR (betterleaks), and a scan of the
  public seed
status: Done
assignee: []
created_date: '2026-12-06T23:03:48Z'
updated_date: '2026-12-13T01:18:51Z'
labels:
  - route-to-v1
  - must-v1
milestone: m-18
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
  - https://github.com/betterleaks/betterleaks
priority: high
type: task
ordinal: 21600
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The repository is due to go public under OD-1 (docs/audit/2026-12/00-v1-definition.md, OD-1; 06-roadmap.md §7.3 #8 schedules a review before it does), and nothing checks for exposed secrets or personal data.

The 2026-12 audit found the owner's Windows username in 11 tracked files (backlog tasks TASK-4, TASK-5, TASK-027, TASK-028 and TASK-036; plans/007-remove-committed-username-portable-links.md; the sample-module.huml test fixture) and in four commits (1ae9cca, cd7a0a3, 2b74033, 1310085). Plan 007 had removed it in June 2026, but its check was a one-off `git grep`, so absolute plan paths came back through backlog notes. A check on every PR makes the guarantee permanent.

Two constraints shape the work:

- Secret scanners' built-in rules find credentials, not personal data. The user-profile-path and email rules must be custom, with tested exemptions, because the repo deliberately cites `%APPDATA%`-style placeholders.
- A PR check detects but cannot prevent: the commit is already on GitHub when it runs. Prevention comes from the local pre-commit hook and from GitHub push protection (free once the repo is public).

Tool: betterleaks (by Gitleaks' original author; v1 reads Gitleaks configs; v2 replaces allowlists with CEL prefilter/filter expressions, loads no config file automatically and has no baseline file). Run it as a pinned binary rather than through gitleaks/gitleaks-action, which has been under a commercial licence since v2. Gitleaks itself is an acceptable fallback. Without a baseline file, the PR check scans only the PR's commit range. The history is never published: the public repository is seeded from a snapshot (decision-021), so the known history findings need no rewrite.

Roadmap entry: docs/audit/2026-12/06-roadmap.md, N-62 (Must-v1; gates N-28 AC#1 under OD-1 (a)).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A `secrets` job in `.github/workflows/ci.yml` runs on `ubuntu-latest` with a pinned betterleaks release whose SHA-256 is verified, and passes `--config .betterleaks.toml --redact` explicitly
- [x] #2 On `pull_request` the job scans only the PR commit range (base..head, from a full-history checkout); on `push` to master it scans the pushed range; any finding fails the job
- [x] #3 `.betterleaks.toml` keeps the default rules and adds custom rules for Windows user-profile paths and email addresses, exempting `%USERPROFILE%`, `Public`, `Default`, `<user>`-style placeholders, `noreply` and `example.*` addresses
- [x] #4 A step fails the job when the scanned range adds a `*.pfx`, `*.p12`, `*.snk` or `radkit.signing.local.props` file
- [x] #5 Each custom rule has one fixture that must be flagged and one that must pass; CI asserts both outcomes, and the main scan excludes the fixture folder
- [x] #6 Before the job is made required, the tracked leaks are cleaned: TASK-4, TASK-5, TASK-027, TASK-028 and TASK-036 through the backlog CLI (archived ones restored, edited and re-archived), the quotes in `plans/007-remove-committed-username-portable-links.md`, and the `author` in `src/RadKit.Revit.SDK.Tests/TestData/sample-module.huml` with its test, unless the owner records that the handle stays; a full working-tree scan then passes
- [x] #7 The public repository's seed (decision-021) passes a full scan of its files with the default and custom rules before the first public push, and its commit uses the owner's GitHub noreply identity; the redacted counts are recorded for the pre-public review (06 §7.3 #8). No history scan or rewrite is needed: the private history is never published
- [x] #8 `CONTRIBUTING.md` documents an optional local pre-commit hook (`betterleaks git . --staged --config .betterleaks.toml`)
- [x] #9 The `secrets` check is required on master where the GitHub plan allows it, and GitHub secret scanning with push protection is enabled when the repo goes public
- [x] #10 `.claude/rules/build.md` gains one line naming the job and its config file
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
Slice 2026-12-09 (Claude, owner-delegated overnight run): AC#1-6, #8 and #10. AC#7 and #9 happen at go-public time (decision-021), and the sample-module.huml author handle is the owner's call (AC#6).
1. Pin betterleaks v1.10.1, the latest stable release (v2 is still at rc.18).
   - The linux_x64 SHA-256 c174b42d...913e was verified locally against checksums.txt.
   - The Windows build is used locally to test the config.
2. .betterleaks.toml:
   - [extend] useDefault = true keeps the default rules (verified: a token-shaped string outside the repo is flagged).
   - Custom rules windows-user-profile-path and email-address, each with Expr filters for the exemptions.
   - A prefilter skips .github/secrets-fixtures/.
3. Fixtures: .github/secrets-fixtures/{rule}.flag.txt and {rule}.pass.txt, checked by check.sh. A mutation test confirmed the check fails on a planted leak.
4. ci.yml gets a secrets job on ubuntu-latest:
   - full-history checkout;
   - the pinned binary, SHA-256 verified;
   - the range: PR base..head, or push before..after;
   - betterleaks git --log-opts range --config --redact;
   - a step failing on added *.pfx, *.p12, *.snk or radkit.signing.local.props;
   - the fixture check.
5. Clean the tracked leaks:
   - TASK-4, 5, 027, 028 and 036 through the backlog CLI;
   - plans/007 and plans/README.md;
   - then a full working-tree scan must pass.
6. Docs: the CONTRIBUTING.md pre-commit hook, and one line in build.md.
7. Standard verification, inline self-review, PR. Making the check required on master (AC#9) waits for the go-public step.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
decision-021 (2026-12-07): the public repository is seeded from a snapshot, so AC#7 scans the seed instead of the history, and the rewrite-or-accept record for 1ae9cca, cd7a0a3, 2b74033 and 1310085 is no longer needed. AC#1-6 and AC#8-10 are unchanged.

2026-12-09 (Claude, overnight run).

Decisions (delegated minor calls):
- Pinned betterleaks v1.10.1, the latest stable release, not v2.0.0-rc.18, so that a CI gate does not move with each release candidate. v1.10.1 already has Expr filters.
- [extend] useDefault = true keeps the default rules (verified with a throwaway token-shaped string outside the repo, never committed). Under extend, the default config's global prefilter replaces this file's, so the fixture exclusion lives in each custom rule's filter. It accepts either path separator, because Windows dir scans report backslash paths.
- Fixtures use invented identities (jdoe, contoso.com, fabrikam.co.uk). check.sh copies each fixture out of the excluded folder and isolates the rule with --enable-rule. A mutation test confirmed it fails when a pass fixture gains a leak.
- The ellipsis (C:\Users\…\) counts as a placeholder: the rule flagged the first draft of CONTRIBUTING.md.

AC#6:
- The account name is gone from TASK-4, 5, 027, 028 and 036, edited through the CLI. TASK-4 and 5 had it in NOTES, 027, 028 and 036 in PLAN. The archived ones were restored, edited and re-archived; the CLI also normalised their older frontmatter.
- plans/007 and plans/README.md now use <user>.
- A full working-tree dir scan passes, as do the PR range scan and the staged hook command.
- Left for the owner: the `author` handle in src/RadKit.Revit.SDK.Tests/TestData/sample-module.huml and its assertion in ModuleManifestDeserializationTests. No rule can detect a bare handle. The question is in MANUAL-CHECKS.md.

AC#9: branch protection is available on this private user repo (the API answers "Branch not protected", not "upgrade"). Making `secrets` required changes the owner's push workflow, so it is in MANUAL-CHECKS.md with the command, to apply after the job's first green run on master. Push protection waits for go-public.

2026-12-09, owner decisions (MANUAL-CHECKS section 2, items 3 and 4):
- AC#6 ('replace'): the fixture author in sample-module.huml and its assertion in ModuleManifestDeserializationTests are now 'RAD·kit Samples'. git grep finds the handle in no tracked file. A full working-tree scan (betterleaks dir, repo config) reports no leaks. The manifest tests pass 34/34.
- AC#9, first half ('do it'): Claude set master's branch protection with 'Secret and personal-data scan' as a required check. Admins are exempt (enforce_admins false), with no required reviews or restrictions. Verified by the API's response. The second half (secret scanning with push protection) waits for go-public (decision-021), so AC#9 stays open.
- Still open: AC#7 and AC#9's second half, both at go-public.

AC#7 seed scan (2026-12-12, for TASK-148): a snapshot of master 4ccd46e's tracked files (1136 files, 16 MB) scanned with the pinned betterleaks 1.10.1 (SHA-256 verified against CI's pin) and the repository's .betterleaks.toml: 0 findings. Identity search (every name and email in the private history's authors and committers, their parts, the Windows user name, the machine name, the company domain; UTF-8 and UTF-16): one real hit, the old handle in 22 files (example module names and two old repository paths), put to the owner; one false positive inside ordinary words and hashes. The three sample models scanned clean. Citations of private commit IDs: 150 distinct, mostly in backlog/tasks, docs/audit and plans; no links to private PRs or issues. The final seed is scanned again before it is pushed.

AC#7 final (2026-12-13): the seed is the private master ba3bc4e's tree, 1135 files, scanned after the owner's review answers (seed A, handle A, PRs #193 and #194): betterleaks with the repository's rules, 0 findings; identity search, only the public handle primeBeri and two three-letter strings inside the binary sample models' bytes; no old handle. The public seed commit b82508a has that exact tree, no parent, and the owner's GitHub noreply identity as author and committer. AC#9: on the public primeBeri/radkit-revit, master requires 'Secret and personal-data scan', and secret scanning with push protection is enabled.

2026-12-13, after going public: the seed push's secrets run failed without scanning. A new ref's range was <sha>~1..<sha>, and the seed has no parent, so git refused it ('unknown revision'). Fixed in PR #1: a parentless commit is scanned as the whole history, and the signing-material step lists its files with git show. Tested on a throwaway repository (the root commit lists every file, a signing key included; a commit with a parent is unchanged). Only the seed is parentless, so the fix guards the edge rather than a recurring path. The seed's tree had its full scan locally before the push (AC#7).
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-09T03:25:10Z

---

Paused at the owner's AC#6 handle decision and the go-public step (AC#7 seed scan, AC#9 required check and push protection). Resume when MANUAL-CHECKS.md answers the handle question, or at go-public (decision-021).

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
CI's secrets job (betterleaks, pinned and SHA-verified) scans every PR's commits with the default rules plus custom user-path and email rules, each with a fixture, and fails a commit that adds a user-profile path or a personal address. The public seed passed a full scan before the first public push (AC#7; counts in the notes), and the public repository requires the check on master, with GitHub secret scanning and push protection on (AC#9). CONTRIBUTING documents the optional local pre-commit hook.
<!-- SECTION:FINAL_SUMMARY:END -->
