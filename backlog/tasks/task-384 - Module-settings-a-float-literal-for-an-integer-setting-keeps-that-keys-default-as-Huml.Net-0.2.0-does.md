---
id: TASK-384
title: >-
  Module settings: a float literal for an integer setting keeps that key's
  default, as Huml.Net 0.2.0 does
status: Done
assignee:
  - '@claude'
created_date: '2026-12-17T19:48:25Z'
updated_date: '2026-12-17T22:47:43Z'
labels:
  - bug
  - should-v1
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 41930
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner decision 2026-12-17 (MANUAL-CHECKS item 3, answer B, for consistency): SettingsTree (src/RadKit.Revit.Core/Services/SettingsTree.cs, ToNumber) still binds a whole float such as 3.0 or 1e3 to an integer property, and refuses only a fractional one (3.5). Huml.Net 0.2.0 refuses any literal with a decimal point or exponent for an integer type, as System.Text.Json does, and RAD·kit's manifest and config.huml reads follow it (TASK-153, HumlValueErrorTests). SettingsTree binds per key, so the change is local: the key keeps its default and the existing per-key warning says why; the module's other settings still load. The untyped tree keeps the distinction (an integer literal reads as long, a float as double). SaveSettings writes an integer as an integer, so only a hand-edited file is affected. Settings contract: decision-030.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A settings file with an integer key written as 3.0 or 1e3 loads with that key at its default and a warning naming the key, and the module's other keys load; seen failing first
- [x] #2 A fractional value (3.5) keeps behaving as today (refused, default kept), and float, double and decimal targets still accept 3.0
- [x] #3 docs/conventions/module-settings.md says how numbers bind, if it describes it
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Done test-first: ModuleSettingsStoreTests.AFloatLiteralForAnIntegerSetting_KeepsThatDefault_WithAWarning_AndTheRestLoads (3.0, 1e3, 3.5, -0.0 on int, int? and long) was red on master for the four whole values; AWholeFloatLiteral_StillLoadsIntoAFloatingPointOrDecimalSetting guards double/decimal. SettingsTree.ToNumber refuses any finite double or decimal for an integer target; nan/inf keep their overflow path and reason. The reason names the form, not the value (a parsed 3.0 prints as 3). Guide: module-settings.md gains an Integers bullet; the huml-dotnet skill line is updated. Tiers: headless only; the change is Revit-free and touches no start-up, ribbon or SDK API.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A module setting of an integer type now takes an integer literal only, as Huml.Net 0.2.0 and System.Text.Json do (owner's choice, 2026-12-17). SettingsTree.ToNumber refuses any finite double or decimal for an integer property: a hand-written 3.0, 1e3 or -0.0 keeps that key's default with the per-key warning, as 3.5 already did, and the module's other settings still load. float, double and decimal settings take either form; nan and inf keep their overflow reason. The warning names the form, not the value, since a parsed 3.0 prints as 3. SaveSettings never writes such a value, so only hand-edited files change. Docs: module-settings.md (Integers), the huml-dotnet skill, the HUML history. Verification: test-first theory red on master; R25/R26/R27 0 warnings, 2,309/2,309 headless each; CI 8/8 after a rerun. Headless only: Revit-free, no start-up, ribbon or SDK API change. Follow-ups found on CI: TASK-385, TASK-386 (timing tests on the 2025 runner). PR #110 (009b481).
<!-- SECTION:FINAL_SUMMARY:END -->
