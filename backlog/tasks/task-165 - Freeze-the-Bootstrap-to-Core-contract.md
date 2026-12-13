---
id: TASK-165
title: Freeze the Bootstrap-to-Core contract
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:49Z'
updated_date: '2026-12-09T09:06:17Z'
labels:
  - must-v1
milestone: m-4
dependencies:
  - TASK-109
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: task
ordinal: 20900
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The Bootstrap is never replaced by self-update (`CoreStagedUpdate.cs:35-36`), so the hand-off it makes to Core is a 1.x compatibility surface (V1-44, V1-27, V1-10). Today it lives in `Bootstrap.OnStartup`, with comment-only links to Core's staging code.

- **Tier (after decisions):** must-v1 · V1-44, V1-27, V1-10 · Size M (06's L included the dropped AC#6-8) · Phase P1, after TASK-109's spike · Owner legs: none
- **Depends on:** TASK-109 (decision-004: the 2027 spike reports first, because 2027's native add-in isolation may change the hand-off)
- **Decisions applied:** decision-001 (06's AC#6 and AC#8, the 0.9.1-bootstrap legs, dropped; size back to M); decision-017 (06's AC#7, the binding rule, kept as AC#6: the hazard is not specific to 0.9.1); decision-004 (waits for TASK-109's spike)
- **Source:** 06 §3 N-10 (04 T-10, UL-16; 02 G-08; 03 CQ-07)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The hand-off moves into a Revit-free `CoreHandOff` with an activation factory, and `Bootstrap.OnStartup` becomes a thin shell
- [x] #2 `BootstrapContractTests` pin the contract: the entry type `RadKit.Revit.Core.App` (resolved against the Core assembly, so that a rename fails the tests), the layout `core\`, `core.apply\` and `quarantine\`, and the journal steps `begin`, `backup-done` and `copy-done`
- [x] #3 Core and the Bootstrap compute the staging root in one shared place, replacing the comment-only link (`UpdateStaging.cs:105-113` vs `CoreStagedUpdate.cs:46-55`)
- [x] #4 A staged Core can declare a minimum Bootstrap version, and the 1.0 Bootstrap quarantines a payload it cannot host, with a logged reason (headless)
- [x] #5 The contract, including TASK-117's owned-file manifest if it lands, is listed in TASK-131's compatibility document
- [x] #6 Core never binds a Bootstrap type newer than the hosting Bootstrap's: code both need (AC#3's staging root, N-55's paths) is linked source compiled into each assembly, or the Bootstrap's AssemblyVersion is pinned for 1.x, as the SDK's is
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
Plan (2026-12-08, owner-delegated overnight run; Complex; Pass 1 review by Radberi-ProductionReadiness):
1. Shared staging layout (AC#3, AC#6, Complex): one linked source file, src/Shared/CoreStagingLayout.cs, compiled into Bootstrap and Core (namespace chosen by a RADKIT_BOOTSTRAP define so the two internal copies never collide). It holds the staging root, the core\, core.apply\ and quarantine\ names, the journal steps and RevitApiReferenceMatchesYear. Core stops calling CoreStagedUpdate (its only Bootstrap bindings); CoreStagedUpdate keeps its public statics, delegating, so an older Core on a newer Bootstrap still binds. Tests: both copies equal the frozen values; Core.dll's metadata has no AssemblyRef to RadKit.Revit.Bootstrap (AC#6, failure message explains why).
2. CoreHandOff (AC#1, AC#2, Complex): Revit-free; loads Core with AssemblyLoadContext.GetLoadContext(Bootstrap assembly).LoadFromAssemblyPath, resolves Core's siblings from installDir through AppDomain.AssemblyResolve scoped to requesting assemblies that sit in installDir (ALC.Resolving has no requester, so it cannot be scoped like LoadFrom), and creates the entry through an activation factory. Bootstrap.OnStartup becomes a shell. Runtime floor: below .NET 10 the Bootstrap shows "RAD·kit needs Revit 2025.5 / 2026.5 or later" and returns Failed without touching Core (Revit-free decision, headless test). Tests: BootstrapContractTests (entry type RadKit.Revit.Core.App found in Core's metadata, layout, journal steps); hand-off loaded into a custom ALC with the PrivateDep fixture as "Core" and its private dependency as the sibling: both land in that ALC; a requester outside installDir is not served.
3. Minimum Bootstrap version (AC#4, Standard): Core declares AssemblyMetadata("RadKit.MinBootstrapVersion") from a Directory.Build.props constant (0.9.1, raised only when Core needs a newer Bootstrap); the Bootstrap reads it from the staged Core's metadata and quarantines a payload it cannot host, with a logged reason. Headless tests.
4. Docs (AC#5, Standard): docs/conventions/compatibility.md seeded with the Bootstrap-to-Core contract section (TASK-131 completes the file); updater-core.md, Bootstrap/Core comments.
5. Validation: standard verification; in-Revit tier on 2025, 2026, 2027; bundle check; Revit smoke on every year from Addins and from the bundle, including a start that applies a staged Core.
6. End-of-plan review (Pass 1; Pass 2 if over ~200 lines). 7. Learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
TASK-109 (decision-022, decision-023; docs/decisions/2026-12-08-revit-2027-isolation-and-tfm.md). Both items below are frozen Bootstrap surface and on the freeze-gate list.

1. Isolation-ready hand-off. Load Core with AssemblyLoadContext.GetLoadContext(typeof(Bootstrap).Assembly)!.LoadFromAssemblyPath(corePath) instead of Assembly.LoadFrom.
   - The hand-off owns sibling resolution, because LoadFrom's directory-probing resolver goes away. Add a Resolving handler on that context, scoped like LoadFrom's: only when the requesting assembly sits in installDir, load installDir\{name}.dll into the same context. It must never serve RAD·kit's copies to other add-ins sharing Default.
   - Without the handler, Core's non-TPA dependencies would resolve only through Revit's undocumented probing: the SDK, Huml.Net, the Serilog sinks, Wpf.Ui, Material.Icons(.WPF), the Toolkit and Extensions. That probing was seen working on 2027 in both modes, but never on 2025 or 2026, and some of these load late (Material.Icons.WPF at the first Output window).
   - Pin it with a headless test: load the hand-off into a custom non-Default ALC, and assert that Core and a sibling dependency land there.
   - Add an in-Revit start-up check on 2025, 2026 and 2027, from Addins\{year} and the bundle, including one start that applies a staged Core.
   - Measured on 2027 in default mode: start-up in 19 steps, modules Active, one IRadKitModule, everything in Default.
   - Update the comments that say LoadFrom: Bootstrap.cs:16-18 and Core.csproj:94-97.
2. Floor message. The Bootstrap stays net8.0-windows on 2025 and 2026 (decision-023). When Environment.Version.Major < 10, show 'RAD·kit needs Revit 2025.5 / 2026.5 or later' and return Result.Failed without touching Core. Keep the decision a Revit-free function, tested headless.

2026-12-08 implementation (commits 3395c11, 9a1e5d5, dffe653, 7078032, d69fa43):
- Task 1: src/Shared/CoreStagingLayout.cs linked into Bootstrap and Core (namespace by RADKIT_BOOTSTRAP). Core.dll no longer references the Bootstrap (guard test seen red, then green).
- Task 2: CoreHandOff + RuntimeFloor; Bootstrap a thin shell. Deviation from the plan, found by the first red test: AppDomain.AssemblyResolve cannot return an assembly from a collectible (or, generally, non-Default) context, so the resolver is the requester-scoped AppDomain handler when the Bootstrap is in Default (shared with other add-ins, LoadFrom-equivalent scope) and the context's own Resolving event when it is in a non-Default context (RAD·kit's own add-in context, TASK-218 variant D). ModuleLoadContext's contract forwarding to the host context stays TASK-218's (its variant D part 2).
- Task 3: Core declares AssemblyMetadata RadKit.MinBootstrapVersion 0.9.1 in its csproj (the plan said Directory.Build.props; Core is its only consumer). Bootstrap quarantines below it or on an unreadable value.
- Task 4: docs/conventions/compatibility.md seeded; updater-core.md rewritten for the hand-off, and now loads for src/Shared/**.
Standard verification: R25/R26/R27 684/684, 0 warnings; format clean (after the file-scoped namespace fix).
Smoke (run by Claude, no rvt-mcp in these sessions), 2025.x / 2026.x / 2027.3:
- start from Addins: Core startup complete, 19 steps, on all three; modules Active (2025: GammaModule refused by the gate, its fixture's purpose).
- start with a staged Core (install files + marker): bootstrap.log "Core update applied (14 file(s))", Bootstrap in the payload skipped, marker in install dir, staging consumed, core.apply cleaned, Core starts; all three years.
- bundle: pack-bundle.ps1 OK (Bootstrap on System.Runtime 8 for 2025/2026, 10 for 2027); a start from ApplicationPlugins\RADkit.bundle loads Bootstrap, Core and SDK from Contents\{year} and Core starts; all three years.

Correction to the Task 2 note: what was measured is that AppDomain.AssemblyResolve refuses an assembly from a COLLECTIBLE context ('Resolving to a collectible assembly is not supported'); that it fails for any non-Default context was not measured. The Resolving event is used for every non-Default context because that context is RAD·kit's own, so the requester scoping Default needs is moot there.

In-Revit tier: Debug R25 / Debug (2026) / Debug R27 each 'Test Run Successful', 18/18, exit 0. Late-load evidence (Direction Check): a start from Addins\2026 and from RADkit.bundle\Contents\2027 loaded Huml.Net, Nice3point.Revit.Toolkit, RadKit.Revit.SDK, Serilog (+ Debug, File sinks) and Wpf.Ui from RAD·kit's own directory, none of which is on Revit's probing path, so all came through CoreHandOff's resolver.

End-of-plan review Pass 1 (Radberi-ProductionReadiness): no CRITICAL; I-1 (Core's stager can stage a Core the running Bootstrap will refuse -> stage/quarantine loop once the floor is raised) added to TASK-164 as an AC (must-v1, so it ships in 1.0's Core) and stated as a precondition in compatibility.md; M-1..M-8 fixed in 9288837 (resolver refuses non-Default requesters as LoadFrom's did; exact-dir predicate tested against RvtMcp-style subfolder and prefix folder; OnShutdown contains a throwing Core; unreadable floor metadata quarantines; Bootstrap AssemblyVersion carries the patch, pinned; compatibility.md wording; test isolation and temp sweep).
Review R-2/R-3 (in Revit, from the real ribbon via UIA, no rvt-mcp): 2025.5 and 2026.5, Snowdon Towers HVAC open, Output Log + Modules + Update Modules invoked: Material.Icons, Material.Icons.WPF, Wpf.Ui (late) plus Huml.Net, Toolkit, SDK, Serilog x3 all loaded from Addins\{year}; Core log clean for the session; RvtMcp's plug-in and its SQLite dependencies loaded from Addins\{year}\RvtMcp, unaffected. A 2025 close hung on Enscape's OnShutdown ArgumentNullException (third-party, journal.0055), not RAD·kit.
Verification after the fixes: R26 and R27 688/688, format clean; R25 hit TASK-225's flake once (PrivateMicrosoftPackage_ModuleAlcStillCollectsAfterUnload), five reruns 688/688 (sighting on TASK-225).
Draft from this task: draft-002 (Revit journals API_ERROR 'Assembly version conflict' for the Bootstrap; pre-existing).

Plan step added (blocked DoD#1): TASK-225's flake rose to 4/16 on R25 with this branch's collectible-context tests in the parallel collection; fixed here by moving the test to the serial AlcCollectionTestGroup (0/10). Final standard verification on 239116d: R25/R26/R27 689/689, 0 warnings, format clean.

CI (PR #49, first run): R25 job failed every CoreHandOffTests case: M-3's stale-folder sweep enumerated %TEMP%\RadKitTests before anything created it on the fresh runner (DirectoryNotFoundException in the ctor); 2026/2027 passed only because another test created the folder first. Reproduced locally by deleting the folder; fixed in da8f4a8 (create the test folder first); full R26 suite 689/689 from a clean temp.

2026-12-09: the owner's real-host check of the .NET floor message (MANUAL-CHECKS section 3, item 1) is skipped. Autodesk's installers apply the latest update during install, so no Revit 2025.0–2025.4 or 2026.0–2026.4 is obtainable. The message stays covered by its headless test.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Froze the Bootstrap-to-Core contract (V1-44). The Bootstrap is never replaced by a Core self-update, so its contract is now explicit, small and tested.
- Core no longer binds the Bootstrap: shared code (staging root, layout, journal words, the RevitAPI year check) is linked source in src/Shared/CoreStagingLayout.cs; BootstrapContractTests fails on a Core AssemblyRef to the Bootstrap. CoreStagedUpdate's public statics stay, delegating, for pre-TASK-165 Cores.
- CoreHandOff loads Core into the Bootstrap's load context (not LoadFrom's Default), resolving Core's siblings from the install dir into it: in Default only for Default requesters in the install dir (LoadFrom's scope), in RAD·kit's own context via Resolving.
- The Bootstrap is a thin shell: .NET floor ("RAD·kit needs Revit 2025.5 / 2026.5 or later"), apply, hand-off; OnShutdown contains a throwing Core.
- Core declares RadKit.MinBootstrapVersion 0.9.1; the Bootstrap quarantines a staged Core it cannot host or whose floor it cannot read.
- Contract tests pin the entry type, layout, journal (step= prefix + words), staging root in both copies, the floor and the Bootstrap's AssemblyVersion patch. compatibility.md seeded (TASK-131 completes it); updater-core.md rewritten.
- TASK-225's flake fixed on this branch (it blocked verification).
Verification: standard 689/689 on R25/R26/R27, 0 warnings, format clean; in-Revit tier 18/18 on 2025/2026/2027; bundle OK; Revit smoke on 2025.5/2026.5/2027.3 from Addins, from the bundle and with a staged-Core apply; late loads (Material.Icons.WPF, Wpf.Ui) through the new resolver on 2025.5/2026.5; RvtMcp unaffected.
Follow-ups: TASK-164 gains the stager-side floor check (review I-1; must ship in 1.0's Core before any floor raise); TASK-227 (journal API_ERROR for the Bootstrap, pre-existing); optional owner check of the floor dialog on a pre-2025.5 Revit (MANUAL-CHECKS.md).
<!-- SECTION:FINAL_SUMMARY:END -->
