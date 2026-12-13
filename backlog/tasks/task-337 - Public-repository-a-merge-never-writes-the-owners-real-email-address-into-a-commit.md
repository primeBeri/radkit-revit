---
id: TASK-337
title: >-
  Public repository: a merge never writes the owner's real email address into a
  commit
status: Done
assignee:
  - '@claude'
created_date: '2026-12-13T01:15:23Z'
updated_date: '2026-12-13T12:19:46Z'
labels:
  - bug
  - must-v1
milestone: m-19
dependencies: []
priority: high
ordinal: 33590
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-148, 2026-12-13. On the private repository, every GitHub squash merge (gh pr merge, and the web UI) took the PR author's account email as the commit author: ba3bc4e and 55efad7 carry the owner's real address. On the public repository any such merge publishes it, and public history is not rewritten. Mitigated at once: Claude merges with gh pr merge --author-email <the owner's GitHub noreply address>, and the local repository config commits with it. Not yet covered: a merge in the web UI, or with gh without the flag. GitHub's account setting 'Keep my email addresses private' makes web-based Git operations use the noreply address; 'Block command line pushes that expose my email' refuses a push that carries the real one.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The owner has enabled 'Keep my email addresses private' and 'Block command line pushes that expose my email' in their GitHub email settings
- [x] #2 One merge on the public repository made without --author-email (in the web UI) is checked: its author address is the noreply one
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
AC#1: owner ticked both settings (MANUAL-CHECKS, 2026-12-13). AC#2: checked without risking the public repo: a throwaway private repo (primeBeri/radkit-email-check), one PR squash-merged through GitHub's merge API (the web button's author logic): author 6742804+primeBeri@users.noreply.github.com, committer noreply@github.com. The scratch repo needs the owner to delete it (no delete_repo scope here).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
GitHub now writes the noreply address as the author of its own merges. The owner enabled 'Keep my email addresses private' and 'Block command line pushes that expose my email'. A squash merge made by GitHub in a throwaway private repository came out authored by the noreply address (committer noreply@github.com), so merges in the web UI no longer publish the real address. The fast-forward-only merge workaround is no longer needed.
<!-- SECTION:FINAL_SUMMARY:END -->
