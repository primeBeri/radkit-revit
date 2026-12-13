---
id: TASK-036
title: Add a proxy-slot capacity audit and graceful overflow handling
status: Done
assignee:
  - primeBeri
created_date: '2026-06-21T21:08:00Z'
updated_date: '2026-12-13T00:35:25Z'
labels:
  - should-v1
milestone: m-20
dependencies:
  - TASK-238
modified_files:
  - src/RadKit.Revit.Core/Commands/ProxySlotCounter.cs
  - src/RadKit.Revit.Core/Commands/PoolExhaustedCommand.cs
  - src/RadKit.Revit.Core/Commands/ProxyTypePool.cs
  - src/RadKit.Revit.Core/Ribbon/RibbonBuilder.cs
  - src/RadKit.Revit.SDK.Tests/ProxySlotCounterTests.cs
  - src/RadKit.Revit.SDK.IntegrationTests/RibbonIntegrationTests.cs
  - .claude/rules/commands.md
priority: low
ordinal: 22400
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** The proxy slot pools are fixed (256 command / 64 resource-link / 256 availability) and overflow throws fatally at ribbon-build time, failing the whole load with no warning. As ribbon richness adds more buttons across modules, this global ceiling becomes a real risk. (Distributed here from the architecture review because it touches ribbon/command building.)

**Outcome:** Log projected slot usage at startup, warn at >80% of any pool, and on exhaustion render a disabled "pool exhausted" placeholder for the overflowing button instead of throwing.

**Estimate:** ~1.5 ideal-dev-days.

Status 2026-12-06: implemented and merged (ee76daf). Headless coverage: ProxySlotCounterTests (exhaustion, threshold). AC#1 is observed in the field logs: radkit-20261206.log:72-76 (Revit 2026: command 24/256, link 7/64, availability 31/256) and radkit-20261206_001.log:25-29 (Revit 2025.5). Remaining work: one forced-overflow check in Revit for AC#2-4. Re-homed from the archived m-15. The old reference (.Analysis/Review_20260621.md §5.1) is git-ignored; the design is in .claude/rules/commands.md ("Proxy-slot exhaustion is non-fatal"). v1: Should-v1 via V1-06 (one module overflowing the pool must not stop other modules loading).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Startup logs the slot utilisation of each pool (command / link / availability). Check this now, citing the log lines above.
- [x] #2 With a throwaway module that declares enough resource-link buttons to exceed the 64-slot link pool (65 or more), startup logs the >80% warning for the link pool.
- [x] #3 Each overflowing button renders as a greyed placeholder, and a warning names the pool, the module (by GUID is acceptable), the panel and the button.
- [x] #4 Other modules and their buttons load and run normally in the same session.
- [x] #5 The run (Revit build, module used) is recorded in the task notes, and the throwaway module is removed.
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
## Approach (approved 2026-06-29)

Make proxy-slot exhaustion non-fatal and add a startup capacity audit. Plan file:
`C:\Users\<user>\.claude\plans\playful-sleeping-snowflake.md`.

### Mechanism per AC
- **#1/#2** — new `ProxyTypePool.LogUtilisation()` called at end of `RibbonBuilder.BuildAll`: one
  `Log.Information` per pool (used/total/%), `Log.Warning` when `used/total > 0.80`.
- **#3** — `ProxyTypePool.Assign*` becomes non-throwing (returns `Type?`, null = exhausted);
  `RibbonBuilder` builds a greyed placeholder button + `Log.Warning` naming module/panel/button/pool.
- **#4** — no exception escapes any slot-assignment site, so build loops continue.

### Key decisions
1. Disable placeholders via a fixed `NeverAvailable : IExternalCommandAvailability` (`=> false`) +
   fixed `PoolExhaustedCommand : IExternalCommand` — standalone Core classes, NOT pool slots, so a
   placeholder consumes zero slots. Use `AvailabilityClassName`, not `RibbonItem.Enabled` (unused/
   unverified in Revit host). Placeholder name = `{guid:N}_Exhausted_{panel}_{button}` (slot-free).
2. `Assign*` returns `Type?`; the compiler forces all ~10 call sites to handle null (the AC#4 guard).
3. Availability-pool overflow degrades softly (button stays enabled, no `AvailabilityClassName`,
   warn) — placeholders only for command/link overflow.
4. Extract Revit-free `Commands/ProxySlotCounter.cs` POCO (dedup cache + capacity cap + utilisation
   + threshold) so the logic is headless-unit-testable; `ProxyTypePool` becomes a thin wrapper.

### Files
- new `Commands/ProxySlotCounter.cs` (POCO), `Commands/PoolExhaustedCommand.cs` (+ `NeverAvailable`)
- edit `Commands/ProxyTypePool.cs` (counters→ProxySlotCounter, Assign*→Type?, LogUtilisation)
- edit `Ribbon/RibbonBuilder.cs` (placeholder builder + null-handle every Assign* site +
  ResolveAvailability→string? + LogUtilisation call)
- new test `SDK.Tests/.../ProxySlotCounterTests.cs`

### Out of scope
No pool resizing / slot reclamation (log as M-Docs follow-up). Hot-reload diff only null-guarded.

### Verify
`pwsh tools/run-tests.ps1` (new tests + suite green) → `dotnet build` clean (Type? resolves at all
sites) → manual Revit 2026 smoke for AC#1-4 (utilisation log lines, >80% warning, greyed placeholder
on forced overflow, other buttons unaffected).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Implemented; full solution builds clean (0 warnings) and the headless xUnit suite is green
(168/168, incl. 8 new `ProxySlotCounterTests`).

**New files**
- `Commands/ProxySlotCounter.cs` — Revit-free POCO: stable key→index dedup cache, capacity cap
  (`TryReserve` returns false/-1 on exhaustion, never throws), `Fraction`/`ExceedsThreshold` maths.
- `Commands/PoolExhaustedCommand.cs` — `PoolExhaustedCommand : IExternalCommand` (placeholder
  `className`) + `NeverAvailable : IExternalCommandAvailability` (`=> false`). Standalone, not pool
  slots → a placeholder costs zero slots.

**Changed**
- `Commands/ProxyTypePool.cs` — counters → 3× `ProxySlotCounter`; `Assign*` now return `Type?`
  (null = exhausted, throw removed); new `LogUtilisation()` (Information per pool, Warning when
  `used/total > 0.80`).
- `Ribbon/RibbonBuilder.cs` — `BuildExhaustedPlaceholder` (greyed, slot-free name
  `{guid:N}_Exhausted_{panel}_{button}`, warns naming pool/module/panel/button); every `Assign*`
  call site null-handled (CreateButtonData push/link, BuildPulldownItem push/link, RegisterButton,
  GetProxyNameForButton); `ResolveAvailability` returns `string.Empty` on availability-pool
  exhaustion (Revit default availability — NOT null, the setter rejects null); `LogUtilisation()`
  called at end of `BuildAll`.
- `IntegrationTests/RibbonIntegrationTests.cs` — null-forgive/assert the now-`Type?` Assign returns.
- `.claude/rules/commands.md` — new "Proxy-slot exhaustion is non-fatal" section (DoD #1).

**DoD:** #1 rules documented; #2 deferred scope (raise ceiling / reclaim slots) logged as TASK-056
(m-7); #3 no HUML schema/Huml.Net change, so huml.md untouched (N/A).

**Still pending (in-Revit, per CLAUDE.md ribbon paths are manually verified):** the 4 ACs are
in-Revit observable. Manual Revit 2026 smoke needed to confirm — (#1) three "proxy-slot pool …"
Information lines at startup; (#2) ">80% approaching capacity" Warning (force by temporarily
lowering a pool capacity or loading >256 buttons); (#3) a greyed, unclickable placeholder per
overflowing button + the per-overflow Warning; (#4) all other modules/buttons still load. ACs left
unchecked until that smoke is run.

Forced-overflow leg, 2026-12-09, run unattended by Claude on Revit 2026.5 (26.5.0.55), with the Core from master plus TASK-152:
- Throwaway module "ZzSlotFlood": GUID 00000036-0000-4000-8000-000000000036, id slot-flood-036, built on AlphaModule.dll, with 66 resource-link buttons in 6 panels on the tab "RAD·kit Slot Flood". Scripts: legs036.ps1 (Start/Finish) plus an in-process rvt-mcp ribbon query.
- AC#2 PASS: "RAD·kit proxy-slot pool 'link' at 100% (64/64) — approaching capacity; further buttons in this pool will render as disabled placeholders".
- AC#3 PASS: 9 placeholders, each with a Warning naming the pool, button, panel and module GUID, for example "link slot pool exhausted — rendering disabled placeholder for button Flood66 in panel Flood Panel 6 (module "00000036-…")". Greyed, verified in-process: each placeholder is PoolExhaustedCommand with NeverAvailable, and its AdWindows CommandHandler.CanExecute is false. Real buttons (L01, L64, Hello Alpha) return true. (AdWindows IsEnabled reads true for all items and does not reflect Revit's availability classes.)
- AC#4 NOT MET as written: every module loaded with no ERR or FTL lines, and Alpha's Hello command ran (its dialog opened). But the ribbon builds by tab, so the flood tab built first, and 7 of the 9 placeholders were AlphaModule's and BetaModule's link buttons; the flood module lost only Flood65 and Flood66. Filed as TASK-238 (Bug Fixes, should-v1, ordinal 22420), which this task now depends on for an AC#4 re-run.
- AC#5 PASS: the throwaway module, its ribbon session and the scratch model are removed; the 2026 Modules folder is back to AlphaModule, BetaModule and the two PyRevit modules.
Paused: AC#4 waits for TASK-238.

2026-12-09 (Claude): AC#4 met after TASK-238. The same 66-link flood on Revit 2026 (26.5.0.55) now leaves every module's links live: the link pool shows 73/256 with no placeholder warnings. Alpha, Beta and the flood module loaded, with no ERR or FTL lines, and Alpha's Hello command ran. The throwaway module was removed.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:41Z

---

P0b backlog rewrite (2026-12 audit): update (re-homed from archived m-15; AC#1 checked from field logs; returned to To Do pending the forced-overflow smoke). Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Proxy-slot exhaustion is non-fatal and visible. Startup logs each pool's utilisation and warns above 80%. A button beyond its pool renders as a disabled placeholder, with a warning naming the pool, module GUID, panel and button, and every other module keeps loading. The forced-overflow leg in Revit 2026 confirmed AC#1-3 and #5. AC#4 failed on the 64-slot link pool, because the flood tab built first and took other modules' links; TASK-238 enlarged the pool to 256, and the re-run passes.
<!-- SECTION:FINAL_SUMMARY:END -->
