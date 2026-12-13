---
id: decision-021
title: >-
  Go public as a fresh repository seeded from a snapshot; keep the history
  private
date: '2026-12-07T21:27:03Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
decision-002 makes the repository public before the rc.1 dispatch. Its history holds material that should not be published:
- Fixtures/sample.rvt from 1310085 appears to derive from Autodesk's basic sample project (DRAFT-002);
- the owner's Windows username, in the content of 26 commits and in one commit message;
- commit identities with the owner's full name and work email addresses.

A history rewrite (git filter-repo) would give 181 of the 372 commits new IDs and break 138 commit citations in the repository's own text, and it removes only what is known to look for. GitHub would still hold the old objects in the refs of 26 of the 30 pull requests until GitHub Support purges them, which costs those pull requests their diff views. Nothing in the build depends on git history: there is no git-based versioning.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
When the repository goes public (N-28, TASK-148):
1. Rename the private repository (for example to radkit-revit-history) and archive it. It stays private and read-only; it is not deleted.
2. Create a new public repository named primeBeri/radkit-revit, so release.yml, Directory.Build.props and the README need no change.
3. Seed it with one commit holding the files that the owner's review before going public (owner step #8) selects, authored with the owner's GitHub noreply address. Every later commit uses that address too.

No history rewrite is done, now or later. This supersedes decision-009: the legacy tags stay in the archive. It amends decision-002 (how the repository becomes public) and 06 D-23 (TASK-143 scans the seed instead of the history).
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- No force-push. Commit IDs cited in the private repository stay valid.
- The public repository has no history before 1.0: no blame, bisect or pull-request trail. The archive keeps that provenance.
- TASK-143 AC#7: the seed's files are scanned before the first public push; there is no history scan and no rewrite-or-accept record. The per-PR check (AC#1-2) still keeps the tree clean until then.
- TASK-148 AC#1: seed the new repository, recreate its settings (the NUGET_USER secret, branch protection, automatic deletion of head branches) and check nuget.org's Trusted Publishing policy against it.
- TASK-128 AC#6: the public repository starts with no legacy tags.
- Owner step #8 chooses the seed's contents. Candidates to leave out or tidy: plans/, docs/audit/ (its commit citations point at history the public cannot see) and the backlog notes.
- DRAFT-002 is resolved.
- If the archive is ever deleted, take a mirror backup and export the pull requests first.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- Rewrite in place with git filter-repo (drop the old model, replace the username, remap the identities), force-push, then ask GitHub Support to purge the 26 pull-request refs. Rejected: it removes only known items, changes 181 commit IDs and costs those pull requests their diffs.
- Seed the public repository and delete the private one. Rejected for now: the archive is the design record and costs nothing.
<!-- SECTION:ALTERNATIVES:END -->

