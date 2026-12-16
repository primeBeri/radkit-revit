---
id: TASK-336
title: >-
  A release that throws after OnUnload leaves record.Module set, so the backstop
  release gives the module OnUnload twice
status: To Do
assignee: []
created_date: '2026-12-13T00:01:44Z'
updated_date: '2026-12-16T03:40:35Z'
labels:
  - bug
  - loader
  - post-v1
milestone: m-20
dependencies: []
priority: low
type: bug
ordinal: 90340
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-329 (Pass 1, out of scope). ShutDownAndInitiateUnload runs record.Module?.OnUnload() before InitiateUnload nulls record.Module; if InitiateUnload then throws (WpfAssemblyCacheScrubber.Release, LoadContext.Assemblies, Unload), the module stays in Error holding its instance, and the backstop (ReloadAll's loop, RetryFromError's ReleaseThenLoad, DisableModule) calls ReleaseErrorInstance again: a second OnUnload, and a deterministic throw then escapes ReloadAll, Disable or Retry, which call it unguarded. Fix: take the module into a local inside the NoInlining frame and null record.Module before OnUnload; wrap the backstop calls as ReleaseAfterFailure does. Also: UnloadHistory records failedLoad: true for a release after an OnRevitStartup or sync failure, whose OnLoad returned (diagnostics wording only). Pre-existing since TASK-271/293.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
