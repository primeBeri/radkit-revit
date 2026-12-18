---
id: TASK-387
title: >-
  A module's in-Revit tests fail while that module is deployed for the same
  year: a non-collectible assembly may not reference a collectible one
status: Done
assignee:
  - '@claude'
created_date: '2026-12-17T22:37:50Z'
updated_date: '2026-12-18T20:13:15Z'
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
- [x] #1 Reproduced in RAD·kit's own in-Revit tier or the template test, red first
- [x] #2 A template-generated family's in-Revit tests pass on every supported year with the module deployed for that year, or fail at once with a message naming the deployed folder and what to do
- [x] #3 integration-testing.md and the template README describe the behaviour as measured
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
Route A (owner, 2026-12-18). 1. Upstream: a minimal Revit-free repro (ricaun.NUnit 1.6.1 and a collectible plugin copy) is red; the one-line fix, built from ricaun.NUnit master, is green; issue ricaun-io/ricaun.NUnit#40 opened. 2. AC#2 without a Core seam: the template's RevitTests project gets DeployedModuleBinding.cs, a [ModuleInitializer] that eagerly loads the test folder's own copy of every assembly loaded only as collectible into the test assembly's own load context, which a bind checks first. Template content only: no SDK or Core surface. Authors delete the file once ricaun ships #40. (First version: answering the context's Resolving event. It passed the repro, but in Revit the event was never raised for the module, measured with logging, so it was replaced.) 3. Docs: integration-testing.md and the template README. 4. In-Revit: the pyRevit family (made from the template; module deployed on every year), and a freshly generated family on 2026, each red without the file and green with it. 5. Validation: Test-ModuleTemplate (2026) locally, the fast loop, CI.
<!-- SECTION:PLAN:END -->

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

2026-12-18, owner decision (MANUAL-CHECKS item 1): A. Claude opens an issue on ricaun-io/ricaun.NUnit with a minimal repro using public types only, the one-line fix (skip collectible assemblies in AssemblyResolveService.ReadExistingAssembly, .NET builds only) and an offer of a PR; the answer is the owner's OK to post it. Meanwhile RAD·kit corrects integration-testing.md and the template README and documents the workaround (set the deployed folder aside, then test with -p:RadKitDeployModule=false). If no ricaun release lands before rc.1, fall back to B (a Core seam that skips loading the module under test).

2026-12-18 (Claude), route A carried out:
- Upstream: issue ricaun-io/ricaun.NUnit#40. Revit-free repro: a host loads Lib into a collectible AssemblyLoadContext, then ricaun.NUnit 1.6.1 runs a test using Lib: FileLoadException 'Resolving to a collectible assembly is not supported'. ricaun.NUnit built from master 34c37b2 with only 'if (assembly.IsCollectible) continue;' (#if NET) passes the same case.
- In Revit, the test's load context falls back to Default, whose Resolving list includes Revit 2026/2027's AddInLoader.AddInLoadContext.DefaultContextAssemblyResolver. Called with the module's name, it returns null, so Revit is not the one handing out the collectible copy.
- First workaround, answering the test context's Resolving event: green in the repro, red in Revit. Measured with logging: the event is never raised for the module (it is for RadKit.Revit.SDK.Testing on 2025 and 2027); not explained further.
- Final: the template's RevitTests/DeployedModuleBinding.cs, a [ModuleInitializer] that LoadFromAssemblyPath's the test folder's copy of each assembly loaded only as collectible into the test assembly's own context. CA2255 is suppressed with a justification. System.IO is stated, since UseWPF removes it from the implicit usings (the pyRevit family hit that).
- Red then green, module deployed: a fresh template family (Test-ModuleTemplate -Years 2026 -Keep, Acme.Modules.Survey.Main) failed 1/1 with 'A non-collectible assembly may not reference a collectible assembly' without the file, and passed 1/1 with it, on 2026. The pyRevit family failed 22/22 without it on 2026 (FindLoadedAssemblies shown red first). With it, 22/22 on 2025, 2026 and 2027 with Tab Colouring saved off. With colouring saved on (the owner's state), 20/22: the two tab-style tests see the deployed copy colouring the tabs beside the test's copy. That is module behaviour, recorded as a TASK-350.11 AC. The owner's settings.huml was restored byte for byte after each run.
- pyRevit family: the same file and a README note, local commit 75db1a4 on fix/task-387-deployed-module-binding (not pushed).
- Test-ModuleTemplate -Years 2026: every check passed, including the family's warning-free build with the file and dotnet format.

2026-12-18: ricaun fixed #40 in ricaun.NUnit 1.6.2 (it skips loaded assemblies outside the Default and LoadFile contexts, which is broader than the proposed IsCollectible check). Not yet in any ricaun.RevitTest release. Follow-up: TASK-407.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A template family's in-Revit tests now run while its module is deployed for the same year. Before, every test failed at once with 'A non-collectible assembly may not reference a collectible assembly'.

Cause: RAD·kit loads a deployed module into a collectible context at Revit start-up, and ricaun.NUnit's AssemblyResolveService.ReadExistingAssembly hands that copy to the non-collectible test assembly. Route A (owner): issue ricaun-io/ricaun.NUnit#40 with a Revit-free repro and the one-line fix, proven on ricaun.NUnit built from source.

The template side needs no Core seam and adds no SDK surface. The template's RevitTests project gets DeployedModuleBinding.cs, a module initializer that loads the test folder's own copy of each assembly loaded only as collectible into the test assembly's load context, which a bind checks first. Authors delete it once ricaun ships the fix. Answering the context's Resolving event, tried first, works outside Revit but not in it (measured).

Docs: integration-testing.md and the template README, including that the deployed copy's start-up code still runs beside the test's copy.

Verified:
- A fresh template family on 2026: red without the file, green with it.
- The pyRevit family: 22/22 on 2025, 2026 and 2027 with its module deployed. Two Tab Colouring tests fail only while its saved settings have colouring on; that is now a TASK-350.11 AC.
- Test-ModuleTemplate -Years 2026: all checks passed.
- Fast loop: 2,311/2,311.

Follow-ups: drop the file from the template when a ricaun.RevitTest release includes #40. Fall back to B only if that does not land before rc.1 and the workaround fails.
<!-- SECTION:FINAL_SUMMARY:END -->
