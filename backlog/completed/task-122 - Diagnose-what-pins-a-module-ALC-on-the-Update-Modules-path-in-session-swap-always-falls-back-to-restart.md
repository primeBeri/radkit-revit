---
id: TASK-122
title: >-
  Diagnose why module ALCs never unload (every reload/update times out → module
  Error or restart-only update)
status: Done
assignee:
  - '@claude'
created_date: '2026-11-08T13:17:00Z'
updated_date: '2026-11-08T17:05:00Z'
labels:
  - updater
  - loader
milestone: m-4
dependencies:
  - TASK-094
references:
  - backlog/docs/testing/rv1-f-manual-log
  - src/RadKit.Revit.Core/Commands/UpdateModulesCommand.cs
  - src/RadKit.Revit.Core/Loader/ModuleLoader.cs
priority: high
type: bug
ordinal: 116000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Every module unload in production Revit fails ModuleLoader.WaitForUnload: 'ALC for module X did not unload within timeout. Possible leak (WPF, event subscription, static field). Module marked Error. Restart Revit to fully release.' Seen for ALL modules on dev reload / Module Management reload (2026-11-08 log: alpha-module, beta-module, pyrevit.tools.analysis, pyrevit.tools.project in one session) and on Update Modules (RV1-F S3 2026-07-15, R1b 2026-11-08 → falls back to staged/restart). The user reports it has affected every reloaded module since the start of the project; hot-reload is effectively one-shot, which blocks agent-driven testing. CORRECTION: earlier notes said dev reloads of the same module succeed — that was inferred from the S2 ribbon advisory, not observed; it is wrong. Facts: OnUnload runs (EventTracker releases its subscriptions); InitiateUnload is NoInlining and nulls record.LoadContext/Module/Services; CommandRegistry.UnregisterModule removes the AppDomain-held ALC + services entries before unload; PyRevit modules subscribe to no events yet fail too, so the pin is universal (Core- or host-side). Clue: LoaderIntegrationTests (ricaun, in-Revit) only proves collection by driving its OWN extra GC loop after ReloadModule ('the loader's bounded pass may not finish collection') — so slow-but-eventual collection (wait strategy) vs a true root is the first question. Secondary suspect (AlphaModule only): DocumentOpened is subscribed via the startup-only UIControlledApplication wrapper and unsubscribed through it later.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Root cause identified and recorded: what keeps a module ALC alive after Unload() in production Revit (or proof it is collection timing, not a root)
- [x] #2 An in-Revit integration test drives ReloadModule AND UpdateModule on a production-shaped module and asserts the old ALC is collected using only the loader's own wait (fails before the fix)
- [x] #3 After the fix, a dev reload and Update Modules of AlphaModule, BetaModule and both PyRevit modules complete in-session with no 'did not unload within timeout' warning (manual Revit 2026 check)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [ ] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [ ] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Tooling (2026-11-08): dotnet-dump (global tool) for heap dumps + SOS gcroot; rvt-mcp v1.2.2 (bimwright) wired to Claude Code with toolsets meta+query, used for revit_send_code_to_revit to drive reloads and inspect AssemblyLoadContext.All in-session without the user clicking.
1. E1 slow-vs-leak: in a fresh Revit 2026 session, reload AlphaModule (send_code → App.Current.ReloadModule via reflection), then keep forcing GC for ~60 s and enumerate AssemblyLoadContext.All for the old ModuleLoadContext. Collected eventually → timing; never → a root.
2. E2 root: dotnet-dump collect -p <Revit pid> after a failed unload; dotnet-dump analyze: dumpheap -type RadKit.Revit.Core.Loader.ModuleLoadContext → gcroot on the Unloading instance (and on its LoaderAllocator) → the exact retention chain.
3. E3 bisect if needed: blank module (no events, no logging), startup-loaded vs reload-loaded, with/without ribbon build; AlphaModule with/without the startup event subscription.
4. Fix the cause test-first: extend LoaderIntegrationTests so ReloadModule/UpdateModule assert collection WITHOUT the test's own GC loop (fails before the fix); production code change; manual check that Update Modules swaps in-session.
5. Record the root cause in loader.md (one imperative line) + .claude/history.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
ROOT CAUSE (2026-11-08, live Revit 2026.4 / .NET 8.0.33 via rvt-mcp send_code + dotnet-dump/ClrMD heap walks). Two independent defects, both needed for the user-visible symptom:

1) STACK PIN in ModuleLoader.UnloadModule — the loader's own wait ALWAYS times out, even for a perfectly clean module. UnloadModule calls record.Module?.OnUnload() inside try/catch and then WaitForUnload in the SAME frame; the JIT keeps the module reference (EH-region temp) live in that frame for the whole wait. Proof (same module, same session): real UnloadModule -> Error after 2060 ms; replica with try{OnUnload}+Unload+wait in one method -> timeout 2035 ms; identical steps with OnUnload+initiate in their own [NoInlining] method and the wait in the caller -> Unloaded in 101 ms. Every bisect module (B1/B2/D0/D1/E1/E2) timed out inside ReloadModule yet was collected ~90 ms after it returned. This is why LoaderIntegrationTests needs its own post-call GC loop, and why 'Module marked Error' appears on every reload since the project began. InitiateUnload's [NoInlining] does not help — the live reference is in the CALLER's frame.

2) WPF ASSEMBLY CACHES pin a module permanently once any XAML has been parsed while it is loaded (Revit's UI parses XAML constantly; module need not use WPF). gcroot chains (dump 1/2): WpfSharedXamlSchemaContext (XamlReader.GetWpfSchemaContext()) ._xmlnsInfo ConcurrentDictionary<Assembly,XmlNsInfo> -> RuntimeAssembly -> LoaderAllocator; and the static Dictionary<object,AssemblyName> _assemblies in MS.Internal.PresentationCore.SafeSecurityHelper, MS.Internal.WindowsBase.SafeSecurityHelper and System.Xaml.SafeSecurityHelper (WPF uses a weak table only for IsDynamic assemblies; collectible-from-disk ones are held strongly). Also _unexaminedAssemblies before examination. Proof C1: XAML parse while loaded populated _xmlnsInfo + System.Xaml._assemblies; after reload returned still alive; removing those entries -> collected immediately. C2 (no cache entries) -> collected on return.

Ruled out (each collected cleanly): bare collectible ALC load/instantiate (T1/T2); OnRevitStartup incl. Revit event subscribe/unsubscribe via UIApplication (B2); DeveloperMode + file logging (D1); real ribbon build with/without icon files (E1/E2); CommandRegistry (UnregisterModule removes ALC + services); no profiler/debugger; workstation GC.

INVESTIGATION ARTEFACT — do not chase: any module loaded while rvt-mcp compiles a send_code script stays pinned with NO managed path (ClrMD BFS over all strong/pinned/refcounted/dependent roots finds nothing) — rvt-mcp compiles against every loaded assembly. Repro: load in call 1, scrub+reload in call 2 -> leaked; same within one call -> collected. Production (pre-rvt-mcp) failures are explained by 1+2. When agent-testing unload, load AND reload within one send_code call, or use the ricaun tier.

Side observation (unexplained, separate): after reloading pyrevit.tools.analysis in the polluted session, LoadModule failed 'Entry type PyRevit.Modules.Tools.Analysis.AnalysisModuleEntry not found in assembly' — likely a consequence of the artefact/scrub; re-check in a clean session before filing.

Proposed fix (not yet implemented, awaiting approval): (a) move OnUnload + InitiateUnload into one [NoInlining] helper so no frame touching the module is live during WaitForUnload; (b) a guarded WpfAssemblyCacheScrubber called before ALC.Unload() that removes the module ALC's assemblies from the 4 WPF caches via reflection (null-safe per field, never throws, Debug-logs missing fields); (c) integration test per AC#2.

2026-11-08 implementation + verification:
- Fix (03d1436 + follow-up): ShutDownAndInitiateUnload (OnUnload + initiate in a NoInlining frame that returns before WaitForUnload) and WpfAssemblyCacheScrubber called in InitiateUnload before Unload() (logs 'Released {Count} WPF assembly-cache entries' at Debug).
- Headless (real compiled HappyFixtureModule in a real collectible ALC, staged into the unit-test output): UnloadModule_CollectsTheAlc_WithinTheLoadersOwnWait (red before: 'still alive'), UnloadModule_AfterXamlParsedWhileLoaded_... , WPF canary, scrubber releases (red before: 'removed nothing'). Suite 460/460 R25+R26, 0 warnings, format clean.
- In-Revit (ricaun, Revit 2026 Viewer): Reload_HappyModule_ReactivatesAndCollectsOldAlc and new UpdateModule_SwapsInSession_AndCollectsTheOldAlc assert the old ALC is dead straight after the call with NO test-side GC and XAML parsed while loaded. Pre-fix ModuleLoader -> both FAIL (~1 s timeout); fixed -> 12/12 PASS (reload 103 ms, in-session update 112 ms, outcome Updated).
- Found on the way: the TASK-026 test pattern itself pinned the ALC (record.LoadContext read in the same frame as ReloadModule); fixed in the tests + loader.md/integration-testing.md.
- AC#3 (manual Revit check of the four real modules + Update Modules) pending the user.

AC#3 manual check (user, Revit 2026, fixed Release core, no rvt-mcp scripts, 2026-11-08): Module Management reload of AlphaModule, BetaModule, PyRevit Analysis and PyRevit Project — all PASS, no unload-timeout warnings. Update Modules alpha-module 1.1.0 -> 1.2.0 — PASS, applied in-session with no restart. (A first attempt with a mis-built package — min-core-version bumped to 1.2.0 by an unanchored regex — also exercised the in-session swap -> gate rejection -> rollback -> reload of 1.1.0 path cleanly, 'Released 2 WPF assembly-cache entries', no timeout.)
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Module ALCs never unloaded in Revit (every reload/update -> 'did not unload within timeout', Update Modules always restart-only). Two root causes, found live with rvt-mcp + heap dumps: (1) UnloadModule called OnUnload in the same frame as WaitForUnload, so a JIT temp kept the module alive through the wait; (2) WPF's process-wide caches (XamlSchemaContext._xmlnsInfo/_unexaminedAssemblies, SafeSecurityHelper._assemblies x3) hold every loaded assembly strongly once XAML is parsed. Fixed by moving OnUnload+initiate into a NoInlining frame that returns before the wait, and a reflection-only, never-throwing WpfAssemblyCacheScrubber called before Unload(). The TASK-026 test pattern was itself pinning the ALC and was corrected. Verified: headless 460/460 (R25+R26) incl. real-ALC unload tests and a WPF canary; in-Revit 12/12 (pre-fix both new tests fail); manual reload of all four modules and in-session Update Modules pass. Caveat recorded: modules loaded while rvt-mcp compiles a send_code script stay pinned (tool artefact).
<!-- SECTION:FINAL_SUMMARY:END -->
