---
id: TASK-312
title: >-
  A module that has shown its own WPF window class cannot unload in-session:
  WPF's process-wide caches pin its ALC
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T07:32:04Z'
updated_date: '2026-12-12T12:57:14Z'
labels:
  - bug
  - loader
  - should-v1
milestone: m-19
dependencies: []
priority: medium
ordinal: 33365
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-223 (2026-12-11). After a module has shown **its own WPF window class**, its next unload can't finish, and the module stays loaded until Revit restarts. An in-session update or reload of it is then staged for a restart, and the module shows Error. No data is lost.

## Evidence (Revit 2026.5, 2026-12-11)
- **The repro, a scratch leg** (`leg312.ps1`):
  - Beta's Info Panel window is opened and closed. The close is a Win32 `WM_CLOSE`, so no UI Automation touches the window.
  - Then Module Management › Install from file installs a newer Beta.
  - The first attempt times out.
  - A second attempt about 15 s later is still held, even with a GC wait re-run first (an experiment).
  - So the pin is **permanent, not transient**.
- **A heap dump at that point:**
  - Beta's `ModuleLoadContext` is stuck in Unloading, and no Beta objects remain on the heap.
  - Its `LoaderAllocator` is rooted by two of WPF's process-wide static caches:
    1. A `Dictionary<object, AssemblyName>` that holds Beta's `RuntimeAssembly`. It is one of the `SafeSecurityHelper._assemblies` copies that `WpfAssemblyCacheScrubber` clears (PresentationFramework's copy has no such field). So WPF **re-adds** the assembly after the scrub, which runs once before `Unload()`, while the dying assembly is still loaded.
    2. `GlobalEventManager`'s `DTypeMap`, which holds the `DependencyObjectType` of `BetaModule.BetaWindow`. That is a module-defined `Window` subclass; WPF caches class listeners per type when routed events pass through an instance of it. This is a **type** cache, which TASK-122's scrubber (assembly caches only) never covered.
- **An earlier reading was wrong.** On TASK-223 and in an earlier note here, I read the first dump as "collects within seconds". It wasn't: its 7 allocators were the other five modules plus the old and the new Beta. The reload that "unloaded again" was the new copy, which had never shown the window.

## Options (an owner decision)
- **(A) Extend the scrubber to WPF's type caches,** and scrub again between GC passes.
  - Caches: the `GlobalEventManager` DTypeMaps, `DependencyObjectType`'s map, `DependencyProperty` metadata maps, and any others the dump shows.
  - Risk: it is private reflection, and each WPF update can move it (TASK-152 logs a missing field).
  - Cost: iterative, one dump and one `gcroot` per cache found.
- **(B) Accept it and say so.**
  - The timeout message names the cause: "a window this module showed keeps it loaded until Revit restarts".
  - The update stays staged as today, and the SDK docs say it.
- **(C) SDK guidance: modules don't subclass WPF types.**
  - Modules build windows in code from plain `Window` and SDK or Core types, so no module `DependencyObjectType` exists.
  - The assembly cache is also scrubbed again at the end of the wait.
  - First, a probe confirms that a module showing a plain `Window` unloads.

## The shelved experiment
- Branch `fix/task-312-transient-unload`, local and unpushed (worktree `RadKit-s88`).
- It has a self-healing retry and a GC recheck, built on the disproved "transient" premise.
- Discard it, unless the chosen option reuses a piece of it.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The owner's choice between options A, B and C (Description) is recorded on the task or in a decision
- [x] #2 Under the chosen option, the TASK-312 leg (a module's own window shown, then Install from file of a newer version) behaves as decided on 2025, 2026 and 2027, and is encoded under tools/smoke
- [x] #3 The unload-timeout message names the real cause when a module's window type is what pins it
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
Owner decision (AC#1): C plus B, 2026-12-11.
1. Probe (in Revit 2026, the repro leg): Beta's BetaWindow subclass becomes a plain Window built by a factory. Expect the in-session update to apply after the window was shown. If not, add a second WPF assembly-cache scrub during the GC wait (the first runs before Unload, and WPF re-adds the still-loaded assembly) and re-probe. If a plain Window still pins, stop and report (C disproved).
2. B: after an unload timeout, a read-only reflection check of WPF's DependencyObjectType registry finds module-defined WPF classes; the record keeps the cause, and the update, Error note and retry refusal name it ('a window this module showed (Type) keeps it loaded until Revit restarts'). Headless tests.
3. C: guidance in the module template (content AGENTS.md, README) and docs/conventions; one rule line in AGENTS.md for agents; Beta is the worked example.
4. tools/smoke/legs/task-312.ps1 encodes the leg; run on 2025, 2026, 2027 (AC#2).
5. Standard verification, in-Revit tier, Production Readiness review, learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-11, under the owner's standing delegation:
- **First design: self-healing retry.** A timed-out unload refuses only while its ALC lives; Update applies once it has collected. The headless tests passed, but only because the test helper ran a GC.
- **In Revit, the second attempt was still refused.**
- **Second change: a GC recheck** in the loader before deciding. Still held about 15 s later.
- **A heap dump then showed the real cause:** permanent WPF cache roots (see Description).
- **Stopped** under the three-failed-fixes rule. The decision between options A, B and C is the owner's, and is listed in `MANUAL-CHECKS.md`.
- **The master deploy for 2026 was restored** after the experiments. The dumps were deleted after analysis.

Owner decision 2026-12-11: C plus B. C: module-author guidance to build windows from a plain Window in code, not a Window subclass (first prove with a probe that such a module unloads, plus the second clean-up pass); put it in the module template's guidelines (content AGENTS.md / docs) and reference it from this repository's agent instructions as a rule for agents. B: the update/reload message says plainly that a window this module showed keeps it loaded until Revit restarts, for modules that do not follow C.

Implementation (2026-12-12):
- Probe: on 2026, with the plain-Window Beta, the in-session update applied on the first attempt. Option C held, so no second scrub pass was needed (a minor call: the subclass timed out every time in the 2026-12-11 control runs).
- B: WpfTypeCachePins reads DependencyObjectType.DTypeFromCLRType under its _lock, by reflection, in a NoInlining callee, only after the wait has failed. It keeps names only. ErrorRecovery.WpfClassCause is the one wording for the update message, the note, the refusal and the reload warning.
- C: BetaWindow.Create builds a plain Window. The rule is in the template AGENTS.md, AGENTS.md, wpf.md, loader.md, the CodeSimplification skill and the review agent. NoSampleModuleOrTemplateDefinesAWpfSubclass enforces it.
- Leg 312-1 (tools/smoke/legs/task-312.ps1, RC-03 step 4) PASSES on 2025, 2026 and 2027, with 10 checks each.
- Negative control with the subclass Beta, on all three years: the leg fails. The outcome and the log name BetaModule.BetaWindow, and the cleanup and year rows PASS.
- In-Revit tier on 2026.5: 56/56.
- Review: Pass 1 found no Critical issues and two Important ones (the leg's cleanup, the note's instruction). Both were fixed, along with the Minors. The re-check passed, and its nit was applied.
- The review's out-of-scope question (handlers and bindings) became TASK-325: should-v1, Bug Fixes.
- The design spec's module-XAML passage is historical and already superseded by wpf.md; it was left unchanged.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## TASK-312: a module that showed its own WPF window class can't unload in session

**Root cause.** WPF registers every `DependencyObject` class it uses in process-wide statics and never removes it: `DependencyObjectType`'s registry, and `GlobalEventManager`'s per-type maps. A module that defines its own window class (Beta's `class BetaWindow : Window`) and shows it can therefore never unload its collectible ALC. Its in-session update or reload times out and waits for a restart. There's no safe way to release these type caches.

**The owner chose C plus B.**

**C, the guidance:** module windows are a plain `new Window { ... }` built in code, never a subclass of a WPF type.
- BetaModule follows it: `BetaWindow.Create` is a factory.
- The template's `AGENTS.md` tells module authors (and adds WPF control libraries a module ships itself).
- Agents get it from AGENTS.md, `wpf.md`, `loader.md`, the simplification skill and the review agent.
- `NoSampleModuleOrTemplateDefinesAWpfSubclass` fails on a WPF subclass in a sample module or the template. It catches `FluentWindow`, generics, primary constructors, a base list on the next line, and the other `DependencyObject` bases.

**B, naming the cause:** when an unload times out, `WpfTypeCachePins` reads WPF's type registry by reflection, under WPF's own lock. The read is done in a `NoInlining` callee, only after the wait has failed, and keeps names only, so it can't pin the ALC. `ErrorRecovery.WpfClassCause` names the classes WPF holds in four places: the update message, the row's note (in place of the generic leak note), the retry refusal and the reload warning.

**Smoke leg 312-1** (`tools/smoke/legs/task-312.ps1`, indexed in RC-03): it builds Beta, shows and closes its window, then installs a copy one patch version up through Module Management › Install from file.

### Test plan
- Standard verification on 2025, 2026 and 2027: 0 warnings, the headless suite all green, format clean (after the review fixes).
- In-Revit tier on 2026.5: 56/56.
- Revit smoke leg 312-1: **PASS on 2025, 2026 and 2027**. The update applies in session, there's no unload timeout, and nothing is left over.
- Negative control on all three years, with the old subclass Beta: the leg fails as it should. The Install from file outcome and the log name `BetaModule.BetaWindow` ("WPF holds on to a class from its assemblies for the rest of the session…"). The leg's cleanup and the year row still PASS on that failure path.
- New headless tests:
  - The real registry read (`WpfTypeCachePinsTests`).
  - The message, note, refusal and reload warning.
  - The plural form.
  - A clean unload never reads the registry.
  - The fresh copy starts clear.
  - The convention test and its pattern cases.
  - A mutation check: with detection turned off, the loader test fails.
- No manual checks are owed.
<!-- SECTION:FINAL_SUMMARY:END -->
