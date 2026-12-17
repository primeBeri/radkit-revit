---
id: TASK-279
title: >-
  Module settings: an opt-in separate settings file, for a breaking change in a
  module's settings shape
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-10T10:52:58Z'
updated_date: '2026-12-17T00:55:53Z'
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
- [ ] #1 IRadKitServiceProvider gains named GetSettings/SaveSettings overloads as default interface members, writing settings.{name}.huml beside settings.huml, with the name validated as a file name
- [ ] #2 The unnamed methods keep using settings.huml, and the fakes in SDK.Testing support the named overloads
- [ ] #3 module-settings.md shows when to use a named file (a breaking change in a class's shape) and when not to (the shared file is the default)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Self-approved under the owner's delegation (decision 2026-12-17: build for 1.0). Complex (SDK public surface, frozen at 1.0). Task 1 (TDD): IRadKitServiceProvider gains T GetSettings<T>(string name) and void SaveSettings<T>(T settings, string name) as default interface members answering as the unnamed ones do (defaults; a save does nothing). A name is 1-64 ASCII letters, digits, '-' or '_' (no dot, so never a path, '..' or an extension); null throws ArgumentNullException, any other bad name ArgumentException naming the rule, nothing read or written. Task 2: Core: ModuleSettingsStore takes its file name; RadKitServiceProvider validates and opens settings.{name}.huml beside settings.huml, one store per name. Task 3: SDK.Testing fake keeps one in-memory file per name, the unnamed one apart, and rejects what Core rejects (one Theory runs both). PublicAPI.Unshipped for SDK and SDK.Testing. Task 4: module-settings.md: when to use a named file (a breaking change in a class's shape, keyed by schema version or by Revit year) and when not. Verify: three years, format, docs; consumer-module check unaffected (additive DIMs). Review: Radberi-ProductionReadiness Pass 1.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Owner decision (2026-12-17, working through the decision tasks together): build it for 1.0. The named overloads join the public SDK surface frozen at 1.0 (TASK-131's baseline).
<!-- SECTION:NOTES:END -->
