---
id: TASK-139
title: >-
  Major dependency updates: SkiaSharp 4, System.CommandLine 3,
  Serilog.Sinks.File 8
status: Done
assignee:
  - '@claude'
created_date: '2026-12-05T15:36:12Z'
updated_date: '2026-12-05T16:22:32Z'
labels: []
milestone: m-20
dependencies: []
references:
  - tools/RadKit.Revit.IconHelper
  - Directory.Packages.props
priority: low
type: chore
ordinal: 133000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
From the 2026-12-05 toolchain dependency check. Three major versions are behind. SkiaSharp 3.119.4→4.159.0 and System.CommandLine 2.0.9→3.0.0 are used only by the Icon Helper CLI at build time, so the risk is icon generation output and CLI parsing, not the add-in runtime. Serilog.Sinks.File 7.0.0→8.0.0 ships inside Core, which loads in Revit default ALC shared with other add-ins, so a version clash with another add-in matters more than API changes.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Icon Helper builds on SkiaSharp 4 and System.CommandLine 3, and regenerated icons are byte-identical or visually checked
- [x] #2 Serilog.Sinks.File 8 adopted, or the decision to hold at 7 recorded with the reason
- [x] #3 Standard verification passes for both years; bundle tier run because the deployed Core dependencies change
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for both Revit years (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. Bump SkiaSharp 4.159.0, System.CommandLine 3.0.0, Serilog.Sinks.File 8.0.0; relock both years.
2. IconHelper: build; regenerate a 14-symbol set (56 PNGs) with old vs new builds; compare bytes, pixels, and visually; check CLI parse behaviour unchanged.
3. Sinks.File 8: review changes since v7 against Core's AppLog configuration; adopt or hold with reason.
4. Standard verification both years + bundle tier. Inline self-review (<=3 Standard tasks). PR stacked on TASK-138.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
IconHelper: builds with 0 warnings on SkiaSharp 4.159.0 + System.CommandLine 3.0.0, no source change needed. Regenerated 56 PNGs (14 symbols x 16/32 x D/L): none byte-identical; pixel diffs confined to anti-aliased edges (old alpha in coarse 4x4-supersample steps, new finer coverage; max premultiplied delta 58 on edge pixels only). Visual old/new contact sheet at 6x: shapes indistinguishable. Committed icons/ not regenerated (no visible change, avoids churn). CLI: --help and argument handling match the old build (an unknown --flag after generate is taken as a symbol name in both).
Sinks.File 8 adopted: changes since v7 are always-flush on Fatal and a fix for an ObjectDisposedException race in PeriodicFlushToDiskSink, which is exactly the sink Core's AppLog builds (flushToDiskInterval: 2s). It requires Serilog >= 4.4.2 (already on 4.4.2 from TASK-137). Trade-off: AssemblyVersion 7.0.0.0 -> 8.0.0.0 in the shared default ALC, so an add-in that loaded Sinks.File 7 first would now win the race against us; per the core-dependency-isolation decision (2026-07-04) collisions are handled tactically, and Revit 2027 native isolation is TASK-109.
Verification: standard both years (476/476 each, 0 warnings, format clean); bundle tier OK with Serilog.Sinks.File.dll in Contents/2025 and Contents/2026.

PR #20 CI green — run 47541408304 (R25, R26, format, bundle).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Major updates: SkiaSharp 3.119.4 -> 4.159.0 and System.CommandLine 2.0.9 -> 3.0.0 (Icon Helper only, no source change; icons differ only in edge anti-aliasing, visually checked), Serilog.Sinks.File 7.0.0 -> 8.0.0 (adopted: fixes a dispose race in the periodic-flush sink Core uses). Lockfiles regenerated for both years. Verified: standard verification both years and the bundle tier. Risk: Sinks.File's AssemblyVersion rises to 8.0.0.0 in Revit's shared default ALC.
<!-- SECTION:FINAL_SUMMARY:END -->
