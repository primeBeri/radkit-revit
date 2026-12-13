---
id: DRAFT-004
title: Orphaned {guid:N}.backup-{ts} folders are never swept
status: Draft
assignee: []
created_date: '2026-12-10T14:36:58Z'
labels: []
dependencies: []
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-211 (Pass 1 review, out of scope 3). When TryDeleteDirectory(journal.Backup) fails in FinishCommit (ApplyTransaction.cs ~148) or in RollBackApply (~188), the journal is deleted anyway; the backup name is neither .tmp-* nor a Guid, so SweepLeftovers never removes it. Fix: delete those backups through DeleteConsumed (rename to .tmp-consumed-*, swept), with a test.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
