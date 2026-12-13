---
id: DRAFT-002
title: >-
  CI flake:
  ReloadModule_AnUpdateWhoseUnloadTimedOut_IsRefused_StaysError_AndItsCopyIsKept
  finds its shadow copy deleted
status: Draft
assignee: []
created_date: '2026-12-11T16:22:59Z'
labels: []
dependencies: []
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: PR #165 (backlog-only), CI run on d539fa7, 2026-12-11, job 'Build + headless tests (Revit 2026)', self-hosted runner radkit-local-2. 1755 tests, 1 failed: ModuleLifecycleTests.ReloadModule_AnUpdateWhoseUnloadTimedOut_IsRefused_StaysError_AndItsCopyIsKept, at Assert.True(Directory.Exists(copy), "the shadow copy the live ALC runs from is never deleted") (ModuleLifecycleTests.ErrorRecovery.cs ~line 264). The change under test touched no code, so this is a race. Hypothesis to check first: another test running in parallel sweeps the shared shadow-copy root (TASK-233's start-up clean-up of old shadow copies, or a ShadowCopyHelper.TryDeleteCopy path) and removes this test's copy. Sibling flakes: TASK-266, TASK-320.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
