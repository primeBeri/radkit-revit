---
id: TASK-336
title: >-
  A release that throws after OnUnload leaves record.Module set, so the backstop
  release gives the module OnUnload twice
status: Done
assignee:
  - '@claude'
created_date: '2026-12-13T00:01:44Z'
updated_date: '2026-12-16T08:17:14Z'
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

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A release that throws after OnUnload never gives the module OnUnload again: Disable, Retry and Reload Modules leave its count at 1 (headless)
- [x] #2 A release that throws every time never escapes Disable, Retry or Reload Modules; Update and Remove use the same guarded release (headless)
- [x] #3 A Retry whose release throws loads nothing beside the unreleased ALC and leaves the module needing a restart (headless)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Task 1 (Standard, TDD): ShutDownAndInitiateUnload takes record.Module into a local and nulls it before OnUnload; new TryReleaseErrorInstance(record, caller) guards the five backstops (ReloadAll, Retry, UpdateInactiveModule, Disable, Remove), logs, and on a failure that leaves the ALC sets RestartRequiredReason (UnreleasedLoadReason); Retry stops when its release fails. Tests: a module whose OnUnload subscribes a throwing handler to its ALC's Unloading event (Unload raises it before changing state), once or every time; red 7/7 before (OnUnload count 2, the throw escaping). The handler is disarmed first in Dispose, as an ALC alive at process exit raises Unloading. Minor call: the UnloadHistory failedLoad wording (also in the description) is left: after an OnRevitStartup throw the module did throw, and only the sync case is imprecise. Rule: loader.md is over its 8 KB budget, so the 'call only through the guards' note is on ReleaseErrorInstance's doc instead. Task 2: validation R25/R26/R27 + format; in-Revit tier R26 (the real unload goes through the changed frame). Review: inline against loader.md. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Validation: R25/R26/R27 0 warnings, headless 2091/2091 each (floor 2091); format clean. In-Revit tier R26: 70/70 (the real unload goes through the changed frame; collection legs pass). Inline self-review against loader.md (the NoInlining frame rule holds: the module local lives only in ShutDownAndInitiateUnload, which returns before the wait). Learning capture: the guard note is on ReleaseErrorInstance's doc (loader.md over budget). No drafts.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A module whose release fails part-way is no longer given `OnUnload` twice. The failure also no longer escapes Disable, Retry or Reload Modules.

## What changed
- **The fault.**
  - `ShutDownAndInitiateUnload` ran `record.Module?.OnUnload()` before `InitiateUnload` cleared `record.Module`.
  - If `InitiateUnload` then threw, the module stayed in Error, still holding its instance. Possible throwers: the WPF cache scrub, `Assemblies`, or `Unload` itself, whose `Unloading` handlers run before its state changes.
  - Every backstop release then called `OnUnload` a second time. If the throw was deterministic, it escaped the command, because the five backstop calls weren't guarded: Disable, Retry, Reload Modules, the inactive update, and Remove.
- **The fix.**
  - **OnUnload at most once.** `ShutDownAndInitiateUnload` takes the instance into a local, inside its `NoInlining` frame, and clears `record.Module` *before* `OnUnload`.
  - **Guarded backstops.** All five call the new `TryReleaseErrorInstance(record, caller)`. A release that throws is logged, and if its load context is still loaded, the record gets a restart-required reason, so Retry and Enable refuse it until a restart.
  - **Retry.** One whose release fails loads nothing beside the old context, and says why.
  - **Doc.** `ReleaseErrorInstance` now says to call it only through `ReleaseAfterFailure` or `TryReleaseErrorInstance`. This went in the doc comment, not `loader.md`, because that rule file is over its 8 KB budget.
- **Minor call: diagnostics wording left as is.** The task also flags `UnloadHistory` recording `failedLoad: true` for a release after an `OnRevitStartup` or ribbon-sync failure. After an `OnRevitStartup` throw, the "expected after a module throws" wording is accurate; only the sync case is imprecise. It is diagnostics text only, so I left it.

## Tests
- **The test module.** Seven headless tests use a module whose `OnUnload` subscribes a throwing handler to its own load context's `Unloading` event, so the real `Unload()` throws after `OnUnload` has run.
- **OnUnload once:** a one-off throw, then Disable, Retry or Reload Modules. The first instance's `OnUnload` count stays 1.
- **No escape:** a throw every time, then Disable, Retry or Reload Modules. Nothing escapes, and the count stays 1.
- **A Retry whose release throws:** no second instance is created, the warning says to restart, and the module is classified RestartRequired.
- All seven were red before the change: the count was 2, or the throw escaped.
- **Test-host safety.** The fixture turns the handler off first in `Dispose`. A load context still alive at process exit raises `Unloading`, and an armed handler would crash the test host.
<!-- SECTION:FINAL_SUMMARY:END -->
