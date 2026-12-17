---
id: TASK-387
title: >-
  A module's in-Revit tests fail while that module is deployed for the same
  year: a non-collectible assembly may not reference a collectible one
status: To Do
assignee: []
created_date: '2026-12-17T22:37:50Z'
updated_date: '2026-12-17T22:54:56Z'
labels:
  - bug
  - should-v1
milestone: m-19
dependencies: []
priority: high
type: bug
ordinal: 41970
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-129 (template move of the pyRevit family, local SDK 0.9.1-local.2, RAD·kit master 009b481). The family's in-Revit test (RevitCommandRunner.Run on FindLoadedAssembliesCommand, the template's RevitTests project) failed on Revit 2025.5, 2026.5 and 2027.3 in 2-5 ms: System.IO.FileLoadException for the module assembly, inner System.NotSupportedException 'A non-collectible assembly may not reference a collectible assembly', at the test method's first use of a module type. With the module's deployed folder (%APPDATA%\RadKit\Revit\{year}\Modules\<module>) moved aside, the same build passed on all three years (1/1). So when the installed RAD·kit has loaded the module into its collectible module context at start-up, the test assembly (ricaun.RevitTest loads it with Assembly.LoadFile, not collectible) binds its module reference to that collectible copy instead of the one in its own bin, and .NET refuses the link. Not CoreHandOff.Resolve (it serves only requesters in the install directory); likely ricaun's resolver matching by name among loaded assemblies: to confirm. The template's default is exactly this setup (the module deploys on build; --revit-tests is on by default), so a new author following the README hits it on the first run. docs/conventions/integration-testing.md says the deployed copy simply runs beside the test's copy, which is wrong; the in-Revit harness spike (docs/decisions/2026-12-09-in-revit-test-harness-spike.md) measured binding with no deployed module. Fix options to weigh: SDK.Testing stops the deployed copy loading for the test run, or fails early with a message naming the folder; the template's test build doesn't deploy; or the docs and README say to set the deployed module aside. Workaround used: move the folder aside for the run, restore after.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Reproduced in RAD·kit's own in-Revit tier or the template test, red first
- [ ] #2 A template-generated family's in-Revit tests pass on every supported year with the module deployed for that year, or fail at once with a message naming the deployed folder and what to do
- [ ] #3 integration-testing.md and the template README describe the behaviour as measured
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Root cause (Claude, 2026-12-17, read from source): ricaun.NUnit's Services/AssemblyResolveService.cs, an AppDomain.AssemblyResolve handler registered for the test run.
- Its first step, ReadExistingAssembly, returns the first assembly in AppDomain.CurrentDomain.GetAssemblies() whose name and culture match. That list includes assemblies in collectible contexts.
- Only when nothing matches does it Assembly.LoadFile the copy from the test's bin.
- So the copy RAD·kit Core loaded at start-up, in the module's collectible context, is returned to the non-collectible test assembly, and the runtime refuses it (NotSupportedException).
Upstream fix: skip collectible assemblies in ReadExistingAssembly (if (assembly.IsCollectible) continue;, .NET builds only).
Not RAD·kit's resolver: CoreHandOff.Resolve serves only requesters in the install directory.
The owner decides the route in MANUAL-CHECKS (2026-12-17):
- A: an upstream issue, with RAD·kit's docs corrected meanwhile;
- B: a Core seam that skips the module under test;
- C: docs only.
<!-- SECTION:NOTES:END -->
