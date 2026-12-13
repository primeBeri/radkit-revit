---
id: TASK-073
title: Fix or remove the stale tools/self-check.ps1 (QC-15)
status: Done
assignee: []
created_date: '2026-07-02 21:22'
updated_date: '2026-07-03 08:38'
labels:
  - route-to-v1
  - dx
milestone: m-14
dependencies: []
references:
  - plans/route-to-v1/02-code-quality-and-architecture.md
  - tools/self-check.ps1
priority: low
ordinal: 71000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
tools/self-check.ps1 checks for a .planning path that moved to .archive/ and greps two hardcoded commit hashes — it can never pass ("Self-Check: FAILED" on every run). A checked-in tool that always fails trains contributors to ignore tooling output. Either delete it or repoint it at current paths without hardcoded hashes.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The script is removed, or passes on a clean checkout with no hardcoded commit hashes or archived paths
- [x] #2 Any doc referencing the script is updated to match
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Deleted (git rm). Verdict: remove rather than repoint — the script was one-off scaffolding for the 2026-06 icon phase (checked .planning paths + two hardcoded commit hashes); its useful assertions are all superseded by the headless suite (IconResolverTests etc.). Repo-wide grep confirmed no living doc references it — only historical notes in plans/ (left as history). No rules change needed.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
QC-15 closed: the always-failing tools/self-check.ps1 is removed; no doc updates were needed (only historical plan notes referenced it).
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
