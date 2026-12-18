---
id: TASK-391
title: >-
  Module template: a headless guard that module.huml's assembly and entry-type
  match the built assembly
status: Done
assignee:
  - '@claude'
created_date: '2026-12-17T22:44:31Z'
updated_date: '2026-12-18T02:22:17Z'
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
- [x] #1 The template's Tests project has a headless fact that module.huml's assembly equals the built DLL's name and entry-type is a type implementing IRadKitModule, read through System.Reflection.Metadata (no type load), seen failing on each misspelling
- [x] #2 A second fact checks every manifest command names a command class in the module assembly, seen failing on a misspelt command
- [x] #3 Test-ModuleTemplate.ps1 runs both on every year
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
Self-approved (overnight delegation). One Standard task, TDD: 1) Add ManifestTests.cs to radkit-family's Tests project: module.huml (copied beside the test binary) read for assembly, entry-type and every command; the module assembly (located through HelloLogic) read with System.Reflection.Metadata, so no module type loads (load wall). Facts: assembly equals the built DLL's file name; entry-type is a top-level type implementing RadKit.Revit.SDK.IRadKitModule, itself or through a base of its own assembly; every command is a type in the assembly. Messages say what to fix. 2) Red: in a generated repository (Test-ModuleTemplate -Keep), misspell each field and see its fact fail; green on the real one. 3) Test-ModuleTemplate on 2026, then CI's every-year template job. No Test-ModuleTemplate.ps1 change (it already runs the generated tests). Rejected: an SDK build-time check (RADKIT00x): only the assembly name is knowable before compile; entry-type and commands need the built types, and the SDK targets are frozen surface. 4) Inline self-review against templates.md and testing.md.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-18 (Claude): ManifestTests.cs added to radkit-family's Tests project (the sub-module template takes it through its Tests/** source); module.huml is copied beside the test binary; README says what it checks. Test-ModuleTemplate -Years 2026: every check passed (family Main and Export, standalone Tidy; format clean). Red, in the kept standalone repository: baseline 8/8; assembly misspelt -> only TheManifestsAssembly_IsTheBuiltModuleAssembly fails ('module.huml's assembly is "Acme.Modules.Tidyy.dll", but the module builds Acme.Modules.Tidy.dll.'); entry-type misspelt -> only the entry fact ('is not a type in … give its full name'); entry-type set to a command class -> 'does not implement RadKit.Revit.SDK.IRadKitModule'; a command misspelt -> only EveryButtonsCommand_IsATypeInTheAssembly, naming it. No Test-ModuleTemplate.ps1 change: it already runs every generated Tests project, so AC#3 holds unchanged; the other years run in CI's module-template job. Learning capture: nothing to record (the test is the enforcement).
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-18T02:09:44Z

---

Triage 2026-12-18 (Claude, overnight delegation): should-v1 in RV1-G Author Onramp, ordinal 41980. A misspelt manifest identity builds and passes, then loads in Error only in Revit; the pyRevit family's facts show the fix is headless and small. Not must-v1: an author sees the Error state at their first Revit run.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The module templates now generate ManifestTests, a headless guard on module.huml: its assembly is the built DLL, its entry-type is a type implementing IRadKitModule (itself or through a base of its own assembly), and every button's command is a type in the assembly. RAD·kit reads these only in Revit, so before this a misspelling built and passed, then loaded the module in Error or failed on the click. The assembly is read with System.Reflection.Metadata, so no module type loads and the load wall holds. Proven red per field in a generated repository and green on all three shapes (family, sub-module, standalone) by Test-ModuleTemplate on 2026; CI runs every year. Ported from the pyRevit family's facts (DRAFT-002).
<!-- SECTION:FINAL_SUMMARY:END -->
