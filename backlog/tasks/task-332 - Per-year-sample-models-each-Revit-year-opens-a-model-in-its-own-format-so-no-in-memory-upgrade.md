---
id: TASK-332
title: >-
  Per-year sample models: each Revit year opens a model in its own format, so no
  in-memory upgrade
status: Done
assignee:
  - '@claude'
created_date: '2026-12-12T21:30:35Z'
updated_date: '2026-12-12T21:52:06Z'
labels:
  - should-v1
  - testing
milestone: m-20
dependencies: []
priority: low
ordinal: 33310
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner request 2026-12-12. Measured on master: a test that opens a copy of sample.rvt takes about 0.4 s on 2025 (native), 0.9 s on 2026 and 1.2 to 1.4 s on 2027, because Revit upgrades the 2025-format model in memory on every open. About 13 tests open one, so the upgrade costs about 6 s per in-Revit run on 2026 and 10 s on 2027 (about 15% of the run); module authors' runs pay the same. Ship sample-2025.rvt, sample-2026.rvt and sample-2027.rvt in SDK.Testing; its targets copy the build's RevitYear file as RadKitSamples\sample.rvt, so SampleModels.Basic and its contract are unchanged.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The package pack and the module template tier still work (the bundle and template jobs)
- [x] #2 SDK.Testing ships a model saved in each year's format where a commercial save exists (2025: sample.rvt, 2026: sample-2026.rvt; 2027 follows in TASK-333); the build copies the one for RevitYear as RadKitSamples\sample.rvt, else sample.rvt
- [x] #3 SampleModels.Basic, its docs and the in-Revit suite pass on 2025, 2026 and 2027; a sample-opening test on 2026 is measured faster than before (2027: TASK-333)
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
Save the 2025-format sample upgraded in a licensed Revit 2026 and 2027 under a neutral path (C:\Temp\radkit-samples), check each for personal data (bytes and BasicFileInfo). Commit sample-2025/2026/2027.rvt; the targets copy sample-$(RevitYear).rvt as RadKitSamples\sample.rvt, falling back to sample.rvt; the per-year package packs its year's model as build\samples\sample.rvt. Measure a sample-opening test before and after on 2026 and 2027.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Measured: a sample-opening test on 2026 went from about 0.9 s to 0.3 s (the suite's test time 20.0 s to 12.0 s), the same as 2025's native open. 2027 opening the 2026-format model gained nothing (24.8 s vs 24.5 s), so the targets have no previous-year fallback. The 2026 save was made from a licensed (not Viewer) Revit 2026 with TEMP/TMP set to a neutral folder: the first save embedded the session temp path, which named the Windows user, and was discarded; the kept file has no username, AppData path or education flag (byte scan, UTF-8 and UTF-16; BasicFileInfo username empty). Revit 2027 here is an education licence, so no 2027 save was made (TASK-333). The copy is now Always, not PreserveNewest: switching the chosen model left the newer 2026 file in a 2027 output. In-Revit suite 62/62 on 2025, 2026 and 2027; the 2025-format path is master's; pack lists both models; fast loop 1853, format clean.

Owner asked for the 2027 model too: sample-2027.rvt saved from the education-licence Revit 2027 (neutral temp and save path, byte scan clean, BasicFileInfo username empty), in its own commit. 2027: sample opens ~1.0 s to ~0.4 s, suite test time 24.8 s to 13.9 s, 62/62. Whether it ships or is replaced from a commercial licence is TASK-333.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
SDK.Testing now ships sample-2026.rvt and sample-2027.rvt beside the 2025-format sample.rvt, and its targets copy the build's year's own save as RadKitSamples\sample.rvt when there is one, so SampleModels.Basic opens without an in-memory upgrade: per open ~0.9 s to ~0.3 s on 2026 and ~1.0 s to ~0.4 s on 2027; in-Revit test time 20.0 s to 12.0 s (2026) and 24.8 s to 13.9 s (2027), module authors' runs included. 2025 keeps sample.rvt. The copy is Always rather than PreserveNewest, so a year or package change never leaves the wrong year's model in the output. Both files were saved with a neutral temp folder and save path and byte-scanned for personal data. sample-2027.rvt came from an education-licence Revit 2027 at the owner's request, in its own commit; whether it ships or is replaced from a commercial licence before the first public release is TASK-333. SDK.Testing's package grows by ~3.6 MB. Docs: integration-testing.md, SampleModels' XML doc, the integration script's comment.
<!-- SECTION:FINAL_SUMMARY:END -->
