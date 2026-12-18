---
id: TASK-389
title: >-
  Proxy: a command whose module services fail to resolve says 'No active
  document'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-18T00:25:12Z'
updated_date: '2026-12-18T00:57:04Z'
labels:
  - bug
  - commands
  - should-v1
milestone: m-19
dependencies: []
priority: low
ordinal: 41960
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-350.01 (ProductionReadiness Pass 1). When CommandRegistry.TryGetModuleServices fails, the proxy leaves NullRevitCommandContext in place, so a command that reads Context reports 'No active document.' (or throws from Context.UiApplication) instead of saying its module's services are unavailable. Pre-existing; nothing runs either way, but the message misleads. Check the proxy path and give such a run an honest message or a logged warning.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A command whose module services fail to resolve gets a context or message that says so, not 'No active document.'
- [x] #2 An in-Revit test drives ResolveAndInitialize with the module's services missing and sees the failure (ResolveAndInitialize takes a UIApplication, so the test cannot be headless)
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
Standard, 1 task. Root cause: ResolveAndInitialize initialises a RadKitCommandBase only when its module's services resolve; otherwise the command runs with NullOutputChannel and NullRevitCommandContext, so it prints 'No active document.' to nowhere and returns Cancelled: a silent no-op. Fix: when the command needs initialising and the services are missing (or registered null), throw InvalidOperationException naming the module and button; Execute's catch already turns that into Result.Failed with '[RadKit] Command dispatch failed: …', which Revit shows, and logs the error. TDD red first: RibbonIntegrationTests.Dispatch_WithTheModulesServicesMissing_FailsInsteadOfRunningSilently (load the fixture module, RegisterModuleServices(guid, null)). Rules: commands.md, loader.md. Verify: fast loop, R25/R26/R27 build, in-Revit dispatch tests on 2026 (filtered), CI. Inline self-review.
<!-- SECTION:PLAN:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Found under TASK-350.01's review. The finding was worse than its title: when a RadKitCommandBase command's module services did not resolve, RadKitCommandProxy.ResolveAndInitialize skipped Initialize, so the command ran with NullOutputChannel and NullRevitCommandContext. It printed 'No active document.' to nowhere and returned Cancelled: a click that did nothing.

Fix: ResolveAndInitialize now throws InvalidOperationException naming the button and the cause ('its module's services are not registered. Reload the module or restart Revit.'). Execute's existing catch turns that into Result.Failed with '[RadKit] Command dispatch failed: …', which Revit shows, and logs the error. A plain IExternalCommand needs no services and runs as before.

Test: RibbonIntegrationTests.Dispatch_WithTheModulesServicesMissing_FailsInsteadOfRunningSilently, in Revit because ResolveAndInitialize takes a UIApplication. It failed first ('Expected InvalidOperationException, but was null') and also checks the plain command still resolves.

Verified: RibbonIntegrationTests 17/17 in Revit 2026; headless 2309/2309; 0 warnings on R25/R26/R27; format clean; CI on the PR. Nothing to record for learning: the test's comment explains the case.
<!-- SECTION:FINAL_SUMMARY:END -->
