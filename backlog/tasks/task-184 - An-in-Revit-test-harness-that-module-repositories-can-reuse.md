---
id: TASK-184
title: An in-Revit test harness that module repositories can reuse
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:25Z'
updated_date: '2026-12-10T10:52:40Z'
labels:
  - must-v1
milestone: m-13
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: feature
ordinal: 21100
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-21 and V1-29: a module repository cannot run in-Revit tests without RAD·kit's own route, a ProjectReference to Core plus `InternalsVisibleTo` (`IntegrationTests.csproj:42-46`). The spike comes first, because it decides whether `IRadKitCommandInitializer` stays public (N-34 AC#3).

- **Tier (after decisions):** must-v1 · V1-21, V1-29 · Size L · Phase P1 (AC#1, at its start), P1-P2 (AC#2-3), smoke window 2b (AC#4) · Owner legs: AC#4
- **Depends on:** none to start (the spike). AC#2 follows N-34 AC#3, which the spike informs (D-14); AC#3 uses TASK-110 AC#5's 2025-format model (D-05); AC#4 is verified together with TASK-035 AC#4 in smoke window 2b (D-01). The 2027 leg needs N-58's 2027 in-Revit tier
- **Decisions applied:** decision-004 (2027 in AC#3-4)
- **Source:** 06 §3 N-40 (05 P-04, A-04, R-05, R-12, S-14)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A spike records how a module repository's in-Revit test drives a command shell (for example `IRadKitCommandInitializer` with the SDK.Testing in-Revit fakes), and how the SDK binds inside Revit while RAD·kit is loaded
- [x] #2 The harness ships as props or a package, with no ProjectReference to Core and no `InternalsVisibleTo` (`IntegrationTests.csproj:42-46`)
- [x] #3 Sample models that open in 2025, 2026 and 2027 are available to module repositories (the 2025-format model is shared with TASK-110 AC#5)
- [ ] #4 The template's optional in-Revit project uses the harness and passes on Revit 2025, 2026 and 2027 in Viewer mode (an owner run; in-Revit CI is post-v1, TASK-113)
- [x] #5 If the harness ships as a package, TASK-128 publishes it and N-31 covers its prefix (D-19)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Plan 2026-12-09 (Claude, under the owner's delegation; self-approved, the public API listed for the owner in MANUAL-CHECKS):
1. (Complex) SDK.Testing gains a runner: RevitCommandRunner.Run(command, uiApplication, CommandRunOptions?) returning CommandRun (Result, Message, Elements, the Output, Log and Context fakes). It wraps initialise-then-execute through the public IRadKitCommandInitializer (decision-025), with null ExternalCommandData by default and a reflected instance on request. SampleModels.Basic gives the path of the shared 2025-format model. The options are an object, so 1.x can add to them without a binary break. Tests: in-Revit in this repo's suite on 2025, 2026 and 2027; headless where the code is Revit-free.
2. (Complex) Package plumbing in SDK.Testing build/ (no new package, so AC#5 needs no new prefix or publish step), opt-in with RadKitInRevitTests=true: the /viewer run settings, NUnit.Open and NUnit.Close metadata unless set, RADKIT006 when the resolved NUnit isn't 3.13.3, and the sample model copied to RadKitSamples\ in the output. This repo's in-Revit project dogfoods it.
3. Docs: testing.md and command-authoring.md (testing your own module), the integration-testing runbook, compatibility.md (the new MSBuild knob and RADKIT006).
4. Validation: the standard verification; the in-Revit tier on 2025, 2026 and 2027; the spike repo (TASK-184 AC#1) rebuilt against packed packages, with only package references, the opt-in and a nested global.json, run on all three years; a negative NUnit 3.14 build trips RADKIT006; pack contents checked.
5. End-of-plan review: Radberi-ProductionReadiness (Complex tasks). 6. Learning capture.
AC#4 stays open for TASK-035's template and smoke window 2b.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
AC#1 spike (2026-12-09): docs/decisions/2026-12-09-in-revit-test-harness-spike.md. A module-shaped repository (SDK + SDK.Testing as packages from a local feed, ricaun 1.11.1, NUnit 3.13.3, no Core reference, no InternalsVisibleTo) drove a RadKitCommandBase command through the public IRadKitCommandInitializer and the in-Revit fakes: 4/4 on Revit 2025.5, 2026.5 and 2027.3 in Viewer mode (null data, reflected ExternalCommandData, the 2025-format Fixtures\sample.rvt), and 4/4 on 2026 without RAD·kit installed. Binding: ricaun LoadFile-loads each test-bin DLL in its own context; with RAD·kit installed the SDK binds to the installed copy in Default (Addins\{year}), otherwise to the bin copy. Next: AC#2 waits for TASK-150 AC#3 (owner decision on the initializer's visibility); the record carries the evidence and a recommendation (keep public).

2026-12-09: unblocked by decision-025. IRadKitCommandInitializer stays public, so the harness (AC#2) can wrap it without InternalsVisibleTo.

2026-12-09 (Claude), AC#2-3 evidence.

In-Revit tier (this repo's suite, dogfooding the SDK.Testing targets): 29/29 on 2025.5, 2026.5 and 2027.3, including the 5 new CommandRunnerIntegrationTests. The first run caught a test bug: UIDocument.Document returns a new wrapper, so Is.SameAs failed. The test now compares PathName.

Consumer proof (AC#2): the AC#1 spike repository was rebuilt with only these:
- PackageReferences to SDK and SDK.Testing packed at 0.9.2-t184.1 into an isolated feed and cache;
- Microsoft.NET.Test.Sdk, NUnit 3.13.3 and ricaun 1.11.1;
- RadKitInRevitTests=true and the nested global.json.
It has no run settings or NUnit metadata of its own, and no Core reference or InternalsVisibleTo.
- Builds clean on 2025, 2026 and 2027. NUnit 3.14.0 fails with RADKIT006, and with ricaun removed it fails with RADKIT007.
- Inside Revit: 3/3 on 2025.5, 2026.5 and 2027.3. The report shows each piece working: /viewer reached ricaun from the package's run settings; NUnit.Open and NUnit.Close came from the targets' defaults; SampleModels.Basic resolved to RadKitSamples\sample.rvt in ricaun's copied bin and opened; the command saw the document; WithCommandData gave it data. The SDK bound to the installed RAD·kit copy (Default, Addins\{year}), as the spike found.

AC#3: SampleModels.Basic, the 2025-format model, now ships in SDK.Testing (build/samples) and opens on all three years.

AC#5: no new package, because the harness ships in RadKit.Revit.SDK.Testing, which is already published per year (TASK-034, TASK-121). TASK-128 and N-31 need nothing new.

Found: Revit 2027 still shows one unsigned-add-in prompt per test launch after the owner's Always Load for rvt-mcp. rvt-mcp's AddInId is trusted in the 2027 CodeSigning key, and the dialog text couldn't be read automatically, so the add-in is unidentified. Load Once from the poll loop handles it. The owner is asked to read the add-in name (MANUAL-CHECKS).

2026-12-09 (Claude), review and wrap-up of this slice.

Pass 1 (Radberi-ProductionReadiness): no Critical, 3 Important, 12 Minor.
- I1: added RadKitSkipInRevitPackageCheck. compatibility.md no longer freezes the NUnit literal or ricaun.
- I2: exact versions in the worked example.
- I3: the transaction limitation is documented and filed as TASK-239 (should-v1, decide before the freeze).
- Minor 4-12 and 15 fixed: the copy-first example, proxy differences, placement note, own-run-settings message, design-time-build guard, stale runbook table, TASK-048 AC#2, rule tier table and paths, exception docs, the GenerateAssemblyInfo note.
- Declined: 13 (SampleModels.Basic stays a property that throws, documented on the member); 14 (package size, a release-notes item for TASK-128).
- The package-year check is TASK-240 (post-v1).
- The re-check passed. Its follow-ups A1 (member docs) and A2 (example cleanup) are applied.

Pass 2: the review applied 1-3 to the targets (one private NUnit-version property, item functions in place of scratch items). Declined 4, the CreateCommandData reshuffle, to keep the try narrow.

Verified after the fixes:
- standard verification R25/R26/R27 760/760, format clean. The R27 build shows 13 MSB3026/3027 warnings because the owner's open Revit 2027 locks Addins\2027 for the dev deploy; CI has no Revit.
- in-Revit 2026 29/29, with the dogfood metadata emitted.
- the consumer matrix: 2025/2026/2027 build, RADKIT006, RADKIT007, the skip knob, the own-run-settings message, and no error in a design-time build.

Smoke: leg 162-1 (which copies the moved model) refused to run because the owner's Revit 2027 is open (Assert-NoRevitRunning). The new path resolves (Test-Path); the leg reruns when that Revit closes.

Learning capture:
- integration-testing.md and build-release.md now load for src/RadKit.Revit.SDK.Testing/build/**.
- testing.md's tier table lists the new types.
- The UIDocument wrapper gotcha is encoded in CommandRunnerIntegrationTests' comment. It is not a rule: one test covers it.

AC#4 waits for TASK-035's template and smoke window 2b (an owner run).

2026-12-09: CI's coverage ratchet failed on the first PR run: SDK.Testing/(root) 26.2% against a 29.2% floor, because the new in-Revit-only types can't run headless. Decision (Claude): mark RevitCommandRunner, CommandRun and CommandRunOptions [ExcludeFromCodeCoverage], with a justification naming CommandRunnerIntegrationTests. The policy is never to lower floors by hand, and this keeps the rest of the folder ratcheted. Verified locally with CI's exact coverage command plus Test-CoverageRatchet: OK, 18 folders. Learning capture: the ratchet's failure message now names this route, and the CI guard self-tests pass.

TASK-035 (2026-12-10): the template's generated RevitTests (HelloCommandTests via RevitCommandRunner on a SampleModels.Basic copy) passed on 2025 and 2026 in Viewer mode (journals confirm) and on 2027, where Revit ignores /viewer and the session is licensed. AC#4 stays open until TASK-258 settles the 2027 Viewer question.

Owner answer (MANUAL-CHECKS §2 item 1, 2026-12-10): OK. The SDK.Testing in-Revit API shape is accepted for the freeze, including TASK-045's change of FakeRevitCommandContext.SetSelectedIds to IEnumerable<ElementId>.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-09T09:45:31Z

---

Paused at AC#4: AC#2, #3 and #5 are done (PR for this slice). Resume when TASK-035's template exists; AC#4 is the template's in-Revit project in smoke window 2b.

---

created: 2026-12-09T15:25:21Z

---

Leg 162-1 (the one that refused while the owner's Revit 2027 was open) PASSED on Revit 2027.3, 7 checks (2026-12-09).

---
<!-- COMMENTS:END -->
