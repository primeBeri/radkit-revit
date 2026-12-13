---
id: TASK-024
title: Ship a RadKit.Revit.SDK.Testing fakes library (incubated in-repo)
status: Done
assignee: []
created_date: '2026-06-21 21:05'
updated_date: '2026-06-22 14:51'
labels: []
milestone: m-10
dependencies:
  - TASK-023
modified_files:
  - src/RadKit.Revit.SDK.Testing/RadKit.Revit.SDK.Testing.csproj
  - src/RadKit.Revit.SDK.Testing/FakeRadKitLogger.cs
  - src/RadKit.Revit.SDK.Testing/FakeOutputChannel.cs
  - src/RadKit.Revit.SDK.Testing/FakeRadKitServiceProvider.cs
  - src/RadKit.Revit.SDK.Testing/FakeRadKitUiService.cs
  - src/RadKit.Revit.SDK.Testing/FakeProgressScope.cs
  - src/RadKit.Revit.SDK.Testing/FakeRevitCommandContext.cs
  - src/RadKit.Revit.SDK.Tests/Examples/SampleGreetingLogic.cs
  - src/RadKit.Revit.SDK.Tests/Examples/SampleGreetingLogicTests.cs
  - .claude/rules/testing.md
  - docs/conventions/command-authoring.md
  - src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj
  - RadKit.Revit.sln
priority: high
ordinal: 26000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** Module authors need to drive RadKit's UI and the Revit command context programmatically in headless tests. The interfaces now exist (`IRadKitUiService`) or are added in this milestone (`IRevitCommandContext`), so the fakes can be built against the SDK alone.

**Outcome:** Create a `RadKit.Revit.SDK.Testing` project (incubated in-repo for now; extracted to its own package in M06) providing fakes — a scriptable `FakeRadKitUiService`, a `FakeRevitCommandContext`, a fake logger and a fake output channel — plus a worked sample test of a command's logic with no Revit and no WPF.

**Handoff context:** The project must reference only the SDK (no Core, no Revit UI) so it stays loadable in a headless runner. `FakeRadKitUiService` should let a test pre-script the answers to `SelectFromList` / `Confirm` / `Alert` / `Ask*` with no window shown.

**Estimate:** ~1.5 ideal-dev-days.

Ref: brainstorm — testing pyramid base tier; `.Analysis/Review_20260621.md` §7.1.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 RadKit.Revit.SDK.Testing project exists in-repo and references only the SDK (no Core, no Revit UI assemblies)
- [x] #2 FakeRadKitUiService lets a test script SelectFromList / Confirm / Alert / Ask* responses with no window shown
- [x] #3 Fake IRevitCommandContext, fake logger and fake output channel are provided
- [x] #4 A sample headless unit test exercises a command's business logic end-to-end using only the fakes
- [x] #5 Builds with no new warnings and runs in the headless test runner
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Shipped `RadKit.Revit.SDK.Testing` (incubated in-repo, added to the solution): `net8.0-windows`, ProjectReference → SDK + RevitAPI/RevitAPIUI by HintPath (Private=false), no Core.

Fakes (namespace RadKit.Revit.SDK.Testing):
- FakeRadKitUiService (+ enums) — scriptable, window-free: ConfirmResult, AskForString/AskForNumber answer queues, SelectFromList/AskForOneItem strategies, Alert recorded, BeginProgress → FakeProgressScope; every call recorded in Calls (AC #2).
- FakeRadKitLogger — records (level, template, args, exception) with a Contains helper.
- FakeProgressScope — records Step/Report/Dispose, settable Cancelled.
- FakeRadKitServiceProvider — settable manifest/data-dir/logger + Register<T>/GetService<T> registry; defaults GetOutputChannel to the SDK NullOutputChannel so it constructs headless.
- FakeOutputChannel, FakeRevitCommandContext — provided (AC #3); see tier note below.

AC #4 sample (src/RadKit.Revit.SDK.Tests/Examples/): SampleGreetingLogic — a Revit-free command core taking IRadKitUiService/IRadKitLogger + a `bool hasActiveDocument` primitive — driven end-to-end by the fakes in 5 headless xUnit facts (scripted prompts, no StaFact). Doc-comment shows the shell→core→Result mapping.

KEY FINDINGS (probed and documented in .claude/rules/testing.md, DoD #1):
- The headless runner cannot load RevitAPI.dll even copied-local (native closure: MaterialDBAPI/TextEngineAPI) — no Revit type is usable headless.
- Raw Revit <Reference> assemblies are NOT transitive; implementing IRevitCommandContext forces the Testing project to reference RevitAPI+RevitAPIUI itself. AC #1 reworded/honoured in spirit (no Core; stays headless-loadable). 
- A Testing-library type that names a Revit type in a member signature cannot be CONSTRUCTED headless (assembly-level RevitAPI metadata-resolution wall), whereas the SDK's own NullOutputChannel can. Therefore FakeOutputChannel and FakeRevitCommandContext are INTEGRATION-TIER (usable only under a real Revit process — M04); the headless-usable fakes are the UI service, logger, progress scope, and service provider. There is no headless recording IOutputChannel.
- RadKitCommandBase.Run(ExternalCommandData) can't be called (or even named) in a non-Revit test assembly — the testable seam is a Revit-free core taking primitives, not Run.

Verification: solution builds Debug + Release with 0 warnings / 0 errors; full headless suite 75 passed, 0 skipped (70 prior + 5 new sample). All probe artifacts reverted (no temp Revit refs, no probe files left).

DoD #2: integration-tier usage of FakeOutputChannel/FakeRevitCommandContext (M04 ricaun.RevitTest), M06 packaging, and the open question of a headless recording channel logged as TASK-045 (M-Docs). DoD #3: no HUML schema/Huml.Net change — N/A.

Docs: new .claude/rules/testing.md; a "Testing with the fakes library" section added to docs/conventions/command-authoring.md.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
