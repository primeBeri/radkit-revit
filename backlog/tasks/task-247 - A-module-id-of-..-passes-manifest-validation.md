---
id: TASK-247
title: A module id of '..' passes manifest validation
status: Done
assignee: []
created_date: '2026-12-09T14:03:37Z'
updated_date: '2026-12-11T14:09:20Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 33505
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-182 (Production Readiness, out of scope). ModuleManifest.Validate (src/RadKit.Revit.SDK/ModuleManifest.cs ~157) rejects path separators in id but accepts '..' because Path.GetFileName("..") == "..". The id names the shadow-copy folder, so '..' should be refused in Core too (RadKitPack's RADKIT009 already refuses it at pack time).
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Already fixed by TASK-275 (PR #109): ModuleManifest's folder-name check refuses an id of '.' or '..' (ModuleManifest.cs, `id is not ("." or "..")`), tested by ModuleManifestValidationTests (InlineData("..")). RADKIT009 refuses it at pack time too (Test-ConsumerModule.ps1, "an id of '..'"). Nothing to change; closed on TASK-248's branch.
<!-- SECTION:FINAL_SUMMARY:END -->
