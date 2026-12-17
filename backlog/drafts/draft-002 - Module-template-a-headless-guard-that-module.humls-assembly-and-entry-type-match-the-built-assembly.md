---
id: DRAFT-002
title: >-
  Module template: a headless guard that module.huml's assembly and entry-type
  match the built assembly
status: Draft
assignee: []
created_date: '2026-12-17T22:44:31Z'
labels: []
dependencies: []
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-129 (ProductionReadiness Pass 1, M4). The radkit-family template's headless tests don't check module.huml's identity fields: a misspelt assembly or entry-type builds and passes, then the module loads in Error, which only a Revit run shows. The pyRevit family added a fact that reads both from the manifest and checks them against the built assembly's metadata (System.Reflection.Metadata, no type load, so it stays on the headless side of the RevitAPI wall): assembly equals the DLL's file name; entry-type is a TypeDefinition implementing IRadKitModule. Seen failing on both misspellings. Same for the command names (the family's EveryManifestCommand_IsACommandClassInTheModuleAssembly). Carry both into the template's Tests project.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
