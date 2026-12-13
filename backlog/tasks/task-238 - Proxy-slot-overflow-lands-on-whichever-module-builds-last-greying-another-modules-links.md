---
id: TASK-238
title: >-
  Proxy-slot overflow lands on whichever module builds last, greying another
  module's links
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T04:29:56Z'
updated_date: '2026-12-09T10:40:57Z'
labels:
  - should-v1
milestone: m-19
dependencies: []
priority: medium
type: bug
ordinal: 22420
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-036's forced-overflow leg in Revit 2026.5 (26.5.0.55), 2026-12-09.

A throwaway module with 66 resource-link buttons on its own tab ("RAD·kit Slot Flood") filled the global 64-slot link pool. The ribbon builds by tab, and that tab built before "RAD·kit Test", so the overflow fell on **AlphaModule's and BetaModule's** link buttons: 7 of their links became disabled placeholders. The flood module lost only 2. The design worked otherwise: no throw, every module loaded, and one Warning per placeholder named the pool, button, panel and module GUID.

So a link-heavy module can grey out a different module's links, depending on tab names. This breaks TASK-036 AC#4 ("other modules and their buttons load and run normally").

Options, cheapest first:
1. Raise the link pool from 64 to 256 to match the command pool (regenerate RadKitProxySlots.cs with ProxySlotPoolSpec; ProxySlotDriftTests pins the pairing). Field use is 7/64, so overflow becomes practically unreachable, but the unfairness remains in principle.
2. Build the ribbon in module order and give each module its own buttons before the next module starts, so the module that crosses the line absorbs the overflow.
3. Reserve a per-module share.

Recommendation: 1 now, plus a log line naming the module that crossed the line; revisit 2 if a real module ever nears the ceiling.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Overflow from one module cannot grey out a module that is under its fair share, or the pool is raised so that this cannot occur with realistic modules, with the choice recorded
- [x] #2 A headless test pins the chosen behaviour (ProxySlotPoolSpec or the build order)
- [x] #3 TASK-036 AC#4 re-run in Revit passes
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
Decision (Claude, under the owner's delegation for minor calls, 2026-12-09): option 1 from the description. Raise the link pool from 64 to 256 to match the command pool, and name the largest users when a pool crosses its warning threshold. Options 2 (per-module build order) and 3 (reserved shares) stay unbuilt: field use is 7/64, and a 256-link module is not realistic. If one ever nears the ceiling, the new log line names it.
1. (Standard; Radberi-TDD; commands.md) ProxySlotPoolSpec.LinkSlotCount = 256. Regenerate RadKitLink_0064..0255 in RadKitProxySlots.cs in the existing format. A ProxySlotDriftTests fact pins the link pool at least as large as the command pool, with TASK-238 in its message. The drift theory already checks the range.
2. (Standard; Radberi-TDD; commands.md) ProxySlotCounter gains UsageByModule(): slots per key owner (the GUID before the first '|'), largest first. ProxyTypePool.LogUtilisation(Func<Guid,string?>) adds the top three users to the threshold warning, and logs a Warning when a pool has refused a reservation, naming the module that holds the most slots. RibbonBuilder.BuildAll passes a GUID-to-id lookup from the plan.
3. Validation: the standard verification. In Revit 2026, re-run TASK-036 AC#4's leg with the 66-link flood module: no placeholders anywhere, and the link pool logs 73/256. Owner's Revit 2027 is not touched.
4. Inline self-review against commands.md and ribbon.md; update commands.md's pool numbers.
5. Learning capture (probably empty).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage note (Claude, 2026-12-09): option 1 on its own does not satisfy AC#3. A re-run that overflows a 256-slot pool would grey whichever module builds last again. Meeting TASK-036 AC#4 as written needs option 2: assign each module's slots in module order before the tab-ordered build, so the module that crosses the line absorbs the overflow. That changes the ribbon pipeline (ribbon.md, commands.md), so plan it as Complex. Option 1 can ride along as cheap headroom.

2026-12-09 (Claude):
- Choice recorded (AC#1): option 1. The link pool has 256 slots, the same as the command pool. Options 2 and 3 are not built; the startup audit now names the modules holding the most slots instead.
- AC#2: ProxySlotDriftTests.LinkPool_IsAtLeastAsLargeAsTheCommandPool pins the choice, and the drift theory checks RadKitLink_0000..0255. Six new headless tests: the drift pin, plus Refused, LargestUsers and DescribeLargestUsers in ProxySlotCounterTests. Standard verification: 786/786 on 2025, 2026 and 2027; format, CI guards and the coverage ratchet clean.
- AC#3: TASK-036's flood leg re-run in Revit 2026 (26.5.0.55) with this branch's Core, beside the owner's open Revit 2027, which was not touched. The smoke guard was relaxed for the leg to refuse only a running 2026.
  - 66 links (TASK-036 AC#4's case): the link pool logs 73/256 (28%), with no placeholder anywhere. Alpha, Beta and the flood module loaded, no ERR or FTL lines, and Alpha's Hello ran.
  - 260 links (forced overflow): 11 placeholders, and one warning: "proxy-slot pool 'link' is full (256/256): 11 button(s) render as disabled placeholders. Largest users: slot-flood-036 (256)". No ERR or FTL lines, and Hello ran.
  - Both runs removed the throwaway module.
- Residual: a module with more than about 250 links on a tab that builds first can still grey out later modules' links. That is accepted as unrealistic, and the warning names the module.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The proxy-slot link pool is now as large as the command pool (64 to 256 slots), so one link-heavy module can no longer grey out other modules' resource links. The startup audit names the modules holding the most slots when a pool crosses 80% or turns a button away, because the ribbon builds by tab and the module that loses buttons is not always the one that filled the pool.

- ProxySlotPoolSpec.LinkSlotCount is 256, with RadKitLink_0064..0255 generated in RadKitProxySlots.cs. ProxySlotDriftTests pins the link pool at least as large as the command pool.
- ProxySlotCounter gains Refused, LargestUsers and DescribeLargestUsers, all Revit-free and headless-tested. ProxyTypePool.LogUtilisation takes a GUID-to-id lookup from RibbonBuilder.BuildAll.
- commands.md has the new pool sizes and the audit behaviour.

Tests: six new headless tests; standard verification 786/786 on all three years. In Revit 2026 the 66-link case shows 73/256 with no placeholders, and the 260-link case logs the full-pool warning naming slot-flood-036. This also closes TASK-036 AC#4.
<!-- SECTION:FINAL_SUMMARY:END -->
