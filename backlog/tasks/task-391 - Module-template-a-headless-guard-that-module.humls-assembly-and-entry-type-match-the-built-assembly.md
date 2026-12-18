---
id: TASK-391
title: >-
  Module template: a headless guard that module.huml's assembly and entry-type
  match the built assembly
status: To Do
assignee: []
created_date: '2026-12-17T22:44:31Z'
updated_date: '2026-12-18T02:09:44Z'
labels:
  - should-v1
  - template
milestone: m-13
dependencies: []
type: feature
ordinal: 41980
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-129 (ProductionReadiness Pass 1, M4). The radkit-family template's headless tests don't check module.huml's identity fields: a misspelt assembly or entry-type builds and passes, then the module loads in Error, which only a Revit run shows. The pyRevit family added a fact that reads both from the manifest and checks them against the built assembly's metadata (System.Reflection.Metadata, no type load, so it stays on the headless side of the RevitAPI wall): assembly equals the DLL's file name; entry-type is a TypeDefinition implementing IRadKitModule. Seen failing on both misspellings. Same for the command names (the family's EveryManifestCommand_IsACommandClassInTheModuleAssembly). Carry both into the template's Tests project.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The template's Tests project has a headless fact that module.huml's assembly equals the built DLL's name and entry-type is a type implementing IRadKitModule, read through System.Reflection.Metadata (no type load), seen failing on each misspelling
- [ ] #2 A second fact checks every manifest command names a command class in the module assembly, seen failing on a misspelt command
- [ ] #3 Test-ModuleTemplate.ps1 runs both on every year
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-18T02:09:44Z

---

Triage 2026-12-18 (Claude, overnight delegation): should-v1 in RV1-G Author Onramp, ordinal 41980. A misspelt manifest identity builds and passes, then loads in Error only in Revit; the pyRevit family's facts show the fix is headless and small. Not must-v1: an author sees the Error state at their first Revit run.

---
<!-- COMMENTS:END -->
