---
id: TASK-108
title: >-
  Bring the design spec in line with shipped behaviour (.NET runtimes,
  compatibility gates, config, error routing)
status: Done
assignee:
  - '@claude'
created_date: '2026-07-04T16:41:00Z'
updated_date: '2026-12-13T03:59:34Z'
labels:
  - docs
  - route-to-v1
  - should-v1
milestone: m-22
dependencies: []
priority: medium
type: docs
ordinal: 41000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Why: CLAUDE.md calls docs/superpowers/specs/2026-03-16-rad-revit-plugin-system-design.md the full design spec, so agents and contributors rely on it, but it contradicts shipped behaviour (V1-41). Drift found on 2026-12-06:

- :48 "Revit 2026 = .NET 9"; :53 Core multi-targets net8/net9; :63 module multi-target net9. Every project targets net8.0-windows, and 2025.5/2026.5 run it on .NET 10 (.claude/rules/build.md:25).
- :286 the loader scans %APPDATA%/RadKit/Revit/2025/Modules, but the default is {year} (CoreConfig.cs:62). The running year comes from ControlledApplication.VersionNumber, passed through the ModuleLoader constructor.
- :289 step b lists only min-core and min/max Revit. Add the RevitAPI-major gate (TASK-127), state that a malformed min-core-version is a hard load error (versioning.md:87-89), and link ModuleCompatibilityGate and docs/conventions/versioning.md.
- :557-560 the config sample has no year scoping and keeps the deprecated store-url. Point to docs/conventions/core-config.md.
- :594 "shown via TaskDialog". RadKitCommandBase failures go to the Output window with a traceback (RadKitCommandProxy.cs:116-124); plain IExternalCommand and pre-instantiation failures still return Result.Failed with a message that Revit shows (:126-131). Describe both paths.
- :602 "skipped with a log warning". Gates hard-fail to ModuleState.Error and name both versions (versioning.md:80-93).
- :70 and the store sections describe the Post-v1 store; mark them as such.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Searching the spec for ".NET 9" and "net9.0" finds nothing.
- [x] #2 The gate sections describe Error-state behaviour, name every load gate (min/max Revit, min-core including the malformed-value hard fail, RevitAPI major, plus the SDK-reference gate once V1-05's task lands), state where the running year comes from, and link ModuleCompatibilityGate and docs/conventions/versioning.md.
- [x] #3 The config, paths and error-routing sections match docs/conventions/core-config.md and the code: year-scoped Modules default, no store-url, RadKitCommandBase failures to the Output window with a traceback, and plain IExternalCommand failures to Revit's failure message.
- [x] #4 Store and catalogue sections are marked Post-v1.
- [x] #5 A status line at the top names the commit the spec was last checked against.
- [x] #6 The spec's Module Store and Updater sections (:502, :530, :560) carry a superseded note pointing to docs/decisions/2026-07-05-update-sources-model.md (04 E-09).
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Self-approved (owner delegation); one Standard docs task, inline review against versioning.md, core-config.md, installation.md, build.md and the proxy's catch. The task predates decision-023, so the target becomes net10.0 (not net8).
<!-- SECTION:PLAN:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:48Z

---

P0b backlog rewrite (2026-12 audit): update (widened to V1-41; 06 AC#6), m-7 -> RV1-I. Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The design spec now agrees with what ships, and says where it does not apply.

- **Status line:** names the commit it was checked against, and says `docs/conventions/` wins on any disagreement.
- **Frameworks (AC#1):** no .NET 9 or net9 anywhere. Every project is `net10.0-windows`, and the Bootstrap is `net8.0-windows` on 2025/2026 (decision-023). The year comes from per-year build configurations, not multi-targeting, and the module-versioning text describes the template's per-year configurations.
- **Gates (AC#2):** the loading flow names every gate: Revit year bounds; `min-core-version`, where a malformed value is a load error; RevitAPI major; and the SDK reference. A failure is `Error` with a message naming both values. The flow says the running year comes from `ControlledApplication.VersionNumber` via the `ModuleLoader` constructor, and links `ModuleCompatibilityGate`'s rules in versioning.md. "Skipped with a log warning" is gone.
- **Config, paths and errors (AC#3):** the modules default is `{year}`-scoped, the config sample defers to core-config.md, and there is no store-url. Command errors have two paths: `RadKitCommandBase` writes a traceback to the Output window, while a plain `IExternalCommand` or a pre-creation failure returns `Result.Failed` with Revit's message.
- **Post-v1 and superseded (AC#4, AC#6):** store filtering, the store dialog and the registry are marked Post-v1. The Module Store & Updater, Update Flow and Core Configuration sections carry superseded notes pointing to the update sources model or core-config.md. The tech-decisions table matches.
- **Also:** the icon section says no build step runs the Icon Helper; icons are committed PNGs, copied by the module payload.

Every relative link resolves.
<!-- SECTION:FINAL_SUMMARY:END -->
