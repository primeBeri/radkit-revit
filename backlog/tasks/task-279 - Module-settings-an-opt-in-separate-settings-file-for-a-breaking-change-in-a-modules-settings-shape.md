---
id: TASK-279
title: >-
  Module settings: an opt-in separate settings file, for a breaking change in a
  module's settings shape
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T10:52:58Z'
updated_date: '2026-12-17T01:14:33Z'
labels:
  - should-v1
milestone: m-13
dependencies: []
priority: low
type: feature
ordinal: 41600
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner question (MANUAL-CHECKS §2 item 5, 2026-12-10): should each module version have its own settings file, or the shared file hold per-version overrides? A module has one settings.huml shared by every Revit year, and each year can run a different module version (an author can cap an old year with max-revit-version). Sharing is what users want for an unchanged preference, and decision-030 keeps keys a saving class lacks. The one unsafe case is a key whose type or meaning changes between versions: the old and new versions then undo each other's value on every save. docs/conventions/module-settings.md now tells authors to add a new key instead. This task is the escape hatch for an author who needs a clean break: an additive overload such as GetSettings<T>(string name) / SaveSettings<T>(T, string name) writing settings.{name}.huml, which an author can key by settings-schema version or by Revit year. It is a default-interface-member addition, so it can land in any minor after 1.0.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 IRadKitServiceProvider gains named GetSettings/SaveSettings overloads as default interface members, writing settings.{name}.huml beside settings.huml, with the name validated as a file name
- [x] #2 The unnamed methods keep using settings.huml, and the fakes in SDK.Testing support the named overloads
- [x] #3 module-settings.md shows when to use a named file (a breaking change in a class's shape) and when not to (the shared file is the default)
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
Self-approved under the owner's delegation (decision 2026-12-17: build for 1.0). Complex (SDK public surface, frozen at 1.0). Task 1 (TDD): IRadKitServiceProvider gains T GetSettings<T>(string name) and void SaveSettings<T>(T settings, string name) as default interface members answering as the unnamed ones do (defaults; a save does nothing). A name is 1-64 ASCII letters, digits, '-' or '_' (no dot, so never a path, '..' or an extension); null throws ArgumentNullException, any other bad name ArgumentException naming the rule, nothing read or written. Task 2: Core: ModuleSettingsStore takes its file name; RadKitServiceProvider validates and opens settings.{name}.huml beside settings.huml, one store per name. Task 3: SDK.Testing fake keeps one in-memory file per name, the unnamed one apart, and rejects what Core rejects (one Theory runs both). PublicAPI.Unshipped for SDK and SDK.Testing. Task 4: module-settings.md: when to use a named file (a breaking change in a class's shape, keyed by schema version or by Revit year) and when not. Verify: three years, format, docs; consumer-module check unaffected (additive DIMs). Review: Radberi-ProductionReadiness Pass 1.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Owner decision (2026-12-17, working through the decision tasks together): build it for 1.0. The named overloads join the public SDK surface frozen at 1.0 (TASK-131's baseline).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
IRadKitServiceProvider gains GetSettings<T>(string name) and SaveSettings<T>(T settings, string name), default interface members that read and write settings.{name}.huml beside settings.huml, for a clean break when a settings class must change a key's type or meaning while an older version of the module still serves another Revit year.

- Name rule: 1 to 64 ASCII letters, digits, '-' or '_' (never a path, a dot or an extension); case-insensitive, as NTFS is. Null throws ArgumentNullException, any other bad name ArgumentException naming the rule, before a file is touched. Core (internal ModuleSettingsName) and the SDK.Testing fake apply the same rule with the same message; one Theory runs both, since an InternalsVisibleTo across separately published packages would tie their versions.
- Core: ModuleSettingsStore takes its file name (its unreadable copies and temporary-file sweep follow it); RadKitServiceProvider makes a store per call (a store holds only paths).
- SDK.Testing: the fake keeps each named file as its own in-memory set of keys, and WithSettings(settings, name) seeds one.
- The default bodies keep nothing and do not check the name (documented, and pinned by a test); compatibility.md records the two members, the frozen path and the name rule (a 1.x Core may accept more names, never fewer); the design spec's interface sketch has them.
- module-settings.md: 'A named file, for a clean break': when and when not, and carrying old values across with a marker property (a file test would copy on every load under the fake).
- PublicAPI.Unshipped: two SDK members, three SDK.Testing members.

Tests: NamedModuleSettingsTests, 29 cases, red first (25 of 26 failing against stubs), then green; the case test was mutation-checked (fails with the fake's comparer set to Ordinal).
Verification: R25, R26 and R27 each 2251/2251 headless, 0 warnings, samples built, format exit 0, docs no issues. No Revit-bound path changed, so no in-Revit tier or smoke.
Review: Radberi-ProductionReadiness Pass 1, no Critical, 3 Important (migration advice, compatibility.md, a case test) and 4 Minor, all fixed; re-review PASS.
Drafts: DRAFT-002 (the fake's SaveSettings(null) throws NullReferenceException where Core throws ArgumentNullException) promoted to TASK-379, Bug Fixes, should-v1, ordinal 41900.
Learning capture: nothing to record; the fake/Core agreement is enforced by the shared Theory.
<!-- SECTION:FINAL_SUMMARY:END -->
