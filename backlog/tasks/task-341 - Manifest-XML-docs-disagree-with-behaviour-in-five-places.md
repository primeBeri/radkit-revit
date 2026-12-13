---
id: TASK-341
title: Manifest XML docs disagree with behaviour in five places
status: Done
assignee:
  - '@claude'
created_date: '2026-12-13T02:56:50Z'
updated_date: '2026-12-13T03:48:48Z'
labels:
  - should-v1
  - docs
milestone: m-20
dependencies: []
priority: low
ordinal: 34160
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-085 (writing docs/conventions/module-manifest.md against the code). 1) PulldownItem.Name says 'unique within the pulldown' and ButtonConfig.Name says uniqueness is 'not validated here', but ModuleManifest.Validate hard-fails a duplicate name anywhere in a panel (TASK-103). 2) PulldownItem.Availability says push items only; RibbonBuilder also honours it on resource-link items (TASK-097). 3) ModuleManifest.Highlight says 'top-level buttons'; whether items and stacked children inherit it is not stated. 4) ValidateRibbon warns for a split-button with no items but not for an empty pulldown. 5) huml.md says a bad stack or split-button is 'skipped'; ValidateRibbon only warns and the builder skips (unverified). Fix the XML docs (and 4 if it is a gap), keeping module-manifest.md in step.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The XML docs of PulldownItem.Name, ButtonConfig.Name, PulldownItem.Availability, ModuleManifest.Highlight and ButtonConfig.Items state the shipped behaviour
- [x] #2 An empty pulldown warns in ValidateRibbon, as an empty split does, top-level and stacked; headless tests red then green
- [x] #3 module-manifest.md and huml.md agree with the code; the other rules, conventions and templates swept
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
Self-approved (owner delegation), one Standard task + checks. Verified each claim against the code: 1) Validate's AddDuplicateRibbonNameErrors is panel-wide and fatal; 2) BuildPulldownItem honours availability on resource-link items (TASK-097); 3) every buildable leaf uses leaf.Highlight ?? module default (BuildProxyNameToHighlightMap), composite faces inherit via AdWindowsBridge's fallback; 4) gap: CreateButtonData builds an empty pulldown with no warning, and stacked pulldown/split children are not checked for items; 5) huml.md is right that a bad stack is skipped (BuildStack 'Skipping stack'), but an empty split/pulldown is only warned, not skipped. Fix: ValidateRibbon warns for empty pulldowns (top-level) and empty pulldown/split stacked children (TDD); correct the XML docs, module-manifest.md and huml.md. Inline self-review (single Standard task).
<!-- SECTION:PLAN:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The manifest's XML docs, `module-manifest.md` and `huml.md` now state what the code does. One validation gap is closed.

**Each claim checked against the code**
1. **Names:** a `name:` must be unique in the whole **panel**, and a duplicate fails the module (`Validate`, TASK-103). `PulldownItem.Name` said "within the pulldown"; `ButtonConfig.Name` said "not validated here". Both corrected.
2. **Availability:** `PulldownItem.Availability` applies to resource-link items as well as push items (TASK-097).
3. **Highlight:** the module's `highlight` is inherited by every ribbon button that sets none, whether top-level, stacked or a dropdown item, and a pulldown or split face always shows it. It previously said "top-level buttons".
4. **Gap, fixed:** an empty `pulldown` built a face with nothing behind it and gave no warning. Empty pulldown or split children of a stack were not checked at all. `ValidateRibbon` now warns for both (3 new headless tests, red then green).
5. **huml.md:** it is right that a bad stack is skipped (`BuildStack`). An empty split or pulldown is only warned about, not skipped, and the docs now say so. The failure summary in `module-manifest.md` separates "skipped" from "a warning only".

**Checks:** headless 1923/0, format clean, SDK built for R25/R27 with 0 warnings. Swept the other rules, conventions, spec and templates: no other copies.
<!-- SECTION:FINAL_SUMMARY:END -->
