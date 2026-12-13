---
id: TASK-259
title: ModuleManifest.Validate accepts '.' and '..' as a module id
status: Done
assignee: []
created_date: '2026-12-10T00:39:35Z'
updated_date: '2026-12-11T14:19:21Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: low
ordinal: 33550
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-035 (Pass 1 review). ModuleManifest.Validate (src/RadKit.Revit.SDK/ModuleManifest.cs:157) rejects an id unless Id == Path.GetFileName(Id), but Path.GetFileName('..') == '..' and Path.GetFileName('.') == '.', so both pass, although the message says traversal is rejected. The id names the module's shadow-copy directory. A fresh install is contained by PathContainment; check whether the shadow-copy path for an id goes through the containment guard too, then reject '.' and '..' in Validate (headless test first). The module template already refuses them (its generated build fails).
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (TASK-035 finishing): Bug Fixes, should-v1, Low. A fresh install is contained by PathContainment; this hardens Validate and corrects its message.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Already fixed by TASK-275 (PR #109); this duplicates TASK-247. ModuleManifest.Validate refuses an id of '.' or '..' (`id is not ("." or "..")`), tested by ModuleManifestValidationTests. RadKitPack's RADKIT009 refuses it as well (Test-ConsumerModule.ps1, "an id of '..'").
<!-- SECTION:FINAL_SUMMARY:END -->
