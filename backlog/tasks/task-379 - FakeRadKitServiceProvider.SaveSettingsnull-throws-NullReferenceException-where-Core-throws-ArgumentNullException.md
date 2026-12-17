---
id: TASK-379
title: >-
  FakeRadKitServiceProvider.SaveSettings(null) throws NullReferenceException
  where Core throws ArgumentNullException
status: Done
assignee:
  - '@claude'
created_date: '2026-12-17T01:05:05Z'
updated_date: '2026-12-17T02:24:30Z'
labels:
  - should-v1
milestone: m-19
dependencies: []
priority: low
ordinal: 41900
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-279 (ProductionReadiness Pass 1). Core's ModuleSettingsStore.Save calls ArgumentNullException.ThrowIfNull(settings); the SDK.Testing fake's SaveSettings(null) (and the new named overload, which also leaves an empty entry for the name) throws NullReferenceException from JsonSerializer.SerializeToNode(...)!. The interface's SaveSettings docs do not document ArgumentNullException for settings either. Fix: the fake throws ArgumentNullException as Core does, and the SDK XML docs name it; a shared test runs both.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 FakeRadKitServiceProvider.SaveSettings(null) and SaveSettings(null, name) throw ArgumentNullException naming settings, as Core does, and store nothing
- [x] #2 The SDK XML docs of both SaveSettings overloads name ArgumentNullException for a null settings object
- [x] #3 One test runs Core and the fake against a null settings object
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
1. Shared test in NamedModuleSettingsTests: Core and the fake both throw ArgumentNullException (ParamName settings) for SaveSettings(null) and SaveSettings(null, name), and store nothing; run it red.
2. Fake: ArgumentNullException.ThrowIfNull(settings) in Overlay, and in the named overload after CheckName (Core checks the name first) and before the entry is created.
3. SDK XML docs of both SaveSettings overloads name the exception; module-settings.md's test-doubles bullet says so.
4. Standard verification on 2025/2026/2027; inline self-review (one Standard task).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (Claude, TASK-279 finish): Bug Fixes, should-v1. A test double that throws a different exception than Core lets an author's test pass where Revit fails; the fix is small and non-breaking, and the docs should name the exception before the 1.0 freeze.

Red first: the shared test failed with NullReferenceException where ArgumentNullException was expected (fake, unnamed overload). Green after the fix: NamedModuleSettingsTests 30/30. A cref to ArgumentNullException in the fake's XML doc is ambiguous there (CS0419); written as System.ArgumentNullException. No public API change (docs and the fake's behaviour only), so no PublicAPI lines.

Verification (master 92867d9 + this fix): locked restore, warning-clean build and headless suite on Release R25/R26/R27, 2278/2278 each; AlphaModule/BetaModule built on each year; dotnet format verify and the docs build clean. No Revit tier: the change is the headless test double and XML docs. Inline self-review against testing.md and module-settings.md: nothing found. Learning capture: nothing to record (the shared Core-and-fake test enforces the rule).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
FakeRadKitServiceProvider.SaveSettings now rejects a null settings object as Core does: ArgumentNullException naming settings, nothing stored. The named overload checks the name first, as Core does. Before this, the fake threw NullReferenceException (unnamed) or stored a null entry (named), so a module author's test could pass where Revit fails.

- Fake: ThrowIfNull(settings) in Overlay and in the named overload, after CheckName.
- SDK XML docs: both SaveSettings overloads name ArgumentNullException for a null settings object (no public API change, so no PublicAPI lines).
- docs/conventions/module-settings.md: the test-doubles bullet says so.
- Test: ANullSettingsObject_IsRejected_ByCoreAndTheFake_AndNothingIsStored runs Core's provider and the fake through both overloads; seen failing first (NullReferenceException).

Verification: R25/R26/R27 build with zero warnings, headless 2278/2278 on each, samples, format, docs. No drafts.
<!-- SECTION:FINAL_SUMMARY:END -->
