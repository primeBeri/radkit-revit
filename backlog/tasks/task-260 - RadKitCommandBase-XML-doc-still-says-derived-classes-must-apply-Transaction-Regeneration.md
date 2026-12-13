---
id: TASK-260
title: >-
  RadKitCommandBase XML doc still says derived classes must apply
  [Transaction]/[Regeneration]
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T23:35:36Z'
updated_date: '2026-12-11T14:33:00Z'
labels:
  - should-v1
milestone: m-20
dependencies: []
priority: low
ordinal: 33560
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-035. src/RadKit.Revit.SDK/RadKitCommandBase.cs:26-29 says derived classes must apply the attributes, but the base class carries both (:32-33) and module commands always run under Manual (03 CQ-46, TASK-035 AC#10). Fix the doc; IntelliSense shows it to module authors.
<!-- SECTION:DESCRIPTION:END -->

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
Triage (TASK-035 finishing): Mop-up, should-v1, Low. A public SDK doc comment that contradicts CQ-46; fix before the P3 freeze.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## Summary

`RadKitCommandBase`'s XML doc, which module authors see in IntelliSense, said derived classes must apply `[Transaction]` and `[Regeneration]`. That was wrong twice over:
- The base class already carries both attributes.
- A module command's own attributes are never read. Revit runs RAD·kit's proxy command (`RadKitProxy_NNNN`, fixed at Manual/Manual), which then runs the module's command (audit CQ-46).

The doc now says a module command needs neither attribute, that one it declares has no effect, and that every module command runs under Manual/Manual. It points at `IRevitCommandContext.RunTransaction`. The template's AGENTS.md and `HelloCommand` already said the same.

## Verification

- Standard verification on 2025, 2026 and 2027: 0 warnings (the new `cref`s resolve), 1734/1734 each, format clean.
- No Revit smoke: a doc comment only.
<!-- SECTION:FINAL_SUMMARY:END -->
