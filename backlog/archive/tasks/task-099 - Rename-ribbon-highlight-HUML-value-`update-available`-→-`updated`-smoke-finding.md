---
id: TASK-099
title: >-
  Rename ribbon highlight HUML value `update-available` → `updated` (smoke
  finding)
status: Done
assignee: []
created_date: '2026-07-04 10:14'
updated_date: '2026-07-04 10:22'
labels:
  - route-to-v1
  - huml-schema
  - ribbon
milestone: m-15
dependencies: []
references:
  - src/RadKit.Revit.SDK/Config/ModuleHighlightMode.cs
  - src/RadKit.Revit.Core/Ribbon/AdWindowsBridge.cs
  - .claude/rules/huml.md
priority: medium
ordinal: 97000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
RV1-B smoke session finding (doc-002): the badge marks a command as UPDATED (Autodesk's own AdWindows HighlightMode member is literally "Updated"); `update-available` is semantically wrong for it. Rename ModuleHighlightMode.UpdateAvailable → Updated; HUML value becomes `highlight: "updated"` via the existing kebab-case policy (LenientEnumConverterFactory derives names by reflection — no converter change). Old `update-available` manifests soft-fail with the TASK-060 warning naming the new allowed values (acceptable pre-V1; only sample modules exist). Note: `"updated"` was previously the canonical INVALID-value example in TASK-060's tests/fixture — swap that fixture to a genuinely invalid value.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
`ModuleHighlightMode.UpdateAvailable` → `Updated`; HUML value `"updated"` maps automatically via the kebab-case policy (converter derives names by reflection — zero converter change). AdWindowsBridge maps `Updated => "Updated"` (Autodesk's own member name). AlphaModule + sample-module fixtures updated; TASK-060's invalid-value fixture switched from "updated" (now canonical) to "sparkly"; multi-word kebab mapping stays pinned via a synthetic `MultiWordProbe` enum in HumlConverterDirectTests (no product enum has a multi-word member any more). huml.md field tables + wpf.md historical notes updated. Old `update-available` manifests soft-fail with the TASK-060 warning naming the new allowed values (accepted pre-V1). Headless: 268 green.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
HUML ribbon badge value renamed `update-available` → `updated` (enum member Updated), matching the badge's semantics and Autodesk's AdWindows HighlightMode.Updated. Docs, fixtures and tests updated; old value soft-fails per TASK-060. Verify the badge renders in the re-verify session (AlphaModule huml already uses "updated").
<!-- SECTION:FINAL_SUMMARY:END -->
